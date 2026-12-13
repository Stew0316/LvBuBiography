using Godot;
using System.Collections.Generic;
using C = LvBuBiography.AttackSettings;

namespace LvBuBiography;

public enum AttackKind { BasicAttack, Skill, HorseImpact }

public interface IAttackTarget
{
    float HitRadius { get; }
    void ReceiveHit(AttackKind kind);
    void ReceiveHit(AttackKind kind,float damage)=>ReceiveHit(kind);
    bool ReceiveHit(DamageInfo hit) { ReceiveHit(hit.Kind, hit.Damage); return true; }
}

public static class AttackResolver
{
    // Mounted physics contacts belong to the rider, including combo capture and
    // projectile hit sets. Never count horse and rider as separate opponents.
    public static Node3D DamageTarget(Node3D node)=>node is HorseMount mount?mount.Rider:node;
    public static Vector3 TargetOrigin(Node3D node)=>node is CharacterActor actor?actor.CombatOrigin:node.GlobalPosition;
    // Sweep the cutting section in world space, including the horse's actual displacement.
    // A target can take damage only once per swing, even across many physics frames.
    public static void ResolveBladeSweep(CharacterActor source, CharacterSkillDefinition skill,
        Vector3 fromInner, Vector3 fromTip, Vector3 inner, Vector3 tip, HashSet<ulong> hitTargets)
    {
        if(!skill.DealsDamage)return;
        int samples=Mathf.Max(1,Mathf.CeilToInt(Mathf.Max(fromInner.DistanceTo(inner),fromTip.DistanceTo(tip))/MountedAttackSettings.SweepSpacing));
        using var shape=new CapsuleShape3D {Radius=MountedAttackSettings.BladeRadius};
        using var query=new PhysicsShapeQueryParameters3D {Shape=shape,CollisionMask=C.TargetLayer,
            Exclude=new Godot.Collections.Array<Rid>{source.GetRid()},CollideWithBodies=true,CollideWithAreas=false};
        for(int sample=0;sample<=samples;sample++)
        {
            float fraction=(float)sample/samples;
            Vector3 a=fromInner.Lerp(inner,fraction),b=fromTip.Lerp(tip,fraction),edge=b-a;
            shape.Height=edge.Length()+shape.Radius*2;
            var basis=edge.LengthSquared()>RidingSettings.Epsilon?new Basis(new Quaternion(Vector3.Up,edge.Normalized())):Basis.Identity;
            query.Transform=new Transform3D(basis,(a+b)*CharacterDefaults.Half);
            foreach(var result in source.GetWorld3D().DirectSpaceState.IntersectShape(query,C.MaxTargets))
            {
                if(result[C.ColliderKey].AsGodotObject() is not Node3D collider)continue;
                var node=DamageTarget(collider);
                if(node==source || node is not IAttackTarget target || hitTargets.Contains(node.GetInstanceId()))continue;
                if(node is CharacterActor actor && actor.IsDefeated)continue;
                Vector3 origin=source.CombatOrigin;
                if(!HasClearPath(source,origin,node,HitFeedbackSettings.DefaultContactHeight))continue;
                Vector3 direction=TargetOrigin(node)-origin;direction.Y=0;
                direction=direction.LengthSquared()>RidingSettings.Epsilon?direction.Normalized():Vector3.Back.Rotated(Vector3.Up,source.Heading);
                if(ApplyHit(source,node,target,skill.HitKind,source.SkillDamage(skill),direction,skill.ImpactWeight))hitTargets.Add(node.GetInstanceId());
            }
        }
    }

    // Called once at the animation's impact phase, never on input or during windup.
    public static void Resolve(CharacterActor source, CharacterSkillDefinition skill)
        => ResolveAt(source, skill, source.CombatOrigin, null);

    // Sample only actual travel, so a blocked dash never checks its intended endpoint.
    public static void ResolveTravel(CharacterActor source, CharacterSkillDefinition skill, Vector3 from, HashSet<ulong> hitTargets)
    {
        Vector3 to = source.CombatOrigin;
        int steps = Mathf.Max(1, Mathf.CeilToInt(from.DistanceTo(to) / (skill.HitRange * CharacterDefaults.Half)));
        for (int i = 0; i <= steps; i++)
            ResolveAt(source, skill, from.Lerp(to, (float)i / steps), hitTargets);
    }

