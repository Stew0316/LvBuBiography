using Godot;

namespace LvBuBiography;

// 赵云全套技能标识、键位、四连派生、银龙破阵(C)、回风扫月(E)、盘龙卷云(Q)与惊龙坠大招(F)参数配置。
public static class ZhaoYunUltimateSettings
{
    public const string DragonChargeId = "zhaoyun_dragon_charge";
    public const string WhirlSweepId = "zhaoyun_whirl_sweep";
    public const string TornadoId = "zhaoyun_tornado";
    public const string SkySlamId = "zhaoyun_sky_slam";
    public const string FourThrustId = "zhaoyun_four_thrust";
    public const string ChargedHeavyId = "zhaoyun_charged_heavy";
    public const string GrievousId = "zhaoyun_grievous";
    public const string SkillId = SkySlamId;

    public const Key DragonChargeKey = Key.C;
    public const Key WhirlSweepKey = Key.E;

    // 派生「龙胆四连刺」(JJJK / JJJJK) 四段节拍
    public static readonly float[] FourHitTimes = { 0.24f, 0.46f, 0.68f, 1.24f };
    public static readonly float[] FourLateralOffsets = { 0.00f, -0.22f, 0.24f, 0.00f };
    public static readonly float[] FourHeightOffsets = { 1.12f, 1.34f, 0.96f, 1.16f };
    public const int FourHitCount = 4;
    public const int FourFinalIndex = 3;
    public const float FourChargeCueTime = 0.90f;
    public const float FourRegularRatio = 0.18f;
    public const float FourFinalRatio = 0.46f;
    public const float FourRegularStep = 0.16f;
    public const float FourFinalStep = 0.85f;

    // 技能1「银龙破阵」(C) 冲锋残影与穿刺爆发节点
    public const float ChargeFxStartTime = 0.26f;
    public const float ChargeFxEndTime = 0.62f;

    // 技能2「回风扫月」(E) 360° 银风环爆发节点
    public const float WhirlFxTime = 0.44f;
    public const float WhirlRingRadius = 3.55f;

    // 技能3「盘龙卷云」(Q) 前方龙卷风柱：持续聚怪牵引 + 多段风刃切割
    public const float TornadoSpawnTime = 0.42f;
    public const float TornadoSpawnDistance = 3.00f;
    public const float TornadoDuration = 2.80f;
    public const float TornadoHeight = 4.75f;
    public const float TornadoPullRadius = 4.60f;
    public const float TornadoPullMinRadius = 0.72f;
    public const float TornadoPullSpeed = 4.60f;
    public const float TornadoDamageRadius = 2.95f;
    public const float TornadoTickInterval = 0.45f;
    public const float TornadoTickDamageRatio = 0.20f;

    // 技能4大招「惊龙坠」(F) 高空跃起 + 悬空蓄势 + 俯冲砸地冲击波（落点正好精准砸入 Q 龙卷风眼！）
    public const float SkyLeapStartTime = 0.26f;
    public const float SkyLeapEndTime = 1.14f;
    public const float SkyLeapForwardDistance = 3.00f;
    public const float SkyChargeCueTime = 0.84f;
    public const float SkyImpactTime = 1.14f;
    public const float SkyImpactRadius = 4.80f;
    public const float SkyChargeGlintExtraHeight = 2.80f;
    public const float SkyImpactForwardOffset = 0.65f;
    public const float FullCircleArcDegrees = 360f;
    public const float ChargeThrustHeight = 1.05f;
    public const float ChargeThrustReach = 3.40f;
    public const float ChargeFinalThrustHeight = 1.08f;
    public const float ChargeFinalThrustReach = 4.10f;
    public const float WhirlThrustHeight = 1.12f;
    public const float WhirlThrustReach = 4.20f;
    public const int CancelledStageSentinel = 99;

    // 通用位移窗、攻击范围与震屏
    public const float RegularRange = 3.30f;
    public const float FinalRange = 4.60f;
    public const float RegularArc = 85f;
    public const float FinalArc = 120f;
    public const float StepWindow = 0.10f;
    public const float FinalStepWindow = 0.18f;
    public const float RegularCameraKick = 0.09f;
    public const float FinalCameraKick = 0.46f;
    public static readonly Color RageColor = new("6cc8ff");
}
