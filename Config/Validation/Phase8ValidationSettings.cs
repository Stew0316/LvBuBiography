using Godot;

namespace LvBuBiography;

// 第八阶段（东侧山坡山谷地形、昼夜、四地表、四天气、方案 A 战争阴影与互动机关）自动化验收与截帧参数。
public static class Phase8ValidationSettings
{
    public const string ValidateArg = "--validate-phase8", CaptureArg = "--capture-phase8";
    public const string OutputDir = "res://Build/Combat/Phase8/", ReportFile = "Phase8Validation.json";
    public const string DayFieldShot = "01_DayHighlandValley.png";
    public const string NightFogFireShot = "02_NightFogBrazierFire.png";
    public const string SnowShot = "03_SnowfieldSnowfall.png";
    public const string RainThunderShot = "04_RainThunderConduct.png";
    public const string DayFogShot = "05_DayHeavyFog.png";
    public const string DayDesertShot = "06_DayDesertSand.png";
    public const string DaySnowShot = "07_DaySnowfieldClear.png";

    public static readonly Vector3 HighlandPoint = new(33.0f, 2.6f, -8.2f);
    public static readonly Vector3 ValleyPoint = new(33.0f, -1.4f, 8.2f);
    public static readonly Vector3 FlatPoint = new(24.0f, 0.2f, 0.0f);
    public static readonly Vector3 HighlandEnemyPoint = new(33.0f, 0.6f, -3.5f);
    public static readonly Vector3 OverviewFocus = new(30.5f, 0.6f, 0.2f);
    public static readonly Vector3 OverviewCameraOffset = new(-4.5f, 16.5f, 18.5f);
    public static readonly Vector3 DesertGateFocus = new(21.5f, 0.4f, -1.0f);
    public static readonly Vector3 DesertGateOffset = new(-4.2f, 14.0f, 15.8f);
    public const float OverviewZoom = 19.5f;
    public const float CloseZoom = 14.5f;

    public const int SettleFrames = 10, StepFrames = 6, VisionSettleFrames = 10, ShotFrames = 4;
    public const float FloatTolerance = 0.02f;
    public const float HighlandMinY = 2.0f;
    public const float ValleyMaxY = -1.2f;
    public const float ProbeAttackDamage = 40f;
}
