using Godot;
using System.Collections.Generic;
using C = LvBuBiography.AttackSettings;

namespace LvBuBiography;

public enum AttackKind { BasicAttack, Skill }

public interface IAttackTarget
{
    float HitRadius { get; }
    void ReceiveHit(AttackKind kind);
    void ReceiveHit(AttackKind kind,float damage)=>ReceiveHit(kind);
    bool ReceiveHit(DamageInfo hit) { ReceiveHit(hit.Kind, hit.Damage); return true; }
}

public static class AttackResolver
{
    // Called once at the animation's impact phase, never on input or during windup.
    public static void Resolve(CharacterActor source, CharacterSkillDefinition skill)
        => ResolveAt(source, skill, source.GlobalPosition, null);

    // Sample only actual travel, so a blocked dash never checks its intended endpoint.
    public static void ResolveTravel(CharacterActor source, CharacterSkillDefinition skill, Vector3 from, HashSet<ulong> hitTargets)
    {
        Vector3 to = source.GlobalPosition;
        int steps = Mathf.Max(1, Mathf.CeilToInt(from.DistanceTo(to) / (skill.HitRange * CharacterDefaults.Half)));
        for (int i = 0; i <= steps; i++)
            ResolveAt(source, skill, from.Lerp(to, (float)i / steps), hitTargets);
    }

    private static void ResolveAt(CharacterActor source, CharacterSkillDefinition skill, Vector3 origin, HashSet<ulong> hitTargets)
    {
        if(!skill.DealsDamage)return;
        using var shape = new CylinderShape3D { Radius = source.SkillRange(skill), Height = skill.HitHeight };
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape,
            Transform = new Transform3D(Basis.Identity, origin + Vector3.Up * skill.HitHeight * CharacterDefaults.Half),
            CollisionMask = C.TargetLayer,
            Exclude = new Godot.Collections.Array<Rid> { source.GetRid() },
            CollideWithBodies = true,
            CollideWithAreas = false
        };
        Vector3 forward = source.GlobalBasis * Vector3.Back.Rotated(Vector3.Up, source.Heading);
        forward.Y = 0;
        forward = forward.Normalized();
        foreach (var result in source.GetWorld3D().DirectSpaceState.IntersectShape(query, C.MaxTargets))
        {
            if (result[C.ColliderKey].AsGodotObject() is not Node3D node || node == source || node is not IAttackTarget target) continue;
            if(node is CharacterActor actor && actor.IsDefeated)continue;
            Vector3 offset = node.GlobalPosition - origin;
            offset.Y = 0;
            float distance = offset.Length();
            // Include the target's edge when it overlaps the attack sector.
            float allowance = Mathf.Asin(Mathf.Clamp(target.HitRadius / Mathf.Max(distance, target.HitRadius), 0, 1));
            if (distance > target.HitRadius && forward.AngleTo(offset) > Mathf.DegToRad(skill.HitArcDegrees) * CharacterDefaults.Half + allowance) continue;
            // All melee attacks respect solid scenery, including targets within reach behind a wall.
            using var ray = PhysicsRayQueryParameters3D.Create(
                origin + Vector3.Up * skill.HitHeight * CharacterDefaults.Half,
                node.GlobalPosition + Vector3.Up * skill.HitHeight * CharacterDefaults.Half,
                CharacterDefaults.GroundLayer);
            if(node is PhysicsBody3D body)ray.Exclude=new Godot.Collections.Array<Rid> {source.GetRid(),body.GetRid()};
            if (source.GetWorld3D().DirectSpaceState.IntersectRay(ray).Count > 0) continue;
            if (hitTargets != null && !hitTargets.Add(node.GetInstanceId())) continue;
            Vector3 direction = distance > 0 ? offset.Normalized() : forward;
            ApplyHit(source, node, target, skill.HitKind, source.SkillDamage(skill), direction, skill.ImpactWeight);
        }
    }

    public static bool ApplyHit(CharacterActor source, Node3D node, IAttackTarget target,
        AttackKind kind, float damage, Vector3 direction, ImpactWeight weight, bool stopAttacker = true)
    {
        if (damage <= 0) return false;
        float height = node is CharacterActor actor ? actor.Definition.ColliderHeight * HitFeedbackSettings.ContactHeightRatio : HitFeedbackSettings.DefaultContactHeight;
        Vector3 point = node.GlobalPosition + Vector3.Up * height - direction * target.HitRadius;
        var hit = new DamageInfo(source, node, kind, damage, point, direction, weight);
        if (!target.ReceiveHit(hit)) return false;
        if (GodotObject.IsInstanceValid(source)) source.ConfirmHit(hit, stopAttacker);
        return true;
    }
}
