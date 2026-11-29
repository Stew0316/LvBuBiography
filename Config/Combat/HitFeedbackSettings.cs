using Godot;

namespace LvBuBiography;

public static class HitFeedbackSettings
{
    public const float LightStop = 0.035f, HeavyStop = 0.075f;
    public const float LightFlash = 0.10f, HeavyFlash = 0.16f;
    public const float LightRecoil = 0.16f, HeavyRecoil = 0.34f;
    public const float LightLeanDegrees = 5f, HeavyLeanDegrees = 12f;
    public const float ComboHoldLeanDegrees = 8f;
    public const float HeavyStun = 0.32f, StaggerGrace = 0.65f;
    public const float KnockbackDistance = 0.45f, KnockbackDuration = 0.26f;
    public const float ContactHeightRatio = 0.58f, DefaultContactHeight = 1.15f;
    public const float CameraLife = 0.16f, CameraStrength = 0.045f, CameraFrequency = 70f;
    public const float BurstLife = 0.22f, BurstSize = 0.19f, HeavyBurstScale = 1.55f;
    public const float SparkTravel = 0.65f, SparkWidth = 0.018f, SparkLength = 0.17f;
    public const int SparkCount = 9, MaxBursts = 12;
    public const float SparkPhase = 2.399963f, SparkLift = 0.35f, SparkGravity = 1.8f;
    public const float FlashOpacity = 0.30f, FlashExpansion = 0.002f;
    public static readonly Color FlashColor = new("fff3df"), SparkColor = new("ffcf76"), CoreColor = new("fffbee");
    public const string ShaderPath = "res://Config/Effects/HitFlash.gdshader";
    public const string FlashParameter = "flash_amount", ColorParameter = "flash_color", ExpansionParameter = "expansion";
    public const string NodeName = "HitFeedback", OverlayName = "DamageFlash";
    public static readonly string[] RecoilBones = { "Chest", "Spine2", "Spine1", "Spine" };
    public const string LightSound = "res://Resource/Audio/Combat/HitLight.wav", HeavySound = "res://Resource/Audio/Combat/HitHeavy.wav";
    public const float SoundVolumeDb = -8f, SoundUnitSize = 7f, SoundMaxDistance = 32f;
    public const int SoundPolyphony = 4;
}
