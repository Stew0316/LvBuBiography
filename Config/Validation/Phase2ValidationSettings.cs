using Godot;

namespace LvBuBiography;

// 第二阶段（破防额外怒气、六段普攻、独立重击/蓄力与两套派生连招）验证与截图参数。
public static class Phase2ValidationSettings
{
    public const string ValidateArg = "--validate-phase2", CaptureArg = "--capture-phase2";
    public const string OutputDir = "res://Build/Combat/Phase2/";
    public const string ReportFile = "Phase2Validation.json";

    public const string Stage5Shot = "01_Stage5Uppercut.png";
    public const string Stage6Shot = "02_Stage6SpinSweep.png";
    public const string HeavyShot = "03_HeavyStrike.png";
    public const string ChargeShot = "04_ChargeHoldFx.png";
    public const string ChargedCleaveShot = "05_ChargedHeavyCleave.png";
    public const string DeriveSweepShot = "06_DeriveSweep.png";
    public const string DeriveSlamShot = "07_DeriveSlam.png";

    public const int SettleFrames = 8, MaxActionFrames = 140;
    public const float Tick = 1f / 60f, Tolerance = 0.05f;
    public static readonly Vector3 LeftStart = new(-1.15f, 0f, -8.2f), RightStart = new(1.15f, 0f, -8.2f);
    public static readonly Vector3 Focus = new(0f, 1.38f, -8.2f), CameraOffset = new(3.8f, 4.4f, 11.8f);
    public const float Zoom = 4.6f;
}
