using Godot;

namespace LvBuBiography;

public static class MartialSkillFxSettings
{
    public static readonly Color EmissionTint = Colors.White;
    public const float Height = 1.15f, Life = 0.22f, Emission = 1.3f;
    public const float SweepWidth = 0.46f, CoreWidth = 0.045f, TailDegrees = 110f;
    public const float EchoScale = 0.88f, EchoOpacity = 0.3f, BodyOpacity = 0.72f;
    public const float DashHalfWidth = 0.46f, DashWidth = 0.055f, DashMinTravel = 0.035f;
    public const float DashTipLength = 0.45f, DashTipWidth = 0.055f;
    public const int Segments = 36, MaxTrails = 24;
    public static readonly Color Sweep = new("ffb84d"), Core = new("fff1cf"), Dash = new("b7e8f2");
}
