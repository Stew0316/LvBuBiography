using Godot;

namespace LvBuBiography;

public static class WeiYanGroundCleaveSettings
{
    public const float GroundHeight = 0.045f, BoundaryWidth = 0.035f;
    public const float WarningOpacity = 0.11f, WarningPulse = 0.05f, PulseRate = 18f;
    public const float ImpactLife = 0.75f, ShockWidth = 0.12f, CrackWidth = 0.055f;
    public const float ChargeGlowSize = 0.08f, ChargeGlowGrowth = 0.16f;
    public const float CutHeight = 2.8f, CutWidth = 0.09f, CutLife = 0.16f;
    public const float CutCoreRatio = 0.24f, CutOpacity = 0.75f;
    public const float DustHeight = 0.65f, DustSize = 0.12f, DustOpacity = 0.38f;
    public const float CrackSideOffset = 0.14f, CrackMidpoint = 0.55f;
    public const int Segments = 32, Cracks = 5, DustCount = 14;
    public static readonly Color Warning = new("ed9b35"), Core = new("fff2bd"), Crack = new("d7772c"), Dust = new("a08b72");
    public const string ChargeSound = "res://Resource/Audio/Combat/CleaveCharge.wav", ImpactSound = "res://Resource/Audio/Combat/GroundSlam.wav";
}
