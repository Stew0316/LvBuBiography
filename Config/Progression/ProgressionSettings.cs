using Godot;
using System.Collections.Generic;

namespace LvBuBiography;

// 技能树三大分支枚举：戟道·破军、霸体·铁壁、武神·战意。
public enum SkillBranch
{
    Halberd = 0,
    Fortitude = 1,
    WarGod = 2
}

// 装备槽位枚举：兵器、战甲、头冠、兵符。
public enum EquipmentSlot
{
    Weapon = 0,
    Armor = 1,
    Headgear = 2,
    Talisman = 3
}

// 装备品阶枚举：初始、精良、神兵。
public enum EquipmentRarity
{
    Starter = 0,
    Fine = 1,
    Legendary = 2
}

// 统一描述成长加成增量（七维基础属性 + 战斗百分比与专项强化），供技能树、装备与名将领悟共用。
public readonly record struct ProgressionBonus(
    float MaxHealth = 0f,
    float Might = 0f,
    float Defense = 0f,
    float MaxPosture = 0f,
    float Tenacity = 0f,
    float BreakPower = 0f,
    float PostureRecovery = 0f,
    float AttackSpeedRatio = 0f,
    float MoveSpeedRatio = 0f,
    float DamageRatio = 0f,
    float GrievousDamageRatio = 0f,
    float CooldownReduction = 0f,
    float DodgeCooldownReduction = 0f,
    float RageGainRatio = 0f,
    float PostureRecoveryRatio = 0f,
    float ParryPostureBonus = 0f,
    float ParryAttackerBreakBonus = 0f,
    float ParryRageBonus = 0f,
    float PostureBreakRageBonus = 0f,
    float WarGodDurationBonus = 0f,
    float WarGodDamageBonus = 0f,
    float WarGodBreakHealBonus = 0f,
    float GourdHealBonus = 0f,
    float LowHpDamageBonus = 0f,
    float LightArmorExtraPostureReduction = 0f,
    int PeerlessMaxStackBonus = 0)
{
    // 累加两份成长加成，供总属性汇总调用。
    public static ProgressionBonus operator +(ProgressionBonus a, ProgressionBonus b) => new(
        MaxHealth: a.MaxHealth + b.MaxHealth,
        Might: a.Might + b.Might,
        Defense: a.Defense + b.Defense,
        MaxPosture: a.MaxPosture + b.MaxPosture,
        Tenacity: a.Tenacity + b.Tenacity,
        BreakPower: a.BreakPower + b.BreakPower,
        PostureRecovery: a.PostureRecovery + b.PostureRecovery,
        AttackSpeedRatio: a.AttackSpeedRatio + b.AttackSpeedRatio,
        MoveSpeedRatio: a.MoveSpeedRatio + b.MoveSpeedRatio,
        DamageRatio: a.DamageRatio + b.DamageRatio,
        GrievousDamageRatio: a.GrievousDamageRatio + b.GrievousDamageRatio,
        CooldownReduction: a.CooldownReduction + b.CooldownReduction,
        DodgeCooldownReduction: a.DodgeCooldownReduction + b.DodgeCooldownReduction,
        RageGainRatio: a.RageGainRatio + b.RageGainRatio,
        PostureRecoveryRatio: a.PostureRecoveryRatio + b.PostureRecoveryRatio,
        ParryPostureBonus: a.ParryPostureBonus + b.ParryPostureBonus,
        ParryAttackerBreakBonus: a.ParryAttackerBreakBonus + b.ParryAttackerBreakBonus,
        ParryRageBonus: a.ParryRageBonus + b.ParryRageBonus,
        PostureBreakRageBonus: a.PostureBreakRageBonus + b.PostureBreakRageBonus,
        WarGodDurationBonus: a.WarGodDurationBonus + b.WarGodDurationBonus,
        WarGodDamageBonus: a.WarGodDamageBonus + b.WarGodDamageBonus,
        WarGodBreakHealBonus: a.WarGodBreakHealBonus + b.WarGodBreakHealBonus,
        GourdHealBonus: a.GourdHealBonus + b.GourdHealBonus,
        LowHpDamageBonus: a.LowHpDamageBonus + b.LowHpDamageBonus,
        LightArmorExtraPostureReduction: a.LightArmorExtraPostureReduction + b.LightArmorExtraPostureReduction,
        PeerlessMaxStackBonus: a.PeerlessMaxStackBonus + b.PeerlessMaxStackBonus);

    // 按技能等级倍率放大单级成长加成。
    public ProgressionBonus Scale(int rank) => new(
        MaxHealth: MaxHealth * rank,
        Might: Might * rank,
        Defense: Defense * rank,
        MaxPosture: MaxPosture * rank,
        Tenacity: Tenacity * rank,
        BreakPower: BreakPower * rank,
        PostureRecovery: PostureRecovery * rank,
        AttackSpeedRatio: AttackSpeedRatio * rank,
        MoveSpeedRatio: MoveSpeedRatio * rank,
        DamageRatio: DamageRatio * rank,
        GrievousDamageRatio: GrievousDamageRatio * rank,
        CooldownReduction: CooldownReduction * rank,
        DodgeCooldownReduction: DodgeCooldownReduction * rank,
        RageGainRatio: RageGainRatio * rank,
        PostureRecoveryRatio: PostureRecoveryRatio * rank,
        ParryPostureBonus: ParryPostureBonus * rank,
        ParryAttackerBreakBonus: ParryAttackerBreakBonus * rank,
        ParryRageBonus: ParryRageBonus * rank,
        PostureBreakRageBonus: PostureBreakRageBonus * rank,
        WarGodDurationBonus: WarGodDurationBonus * rank,
        WarGodDamageBonus: WarGodDamageBonus * rank,
        WarGodBreakHealBonus: WarGodBreakHealBonus * rank,
        GourdHealBonus: GourdHealBonus * rank,
        LowHpDamageBonus: LowHpDamageBonus * rank,
        LightArmorExtraPostureReduction: LightArmorExtraPostureReduction * rank,
        PeerlessMaxStackBonus: PeerlessMaxStackBonus * rank);
}

