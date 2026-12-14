using Godot;

namespace LvBuBiography;

public static class BattleSettings
{
    public const float MaxHealth = 300f, BasicDamage = 12f, SkillDamage = 36f;
    public const float NoCooldown = 0f;
    public const float DetectionRange = 18f, MeleeDistance = 1.8f, RunDistance = 4f;
    public const float SkillMinDistance = 1.5f, SkillMaxDistance = 7f;
    public const float AttackInterval = 0.28f, ComboRecovery = 1.1f, InitialDelay = 1.2f;
    public const float FacingTolerance = 0.16f, ArrivalTolerance = 0.05f;
    public const float MeleeBodyGap = 0.4f;
    public const string InvalidHealth = "Health must be positive. Cooldown and posture damage must be nonnegative.";
    public const string CooldownFormat = "{0}  ({1:0.0}s)";
    public const string HealthFormat = "{0}  {1:0}/{2:0}";
    public const string Defeated = "已战败 · 按 R 重新开始";
    public const string AiOn = "魏延 AI：开 F3", AiOff = "魏延 AI：关 F3";
    public const string Help = "F3 魏延参战 / 待命 · F2 换将 · R 恢复血量与技能";
    public const Key AiKey = Key.F3;
    public const string HealthBarNode = "WeiYanHealthBar";
    public static readonly Vector3 HealthOffset = new(0f, 3.1f, 0f);
    public static readonly Vector2 HealthBarSize = new(134f, 18f);
    public const float HealthBarBorder = 2f, LabelHeight = 23f;
    public const int HealthFontSize = 15;
    public static readonly Color HealthBackground = new("251c1cee"), HealthFill = new("d9534f"), HealthBorder = new("e3d2ae");
}
