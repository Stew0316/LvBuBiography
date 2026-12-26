using Godot;
using U = LvBuBiography.WarGodSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterActor
{
    public float Rage { get; private set; }
    public float UltimateRemaining { get; private set; }
    public bool SupportsUltimate => Definition.HasWarGodUltimate || !string.IsNullOrEmpty(Definition.UltimateSkill);
    public bool IsUltimateActive => UltimateRemaining > 0;
    public bool IsUltimateSequence => IsWolfUltimate || IsZhaoYunUltimate || IsUltimateActive || ActiveSkill?.Id == U.AwakenId || ActiveSkill?.Id == U.FinishId;
    public bool CanUseUltimate => SupportsUltimate && !IsDefeated && !IsActing && (IsUltimateActive || Rage >= U.MaxRage) &&
        (IsMounted ? Definition.HasWarGodUltimate && CanUseMountedSkill(IsUltimateActive ? U.FinishId : U.AwakenId) : !IsCombatLocked && (!IsGuarding || IsParryCounterWindow));

    public float WarGodAttackSpeedMultiplier => IsUltimateActive ? U.AttackSpeedMultiplier : D.Unit;
    public float WarGodMoveSpeedMultiplier => IsUltimateActive ? U.MoveSpeedMultiplier : D.Unit;
    public float WarGodPostureBreakMultiplier => IsUltimateActive ? U.PostureBreakMultiplier : D.Unit;
    public int WarGodAwakenHits { get; private set; }
    public int WarGodExtendCount { get; private set; }
    public float WarGodHealTotal { get; private set; }

    private float _rageFromAttack;
    private WarGodAura _warGodAura;
    private bool _castingUltimate;

    // 演武场开局或复位时为支持大招的武将填满怒气。
    public void FillArenaRage()
    {
        if (SupportsUltimate && !IsUltimateSequence) Rage = U.MaxRage;
    }

    // 快捷消耗品（如烈火酒）调用：补充指定怒气，若已满或处于大招期间则返回 false。
    public bool TryAddRage(float amount)
    {
        if (!SupportsUltimate || IsDefeated || IsUltimateSequence || amount <= 0f || Rage >= U.MaxRage - U.ConsumableFullTolerance)
            return false;
        Rage = Mathf.Min(U.MaxRage, Rage + amount);
        return true;
    }

    // 触发大招开启或武神持续期间的二段终结「焚天裂地」。
    public bool TryUseUltimate()
    {
        if (!CanUseUltimate) return false;
        bool finish = IsUltimateActive;
        _castingUltimate = true;
        bool started;
        try { started = TryUseSkill(Definition.HasWarGodUltimate ? (finish ? U.FinishId : U.AwakenId) : Definition.UltimateSkill); }
        finally { _castingUltimate = false; }
        if (!started) return false;
        if (finish) UltimateRemaining = 0;
        else Rage = 0;
        return true;
    }

    // 重置武神、狂狼破阵与赵云大招的怒气、持续时间、特效与延长回血统计。
    private void ResetUltimate()
    {
        CancelWolfUltimate();
        CancelZhaoYunUltimate();
        Rage = 0;
        UltimateRemaining = 0;
        _rageFromAttack = 0;
        WarGodAwakenHits = 0;
        WarGodExtendCount = 0;
        WarGodHealTotal = 0f;
        _warGodAura?.Clear();
    }

    // 推进武神降临持续时间倒计时。
    private void TickUltimate(float delta)
    {
        UltimateRemaining = Mathf.Max(0, UltimateRemaining - delta);
    }

    // 结算武神开启威压震场（范围伤害/高破势/震退/瞬回50%架势）与二段终结焚天裂地。
    private void UltimateImpact(CharacterSkillDefinition skill)
    {
        if (skill.Id == U.AwakenId)
        {
            UltimateRemaining = U.Duration + EffectiveWarGodDurationBonus;
            if (MaxPosture > 0f) RestorePostureAmount(MaxPosture * U.AwakenPostureRestoreRatio);
            ResolveWarGodAwakenShockwave();
            _warGodAura?.Burst(this, false);
        }
        else if (skill.Id == U.FinishId)
        {
            ResolveWarGodFinisher(skill);
            _warGodAura?.Burst(this, true);
        }
    }

    // 开大瞬间以吕布为中心爆发 360° 武神威压波，震退小兵、削减敌将架势并打断非霸体起手。
    private void ResolveWarGodAwakenShockwave()
    {
        int hits = 0;
        foreach (var node in AttackResolver.TargetsInSector(this, CombatOrigin, U.AwakenRadius, U.AwakenArcDegrees, U.AwakenHeight))
        {
            Vector3 push = AttackResolver.TargetOrigin(node) - CombatOrigin;
            push.Y = 0f;
            push = push.LengthSquared() > MultiGeneralSettings.DirectionEpsilon
                ? push.Normalized()
                : GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading);
            var knock = new HitKnockback(push, U.AwakenKnockback, U.AwakenKnockDuration, U.AwakenStun);
            if (AttackResolver.ApplyHit(this, node, (IAttackTarget)node, AttackKind.Skill, U.AwakenDamage, push,
                ImpactWeight.Heavy, stopAttacker: false, knockback: knock, postureDamage: U.AwakenPostureDamage))
            {
                hits++;
            }
        }
        WarGodAwakenHits += hits;
        if (hits > 0) HitStopRemaining = Mathf.Max(HitStopRemaining, U.AwakenHitStop);
    }

    // 结算二段终结「无双 · 焚天裂地」的大范围高伤高破势裂地重击与击退反馈。
    private void ResolveWarGodFinisher(CharacterSkillDefinition skill)
    {
        float damage = SkillDamage(skill);
        bool hitAny = false;
        foreach (var node in AttackResolver.TargetsInSector(this, CombatOrigin, SkillRange(skill), skill.HitArcDegrees, skill.HitHeight))
        {
            Vector3 push = AttackResolver.TargetOrigin(node) - CombatOrigin;
            push.Y = 0f;
            push = push.LengthSquared() > MultiGeneralSettings.DirectionEpsilon
                ? push.Normalized()
                : GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading);
            var knock = new HitKnockback(push, U.FinishKnockback, U.FinishKnockDuration, U.FinishStun);
            if (AttackResolver.ApplyHit(this, node, (IAttackTarget)node, AttackKind.Skill, damage, push,
                ImpactWeight.Heavy, stopAttacker: true, knockback: knock, postureDamage: skill.PostureDamage))
            {
                hitAny = true;
            }
        }
        if (hitAny) HitStopRemaining = Mathf.Max(HitStopRemaining, U.FinishHitStop);
    }

    // 武神形态下击杀小兵时触发以战养战：延长少量持续时间并回复少量生命。
    internal void NotifyWarGodSoldierKill()
    {
        if (!IsUltimateActive || IsDefeated) return;
        ApplyWarGodExtendAndHeal(U.KillDurationExtend, U.KillHealAmount);
    }

    // 武神形态下击破敌将架势时触发以战养战：显著延长持续时间并回复生命（叠加成长加成）。
    internal void NotifyWarGodPostureBreak()
    {
        if (!IsUltimateActive || IsDefeated) return;
        ApplyWarGodExtendAndHeal(U.BreakDurationExtend, U.BreakHealAmount + EffectiveWarGodBreakHealBonus);
    }

    // 在持续上限与有效生命上限内累加武神延长时长与回血收益。
    private void ApplyWarGodExtendAndHeal(float extendSeconds, float healAmount)
    {
        UltimateRemaining = Mathf.Min(U.MaxExtendedDuration + EffectiveWarGodDurationBonus, UltimateRemaining + extendSeconds);
        float beforeHp = Health;
        Health = Mathf.Min(EffectiveMaxHealth, Health + healAmount);
        WarGodHealTotal += Mathf.Max(0f, Health - beforeHp);
        WarGodExtendCount++;
        if (Health > beforeHp) HealthHealed?.Invoke(beforeHp, Health);
    }

    // 命中目标时按攻击类型累计怒气，叠加成长怒气增益并受单次挥招上限约束。
    public void GainHitRage(AttackKind kind)
    {
        if (!SupportsUltimate || IsDefeated || IsUltimateSequence) return;
        if (kind == AttackKind.HorseImpact)
        {
            Rage = Mathf.Min(WarGodSettings.MaxRage, Rage + MountedImpactSettings.RiderRage * EffectiveRageGainMultiplier);
            return;
        }
        float rawGain = (kind == AttackKind.BasicAttack ? U.BasicRage : U.SkillRage) * PeerlessRageMultiplier * EffectiveRageGainMultiplier;
        float gain = Mathf.Min(rawGain, U.MaxRagePerAttack - _rageFromAttack);
        _rageFromAttack += gain;
        Rage = Mathf.Min(U.MaxRage, Rage + gain);
    }

    // 击破敌将架势时额外奖励怒气（叠加成长破防回怒），武神状态与倒地时不重复累计。
    internal void GainPostureBreakRage()
    {
        if (!SupportsUltimate || IsDefeated || IsUltimateSequence) return;
        Rage = Mathf.Min(U.MaxRage, Rage + (U.PostureBreakRage + EffectivePostureBreakRageBonus) * PeerlessRageMultiplier * EffectiveRageGainMultiplier);
    }

    // 完美格挡成功时为防御方奖励怒气（叠加弹反回怒与成长怒气增益）。
    internal void GainParryRage()
    {
        if (!SupportsUltimate || IsDefeated || IsUltimateSequence) return;
        Rage = Mathf.Min(U.MaxRage, Rage + (GuardSettings.ParryRageGain + EffectiveParryRageBonus) * PeerlessRageMultiplier * EffectiveRageGainMultiplier);
    }

    // 返回招式有效攻击范围，武神期间普攻及重击/派生范围同步扩张。
    public float SkillRange(CharacterSkillDefinition skill) => skill.HitRange * (IsUltimateActive && skill.HitKind == AttackKind.BasicAttack ? U.BasicRangeMultiplier : D.Unit);

    // 结合武神普攻强化、残血狂暴、无双战意叠层、完美弹反与成长增伤，返回招式基础伤害。
    public float SkillDamage(CharacterSkillDefinition skill)
    {
        float damage = skill.Damage > 0 ? skill.Damage : skill.HitKind == AttackKind.BasicAttack ? BattleSettings.BasicDamage : BattleSettings.SkillDamage;
        float warGodScale = IsUltimateActive ? ((skill.HitKind == AttackKind.BasicAttack ? U.BasicDamageMultiplier : D.Unit) + EffectiveWarGodDamageBonus) : D.Unit;
        return damage * warGodScale
            * BerserkDamageMultiplier * PeerlessDamageMultiplier * ParryCounterDamageMultiplier * EffectiveDamageMultiplier;
    }
}
