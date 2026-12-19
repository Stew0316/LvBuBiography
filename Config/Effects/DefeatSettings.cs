using Godot;

namespace LvBuBiography;

public enum DefeatStyle { None = 0, Frost = 1, Flame = 2, Water = 3 }

public static class DefeatSettings
{
    public static readonly float[] Times={0,0.20f,0.40f,0.62f,0.82f,1};
    public static readonly float[] Tilt={0,0.04f,0.17f,0.42f,0.74f,1};
    public static readonly float[] Buckle={0,0.70f,1,0.65f,0.22f,0};
    public static readonly float[] Sink={0,0.07f,0.29f,0.47f,0.71f,1};
    public const float RollBias=0.28f;
    // 魏延的披风较薄，靴跟比吕布的更厚。
    public const float WeiYanBodyDrop=0.125f, WeiYanHeelLift=0.035f;
    public const float Rest=0.15f, Duration=2.6f, ParticleLife=0.64f;
    public const float Start=MountedFallSettings.Flight+MountedFallSettings.ReboundTime+Rest;
    public const float End=Start+Duration+ParticleLife;
    public const string ShaderPath="res://Config/Effects/DefeatDissolve.gdshader";
    public const string Albedo="base_map", Tint="base_tint", Progress="progress", Center="center", Forward="axis";
    public const string Burning="burning", StyleParam="style", Clock="effect_time", FadeParam="fade_out";
    public const string IceParticles="FrostCrystals", Embers="Embers", Flames="Flames", WaterParticles="WaterDroplets", WaterPool="WaterPool";
    public const string FlameShader="res://Config/Effects/DefeatFlame.gdshader";
    public const string WaterPoolShader="res://Config/Effects/DefeatWaterPool.gdshader";
    public const int FlameCount=28;
    public const float FlameBase=0.08f, FlameLift=0.28f, FlameWidth=0.49f, FlameJitter=0.08f;
    public const float FireRange=2.35f, FireLift=0.73f, FireEnergy=2.4f, FirePulse=0.17f, PulseRate=22f;
    public const float LightIn=0.095f, LightOut=0.80f, SparkRise=2.5f, SparkLength=1.7f, SparkThickness=0.52f;
    public static readonly Color Firelight=new("ff300d"), Coal=new("ff2306"), Spark=new("ffad33");
    public const int Flakes=224;
    public const ulong Seed=2739;
    public const float FirstFlake=0.065f, LastFlake=0.91f, Height=0.36f, Width=0.61f;
    public const float Heel=0.82f, Crown=-1.54f, Spread=0.37f, Drift=0.41f, Rise=0.61f, SinkDepth=0.29f;
    public const float MinSize=0.008f, MaxSize=0.031f, SparkScale=2.1f, SparkWidth=0.24f;
    public const int SparkInterval=5;
    public static readonly Color Ice=new("89dfff"), Snow=new("efffff");
    // 赵云「澄澜归水」消融参数（色阶取自 effect/src/fx/water/_lib.js，水纹与水泡参考 ripples.js / splash.js / bubbles.js）。
    public const float WaterPoolWidth=2.5f, WaterPoolLength=3.1f, WaterPoolHeight=0.03f, WaterPoolCenterShift=-0.32f;
    public const float WaterLightRange=2.5f, WaterLightLift=0.55f, WaterLightEnergy=1.65f, WaterLightPulse=0.14f, WaterLightRate=11f;
    public const int BubbleInterval=3;
    public const float DropletArcLift=0.52f, DropletGravity=1.35f, DropletTailStretch=2.1f, DropletWidthScale=0.58f;
    public const float BubbleRiseScale=1.75f, BubbleSwayFreq=8.5f, BubbleSwayAmp=0.11f, BubbleSizeScale=1.45f, BubbleHighlightScale=0.38f;
    public static readonly Color WaterLight=new("45a9e3"), WaterDeep=new("2a7fc4"), WaterBright=new("86d3f5"), WaterFoam=new("ffffff");
}
