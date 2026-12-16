using Godot;

namespace LvBuBiography;

// 第四阶段（专属重创、重创受击反馈与破防特效）自动化验收与截帧参数。
public static class Phase4ValidationSettings
{
    public const string ValidateArg = "--validate-phase4", CaptureArg = "--capture-phase4";
    public const string OutputDir = "res://Build/Combat/Phase4/", ReportFile = "Phase4Validation.json";
    public const string BreakWindowShot = "01_BreakWindow.png";
    public const string GrievousWindupShot = "02_GrievousWindup.png";
    public const string GrievousImpactShot = "03_GrievousImpact.png";
    public const string GrievousFatalShot = "04_GrievousFatal.png";
    public const string LvBuGrievousClip = "AttackGrievous";
    public const string WeiYanGrievousClip = "WeiYanGrievous";

    public static readonly Vector3 LeftStart = new(-1.3f, 0.03f, 0.25f);
    public static readonly Vector3 RightStart = new(1.3f, 0.03f, 0.25f);
    public static readonly Vector3 FarStart = new(-6f, 0.03f, 0.25f);
    public static readonly Vector3 AdjacentDummyPos = new(1.45f, 0.03f, -1.15f);
    public static readonly Vector3 AwayDummyPos = new(11f, 0.03f, 10f);
    public static readonly Vector3 Focus = new(0f, 1.05f, 0.25f);
    public static readonly Vector3 CameraOffset = new(0.25f, 4.4f, 8.6f);

    public const float Zoom = 4.6f, Tolerance = 0.6f, BreakAmount = 10000f, ProbeDamage = 1f;
    public const float LowSurviveHealth = 220f, FatalHealth = 60f, StrayHit = 40f, StrayPosture = 500f, LowPostureRemainder = 10f;
    public const float LowBreakTarget = 0.9f, WindupCapturePhase = 0.36f, MinKnockbackTravel = 0.6f;
    public const float MinExtendedBreak = 0.5f, HalfPi = Mathf.Pi * 0.5f;
    public const int SettleFrames = 10, MaxActionFrames = 240, KnockbackWaitFrames = 45, GraceWaitFrames = 160;
    public const int DodgeWaitFrames = 40, AiWaitFrames = 90, FatalSettleFrames = 8, KeyFrames = 2, StepFrames = 4, ArmorWaitFrames = 6;
}