// 技能树单个节点的静态定义。
public readonly record struct SkillTreeNodeSpec(
    string Id,
    SkillBranch Branch,
    int Tier,
    int MaxRank,
    string PrerequisiteId,
    int PrerequisiteRank,
    string NameKey,
    string DescKey,
    ProgressionBonus PerRank);

// 单件装备的静态定义。
public readonly record struct EquipmentItemSpec(
    string Id,
    EquipmentSlot Slot,
    EquipmentRarity Rarity,
    int RequiredLevel,
    bool UnlockOnGeneralDefeat,
    string NameKey,
    string DescKey,
    ProgressionBonus Bonus);

// 单条名将领悟的静态定义。
public readonly record struct GeneralComprehensionSpec(
    string Id,
    string GeneralId,
    string NameKey,
    string SourceKey,
    string ConditionKey,
    string DescKey,
    int MaxProgress,
    ProgressionBonus Bonus);

// 战前可替换主动技能（Q 槽位）选项定义。
public readonly record struct SpecialSkillOptionSpec(
    string SkillId,
    string NameKey,
    string DescKey);

// 第七阶段：等级成长、技能树、装备、战前主动技能装配与名将领悟的全部静态参数与界面样式配置。
public static class ProgressionSettings
{
    public const Key ToggleKey = Key.I;
    public const string SavePath = "user://progression.json";
    public const string PanelNodeName = "ProgressionPanel";
    public const string BackdropNodeName = "ProgressionPanelBackdrop";
    public const string ToastNodeName = "ProgressionToast";
    public const string HudBadgeNodeName = "ProgressionBadge";
    public const string TabSkillTreeName = "TabSkillTree";
    public const string TabEquipmentName = "TabEquipment";
    public const string TabComprehensionName = "TabComprehension";
    public const string GridHSeparation = "h_separation";
    public const string GridVSeparation = "v_separation";
    public const string IntFormat = "0";
    public const string DecimalFormat = "0.0";
    public const string BonusDisplayFormat = "{0} (+{1})";
    public const string RatioDisplayFormat = "{0}/{1}";
    public const float BonusDisplayThreshold = 0.01f;
    public const string ModalLayerNodeName = "ProgressionCanvasLayer";
    public const int ModalCanvasLayer = 10;
    public const float BadgeHeight = 78f;
    public const int BadgePadY = 6;
    public const int BadgeSeparation = 4;
    public const int ToastPadY = 6;
    public const int TightGap = 2;
    public const int StatRowGap = 4;
    public const int SpecialRowGap = 6;
    public const int CardPadX = 10;
    public const int CardPadY = 6;
    public const int CardBorderWidth = 1;
    public const int CardCornerRadius = 6;
    public const int ComprehensionGridColumns = 2;
    public const int TabSkillIndex = 0;
    public const int TabEquipmentIndex = 1;
    public const int TabComprehensionIndex = 2;
    public const float MinRescaledHealth = 1f;

