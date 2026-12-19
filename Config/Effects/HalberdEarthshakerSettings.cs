using Godot;

namespace LvBuBiography;

// 吕布新 Q 技「震天戟 · 裂岳砸地」的判定、外圈震波、击退及裂地赤金特效参数（参考 effect/src/fx/impacts/ground-slam.js 与 fire/fire-ring.js）。
public static class HalberdEarthshakerSettings
{
    public const string NodeName = "LvBuEarthshakerFx";
    public const string ChargeSound = "res://Resource/Audio/Combat/CleaveCharge.wav";
    public const string ImpactSound = "res://Resource/Audio/Combat/GroundSlam.wav";
    public const float ImpactVolumeDb = -2.2f;

    // 砸地中心高破势与 360° 外圈震退参数。
    public const float ImpactForwardOffset = 1.35f;
    public const float ShockwaveRadius = 4.6f;
    public const float ShockwaveArcDegrees = 360f;
    public const float OuterDamageRatio = 0.50f;
    public const float OuterPostureDamage = 45f;
    public const float CoreKnockback = 1.35f;
    public const float OuterKnockback = 2.15f;
    public const float KnockDuration = 0.30f;
    public const float CoreStun = 0.36f;
    public const float OuterStun = 0.24f;
    public const float ImpactHitStop = 0.085f;
    public const float CameraKick = 0.32f;

    // 蓄力与砸地裂纹、双环震波、飞石余烬与闪光参数。
    public const float GroundHeight = 0.08f;
    public const float ImpactLife = 0.78f;
    public const float FlashLife = 0.22f;
    public const int RingSegments = 36;
    public const int CrackCount = 10;
    public const int RockCount = 14;
    public const int EmberCount = 18;
    public const float ChargeRingRadius = 1.65f;
    public const float ChargeRingWidth = 0.09f;
    public const float ChargeRayLength = 0.34f;
    public const float ChargeRayGrowth = 0.28f;
    public const float ChargeRayWidth = 0.032f;
    public const float ChargeRayOpacity = 0.85f;
    public const float ChargeCoreSize = 0.055f;
    public const int ChargeStreakCount = 6;
    public const float ChargeStreakRadius = 0.62f;
    public const float ChargeStreakWidth = 0.022f;
    public const float ChargeSpinCycles = 2f;
    public const float ChargePulseRate = 24f;
    public const float ShockStartRadius = 1.15f;
    public const float ShockWidth = 0.56f;
    public const float InnerRingScale = 0.68f;
    public const float InnerRingWidth = 0.30f;
    public const float CrackMidRatio = 0.54f;
    public const float CrackWidth = 0.18f;
    public const float CrackZigzag = 0.28f;
    public const float RockLift = 1.35f;
    public const float RockSize = 0.16f;
    public const float EmberLift = 2.1f;
    public const float EmberSize = 0.085f;
    public const float EmberSpread = 0.88f;
    public const float LightEnergy = 3.2f;
    public const float LightRange = 6.8f;
    public const float LightHeight = 1.1f;
    public const float SeedMultiplier = 1.618034f;
    public const float RadialFactorMin = 0.45f;
    public const float RadialFactorSpan = 0.55f;

    public static readonly Color CoreGold = new("fff2b8");
    public static readonly Color MoltenGold = new("ff9b2e");
    public static readonly Color CrimsonFire = new("e52421");
    public static readonly Color DeepCrack = new("6c1112");
    public static readonly Color StoneDust = new("4d3b32");
    public static readonly Color EmissionTint = Colors.White;
    public const float EmissionEnergy = 1.8f;
}
