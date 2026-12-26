using Godot;
using System;
using D = LvBuBiography.CharacterDefaults;
using P = LvBuBiography.ProgressionSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    public CharacterProgression Progression { get; private set; }
    public event Action<CharacterActor> Defeated;
    private float _lastEffectiveMaxHealth, _lastEffectiveMaxPosture;

    // 返回当前生效的成长加成汇总，未挂载成长档案的敌将返回零加成。
    private ProgressionBonus ActiveBonus => Progression?.TotalBonus ?? default;

    // 综合基础配置与成长系统，返回武将当前生效的七维核心属性与战斗衍生倍率。
    public float EffectiveMaxHealth => Definition.MaxHealth + ActiveBonus.MaxHealth;
    public float EffectiveMight => Definition.Might + ActiveBonus.Might;
    public float EffectiveDefense => Definition.Defense + ActiveBonus.Defense;
    public float EffectiveMaxPosture => Definition.MaxPosture > 0f ? Definition.MaxPosture + ActiveBonus.MaxPosture : 0f;
    public float EffectiveBreakPower => Definition.BreakPower + ActiveBonus.BreakPower;
    public float EffectivePostureRecovery => Definition.PostureRecovery + ActiveBonus.PostureRecovery;
    public float EffectiveAttackSpeed => Definition.AttackSpeed * (D.Unit + ActiveBonus.AttackSpeedRatio);
    public float EffectiveMoveSpeedMultiplier => D.Unit + ActiveBonus.MoveSpeedRatio;
    public float EffectiveCooldownScale => Mathf.Max(D.Unit - P.MaxCooldownReduction, D.Unit - ActiveBonus.CooldownReduction);
    public float EffectiveDodgeCooldownScale => Mathf.Max(D.Unit - P.MaxDodgeCooldownReduction, D.Unit - ActiveBonus.DodgeCooldownReduction);
    public float EffectiveRageGainMultiplier => D.Unit + ActiveBonus.RageGainRatio;
    public float EffectivePostureRecoveryMultiplier => D.Unit + ActiveBonus.PostureRecoveryRatio;
    public float EffectiveParryPostureBonus => ActiveBonus.ParryPostureBonus;
    public float EffectiveParryAttackerBreakBonus => ActiveBonus.ParryAttackerBreakBonus;
    public float EffectiveParryRageBonus => ActiveBonus.ParryRageBonus;
    public float EffectivePostureBreakRageBonus => ActiveBonus.PostureBreakRageBonus;
    public float EffectiveWarGodDurationBonus => ActiveBonus.WarGodDurationBonus;
    public float EffectiveWarGodDamageBonus => ActiveBonus.WarGodDamageBonus;
    public float EffectiveWarGodBreakHealBonus => ActiveBonus.WarGodBreakHealBonus;
    public float EffectiveGourdHealBonus => ActiveBonus.GourdHealBonus;
    public int EffectivePeerlessMaxStacks => LvBuPeerlessSettings.MaxStacks + ActiveBonus.PeerlessMaxStackBonus;
    public float EffectiveLightArmorPostureScale => Mathf.Max(P.MinLightArmorPostureScale, ArmorTierSettings.LightArmorPostureScale - ActiveBonus.LightArmorExtraPostureReduction);

    // 返回当前生效的攻击伤害倍率（包含技能树增伤与魏延领悟「狂狼血性」残血增伤）。
    public float EffectiveDamageMultiplier
    {
        get
        {
            float scale = D.Unit + ActiveBonus.DamageRatio;
            if (ActiveBonus.LowHpDamageBonus > 0f && EffectiveMaxHealth > 0f &&
                Health / EffectiveMaxHealth <= P.LowHpComprehensionRatio)
                scale *= D.Unit + ActiveBonus.LowHpDamageBonus;
            return scale;
        }
    }

    // 返回当前生效的专属重创伤害倍率（叠加技能树与关羽领悟加成）。
    public float EffectiveGrievousDamageMultiplier => D.Unit + ActiveBonus.GrievousDamageRatio;

    // 返回当前战前装配在 Q 槽位的主动绝技 ID（优先使用成长档案装配项，且校验角色技能表）。
    public string ActiveSpecialSkillId
    {
        get
        {
            string configured = Progression?.EquippedSpecialSkillId;
            if (!string.IsNullOrEmpty(configured) && _skills.ContainsKey(configured))
                return configured;
            return Definition.SpecialSkill;
        }
    }

    // 为角色挂载成长档案并订阅成长变化与升级事件，实时同步生命/架势上限。
    public void BindProgression(CharacterProgression progression)
    {
        float prevMaxHp = EffectiveMaxHealth > 0f ? EffectiveMaxHealth : Definition.MaxHealth;
        float prevMaxPosture = EffectiveMaxPosture > 0f ? EffectiveMaxPosture : Definition.MaxPosture;
        if (Progression != null)
        {
            Progression.Changed -= OnProgressionChanged;
            Progression.LeveledUp -= OnProgressionLeveledUp;
        }
        Progression = progression;
        _lastEffectiveMaxHealth = prevMaxHp;
        _lastEffectiveMaxPosture = prevMaxPosture;
        if (Progression != null)
        {
            Progression.Changed += OnProgressionChanged;
            Progression.LeveledUp += OnProgressionLeveledUp;
            RefreshProgressionVitals(healToFull: false);
        }
    }

    // 响应成长属性变动，按原生命与架势比例平滑调整当前值，不打断战斗节奏。
    private void OnProgressionChanged()
    {
        if (!GodotObject.IsInstanceValid(this)) return;
        RefreshProgressionVitals(healToFull: false);
    }

    // 升级时自动补满生命与架势（存活状态下），提供清晰的正向成长反馈。
    private void OnProgressionLeveledUp(int newLevel, int gainedPoints)
    {
        if (!GodotObject.IsInstanceValid(this)) return;
        if (!IsDefeated) RefreshProgressionVitals(healToFull: true);
    }

    // 同步最新生命上限与架势上限，可选择回满或按比例保持当前状态。
    public void RefreshProgressionVitals(bool healToFull)
    {
        float newMaxHp = EffectiveMaxHealth;
        float newMaxPosture = EffectiveMaxPosture;
        if (healToFull && !IsDefeated)
        {
            float before = Health;
            Health = newMaxHp;
            if (Health > before) HealthHealed?.Invoke(before, Health);
            if (!IsPostureBroken && newMaxPosture > 0f) Posture = newMaxPosture;
        }
        else if (!IsDefeated)
        {
            if (_lastEffectiveMaxHealth > 0f && !Mathf.IsEqualApprox(_lastEffectiveMaxHealth, newMaxHp))
            {
                float ratio = Mathf.Clamp(Health / _lastEffectiveMaxHealth, 0f, D.Unit);
                Health = Mathf.Clamp(ratio * newMaxHp, P.MinRescaledHealth, newMaxHp);
            }
            else if (Health > newMaxHp)
            {
                Health = newMaxHp;
            }

            if (newMaxPosture > 0f && !IsPostureBroken)
            {
                if (_lastEffectiveMaxPosture > 0f && !Mathf.IsEqualApprox(_lastEffectiveMaxPosture, newMaxPosture))
                {
                    float pRatio = Mathf.Clamp(Posture / _lastEffectiveMaxPosture, 0f, D.Unit);
                    Posture = Mathf.Clamp(pRatio * newMaxPosture, 0f, newMaxPosture);
                }
                else if (Posture > newMaxPosture)
                {
                    Posture = newMaxPosture;
                }
            }
        }
        _lastEffectiveMaxHealth = newMaxHp;
        _lastEffectiveMaxPosture = newMaxPosture;
    }

    // 返回成长档案对韧性提供的加成增量，供士兵干扰与架势系统统一叠加。
    private float ProgressionTenacityBonus => ActiveBonus.Tenacity;

    public bool VisionHidden { get; private set; }

    // 供方案 A 战争阴影系统控制视野外未交战敌将模型与血条的显隐，不影响增援入场显隐逻辑。
    internal void SetVisionHidden(bool hidden)
    {
        if (VisionHidden == hidden) return;
        VisionHidden = hidden;
        if (Visual != null) Visual.Visible = !hidden;
    }
}
