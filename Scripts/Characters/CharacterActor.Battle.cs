using Godot;
using System.Collections.Generic;

namespace LvBuBiography;

public partial class CharacterActor : IAttackTarget
{
    public float Health { get; private set; }
    public bool IsDefeated => Health <= 0;
    public float HitRadius => Definition.ColliderRadius;
    private readonly Dictionary<string, float> _cooldowns = new();

    public float GetCooldownRemaining(string id) => _cooldowns.GetValueOrDefault(id);

    private void TickCooldowns(float elapsed)
    {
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
    {
        if (IsDefeated || damage<=0) return;
        Health = Mathf.Max(0, Health - damage);
        if(SupportsUltimate && !IsUltimateSequence)Rage=Mathf.Min(WarGodSettings.MaxRage,Rage+WarGodSettings.HurtRage);
        if (!IsDefeated) return;
        ResetUltimate();
        ActiveSkill = null;
        _basicAttackQueued = false;
        Velocity = Vector3.Zero;
        ActualSpeed = 0;
        Play(Definition.IdleAnimation, true);
    }

    private void ResetBattle()
    {
        Health = Definition.MaxHealth;
        _cooldowns.Clear();
        ResetUltimate();
    }
}
