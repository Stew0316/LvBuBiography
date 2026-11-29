using Godot;
namespace LvBuBiography;

public static class WeiYanUltimateFxSettings
{
    public static readonly Color Ink = new("071b17"), Green = new("14624c"), Edge = new("70cdb6"), Core = new("defff8");
    public const float TrailLife = 0.15f, TrailOpacity = 0.75f, CoreWidth = 0.025f, Emission = 0.7f;
    public const int TrailLimit = 24, Segments = 24;
    public const float ChargeRadius = 0.72f, ChargeWidth = 0.025f, GroundHeight = 0.06f, GlintSize = 0.14f;
    public const float GhostLife = 0.24f, GhostOpacity = 0.22f, GhostFirst = 0.61f, GhostSecond = 0.74f;
    public const string Headless = "headless";
    public const float WaveHeight = 1.3f, WaveWidth = 3.2f, WaveBoxHeight = 1.8f, WaveDepth = 0.3f;
    public const float WaveSpeed = 8.5f, WaveRange = 6.5f, WaveSpawn = 0.9f, WaveFade = 0.20f;
    public const float CrossRadius = 1.65f, CrossWidth = 0.13f, CrossBow = 0.28f, CrossRise = 0.65f;
    public const float CutLife = 0.18f, CutRadius = 2.1f, CutWidth = 0.16f, CutSpan = 2.8f;
    public const float SecondTrailStart = 0.96f, SecondTrailEnd = 1.22f, FinalTrailStart = 1.32f;
    public const string ChargeSound = "res://Resource/Audio/Combat/WolfCharge.wav", SlashSound = "res://Resource/Audio/Combat/WolfSlash.wav", FinishSound = "res://Resource/Audio/Combat/WolfFinish.wav";
}
