using Godot;

namespace LvBuBiography;

// 吕布新 Q 技「震天戟」与大招「武神降临」三段重做自动化验收与实机截帧参数。
public static class LvBuKitValidationSettings
{
    public const string ValidateArg = "--validate-lvbu-kit", CaptureArg = "--capture-lvbu-kit";
    public const string OutputDir = "res://Build/Combat/LvBuKit/", ReportFile = "LvBuKitValidation.json";
    public const string EarthshakerShot = "01_EarthshakerSlam.png";
    public const string AwakenShot = "02_WarGodAwakenShockwave.png";
    public const string SlashShot = "03_WarGodCrimsonSlash.png";
    public const string FinisherShot = "04_WarGodFinisherCleave.png";

    public static readonly Vector3 LvBuStart = new(0f, 0.03f, 0f);
    public static readonly Vector3 FrontEnemy = new(2.3f, 0.03f, 0f);
    public static readonly Vector3 FrontEnemyTwo = new(2.6f, 0.03f, 1.3f);
    public static readonly Vector3 RearSoldier = new(-1.6f, 0.03f, 0.35f);
    public static readonly Vector3 SideSoldier = new(1.8f, 0.03f, -1.2f);
    public static readonly Vector3 AwayPos = new(13f, 0.03f, 11f);
    public static readonly Vector3 Focus = new(1.0f, 1.0f, 0.1f);
    public static readonly Vector3 CameraOffset = new(0.4f, 5.4f, 10.2f);

    public const float Zoom = 5.6f, HalfPi = Mathf.Pi * 0.5f;
    public const float PostureDropRatio = 0.70f, HpProbeDamage = 180f, SoldierKillDamage = 999f;
    public const int SettleFrames = 10, StepFrames = 4, ActionWaitFrames = 120;
    public const float CaptureSlashPhase = 0.44f, CaptureFinishPhase = 0.65f;
}
