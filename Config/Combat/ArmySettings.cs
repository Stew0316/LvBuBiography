using Godot;

namespace LvBuBiography;

public enum ArmySide { None, Red, Blue }

// 两军的出场坐标以演武场中心为原点。各兵种按原编队中的出现顺序分队。
public static class ArmySettings
{
    public const Key Toggle = Key.M;
    public const string Leave = "返回围攻  M";
    public static readonly Color Backdrop = new("0b0c0a77");
    public const float BannerDepth = .085f, PoleClearance = .12f;
    public const string Help = "M 返回围攻 · F3 魏延 AI · T 士兵 AI · R 重开";
    public const string Actions = "WASD 移动 · Shift 跑步 · 空格 闪避 · J / 左键 普攻 · C 横扫 · E 突刺 · Q 雷击 · F 武神 / 终结 · H 回复";
    public const string Units = "兵力  {0} / {1}";
    public const string Title = "两 军 混 战", ScoreName = "ArmyStrength", ResultName = "ArmyResult";
    public const float AiStep = .26f, KeepTarget = 1.15f, FocusCost = 3.6f, GeneralCost = 1.15f;
    public const float GeneralDamage = 1.7f, SoldierDamage = .7f, FootContact = 1.04f;
    public const int HeroLimit = 2, MeleeLimit = 4, BowLimit = 1, MaxPlanBatch = 24;
    public const float SideDelay = .105f, BowDelay = 1.15f, Stagger = .12f;
    public const float HorseBreak = .82f, HorseFlank = .84f, SoldierWindup = .4f;
    public const float WeiIntervene = 3.3f, WeiPriority = 2.6f, ChaseRange = 46f;
    public const float CameraYaw = 13f, CameraLead = .34f, MaxLead = 4.1f;
    public static readonly Vector3 GeneralStart = new(-5.15f, .03f, 0);
    public static readonly Vector3 OpponentStart = new(5.15f, .03f, 0);
    public static readonly Vector2[] Shields = { new(2.55f,-2.65f), new(2.55f, .96f), new(2.55f, 3.78f) };
    public static readonly Vector2[] Spears = { new(3.94f,-1.46f), new(3.94f,2.52f) };
    public static readonly Vector2[] Archers = { new(6.72f,-2.84f), new(6.72f,2.49f) };
    public static readonly Vector2[] Riders = { new(4.61f,-4.8f) };
    public static readonly Vector2[][] Ranks = { Spears, Shields, Archers, Riders };
    public const string UniformShader = "res://Config/Scenes/Soldiers/ArmyUniform.gdshader";
    public const string Albedo = "cloth_map", Dye = "dye", FlagDye = "camp_color";
    public static readonly Color Red = new("ef5140"), Blue = new("409ef1");
    public static readonly Color RedCloth = new("ac231e"), BlueCloth = new("115bad");
    public static readonly Color RedTrim = new("ffb494"), BlueTrim = new("9fdfff");
    public static readonly Color Ink = new("141b1af2"), Gold = new("d8b378"), Text = new("fff1d7");
    public static readonly Vector3 Standard = new(8.65f, 0, -3.55f);
    public static readonly Vector3 ClothSize = new(1.15f, 1.82f, .04f);
    public const float PoleHeight = 3.25f, PoleRadius = .045f, FlagTop = 3.1f, FlagTextSize = .012f;
    public const int BannerFont = 58;
    public static readonly Vector2 ScoreSize = new(466, 66), ResultSize = new(428, 265);
    public const int Pad = 14, Space = 10, Border = 2, Meter = 8, TitleFont = 20, ResultFont = 40;
    public const float ResultDelay = .68f, EnterTime = .24f, Rise = 22f;
}
