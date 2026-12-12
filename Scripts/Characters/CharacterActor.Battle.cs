using Godot;
using System.Collections.Generic;

namespace LvBuBiography;

public partial class CharacterActor : IAttackTarget
{
    public float Health { get; private set; }
    public bool IsDefeated => Health <= 0;
    public float HitRadius => IsMounted?Mount.HitRadius:Definition.ColliderRadius;
    internal float ContactHeight => IsMounted ? MountedCombatSettings.ContactHeight :
        Definition.ColliderHeight * HitFeedbackSettings.ContactHeightRatio;
    private readonly Dictionary<string, float> _cooldowns = new();

    public float GetCooldownRemaining(string id) => _cooldowns.GetValueOrDefault(id);

    private void TickCooldowns(float elapsed)
    {
        DodgeCooldownRemaining = Mathf.Max(0, DodgeCooldownRemaining - elapsed);
        foreach (var id in new List<string>(_cooldowns.Keys))
        {
            float remaining = Mathf.Max(0, _cooldowns[id] - elapsed);
            if (remaining <= 0) _cooldowns.Remove(id);
            else _cooldowns[id] = remaining;
        }
    }

    public void ReceiveHit(AttackKind kind)
        => ReceiveHit(kind,kind==AttackKind.BasicAttack?BattleSettings.BasicDamage:BattleSettings.SkillDamage);

    public void ReceiveHit(AttackKind kind,float damage)
        => ReceiveHit(new DamageInfo(null, this, kind, damage,
            CombatOrigin + Vector3.Up * ContactHeight,
            GlobalBasis * Vector3.Forward.Rotated(Vector3.Up, Heading), ImpactWeight.Light));

    public bool ReceiveHit(DamageInfo hit)
    {
        if (IsDefeated || IsRecoveringFromFall || IsDodgeInvulnerable || hit.Damage<=0) return false;
        Health = Mathf.Max(0, Health - hit.Damage);
        ReactToHit(hit);
        if(SupportsUltimate && !IsUltimateSequence)Rage=Mathf.Min(WarGodSettings.MaxRage,Rage+WarGodSettings.HurtRage);
        if (!IsDefeated) return true;
        ResetUltimate();
        InterruptAction();
        _hitStunRemaining = 0;
        _knockRemaining = 0;
        Velocity = Vector3.Zero;
        ActualSpeed = 0;
        RefreshMountedCombatPose();
        return true;
    }

    private void ResetBattle()
    {
        ResetGourd();
        ResetDodge();
        Health = Definition.MaxHealth;
        _cooldowns.Clear();
        ResetUltimate();
        ResetHitFeedback();
    }
}
