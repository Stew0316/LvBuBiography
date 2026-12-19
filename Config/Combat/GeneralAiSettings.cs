namespace LvBuBiography;

// 第五阶段：对应需求 6.3 的六大名将 AI 性格枚举，供角色配置与后续多将协同复用。
public enum GeneralPersonality
{
    Default = 0,
    WeiYan = 1,
    ZhangFei = 2,
    GuanYu = 3,
    LiuBei = 4,
    ZhaoYun = 5,
    DianWei = 6
}

// 单个武将 AI 的站位、进攻节奏、主动防反与残血狂暴行为参数。
public readonly record struct GeneralAiProfile(
    GeneralPersonality Personality,
    float PreferredDistance,
    float SpacingTolerance,
    float ChaseRunDistance,
    float AttackCadenceScale,
    float StrafeWeight,
    float GuardCooldown,
    float GuardHoldDuration,
    float GuardReactMinPhase,
    float ParryLeadSeconds,
    int ParryCycleInterval,
    float MinPostureRatioToGuard,
    bool PreferDodge,
    float DodgeCooldown,
    bool CounterAfterBlock,
    float BerserkHealthRatio,
    float BerserkSpeedScale,
    float BerserkDamageScale,
    float BerserkCadenceScale,
    float BerserkGuardCooldownScale,
    float CoverAllyHealthRatio,
    ArmorTier DefaultAttackArmor);

// 六大名将 AI 性格与主动防御反击参数配置。
public static class GeneralAiSettings
{
    // 主动防御威胁判定：敌将面向自身且在威胁半径内挥招时触发防反评估。
    public const float ThreatExtraRange = 0.85f;
    public const float ThreatFacingDegrees = 95f;
    public const float WideArcDegrees = 200f;
    public const float DodgeInvulnLeadRatio = 0.82f;
    public const float ParryMinImpactLead = 0.02f;
    public const float BlockCounterDelay = 0.14f;
    public const float GuardReleasePostImpact = 0.08f;
    public const float DodgeLateralSignSwitch = 1.6f;
    public const float MinAttackInterval = 0.10f;

    // 魏延：激进追击，残血（≤40%）进入狂暴状态；具备主动格挡、周期性完美弹反与防守反击。
    public static readonly GeneralAiProfile WeiYan = new(
        Personality: GeneralPersonality.WeiYan,
        PreferredDistance: 2.15f,
        SpacingTolerance: 0.45f,
        ChaseRunDistance: 4.0f,
        AttackCadenceScale: 1.0f,
        StrafeWeight: 0.0f,
        GuardCooldown: 1.9f,
        GuardHoldDuration: 0.65f,
        GuardReactMinPhase: 0.14f,
        ParryLeadSeconds: 0.15f,
        ParryCycleInterval: 2,
        MinPostureRatioToGuard: 0.25f,
        PreferDodge: false,
        DodgeCooldown: 2.4f,
        CounterAfterBlock: true,
        BerserkHealthRatio: 0.40f,
        BerserkSpeedScale: 1.18f,
        BerserkDamageScale: 1.15f,
        BerserkCadenceScale: 0.65f,
        BerserkGuardCooldownScale: 1.65f,
        CoverAllyHealthRatio: 0.0f,
        DefaultAttackArmor: ArmorTier.None);

    // 张飞：高频进攻，正面施压，极短攻击间隔与贴身压迫。
    public static readonly GeneralAiProfile ZhangFei = new(
        Personality: GeneralPersonality.ZhangFei,
        PreferredDistance: 1.95f,
        SpacingTolerance: 0.35f,
        ChaseRunDistance: 3.0f,
        AttackCadenceScale: 0.68f,
        StrafeWeight: 0.0f,
        GuardCooldown: 2.8f,
        GuardHoldDuration: 0.48f,
        GuardReactMinPhase: 0.16f,
        ParryLeadSeconds: 0.12f,
        ParryCycleInterval: 4,
        MinPostureRatioToGuard: 0.30f,
        PreferDodge: false,
        DodgeCooldown: 3.2f,
        CounterAfterBlock: true,
        BerserkHealthRatio: 0.0f,
        BerserkSpeedScale: 1.0f,
        BerserkDamageScale: 1.0f,
        BerserkCadenceScale: 1.0f,
        BerserkGuardCooldownScale: 1.0f,
        CoverAllyHealthRatio: 0.0f,
        DefaultAttackArmor: ArmorTier.None);

    // 关羽：保持中近距离，稳健格挡并寻找重击/蓄力一击破局机会。
    public static readonly GeneralAiProfile GuanYu = new(
        Personality: GeneralPersonality.GuanYu,
        PreferredDistance: 3.15f,
        SpacingTolerance: 0.45f,
        ChaseRunDistance: 4.8f,
        AttackCadenceScale: 1.12f,
        StrafeWeight: 0.32f,
        GuardCooldown: 1.6f,
        GuardHoldDuration: 0.72f,
        GuardReactMinPhase: 0.12f,
        ParryLeadSeconds: 0.16f,
        ParryCycleInterval: 2,
        MinPostureRatioToGuard: 0.22f,
        PreferDodge: false,
        DodgeCooldown: 2.6f,
        CounterAfterBlock: true,
        BerserkHealthRatio: 0.0f,
        BerserkSpeedScale: 1.0f,
        BerserkDamageScale: 1.0f,
        BerserkCadenceScale: 1.0f,
        BerserkGuardCooldownScale: 1.0f,
        CoverAllyHealthRatio: 0.0f,
        DefaultAttackArmor: ArmorTier.None);

