using Godot;

namespace LvBuBiography;

// 第三阶段（普通格挡、完美格挡、拼刀与闪避衔接）自动化验收与截帧参数。
public static class Phase3ValidationSettings
{
    public const string ValidateArg = "--validate-phase3", CaptureArg = "--capture-phase3";
    public const string OutputDir = "res://Build/Combat/Phase3/", ReportFile = "Phase3Validation.json";
    public const string GuardPoseShot = "01_GuardPose.png";
    public const string GuardBlockShot = "02_GuardBlock.png";
    public const string PerfectParryShot = "03_PerfectParry.png";
    public const string WeaponClashShot = "04_WeaponClash.png";
    public const string DodgeFollowUpShot = "05_DodgeFollowUp.png";

    public static readonly Vector3 LeftStart = new(-1.15f, 0.03f, 0.25f);
    public static readonly Vector3 RightStart = new(1.15f, 0.03f, 0.25f);
    public static readonly Vector3 MultiDummyPos = new(-1.15f, 0.03f, 1.85f);
    public static readonly Vector3 AwayDummyPos = new(11f, 0.03f, 10f);
    public static readonly Vector3 Focus = new(0f, 1.05f, 0.25f);
    public static readonly Vector3 CameraOffset = new(0.25f, 4.4f, 8.6f);

    public const float Zoom = 4.6f, Tolerance = 0.25f;
    public const int SettleFrames = 10, MaxActionFrames = 160;
    public const int GuardHoldFrames = 16; // > ParryWindowSeconds (0.18s) 确保进入普通格挡
}