    // 等级与经验曲线参数。
    public const int StartLevel = 1;
    public const int MaxLevel = 20;
    public const int BaseXpToNext = 100;
    public const int XpLinearStep = 50;
    public const int XpQuadraticStep = 15;
    public const int SkillPointsPerLevel = 1;
    public const int ComprehensionUnlockSkillPoints = 1;
    public const int TrialXpGrant = 150;

    // 实战经验来源数值。
    public const int XpPerSoldierKill = 25;
    public const int XpPerPostureBreak = 35;
    public const int XpPerGrievousStrike = 45;
    public const int XpPerGeneralDefeat = 160;
    public const int XpPerArmyVictory = 220;

    // 每级提升的七维核心属性增量（Lv.1 时为 0，完全兼容 1～6 阶段原始数值基线）。
    public static readonly ProgressionBonus PerLevelBonus = new(
        MaxHealth: 35f,
        Might: 3.5f,
        Defense: 2.8f,
        MaxPosture: 10f,
        Tenacity: 3.0f,
        BreakPower: 3.0f,
        PostureRecovery: 0.6f);

    // 冷却缩减上限与狂狼血性低血量触发比例。
    public const float MaxCooldownReduction = 0.45f;
    public const float MaxDodgeCooldownReduction = 0.50f;
    public const float MinLightArmorPostureScale = 0.25f;
    public const float LowHpComprehensionRatio = 0.45f;

    // 名将领悟可同时装备槽位上限（5 级后由 2 个扩充至 3 个）。
    public const int BaseComprehensionSlots = 2;
    public const int HighLevelComprehensionSlots = 3;
    public const int ExtraComprehensionSlotLevel = 5;

    // 名将领悟实战进度增量（满值均为 100）。
    public const int ComprehensionMaxProgress = 100;
    public const int GeneralBreakProgress = 35;
    public const int GeneralGrievousProgress = 40;
    public const int GeneralDefeatProgress = 100;
    public const int ZhangFeiStreakThreshold = 15;
    public const int ZhangFeiGeneralDefeatProgress = 50;
    public const int GuanYuHeavyHitProgress = 34;
    public const int LiuBeiArmyWinProgress = 100;
    public const int LiuBeiMultiSurviveProgress = 50;
    public const int DianWeiGuardProgress = 25;

    // 名将标识常量（与角色资源 DisplayName 对应）。
    public const string GeneralWeiYan = "weiyan";
    public const string GeneralZhaoYun = "zhaoyun";
    public const string GeneralZhangFei = "zhangfei";
    public const string GeneralGuanYu = "guanyu";
    public const string GeneralLiuBei = "liubei";
    public const string GeneralDianWei = "dianwei";

    // 技能树节点 ID 常量。
    public const string NodeHalberdEdge = "halberd_edge";
    public const string NodeHalberdTempest = "halberd_tempest";
    public const string NodeHalberdShatter = "halberd_shatter";
    public const string NodeHalberdPeerless = "halberd_peerless";
    public const string NodeIronVitality = "iron_vitality";
    public const string NodeIronPoise = "iron_poise";
    public const string NodeIronParry = "iron_parry";
    public const string NodeIronJuggernaut = "iron_juggernaut";
    public const string NodeWarGodFury = "wargod_fury";
    public const string NodeWarGodSwift = "wargod_swift";
    public const string NodeWarGodSustain = "wargod_sustain";
    public const string NodeWarGodDescend = "wargod_descend";

