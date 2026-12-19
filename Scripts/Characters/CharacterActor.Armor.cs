using Godot;
using System;
using A = LvBuBiography.ArmorTierSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    public int ArmoredHitCount { get; private set; }
    public event Action<ArmorTier, Vector3> ArmoredHit;

    // 综合角色资源、AI 性格档案与狂暴状态，得出常态进攻自带的基础霸体等级。
    private ArmorTier EffectiveBaseAttackArmor
    {
        get
        {
            ArmorTier tier = Definition.BaseAttackArmor;
            ArmorTier profileArmor = AiProfile.DefaultAttackArmor;
            if (profileArmor > tier) tier = profileArmor;
            if (IsBerserk && ArmorTier.LightArmor > tier) tier = ArmorTier.LightArmor;
            return tier;
        }
    }

    // 返回武将当前帧生效的霸体等级：绝对霸体 > 招式重霸体 > 狂暴重击重霸体 > 常态轻霸体。
    public ArmorTier CurrentArmorTier
    {
        get
        {
            if (IsDefeated || IsPostureBroken) return ArmorTier.None;
            if (IsGrievousStriking || (Definition.HasWarGodUltimate && IsUltimateSequence))
                return ArmorTier.Unbreakable;
            if (IsWolfUltimate && ActiveSkill != null &&
                ActionPhase >= ActiveSkill.ArmorStartPhase && ActionPhase <= ActiveSkill.ArmorEndPhase)
                return ArmorTier.Unbreakable;

            ArmorTier tier = ArmorTier.None;
            if (IsUltimateActive) tier = IsActing ? ArmorTier.HeavyArmor : ArmorTier.LightArmor;
            if (IsParryCounterEmpowered && ArmorTier.HeavyArmor > tier) tier = ArmorTier.HeavyArmor;
            if (ActiveSkill != null && ActiveSkill.ArmorEndPhase > ActiveSkill.ArmorStartPhase &&
                ActionPhase >= ActiveSkill.ArmorStartPhase && ActionPhase <= ActiveSkill.ArmorEndPhase)
            {
                ArmorTier skillTier = ActiveSkill.ArmorTier > ArmorTier.None ? ActiveSkill.ArmorTier : ArmorTier.HeavyArmor;
                if (skillTier > tier) tier = skillTier;
            }
            if (IsActing && ActiveSkill != null)
            {
                ArmorTier baseTier = EffectiveBaseAttackArmor;
                if (baseTier > tier) tier = baseTier;
                if (IsBerserk && ActiveSkill.ImpactWeight == ImpactWeight.Heavy && ActionPhase <= ActiveSkill.ImpactPhase &&
                    ArmorTier.HeavyArmor > tier)
                    tier = ArmorTier.HeavyArmor;
            }
            return tier;
        }
    }

    // 根据来招重量、破势值与连段标记判定此次攻击的破霸体强度。
    internal static ArmorTier IncomingInterruptTier(DamageInfo hit)
    {
        if (hit.Reaction == HitReaction.ComboFinish ||
            (hit.Weight == ImpactWeight.Heavy && hit.PostureDamage >= A.SuperBreakPostureThreshold))
            return ArmorTier.HeavyArmor;
        if (hit.Weight == ImpactWeight.Heavy)
            return ArmorTier.LightArmor;
        return ArmorTier.None;
    }

    // 判断当前霸体等级是否足以扛住本次受击而不被打断。
    internal bool ArmorResists(DamageInfo hit)
    {
        ArmorTier tier = CurrentArmorTier;
        return tier != ArmorTier.None && tier > IncomingInterruptTier(hit);
    }

    // 根据当前霸体等级缩放受击上身受挫倾角，突出强霸体“硬抗不退”的视觉差异。
    internal float ArmorRecoilScale(ArmorTier tier) => tier switch
    {
        ArmorTier.LightArmor => A.LightArmorRecoilScale,
        ArmorTier.HeavyArmor => A.HeavyArmorRecoilScale,
        ArmorTier.Unbreakable => A.UnbreakableRecoilScale,
        _ => CharacterDefaults.Unit
    };

    // 霸体成功扛下攻击时记录次数并触发护体金光与钝响反馈。
    private void NotifyArmoredHit(ArmorTier tier, Vector3 position)
    {
        ArmoredHitCount++;
        _hitFeedback?.ShowArmorGlint(position, tier);
        ArmoredHit?.Invoke(tier, position);
    }

    // 复位霸体扛招计数。
    private void ResetArmor() => ArmoredHitCount = 0;
}
