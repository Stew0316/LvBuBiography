using Godot;

namespace LvBuBiography;

public static class SprintWindSettings
{
    public const string NodeName = "SprintWind";
    public const float Interval = 0.035f, Lifetime = 0.3f, Drift = 1.8f;
    public const float MinHeight = 0.45f, MaxHeight = 2.1f, SideOffset = 0.65f, FrontOffset = 0.25f;
    public const float MinLength = 0.65f, MaxLength = 1.25f, Width = 0.035f, Curve = 0.12f;
    public const float Opacity = 0.65f, Emission = 0.55f, FadeIn = 0.035f, MinimumSpeedRatio = 0.5f;
    public const int MaxStreaks = 24, Segments = 8;
    public static readonly Color Tail = new("abd8d8"), Head = new("efffff");
}
