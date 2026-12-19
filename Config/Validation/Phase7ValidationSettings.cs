using Godot;

namespace LvBuBiography;

// 第七阶段（等级成长、技能树、装备、战前绝技装配与名将领悟）自动化验收与实机截图参数。
public static class Phase7ValidationSettings
{
    public const string ValidateArg = "--validate-phase7", CaptureArg = "--capture-phase7";
    public const string OutputDir = "res://Build/Combat/Phase7/", ReportFile = "Phase7Validation.json";
    public const string SkillTreeShot = "01_GrowthSkillTree.png";
    public const string EquipmentShot = "02_GrowthEquipment.png";
    public const string ComprehensionShot = "03_GrowthComprehension.png";
    public const string TempSavePath = "res://Build/Combat/Phase7/test_progression.json";

    public static readonly Vector3 LvBuStart = new(-1.2f, 0.03f, 0.2f);
    public static readonly Vector3 WeiYanStart = new(1.2f, 0.03f, 0.2f);
    public static readonly Vector3 AwayPos = new(12f, 0.03f, 11f);
    public const float HalfPi = Mathf.Pi * 0.5f;

    public const int SettleFrames = 8, StepFrames = 4, ShotFrames = 3;
    public const int BulkXpGrant = 900;
    public const float ProbeSoldierDamage = 8f;
    public const int LateRapidSoldierHits = 6;
    public const float LowHpProbeRatio = 0.35f;
    public const float FatalDamage = 5000f;
    public const float FloatTolerance = 0.05f;
}
