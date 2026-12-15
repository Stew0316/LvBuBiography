using Godot;

namespace LvBuBiography;

public static class CharacterHandedPose
{
    public static readonly string[] AuthoredArm = { "UpperArmF", "ForearmF", "HandF" }, RightArm = { "UpperArmN", "ForearmN", "HandN" };
    public static readonly string[] LimbPairs = { "Thigh", "Shin", "Foot" };
    public const string NearSuffix = "N", FarSuffix = "F", Heavy = "AttackHeavy", ChargeHold = "AttackChargeHold", GuardHold = "GuardHold";
    public static readonly string[] HoldTwoHandedClips = { "AttackChargeHold", "GuardHold" };
    public static readonly string[] TwoHandedClips = { "AttackHeavy", "AttackHeavyStrike", "AttackChargedHeavy", "AttackDeriveSweep", "AttackDeriveSlam" };
    public const int SamplesPerSecond = 60;
    public const float Epsilon = 0.00001f, Reach = 0.9995f, GripSpacing = 0.28f;
    public const float SupportReady = 0.16f, SupportRelease = 0.76f, SupportFree = 0.88f;
    public const float SpinPelvisThresholdDegrees = 22f;
    public const float FreeHandRollDegrees = 55f, FreeForearmTwistShare = 0.65f;
    public static readonly Vector3 SourceGrip = new(0.47f, -0.28f, 0.10f), RightPalm = new(-0.26f, -0.48f, 0.415f);
    public static readonly Vector3 SourceShaft = new Vector3(0.278f, 0.959f, 0.055f).Normalized();
    public static readonly Vector3 RightPalmShaft = new Vector3(0.527f, 0, -0.85f).Normalized();
    public static readonly Vector3 RightElbow = new(-0.75f, -0.30f, -0.18f), LeftElbow = new(0.75f, -0.25f, -0.12f);
}
