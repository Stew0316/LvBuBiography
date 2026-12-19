using Godot;

namespace LvBuBiography;

// 第五阶段（武将 AI 个性、霸体差异、主动防御与反击）自动化验收与实机截帧参数。
public static class Phase5ValidationSettings
{
    public const string ValidateArg = "--validate-phase5", CaptureArg = "--capture-phase5";
    public const string OutputDir = "res://Build/Combat/Phase5/", ReportFile = "Phase5Validation.json";
    public const string GuardShot = "01_AiActiveGuard.png";
    public const string ParryShot = "02_AiParryCounter.png";
    public const string BerserkShot = "03_WeiYanBerserk.png";
    public const string ArmorShot = "04_ArmorTierClash.png";
    public const string WeiYanGuardClip = "WeiYanGuard";

    public static readonly Vector3 LeftStart = new(-1.25f, 0.03f, 0.25f);
    public static readonly Vector3 RightStart = new(1.25f, 0.03f, 0.25f);
    public static readonly Vector3 AwayDummyPos = new(11f, 0.03f, 10f);
    public static readonly Vector3 Focus = new(0f, 1.05f, 0.25f);
    public static readonly Vector3 CameraOffset = new(0.25f, 4.4f, 8.6f);

    public const float Zoom = 4.6f, Tolerance = 0.5f, HalfPi = Mathf.Pi * 0.5f;
    public const float BerserkDropRatio = 0.35f, CleaveArmorPhase = 0.32f, WolfArmorPhase = 0.25f;
    public const float LightProbeDamage = 10f, HeavyProbeDamage = 18f, ChargedBreakPosture = 35f;
    public const float GuanYuStartDist = 2.0f;
    public const int SettleFrames = 10, KeyFrames = 2, StepFrames = 4;
    public const int GuardWaitFrames = 120, CooldownWaitFrames = 135, DodgeWaitFrames = 90;
    public const int BerserkSettleFrames = 14, StrafeFrames = 36;
}