    // 装备 ID 常量。
    public const string WeaponStarter = "weapon_iron_halberd";
    public const string WeaponFine = "weapon_steel_halberd";
    public const string WeaponLegendary = "weapon_fangtian";
    public const string ArmorStarter = "armor_iron_scale";
    public const string ArmorFine = "armor_beast_plate";
    public const string ArmorLegendary = "armor_wargod_mail";
    public const string HeadgearStarter = "helm_ribbon";
    public const string HeadgearFine = "helm_gold_band";
    public const string HeadgearLegendary = "helm_pheasant_crown";
    public const string TalismanStarter = "talisman_none";
    public const string TalismanFine = "talisman_bingzhou";
    public const string TalismanLegendary = "talisman_hulao";

    // 名将领悟 ID 常量。
    public const string CompWeiYan = "comp_weiyan";
    public const string CompZhaoYun = "comp_zhaoyun";
    public const string CompZhangFei = "comp_zhangfei";
    public const string CompGuanYu = "comp_guanyu";
    public const string CompLiuBei = "comp_liubei";
    public const string CompDianWei = "comp_dianwei";

    // 吕布 Q 槽位可切换的主动绝技 ID（对应 LvBu.tres 已配置的技能资源）。
    public const string SpecialEarthshakerId = LvBuSkillSettings.EarthshakerId;
    public const string SpecialThunderSlashId = CharacterCombat.DefaultSpecialSkill;

    // 战前可替换主动技能列表（Q 槽位在震天戟与雷霆斩之间自由装配）。
    public static readonly SpecialSkillOptionSpec[] SpecialSkillOptions =
    {
        new(SpecialEarthshakerId, LocalizationKeys.GrowthSpecialEarthshaker, LocalizationKeys.GrowthSpecialEarthshakerDesc),
        new(SpecialThunderSlashId, LocalizationKeys.GrowthSpecialThunder, LocalizationKeys.GrowthSpecialThunderDesc)
    };

    // 三系 12 节点完整技能树定义。
    public static readonly SkillTreeNodeSpec[] SkillTree =
    {
        // 分支一：戟道·破军
        new(NodeHalberdEdge, SkillBranch.Halberd, 1, 3, string.Empty, 0,
            LocalizationKeys.SkillHalberdEdgeName, LocalizationKeys.SkillHalberdEdgeDesc,
            new ProgressionBonus(Might: 6f, BreakPower: 5f)),
        new(NodeHalberdTempest, SkillBranch.Halberd, 2, 2, NodeHalberdEdge, 1,
            LocalizationKeys.SkillHalberdTempestName, LocalizationKeys.SkillHalberdTempestDesc,
            new ProgressionBonus(AttackSpeedRatio: 0.05f, DamageRatio: 0.06f)),
        new(NodeHalberdShatter, SkillBranch.Halberd, 3, 2, NodeHalberdTempest, 1,
            LocalizationKeys.SkillHalberdShatterName, LocalizationKeys.SkillHalberdShatterDesc,
            new ProgressionBonus(BreakPower: 12f, GrievousDamageRatio: 0.15f)),
        new(NodeHalberdPeerless, SkillBranch.Halberd, 4, 1, NodeHalberdShatter, 1,
            LocalizationKeys.SkillHalberdPeerlessName, LocalizationKeys.SkillHalberdPeerlessDesc,
            new ProgressionBonus(Might: 18f, CooldownReduction: 0.12f, PeerlessMaxStackBonus: 2)),

        // 分支二：霸体·铁壁
        new(NodeIronVitality, SkillBranch.Fortitude, 1, 3, string.Empty, 0,
            LocalizationKeys.SkillIronVitalityName, LocalizationKeys.SkillIronVitalityDesc,
            new ProgressionBonus(MaxHealth: 80f, Defense: 6f)),
        new(NodeIronPoise, SkillBranch.Fortitude, 2, 2, NodeIronVitality, 1,
            LocalizationKeys.SkillIronPoiseName, LocalizationKeys.SkillIronPoiseDesc,
            new ProgressionBonus(MaxPosture: 30f, Tenacity: 14f)),
        new(NodeIronParry, SkillBranch.Fortitude, 3, 2, NodeIronPoise, 1,
            LocalizationKeys.SkillIronParryName, LocalizationKeys.SkillIronParryDesc,
            new ProgressionBonus(ParryPostureBonus: 8f, ParryAttackerBreakBonus: 10f, ParryRageBonus: 5f)),
        new(NodeIronJuggernaut, SkillBranch.Fortitude, 4, 1, NodeIronParry, 1,
            LocalizationKeys.SkillIronJuggernautName, LocalizationKeys.SkillIronJuggernautDesc,
            new ProgressionBonus(Tenacity: 25f, PostureRecovery: 4f, PostureRecoveryRatio: 0.20f)),

        // 分支三：武神·战意
        new(NodeWarGodFury, SkillBranch.WarGod, 1, 3, string.Empty, 0,
            LocalizationKeys.SkillWarGodFuryName, LocalizationKeys.SkillWarGodFuryDesc,
            new ProgressionBonus(RageGainRatio: 0.12f, PostureRecovery: 1.5f)),
        new(NodeWarGodSwift, SkillBranch.WarGod, 2, 2, NodeWarGodFury, 1,
            LocalizationKeys.SkillWarGodSwiftName, LocalizationKeys.SkillWarGodSwiftDesc,
            new ProgressionBonus(MoveSpeedRatio: 0.06f, DodgeCooldownReduction: 0.12f)),
        new(NodeWarGodSustain, SkillBranch.WarGod, 3, 2, NodeWarGodSwift, 1,
            LocalizationKeys.SkillWarGodSustainName, LocalizationKeys.SkillWarGodSustainDesc,
            new ProgressionBonus(WarGodDurationBonus: 2.0f, WarGodBreakHealBonus: 40f, GourdHealBonus: 0.08f)),
        new(NodeWarGodDescend, SkillBranch.WarGod, 4, 1, NodeWarGodSustain, 1,
            LocalizationKeys.SkillWarGodDescendName, LocalizationKeys.SkillWarGodDescendDesc,
            new ProgressionBonus(MaxHealth: 150f, Might: 15f, WarGodDamageBonus: 0.12f, PostureBreakRageBonus: 15f))
    };

