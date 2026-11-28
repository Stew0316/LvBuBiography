using Godot;
namespace LvBuBiography;
public static class BladeWaveSettings
{
    public static readonly Color EmissionTint = Colors.White;
    public static readonly Color Edge=new("e8fff0"), Core=new("a4ffd1"), Body=new("21c898"), Halo=new("147b69");
    public const float Speed=9f, Range=6f, Radius=1.3f, ArcDepth=0.55f;
    public const float SpawnForward=0f, Height=1.15f, Width=2.15f, HitHeight=1.8f, Depth=0.24f;
    public const float FadeLife=0.22f, GrowTime=0.08f, TrailLife=0.13f;
    public const float BodyWidth=0.40f, CoreWidth=0.055f, GlowWidth=0.64f;
    public const float GlowOpacity=0.26f, EchoOpacity=0.32f, EchoOffset=0.34f, EchoScale=0.90f;
    public const float Tilt=0f, TaperPower=0.65f, TrailOpacity=0.65f, Emission=1.5f;
    public const int Segments=32, TrailMax=18, SparkCount=9;
    public const float SparkSpeed=2.3f, SparkLength=0.12f, SparkWidth=0.015f;
    public const float HitEpsilon=0.001f;
    public const float Half=0.5f, Unit=1f;
    public const string NodeName="WeiYanBladeWave";
}



