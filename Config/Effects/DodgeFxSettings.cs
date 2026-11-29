using Godot;

namespace LvBuBiography;

public static class DodgeFxSettings
{
    public static readonly Color Dust = new("a5967e"), Wind = new("ddd9ca"), Ghost = new("383631");
    public const float Life = 0.32f, Interval = 0.045f, MinimumTravel = 0.025f;
    public const float DustRadius = 0.08f, DustGrowth = 0.18f, DustSpread = 0.32f, DustLift = 0.14f, DustOpacity = 0.28f;
    public const float GroundHeight = 0.06f, WindHeight = 0.8f, WindSide = 0.4f, WindLength = 0.65f, WindWidth = 0.014f, WindOpacity = 0.32f;
    public const float GhostAt = 0.08f, GhostLife = 0.13f, GhostOpacity = 0.14f;
    public const int Limit = 12;
    public const string Headless = "headless", Sound = "res://Resource/Audio/Combat/DodgeStep.wav";
    public const float SoundVolumeDb = -14f;
}
