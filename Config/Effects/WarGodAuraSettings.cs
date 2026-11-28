using Godot;
namespace LvBuBiography;
public static class WarGodAuraSettings
{
    public static readonly Color EmissionTint = Colors.White;
    public const string ShaderPath="res://Config/Effects/WarGodFlame.gdshader", ClockParameter="effect_time";
    public const string BodyShaderPath="res://Config/Effects/WarGodBodyFlame.gdshader", IntensityParameter="intensity";
    public const string LeanParameter="movement_lean",CameraRightParameter="camera_right",CameraUpParameter="camera_up",CameraDepthParameter="camera_depth";
    public const string SizeParameter="aura_size",DepthParameter="aura_depth";
    public const int AuraLayers=2;
    public const float AuraWidth=3.4f,AuraHeight=3.2f,AuraBackDepth=0.02f,AuraFrontDepth=2f;
    public static readonly Vector3 AuraBoundsOrigin=new(-4,-4,-4),AuraBoundsSize=new(8,10,8);
    public const float FootRingRadius=0.85f,FootRingWidth=0.055f,FootRingOpacity=0.08f;
    public const int Embers=20, BurstSegments=48, DustCount=14, TrailLimit=18;
    public const float AnchorPhase=2.39996f;
    public const float FadeSpeed=5f, MovementLean=0.07f, MaxLean=0.7f, GroundHeight=0.08f;
    public const float EmberCycle=1.3f, EmberRadius=0.7f, EmberHeight=4.1f, EmberSize=0.009f, EmberAspect=3f, EmberDrift=0.16f;
    public const float LightEnergy=0.65f, LightRange=3.2f, LightHeight=1.2f, LightPulse=0.12f, LightRate=8f;
    public const float BurstLife=0.55f, BurstRadius=2.7f, BurstWidth=0.08f, DustSize=0.15f, DustLift=0.35f;
    public const float FinishLife=0.6f, FinishWidth=1.1f, FinishHeight=0.5f, FinishForward=0.6f;
    public const float TrailLife=0.18f, TrailOpacity=0.65f, TrailReach=1.3f, CoreWidth=0.03f;
    public const float FlamePhase=0.63f, EmberSeed=0.618034f, AwakenIntensity=0.4f;
    public static readonly Color Gold=new("ffe51c"), Core=new("fff68c"), Red=new("f35a17"), Dust=new("b69767");
}
