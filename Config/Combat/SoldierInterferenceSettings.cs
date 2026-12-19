namespace LvBuBiography;

// 第六阶段（需求 5.2）：基于韧性划分的面对士兵成长阶段枚举（前期、中期、后期）。
public enum TenacityGrowthStage
{
    Early = 0,
    Mid = 1,
    Late = 2
}

// 第六阶段：士兵干扰机制、韧性分档抗性、连击累积硬直、人群移速阻碍与武神降临强化抗性配置。
public static class SoldierInterferenceSettings
{
    // 韧性分档阈值：低于 55 为前期，55～109 为中期（吕布当前默认 80），110 及以上为后期。
    public const float MidTenacityThreshold = 55f;
    public const float LateTenacityThreshold = 110f;

    // 各成长阶段普通士兵造成的架势伤害附加倍率（与 StatOffset/(StatOffset+Tenacity) 共同生效）。
    public const float EarlyPostureScale = 1.0f;
    public const float MidPostureScale = 0.52f;
    public const float LatePostureScale = 0.22f;

    // 短时间多兵连续命中累积硬直窗口与各阶段触发阈值（单兵难以打断，连击才会造成硬直）。
    public const float PressureWindowSeconds = 1.6f;
    public const int EarlyStaggerHits = 3;
    public const int MidStaggerHits = 5;
    public const float EarlyStaggerDuration = 0.26f;
    public const float MidStaggerDuration = 0.14f;
    public const float SoldierStaggerKnockback = 0.24f;
    public const float SoldierStaggerKnockDuration = 0.16f;
    public const float SoldierStaggerGrace = 0.85f;

    // 近身士兵围堵对移动速度的阻碍参数（后期即使免硬直，被围住仍会受阻且扣血）。
    public const float CrowdRadius = 2.35f;
    public const float CrowdHeight = 2.8f;
    public const float CrowdSlowPerSoldier = 0.08f;
    public const float MaxCrowdSlow = 0.28f;
    public const float MinCrowdMoveScale = 1f - MaxCrowdSlow;
    public const float CrowdSampleInterval = 0.12f;

    // 武神降临开启期间的额外架势抗性与免受士兵干扰参数（需求 5.2）。
    public const float WarGodSoldierPostureScale = 0.25f;
    public const float WarGodGeneralPostureScale = 0.65f;
}