    private static void ResolveAt(CharacterActor source, CharacterSkillDefinition skill, Vector3 origin, HashSet<ulong> hitTargets)
    {
        if (!skill.DealsDamage) return;
        foreach (var node in TargetsInSector(source, origin, source.SkillRange(skill), skill.HitArcDegrees, skill.HitHeight))
        {
            if (hitTargets != null && !hitTargets.Add(node.GetInstanceId())) continue;
            Vector3 direction = TargetOrigin(node) - origin; direction.Y = 0;
            direction = direction.LengthSquared() > 0 ? direction.Normalized() : source.GlobalBasis * Vector3.Back.Rotated(Vector3.Up, source.Heading);
            ApplyHit(source, node, (IAttackTarget)node, skill.HitKind, source.SkillDamage(skill), direction, skill.ImpactWeight);
        }
    }

    public static List<Node3D> TargetsInSector(CharacterActor source, Vector3 origin, float range, float arc, float height)
    {
        var targets = new List<Node3D>();
        var found = new HashSet<ulong>();
        using var shape = new CylinderShape3D { Radius = range, Height = height };
        using var query = new PhysicsShapeQueryParameters3D {
            Shape = shape, Transform = new Transform3D(Basis.Identity, origin + Vector3.Up * height * CharacterDefaults.Half),
            CollisionMask = C.TargetLayer, Exclude = new Godot.Collections.Array<Rid> { source.GetRid() },
            CollideWithBodies = true, CollideWithAreas = false };
        Vector3 forward = source.GlobalBasis * Vector3.Back.Rotated(Vector3.Up, source.Heading);
        forward.Y = 0; forward = forward.Normalized();
        foreach (var result in source.GetWorld3D().DirectSpaceState.IntersectShape(query, C.MaxTargets))
        {
            if (result[C.ColliderKey].AsGodotObject() is not Node3D collider) continue;
            var node=DamageTarget(collider);
            if(node==source || node is not IAttackTarget target || !found.Add(node.GetInstanceId()))continue;
            if (node is CharacterActor actor && actor.IsDefeated) continue;
            Vector3 offset = TargetOrigin(node) - origin; offset.Y = 0;
            float distance = offset.Length();
            float allowance = Mathf.Asin(Mathf.Clamp(target.HitRadius / Mathf.Max(distance, target.HitRadius), 0, 1));
            if (distance > target.HitRadius && forward.AngleTo(offset) > Mathf.DegToRad(arc) * CharacterDefaults.Half + allowance) continue;
            if (HasClearPath(source, origin, node, height * CharacterDefaults.Half)) targets.Add(node);
        }
        targets.Sort((a, b) => TargetOrigin(a).DistanceSquaredTo(origin).CompareTo(TargetOrigin(b).DistanceSquaredTo(origin)));
        return targets;
    }

    // 武将与士兵共用场景遮挡检查，排除攻击者及当前目标。
    public static bool HasClearPath(PhysicsBody3D source, Vector3 origin, Node3D target, float height)
    {
        using var ray = PhysicsRayQueryParameters3D.Create(origin + Vector3.Up * height,
            TargetOrigin(target) + Vector3.Up * height, CharacterDefaults.GroundLayer);
        if (target is PhysicsBody3D body) ray.Exclude = new Godot.Collections.Array<Rid> { source.GetRid(), body.GetRid() };
        return source.GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
    }

    // 统一结算伤害与接触点，仅武将攻击者需要确认顿帧和怒气。
    public static bool ApplyHit(PhysicsBody3D source, Node3D node, IAttackTarget target,
        AttackKind kind, float damage, Vector3 direction, ImpactWeight weight, bool stopAttacker = true,
        HitReaction reaction = HitReaction.Standard, HitKnockback? knockback = null)
    {
        if (damage <= 0) return false;
        if (node is HorseMount mount)
        {
            if (mount.Rider == null) return false;
            node = mount.Rider;
            target = mount.Rider;
        }
        if (node == source) return false;
        var actor = node as CharacterActor;
        float height = actor?.ContactHeight ?? HitFeedbackSettings.DefaultContactHeight;
        float reach = actor?.Mount?.BodyReach(-direction) ?? target.HitRadius;
        Vector3 point = TargetOrigin(node) + Vector3.Up * height - direction * reach;
        var hit = new DamageInfo(source, node, kind, damage, point, direction, weight, reaction, knockback);
        if (!target.ReceiveHit(hit)) return false;
        if (source is CharacterActor attacker && GodotObject.IsInstanceValid(attacker)) attacker.ConfirmHit(hit, stopAttacker);
        return true;
    }
}