    // 四大槽位 12 件装备静态配置表（初始档零额外属性，保持初始基线不变）。
    public static readonly EquipmentItemSpec[] EquipmentCatalog =
    {
        // 兵器
        new(WeaponStarter, EquipmentSlot.Weapon, EquipmentRarity.Starter, 1, false,
            LocalizationKeys.EquipWeaponStarterName, LocalizationKeys.EquipWeaponStarterDesc, new ProgressionBonus()),
        new(WeaponFine, EquipmentSlot.Weapon, EquipmentRarity.Fine, 1, false,
            LocalizationKeys.EquipWeaponFineName, LocalizationKeys.EquipWeaponFineDesc,
            new ProgressionBonus(Might: 14f, BreakPower: 10f, AttackSpeedRatio: 0.04f)),
        new(WeaponLegendary, EquipmentSlot.Weapon, EquipmentRarity.Legendary, 4, true,
            LocalizationKeys.EquipWeaponLegendaryName, LocalizationKeys.EquipWeaponLegendaryDesc,
            new ProgressionBonus(Might: 32f, BreakPower: 24f, AttackSpeedRatio: 0.08f, GrievousDamageRatio: 0.15f)),

        // 战甲
        new(ArmorStarter, EquipmentSlot.Armor, EquipmentRarity.Starter, 1, false,
            LocalizationKeys.EquipArmorStarterName, LocalizationKeys.EquipArmorStarterDesc, new ProgressionBonus()),
        new(ArmorFine, EquipmentSlot.Armor, EquipmentRarity.Fine, 1, false,
            LocalizationKeys.EquipArmorFineName, LocalizationKeys.EquipArmorFineDesc,
            new ProgressionBonus(MaxHealth: 140f, Defense: 14f, Tenacity: 16f)),
        new(ArmorLegendary, EquipmentSlot.Armor, EquipmentRarity.Legendary, 4, true,
            LocalizationKeys.EquipArmorLegendaryName, LocalizationKeys.EquipArmorLegendaryDesc,
            new ProgressionBonus(MaxHealth: 300f, Defense: 28f, Tenacity: 34f, MaxPosture: 45f)),

        // 头冠
        new(HeadgearStarter, EquipmentSlot.Headgear, EquipmentRarity.Starter, 1, false,
            LocalizationKeys.EquipHeadgearStarterName, LocalizationKeys.EquipHeadgearStarterDesc, new ProgressionBonus()),
        new(HeadgearFine, EquipmentSlot.Headgear, EquipmentRarity.Fine, 1, false,
            LocalizationKeys.EquipHeadgearFineName, LocalizationKeys.EquipHeadgearFineDesc,
            new ProgressionBonus(MaxPosture: 30f, PostureRecovery: 2.5f, RageGainRatio: 0.10f)),
        new(HeadgearLegendary, EquipmentSlot.Headgear, EquipmentRarity.Legendary, 4, true,
            LocalizationKeys.EquipHeadgearLegendaryName, LocalizationKeys.EquipHeadgearLegendaryDesc,
            new ProgressionBonus(MaxPosture: 65f, PostureRecovery: 5.5f, RageGainRatio: 0.20f, CooldownReduction: 0.08f)),

        // 兵符 / 饰品
        new(TalismanStarter, EquipmentSlot.Talisman, EquipmentRarity.Starter, 1, false,
            LocalizationKeys.EquipTalismanStarterName, LocalizationKeys.EquipTalismanStarterDesc, new ProgressionBonus()),
        new(TalismanFine, EquipmentSlot.Talisman, EquipmentRarity.Fine, 1, false,
            LocalizationKeys.EquipTalismanFineName, LocalizationKeys.EquipTalismanFineDesc,
            new ProgressionBonus(MaxHealth: 80f, Might: 10f, MoveSpeedRatio: 0.06f)),
        new(TalismanLegendary, EquipmentSlot.Talisman, EquipmentRarity.Legendary, 5, false,
            LocalizationKeys.EquipTalismanLegendaryName, LocalizationKeys.EquipTalismanLegendaryDesc,
            new ProgressionBonus(MaxHealth: 150f, Might: 18f, Tenacity: 18f, BreakPower: 16f, MoveSpeedRatio: 0.08f))
    };

