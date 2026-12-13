using Godot;

namespace LvBuBiography;

// 士卒展示、巡场、受击与头顶血条的参数。
public static class SoldierSettings
{
    public const string Display = "SoldierDisplay", Mounted = "Mounted", Horse = "Mounted/Horse";
    public const string Rider = "Mounted/Rider", Ride = "Ride", Breath = "Breath";
    public static readonly string[] Units = { "Cavalry/Cavalry", "Infantry/Infantry", "Archer/Archer", "Mounted/Rider/Cavalry" };
    public const string Trot = "Trot", Open = "小兵展示  V", Close = "返回演武场  V";
    public const Key ViewKey = Key.V;
    public const float Half = 0.5f, Full = 1f, BreathSpeed = 2.15f, PhaseDelay = 1.73f;
    public const float SeatHeight = 0.69f, CircuitRadius = 1.55f, StartAngle = -2.16f;
    public const float TrotSpeed = 1.46f, SourceScale = 0.85f;
    public static readonly Vector3 CircuitCenter = new(4.92f, 0, -0.26f);
    public static readonly Vector3 Focus = new(0.57f, 1.38f, -2.52f);
    public static readonly Vector3 ViewOffset = new(1.45f, 2.5f, 18);
    public const float ViewHeight = 6.55f;
    public const float LookAmount = 0.035f;

    // 与 Units 的顺序一致，下马骑兵、步兵、弓箭手、巡场骑兵。
    public static readonly float[] Health = { 48f, 60f, 36f, 72f };
    public const string BodyName = "CombatBody", BarsName = "SoldierHealthBars";
    public const float FootRadius = 0.43f, FootHeight = 1.94f;
    public static readonly Vector3 HorseSize = new(0.94f, 1.46f, 2.12f);
    public const float RiderRadius = 0.43f, RiderHeight = 1.55f, RiderBase = 1.1f;
    public const float WalkClearance = 0.003f, FadeTime = 0.48f;
    public const float BarHeight = 2.11f, BarGap = 5f, BarBorder = 1f, BarInset = 2f;
    public static readonly Vector2 BarSize = new(64f, 9f);
    public static readonly Color BarOutline = new("211810ef"), BarTrim = new("c1a375");
    public static readonly Color BarFill = new("cf4036"), BarLight = new("ff8c6c");
    public const float LossHold = 0.18f, LossDrain = 0.33f;
}
