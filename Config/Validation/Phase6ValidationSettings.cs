using Godot;

namespace LvBuBiography;

// 第六阶段（赵云 AI 补齐、多武将协同、增援入场与士兵韧性干扰）自动化验收与实机截帧参数。
public static class Phase6ValidationSettings
{
    public const string ValidateArg = "--validate-phase6", CaptureArg = "--capture-phase6";
    public const string OutputDir = "res://Build/Combat/Phase6/", ReportFile = "Phase6Validation.json";
    public const string ReinforceShot = "01_ReinforcementEntry.png";
    public const string MultiCombatShot = "02_MultiGeneralCoord.png";
    public const string SoldierCrowdShot = "03_SoldierInterference.png";

    public static readonly Vector3 LvBuStart = new(-1.2f, 0.03f, 0.2f);
    public static readonly Vector3 WeiYanStart = new(1.6f, 0.03f, 0.2f);
    public static readonly Vector3 ZhaoYunNear = new(2.2f, 0.03f, -0.4f);
    public static readonly Vector3 ZhaoYunMid = new(3.6f, 0.03f, 0.2f);
    public static readonly Vector3 AwayPos = new(12f, 0.03f, 11f);
    public static readonly Vector3 Focus = new(0.8f, 1.05f, -0.3f);
    public static readonly Vector3 CameraOffset = new(0.4f, 5.8f, 11.2f);

    public const float Zoom = 6.2f, HalfPi = Mathf.Pi * 0.5f;
    public const float TriggerDropRatio = 0.55f, CoverDropRatio = 0.30f;
    public const float EarlyTenacity = 30f, MidTenacity = 80f, LateTenacity = 130f;
    public const float ProbeSoldierDamage = 8f, ProbeGeneralDamage = 15f, ProbeGeneralPosture = 24f;
    public const float FatalDamage = 5000f;
    public const float CooldownAdvanceStep = 0.5f;
    public const int SettleFrames = 10, KeyFrames = 2, StepFrames = 4;
    public const int ReinforceWaitFrames = 180, ZhaoYunCombatFrames = 150, WarGodSettleFrames = 36;
    public const int EarlyRapidHits = 3, MidRapidHits = 5, LateRapidHits = 6;
    public const int CrowdTestSoldiers = 3;
    public const float CrowdRingRadius = 1.45f;
}
