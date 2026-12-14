using Godot;

namespace LvBuBiography;

public enum ImpactWeight { Light, Heavy }
public enum HitReaction { Standard, ComboHold, ComboFinish }
public readonly record struct HitKnockback(Vector3 Direction, float Distance, float Duration, float Stun);

// One confirmed contact, shared by melee and projectiles. Direction is in world space.
public readonly record struct DamageInfo(
    PhysicsBody3D Attacker, Node3D Defender, AttackKind Kind, float Damage,
    Vector3 Position, Vector3 Direction, ImpactWeight Weight, HitReaction Reaction = HitReaction.Standard,
    HitKnockback? Knockback = null, float PostureDamage = 0);
