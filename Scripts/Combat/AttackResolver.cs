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
    private static readonly CapsuleShape3D PooledBladeShape = new() { Radius = MountedAttackSettings.BladeRadius };
    private static readonly PhysicsShapeQueryParameters3D PooledBladeQuery = new()
    {
        Shape = PooledBladeShape,
        CollisionMask = C.TargetLayer,
        CollideWithBodies = true,
        CollideWithAreas = false
    };
    private static readonly Godot.Collections.Array<Rid> PooledBladeExclude = new();

    private static readonly CylinderShape3D PooledSectorShape = new();
    private static readonly PhysicsShapeQueryParameters3D PooledSectorQuery = new()
    {
        Shape = PooledSectorShape,
        CollisionMask = C.TargetLayer,
        CollideWithBodies = true,
        CollideWithAreas = false
    };
    private static readonly Godot.Collections.Array<Rid> PooledSectorExclude = new();
    private static readonly HashSet<ulong> PooledFoundIds = new();
    private static readonly List<float> PooledTargetDistSq = new();

    private static readonly PhysicsRayQueryParameters3D PooledSightRay = new()
    {
        CollisionMask = CharacterDefaults.GroundLayer,
        CollideWithBodies = true,
        CollideWithAreas = false
    };
    private static readonly Godot.Collections.Array<Rid> PooledSightExclude = new();

    // 将坐骑碰撞体映射回骑手，避免把马与人计作两个目标。
    public static Node3D DamageTarget(Node3D node)=>node is HorseMount mount?mount.Rider:node;
    // 返回受击目标的战斗判定中心点（武将用 CombatOrigin，其他节点用世界坐标）。
    public static Vector3 TargetOrigin(Node3D node)=>node is CharacterActor actor?actor.CombatOrigin:node.GlobalPosition;
    // 骑乘扫击按实际轨迹排除友军，马身与骑手只结算一次。
    // A target can take damage only once per swing, even across many physics frames.
    public static void ResolveBladeSweep(CharacterActor source, CharacterSkillDefinition skill,
        Vector3 fromInner, Vector3 fromTip, Vector3 inner, Vector3 tip, HashSet<ulong> hitTargets)
    {
        if(!skill.DealsDamage)return;
        int samples=Mathf.Max(1,Mathf.CeilToInt(Mathf.Max(fromInner.DistanceTo(inner),fromTip.DistanceTo(tip))/MountedAttackSettings.SweepSpacing));
        PooledBladeExclude.Clear();
        PooledBladeExclude.Add(source.GetRid());
        if(source.IsMounted)PooledBladeExclude.Add(source.Mount.GetRid());
        PooledBladeQuery.Exclude=PooledBladeExclude;
        var space=source.GetWorld3D().DirectSpaceState;
        for(int sample=0;sample<=samples;sample++)
        {
            float fraction=(float)sample/samples;
            Vector3 a=fromInner.Lerp(inner,fraction),b=fromTip.Lerp(tip,fraction),edge=b-a;
            PooledBladeShape.Height=edge.Length()+PooledBladeShape.Radius*2f;
            var basis=edge.LengthSquared()>RidingSettings.Epsilon?new Basis(new Quaternion(Vector3.Up,edge.Normalized())):Basis.Identity;
            PooledBladeQuery.Transform=new Transform3D(basis,(a+b)*CharacterDefaults.Half);
            var results=space.IntersectShape(PooledBladeQuery,C.MaxTargets);
            for(int r=0;r<results.Count;r++)
            {
                if(results[r][C.ColliderKey].AsGodotObject() is not Node3D collider)continue;
                var node=DamageTarget(collider);
                if(node==source || !ArmyBattle.CanHit(source,node) || node is not IAttackTarget target || hitTargets.Contains(node.GetInstanceId()))continue;
                if(node is CharacterActor actor && actor.IsDefeated)continue;
                Vector3 origin=source.CombatOrigin;
                if(!HasClearPath(source,origin,node,HitFeedbackSettings.DefaultContactHeight))continue;
                Vector3 direction=TargetOrigin(node)-origin;direction.Y=0;
                direction=direction.LengthSquared()>RidingSettings.Epsilon?direction.Normalized():Vector3.Back.Rotated(Vector3.Up,source.Heading);
                if(ApplyHit(source,node,target,skill.HitKind,source.SkillDamage(skill),direction,skill.ImpactWeight,postureDamage:skill.PostureDamage))hitTargets.Add(node.GetInstanceId());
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

    // 按动作配置结算扇区中的每个有效目标及其架势损失。
    private static void ResolveAt(CharacterActor source, CharacterSkillDefinition skill, Vector3 origin, HashSet<ulong> hitTargets)
    {
        if (!skill.DealsDamage) return;
        foreach (var node in TargetsInSector(source, origin, source.SkillRange(skill), skill.HitArcDegrees, skill.HitHeight))
        {
            if (hitTargets != null && !hitTargets.Add(node.GetInstanceId())) continue;
            Vector3 direction = TargetOrigin(node) - origin; direction.Y = 0;
            direction = direction.LengthSquared() > 0 ? direction.Normalized() : source.GlobalBasis * Vector3.Back.Rotated(Vector3.Up, source.Heading);
            ApplyHit(source, node, (IAttackTarget)node, skill.HitKind, source.SkillDamage(skill), direction, skill.ImpactWeight, postureDamage: skill.PostureDamage);
        }
    }

    // 扇区索敌先过滤友军，避免友方抢占近战锁定、连招捕获或骑乘选侧。
    public static List<Node3D> TargetsInSector(CharacterActor source, Vector3 origin, float range, float arc, float height)
    {
        var targets = new List<Node3D>();
        PooledFoundIds.Clear();
        PooledTargetDistSq.Clear();
        PooledSectorShape.Radius = range;
        PooledSectorShape.Height = height;
        PooledSectorExclude.Clear();
        PooledSectorExclude.Add(source.GetRid());
        if (source.IsMounted) PooledSectorExclude.Add(source.Mount.GetRid());
        PooledSectorQuery.Transform = new Transform3D(Basis.Identity, origin + Vector3.Up * height * CharacterDefaults.Half);
        PooledSectorQuery.Exclude = PooledSectorExclude;
        Vector3 forward = source.GlobalBasis * Vector3.Back.Rotated(Vector3.Up, source.Heading);
        forward.Y = 0; forward = forward.Normalized();
        float halfArc = Mathf.DegToRad(arc) * CharacterDefaults.Half;
        var results = source.GetWorld3D().DirectSpaceState.IntersectShape(PooledSectorQuery, C.MaxTargets);
        for (int r = 0; r < results.Count; r++)
        {
            if (results[r][C.ColliderKey].AsGodotObject() is not Node3D collider) continue;
            var node = DamageTarget(collider);
            if (node == source || !ArmyBattle.CanHit(source, node) || node is not IAttackTarget target || !PooledFoundIds.Add(node.GetInstanceId())) continue;
            if (node is CharacterActor actor && actor.IsDefeated) continue;
            Vector3 targetOrigin = TargetOrigin(node);
            Vector3 offset = targetOrigin - origin; offset.Y = 0;
            float distance = offset.Length();
            float allowance = Mathf.Asin(Mathf.Clamp(target.HitRadius / Mathf.Max(distance, target.HitRadius), 0, CharacterDefaults.Unit));
            if (distance > target.HitRadius && forward.AngleTo(offset) > halfArc + allowance) continue;
            if (!HasClearPath(source, origin, node, height * CharacterDefaults.Half)) continue;
            float distSq = targetOrigin.DistanceSquaredTo(origin);
            int insertAt = targets.Count;
            while (insertAt > 0 && PooledTargetDistSq[insertAt - 1] > distSq) insertAt--;
            targets.Insert(insertAt, node);
            PooledTargetDistSq.Insert(insertAt, distSq);
        }
        return targets;
    }

    // 武将与士兵共用场景遮挡检查，排除攻击者及当前目标。
    public static bool HasClearPath(PhysicsBody3D source, Vector3 origin, Node3D target, float height)
    {
        PooledSightRay.From = origin + Vector3.Up * height;
        PooledSightRay.To = TargetOrigin(target) + Vector3.Up * height;
        PooledSightExclude.Clear();
        PooledSightExclude.Add(source.GetRid());
        if (target is PhysicsBody3D body) PooledSightExclude.Add(body.GetRid());
        PooledSightRay.Exclude = PooledSightExclude;
        using var hit = source.GetWorld3D().DirectSpaceState.IntersectRay(PooledSightRay);
        return hit.Count == 0;
    }

    // 先检查阵营，再按攻防结算生命与架势，只有有效接触才触发命中反馈。
    public static bool ApplyHit(PhysicsBody3D source, Node3D node, IAttackTarget target,
        AttackKind kind, float damage, Vector3 direction, ImpactWeight weight, bool stopAttacker = true,
        HitReaction reaction = HitReaction.Standard, HitKnockback? knockback = null, float postureDamage = 0)
    {
        if (damage <= 0) return false;
        if (node is HorseMount mount)
        {
            if (mount.Rider == null) return false;
            node = mount.Rider;
            target = mount.Rider;
        }
        if (node == source || !ArmyBattle.CanHit(source,node)) return false;
        if (stopAttacker && kind != AttackKind.HorseImpact && reaction == HitReaction.Standard &&
            source is CharacterActor meleeAttacker && node is CharacterActor meleeDefender &&
            meleeAttacker.TryResolveWeaponClash(meleeDefender, TargetOrigin(meleeDefender) + Vector3.Up * meleeDefender.ContactHeight))
            return false;
        var battle = ArmyBattle.Of(source);
        var actor = node as CharacterActor;
        float before = actor?.Health ?? (node as SoldierCombatant)?.Health ?? 0;
        if (EnvironmentDirector.Active is { } env)
        {
            var (hgDmg, hgPosture) = env.HighGroundMultipliers(source.GlobalPosition, TargetOrigin(node));
            damage *= hgDmg;
            if (hgPosture > CharacterDefaults.Unit)
            {
                float baseP = postureDamage > 0f ? postureDamage
                    : kind == AttackKind.Skill ? (weight == ImpactWeight.Heavy ? PostureSettings.HeavySkill : PostureSettings.Skill)
                    : (weight == ImpactWeight.Heavy ? PostureSettings.Heavy : PostureSettings.Light);
                postureDamage = baseP * hgPosture;
            }
            if (source is CharacterActor { ActiveSkill.Lightning: true })
            {
                var (tDmg, tPosture) = env.ThunderSkillMultipliers(true);
                damage *= tDmg;
                if (tPosture > CharacterDefaults.Unit)
                {
                    float baseP = postureDamage > 0f ? postureDamage
                        : (weight == ImpactWeight.Heavy ? PostureSettings.HeavySkill : PostureSettings.Skill);
                    postureDamage = baseP * tPosture;
                }
            }
        }
        if (battle != null) damage = ArmyBattle.Scale(source, node, damage);
        damage = CharacterActor.CombatDamage(source, node, kind, damage);
        float height = actor?.ContactHeight ?? HitFeedbackSettings.DefaultContactHeight;
        float reach = actor?.Mount?.BodyReach(-direction) ?? target.HitRadius;
        Vector3 point = TargetOrigin(node) + Vector3.Up * height - direction * reach;
        var hit = new DamageInfo(source, node, kind, damage, point, direction, weight, reaction, knockback, postureDamage);
        if (!target.ReceiveHit(hit)) return false;
        float after = actor?.Health ?? (node as SoldierCombatant)?.Health ?? before;
        float dealt = before > after ? before - after : damage;
        battle?.Record(source, dealt, before);
        if (source is CharacterActor attacker && GodotObject.IsInstanceValid(attacker)) attacker.ConfirmHit(hit, stopAttacker);
        return true;
    }
}