    // 刘备：稳守游走、寻找进攻空隙，并在多将战中优先掩护残血友军。
    public static readonly GeneralAiProfile LiuBei = new(
        Personality: GeneralPersonality.LiuBei,
        PreferredDistance: 2.85f,
        SpacingTolerance: 0.50f,
        ChaseRunDistance: 4.2f,
        AttackCadenceScale: 1.05f,
        StrafeWeight: 0.42f,
        GuardCooldown: 1.45f,
        GuardHoldDuration: 0.75f,
        GuardReactMinPhase: 0.12f,
        ParryLeadSeconds: 0.16f,
        ParryCycleInterval: 2,
        MinPostureRatioToGuard: 0.20f,
        PreferDodge: false,
        DodgeCooldown: 2.0f,
        CounterAfterBlock: true,
        BerserkHealthRatio: 0.0f,
        BerserkSpeedScale: 1.0f,
        BerserkDamageScale: 1.0f,
        BerserkCadenceScale: 1.0f,
        BerserkGuardCooldownScale: 1.0f,
        CoverAllyHealthRatio: 0.45f,
        DefaultAttackArmor: ArmorTier.None);

    // 赵云：灵活游走，面对来招优先主动闪避并衔接反击。
    public static readonly GeneralAiProfile ZhaoYun = new(
        Personality: GeneralPersonality.ZhaoYun,
        PreferredDistance: 2.65f,
        SpacingTolerance: 0.45f,
        ChaseRunDistance: 3.8f,
        AttackCadenceScale: 0.85f,
        StrafeWeight: 0.65f,
        GuardCooldown: 2.2f,
        GuardHoldDuration: 0.50f,
        GuardReactMinPhase: 0.14f,
        ParryLeadSeconds: 0.14f,
        ParryCycleInterval: 3,
        MinPostureRatioToGuard: 0.28f,
        PreferDodge: true,
        DodgeCooldown: 1.25f,
        CounterAfterBlock: true,
        BerserkHealthRatio: 0.0f,
        BerserkSpeedScale: 1.0f,
        BerserkDamageScale: 1.0f,
        BerserkCadenceScale: 1.0f,
        BerserkGuardCooldownScale: 1.0f,
        CoverAllyHealthRatio: 0.0f,
        DefaultAttackArmor: ArmorTier.None);

    // 典韦：架势雄厚且常态进攻自带轻霸体，能顶着普通攻击持续换招施压。
    public static readonly GeneralAiProfile DianWei = new(
        Personality: GeneralPersonality.DianWei,
        PreferredDistance: 2.05f,
        SpacingTolerance: 0.40f,
        ChaseRunDistance: 3.6f,
        AttackCadenceScale: 0.82f,
        StrafeWeight: 0.0f,
        GuardCooldown: 3.2f,
        GuardHoldDuration: 0.52f,
        GuardReactMinPhase: 0.18f,
        ParryLeadSeconds: 0.10f,
        ParryCycleInterval: 5,
        MinPostureRatioToGuard: 0.35f,
        PreferDodge: false,
        DodgeCooldown: 4.0f,
        CounterAfterBlock: true,
        BerserkHealthRatio: 0.0f,
        BerserkSpeedScale: 1.0f,
        BerserkDamageScale: 1.0f,
        BerserkCadenceScale: 1.0f,
        BerserkGuardCooldownScale: 1.0f,
        CoverAllyHealthRatio: 0.0f,
        DefaultAttackArmor: ArmorTier.LightArmor);

    // 默认档案：不附带残血狂暴或专属轻霸体，供未单独配置性格的武将（如吕布）安全回退。
    public static readonly GeneralAiProfile Default = new(
        Personality: GeneralPersonality.Default,
        PreferredDistance: 2.20f,
        SpacingTolerance: 0.45f,
        ChaseRunDistance: 4.0f,
        AttackCadenceScale: 1.0f,
        StrafeWeight: 0.0f,
        GuardCooldown: 2.0f,
        GuardHoldDuration: 0.60f,
        GuardReactMinPhase: 0.14f,
        ParryLeadSeconds: 0.14f,
        ParryCycleInterval: 2,
        MinPostureRatioToGuard: 0.25f,
        PreferDodge: false,
        DodgeCooldown: 2.4f,
        CounterAfterBlock: true,
        BerserkHealthRatio: 0.0f,
        BerserkSpeedScale: 1.0f,
        BerserkDamageScale: 1.0f,
        BerserkCadenceScale: 1.0f,
        BerserkGuardCooldownScale: 1.0f,
        CoverAllyHealthRatio: 0.0f,
        DefaultAttackArmor: ArmorTier.None);

    // 按性格枚举返回对应的武将 AI 配置档案，未配置时回退至无狂暴的默认档案。
    public static GeneralAiProfile For(GeneralPersonality personality) => personality switch
    {
        GeneralPersonality.WeiYan => WeiYan,
        GeneralPersonality.ZhangFei => ZhangFei,
        GeneralPersonality.GuanYu => GuanYu,
        GeneralPersonality.LiuBei => LiuBei,
        GeneralPersonality.ZhaoYun => ZhaoYun,
        GeneralPersonality.DianWei => DianWei,
        _ => Default
    };
}
