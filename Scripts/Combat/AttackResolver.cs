using Godot;
using C = LvBuBiography.AttackSettings;

namespace LvBuBiography;

public enum AttackKind { BasicAttack, Skill }

public interface IAttackTarget
{
    float HitRadius { get; }
    void ReceiveHit(AttackKind kind);
}

public static class AttackResolver
{
    // Called once at the animation's impact phase, never on input or during windup.
    public static void Resolve(CharacterActor source, CharacterSkillDefinition skill)
    {
        using var shape = new CylinderShape3D { Radius = skill.HitRange, Height = skill.HitHeight };
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape,
            Transform = new Transform3D(Basis.Identity, source.GlobalPosition + Vector3.Up * skill.HitHeight * CharacterDefaults.Half),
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
            Vector3 offset = node.GlobalPosition - source.GlobalPosition;
            offset.Y = 0;
            float distance = offset.Length();
            // Include the target's edge when it overlaps the attack sector.
            float allowance = Mathf.Asin(Mathf.Clamp(target.HitRadius / Mathf.Max(distance, target.HitRadius), 0, 1));
            if (distance > target.HitRadius && forward.AngleTo(offset) > Mathf.DegToRad(skill.HitArcDegrees) * CharacterDefaults.Half + allowance) continue;
            target.ReceiveHit(skill.HitKind);
        }
    }
}