    // 六大名将领悟静态配置表（对应需求 6.3 的六位名将）。
    public static readonly GeneralComprehensionSpec[] Comprehensions =
    {
        new(CompWeiYan, GeneralWeiYan,
            LocalizationKeys.CompWeiYanName, LocalizationKeys.CompWeiYanSource,
            LocalizationKeys.CompWeiYanCondition, LocalizationKeys.CompWeiYanDesc,
            ComprehensionMaxProgress,
            new ProgressionBonus(Might: 12f, BreakPower: 12f, LowHpDamageBonus: 0.15f)),
        new(CompZhaoYun, GeneralZhaoYun,
            LocalizationKeys.CompZhaoYunName, LocalizationKeys.CompZhaoYunSource,
            LocalizationKeys.CompZhaoYunCondition, LocalizationKeys.CompZhaoYunDesc,
            ComprehensionMaxProgress,
            new ProgressionBonus(AttackSpeedRatio: 0.08f, MoveSpeedRatio: 0.08f, DodgeCooldownReduction: 0.20f, ParryRageBonus: 6f)),
        new(CompZhangFei, GeneralZhangFei,
            LocalizationKeys.CompZhangFeiName, LocalizationKeys.CompZhangFeiSource,
            LocalizationKeys.CompZhangFeiCondition, LocalizationKeys.CompZhangFeiDesc,
            ComprehensionMaxProgress,
            new ProgressionBonus(BreakPower: 18f, MaxPosture: 35f, PostureBreakRageBonus: 12f)),
        new(CompGuanYu, GeneralGuanYu,
            LocalizationKeys.CompGuanYuName, LocalizationKeys.CompGuanYuSource,
            LocalizationKeys.CompGuanYuCondition, LocalizationKeys.CompGuanYuDesc,
            ComprehensionMaxProgress,
            new ProgressionBonus(Might: 16f, GrievousDamageRatio: 0.18f)),
        new(CompLiuBei, GeneralLiuBei,
            LocalizationKeys.CompLiuBeiName, LocalizationKeys.CompLiuBeiSource,
            LocalizationKeys.CompLiuBeiCondition, LocalizationKeys.CompLiuBeiDesc,
            ComprehensionMaxProgress,
            new ProgressionBonus(MaxHealth: 140f, PostureRecovery: 4f, PostureRecoveryRatio: 0.25f, GourdHealBonus: 0.10f)),
        new(CompDianWei, GeneralDianWei,
            LocalizationKeys.CompDianWeiName, LocalizationKeys.CompDianWeiSource,
            LocalizationKeys.CompDianWeiCondition, LocalizationKeys.CompDianWeiDesc,
            ComprehensionMaxProgress,
            new ProgressionBonus(Defense: 18f, Tenacity: 26f, LightArmorExtraPostureReduction: 0.18f))
    };

