using Godot;

namespace LvBuBiography;

// 赵云演武场站位、节点名、自动演示节拍与实机验证截图参数配置。
public static class ZhaoYunSettings
{
    public const string DefinitionPath = "res://Config/Characters/ZhaoYun.tres";
    public const string NodeName = "ZhaoYun";
    public const string FxNodeName = "ZhaoYunSpearFx";
    public const string HealthBarNode = "ZhaoYunHealthBar";
    public static readonly Vector3 Spawn = new(-4.5f, 0.03f, 1.35f);
    public const float SpawnHeading = 0.35f;
    public const float ShowcaseReturnRadius = 0.28f;
    public static readonly float[] DemoAttackTimes = { 6.6f, 7.35f, 8.15f, 9.05f, 16.2f };
    public static readonly float[] DemoHeadings = { 0f, 0f, 0f, 0f, 0f };
    public const string CaptureArg = "--capture-zhaoyun";
    public const string CaptureOutput = "res://Build/ZhaoYun/ArenaReview/";
    public const string CaptureOverviewFile = "01_Courtyard_Overview.png";
    public const string CaptureChargeFile = "02_ZhaoYun_DragonCharge.png";
    public const string CaptureWhirlFile = "03_ZhaoYun_WhirlSweep.png";
    public const string CaptureTornadoFile = "04_ZhaoYun_Tornado.png";
    public const string CaptureSkyApexFile = "05_ZhaoYun_SkySlam_Apex.png";
    public const string CaptureSkyImpactFile = "06_ZhaoYun_SkySlam_Impact.png";
    public const float CaptureOverviewDelay = 0.35f;
    public const float CaptureSettleDelay = 0.20f;
    public const float CaptureChargeDelay = 0.34f;
    public const float CaptureWhirlDelay = 0.48f;
    public const float CaptureTornadoDelay = 0.72f;
    public const float CaptureSkyApexDelay = 0.80f;
    public const float CaptureSkyImpactDelay = 0.42f;
}
