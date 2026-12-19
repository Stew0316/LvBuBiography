using Godot;
namespace LvBuBiography;
public static class WarGodAuraSettings
{
    public static readonly Color EmissionTint = Colors.White;
    public const string ShaderPath="res://Config/Effects/WarGodFlame.gdshader", ClockParameter="effect_time";
    public const string BodyShaderPath="res://Config/Effects/WarGodBodyFlame.gdshader", IntensityParameter="intensity";
    public const string LightningShaderPath="res://Config/Effects/WarGodLightning.gdshader";
    public const string LeanParameter="movement_lean",CameraRightParameter="camera_right",CameraUpParameter="camera_up",CameraDepthParameter="camera_depth";
    public const string SizeParameter="aura_size",DepthParameter="aura_depth";
    public const int AuraLayers=2;
    public const float AuraWidth=3.4f,AuraHeight=3.2f,AuraBackDepth=0.02f,AuraFrontDepth=2f;
    public static readonly Vector3 AuraBoundsOrigin=new(-4,-4,-4),AuraBoundsSize=new(8,10,8);
    public const float FootRingRadius=0.85f,FootRingWidth=0.055f,FootRingOpacity=0.08f;
    public const int Embers=10, BurstSegments=48, DustCount=14, TrailLimit=18;
    public const float AnchorPhase=2.39996f;
    public const float FadeSpeed=5f, MovementLean=0.07f, MaxLean=0.7f, GroundHeight=0.08f;
    public const float EmberCycle=1.3f, EmberRadius=0.7f, EmberHeight=4.1f, EmberSize=0.009f, EmberAspect=3f, EmberDrift=0.16f;
    public const float LightEnergy=0.32f, LightRange=3.2f, LightHeight=1.2f, LightPulse=0.12f, LightRate=8f;
    public const float BurstLife=0.72f, BurstStartRadius=1.05f, BurstRadius=4.8f, BurstWidth=0.52f, DustSize=0.18f, DustLift=0.48f;
    public const float AwakenInnerRingScale=0.68f, AwakenInnerWidth=0.28f, AwakenFlameHeight=1.55f, AwakenFlameWidth=0.30f, AwakenFlamePhaseBoost=0.15f;
    public const float AwakenFlameHeightMin=0.62f, AwakenFlameHeightSpan=0.58f, AwakenFlameSway=0.24f, AwakenFlameMidRatio=0.45f;
    public const int AwakenFlameTongues=16;
    public const float FinishLife=0.82f, FinishWidth=1.45f, FinishHeight=1.15f, FinishForward=0.55f;
    public const int FinishCrackCount=5;
    public const float FinishFanDegrees=72f, FinishCrackWidth=0.22f, FinishCrackMidRatio=0.55f, FinishCrackZigzag=0.24f;
    public const float TrailLife=0.24f, TrailOpacity=0.82f, TrailReach=1.65f, TrailOuterWidth=0.14f, CoreWidth=0.055f;
    public const float FlamePhase=0.63f, EmberSeed=0.618034f, AwakenIntensity=0.4f;
    // Short diagonal arcs drift independently in both directions around the body.
    public const int LightningCount=10, LightningSegments=6, LightningBranchSegments=3, LightningBranches=2;
    public const float LightningOrbitSeconds=5f, LightningLength=0.40f;
    public const float LightningMinTiltDegrees=50f, LightningMaxTiltDegrees=65f;
    public const float LightningRadius=0.76f, LightningRadiusVariation=0.12f;
    public const float LightningMinHeight=0.45f, LightningMaxHeight=1.75f;
    public const float LightningWanderRate=0.45f, LightningAngleWander=0.65f, LightningHeightRate=0.8f;
    public const float LightningMinSpeed=0.75f, LightningMaxSpeed=1.15f;
    public const float LightningPathSeed=13.17f, LightningAngleSeed=29.7f, LightningRadiusSeed=43.1f;
    public const float LightningSpeedSeed=71.9f, LightningDirectionSeed=83.5f, LightningTiltSeed=97.3f, LightningSlopeSeed=113.6f;
    public const float LightningHeightSeed=17.3f, LightningVertexSeed=7.13f;
    public const float LightningMinJitter=0.035f, LightningMaxJitter=0.065f, LightningDepthJitter=0.018f, LightningAlongJitter=0.32f;
    public const float LightningIrregularBendChance=0.25f, LightningBendSeed=173.3f;
    public const float LightningNoiseSeed=127.1f, LightningTimeSeed=311.7f, LightningHashScale=43758.5453f;
    // Staggered discharges snap on, decay, and occasionally re-strike with a different shape.
    public const float LightningMinInterval=0.31f, LightningMaxInterval=0.43f, LightningAttackTime=0.008f;
    public const float LightningMinPeakTime=0.045f, LightningMaxPeakTime=0.075f, LightningFadeTime=0.13f, LightningDecayPower=2f;
    public const float LightningRestrikeDelay=0.11f, LightningRestrikeChance=0.45f, LightningRestrikeStrength=0.68f;
    public const float LightningIntervalSeed=139.1f, LightningPhaseSeed=149.7f, LightningLifeSeed=157.3f, LightningRestrikeSeed=163.9f;
    public const float LightningShapeVariants=2f, LightningVisibilityThreshold=0.015f;
    public const float LightningCoreWidth=0.0048f, LightningBodyWidth=0.012f, LightningGlowWidth=0.036f;
    public const float LightningCoreOpacity=0.96f, LightningBodyOpacity=0.88f, LightningGlowOpacity=0.20f;
    public const float LightningWidthPower=0.55f, LightningMinWidthVariation=0.75f, LightningWidthSeed=181.1f;
    public static readonly Color LightningGlowLayer=new(0,0,0), LightningBodyLayer=new(0.5f,0,0), LightningCoreLayer=new(1,0,0);
    public const float LightningFirstBranchChance=0.9f, LightningSecondBranchChance=0.35f, LightningBranchSeed=191.3f;
    public const float LightningMinBranchLength=0.10f, LightningMaxBranchLength=0.18f, LightningBranchWidth=0.55f, LightningBranchOpacity=0.72f;
    public const float LightningBranchForward=0.45f, LightningBranchSpread=0.9f, LightningBranchOutward=0.25f, LightningBranchJitter=0.022f;
    public const int LightningBranchRootMargin=2;
    public static readonly Color Shadow=new("0c080e"), Accent=new("d90927"), Core=new("ff182d"), DeepRed=new("71091b"), Dust=new("29171d");
    public static readonly Color GoldCore=new("ffdf85"), BlazeOrange=new("ff6a1c");
}
