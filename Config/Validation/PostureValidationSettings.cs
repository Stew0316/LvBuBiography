using Godot;

namespace LvBuBiography;

// 演武场武将属性、动态架势、破防表现与五大实战场景的验证参数。
public static class PostureValidationSettings
{
    public const string ValidateArg = "--validate-posture", CaptureArg = "--capture-posture";
    public const string OutputDir = "res://Build/Combat/Posture/";
    public const string ReportFile = "PostureValidation.json";
    public const string LayoutImage = "01_DualBarsLayout.png";
    public const string WarningImage = "02_LowPostureWarning.png";
    public const string ShardsImage = "03_GoldenShardsBurst.png";
    public const string KneelImage = "04_KneelAndBreakSeal.png";
    public const string ArmyImage = "05_ArmyMeleeBars.png";

    public const float Tick = 1f / 60f, Tolerance = 0.03f;
    public const int SettleFrames = 8, DuelMaxFrames = 3200, AiBreakMaxFrames = 4800, SoldierTestFrames = 600;
    public static readonly Vector3 DuelLeft = new(-1.12f, 0f, -8.5f), DuelRight = new(1.12f, 0f, -8.5f);
    public static readonly Vector3 CloseFocus = new(0f, 1.48f, -8.5f), CloseCameraOffset = new(3.6f, 4.6f, 12.6f);
    public const float CloseZoom = 4.8f;
}