    // 每个装备槽位的默认初始装备 ID 映射。
    public static readonly IReadOnlyDictionary<EquipmentSlot, string> StarterEquipment = new Dictionary<EquipmentSlot, string>
    {
        [EquipmentSlot.Weapon] = WeaponStarter,
        [EquipmentSlot.Armor] = ArmorStarter,
        [EquipmentSlot.Headgear] = HeadgearStarter,
        [EquipmentSlot.Talisman] = TalismanStarter
    };

    // 成长界面与提示条的布局与配色常量。
    public const float PanelWidth = 1040f;
    public const float PanelHeight = 620f;
    public const float LeftColumnWidth = 288f;
    public const float PanelPadX = 18f;
    public const float PanelPadY = 14f;
    public const int SectionGap = 12;
    public const int CardGap = 8;
    public const int BorderWidth = 2;
    public const int CornerRadius = 8;
    public const int HeaderFontSize = 20;
    public const int SectionFontSize = 15;
    public const int BodyFontSize = 13;
    public const int SmallFontSize = 12;
    public const float XpBarHeight = 14f;
    public const float MiniXpBarWidth = 110f;
    public const float MiniXpBarHeight = 8f;
    public const float CardMinHeight = 68f;
    public const float ToastWidth = 440f;
    public const float ToastHeight = 62f;
    public const float ToastTopOffset = 94f;
    public const float ToastDuration = 2.8f;
    public const float ToastFadeIn = 0.22f;
    public const float ToastFadeOut = 0.55f;
    public const float PercentScale = 100f;

    public static readonly Color BackdropColor = new(0.03f, 0.03f, 0.05f, 0.72f);
    public static readonly Color PanelBg = new(0.09f, 0.08f, 0.09f, 0.96f);
    public static readonly Color CardBg = new(0.14f, 0.12f, 0.13f, 0.94f);
    public static readonly Color CardActiveBg = new(0.22f, 0.16f, 0.11f, 0.96f);
    public static readonly Color CardLockedBg = new(0.10f, 0.10f, 0.11f, 0.85f);
    public static readonly Color BorderGold = new("d8a748");
    public static readonly Color BorderSubtle = new(0.35f, 0.30f, 0.24f, 0.85f);
    public static readonly Color AccentGold = new("ffd166");
    public static readonly Color AccentBonus = new("7be495");
    public static readonly Color AccentMuted = new("a8a29e");
    public static readonly Color AccentLocked = new("6c6866");
    public static readonly Color RarityStarterColor = new("c9c4bc");
    public static readonly Color RarityFineColor = new("68b8ff");
    public static readonly Color RarityLegendaryColor = new("ffb347");
    public static readonly Color XpBarFill = new("e5a93c");
    public static readonly Color XpBarBg = new(0.18f, 0.16f, 0.15f, 0.95f);
    public static readonly Color ToastBg = new(0.12f, 0.07f, 0.05f, 0.92f);
    public static readonly Color StageEarlyColor = new("f59e0b");
    public static readonly Color StageMidColor = new("60a5fa");
    public static readonly Color StageLateColor = new("4ade80");

    // 按当前等级返回升至下一级所需经验值。
    public static int XpRequiredForLevel(int level)
    {
        if (level >= MaxLevel) return 0;
        int offset = Mathf.Max(0, level - StartLevel);
        return BaseXpToNext + offset * XpLinearStep + offset * offset * XpQuadraticStep;
    }

    // 返回给定装备品阶对应的显示高亮颜色。
    public static Color RarityColor(EquipmentRarity rarity) => rarity switch
    {
        EquipmentRarity.Legendary => RarityLegendaryColor,
        EquipmentRarity.Fine => RarityFineColor,
        _ => RarityStarterColor
    };
}
