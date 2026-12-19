using Godot;

namespace LvBuBiography;

// 第六阶段：多武将协同职责枚举（主攻、侧翼游走夹击、掩护残血友军）。
public enum GeneralCombatRole
{
    Primary = 0,
    Flanker = 1,
    CoverAlly = 2
}

// 第六阶段：武将增援触发条件类型（按目标血量阈值、经过时间或目标战败触发）。
public enum ReinforcementTriggerKind
{
    HealthRatio = 0,
    ElapsedSeconds = 1,
    OnDefeat = 2
}

// 第六阶段：多武将协同调度、赵云 AI 技能节奏、增援触发与增援提示横幅参数配置。
public static class MultiGeneralSettings
{
    public const Key ToggleKey = Key.F6;

    // 多将协同职责分配、侧翼站位、间距分离与强技错峰冷却（防连控）。
    public const float RoleReassignInterval = 0.65f;
    public const float GlobalHeavySkillCooldown = 3.2f;
    public const float GlobalUltimateCooldown = 6.5f;
    public const float FlankDistance = 3.65f;
    public const float FlankCadenceScale = 1.45f;
    public const float FlankStrafeWeight = 0.72f;
    public const float FlankOrbitRadians = 1.85f;
    public const float CoverInterceptDistance = 2.0f;
    public const float CoverAllyMaxDistance = 8.5f;
    public const float CoverEngageBonus = 0.85f;
    public const float SeparationRadius = 1.75f;
    public const float SeparationWeight = 0.82f;
    public const float PrimaryBreakScorePenalty = 6.0f;
    public const float PrimaryDistanceWeight = 1.0f;
    public const float DirectionEpsilon = 1e-4f;

    // 赵云 AI 专属技能（银龙破阵/回风扫月/盘龙卷云/惊龙坠）距离与收招间隔参数。
    public const float ZhaoYunChargeMinDistance = 2.6f;
    public const float ZhaoYunChargeMaxDistance = 5.4f;
    public const float ZhaoYunChargeRecovery = 0.42f;
    public const float ZhaoYunWhirlMaxDistance = 3.25f;
    public const float ZhaoYunWhirlRecovery = 0.40f;
    public const float ZhaoYunTornadoMinDistance = 1.8f;
    public const float ZhaoYunTornadoMaxDistance = 4.6f;
    public const float ZhaoYunTornadoRecovery = 0.55f;
    public const float ZhaoYunUltimateRange = 5.2f;
    public const float ZhaoYunUltimateInitialDelay = 3.0f;
    public const float ZhaoYunUltimateInterval = 11.0f;
    public const float GenericUltimateRange = 4.2f;
    public const float GenericUltimateInterval = 10.5f;

    // 虎牢关雏形：吕布 vs 魏延，魏延生命降至 60% 时赵云从场边满血奔袭增援。
    public const float DefaultTriggerHealthRatio = 0.60f;
    public static readonly Vector3 ReinforcementSpawn = new(9.2f, 0.03f, -4.4f);
    public static readonly Vector3 ReinforcementEntryPoint = new(3.9f, 0.03f, -1.6f);
    public const float ReinforcementArrivalRadius = 0.85f;
    public const float ReinforcementEntryTimeout = 2.4f;
    public const float ReinforcementCameraKick = 0.30f;

    // 增援入场横幅提示样式与持续时间配置。
    public const string BannerNodeName = "ReinforcementBanner";
    public const float BannerDuration = 3.2f;
    public const float BannerFadeIn = 0.25f;
    public const float BannerFadeOut = 0.55f;
    public const float BannerWidth = 420f;
    public const float BannerHeight = 76f;
    public const float BannerTopOffset = 92f;
    public const int BannerTitleFont = 22;
    public const int BannerSubFont = 15;
    public const int BannerBorder = 2;
    public const int BannerPadX = 18;
    public const int BannerPadY = 10;
    public static readonly Color BannerBg = new("141b1aeb");
    public static readonly Color BannerBorderColor = new("e8c468");
    public static readonly Color BannerTitleColor = new("ffdf8e");
    public static readonly Color BannerSubColor = new("d7ecff");
}
