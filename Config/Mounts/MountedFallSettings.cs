using Godot;

namespace LvBuBiography;

public static class MountedFallSettings
{
    // Baseline for scaling mounted knockback. Each profile defines its own unseat threshold.
    public const float ReferenceStability=50f;
    public const float Flight=0.66f, Down=0.52f, Rise=0.84f;
    public const float TouchdownHeight=0.34f, Arc=0.68f, RollDegrees=32f;
    public const float SideDistance=2.18f, EndDistance=2.72f, LongitudinalBias=0.68f;
    public const float PathRadius=0.45f, PathLift=0.35f;
    public const int PathSteps=9;
    public const float BackClearance=0.47f;
    public static readonly Vector3 LandingSize=new(1.86f,1.12f,3.32f);
    // Candidate offsets in horse space, sorted by the incoming hit at runtime.
    public static readonly Vector3[] LandingOffsets={
        new(SideDistance,0,0),new(-SideDistance,0,0),
        new(SideDistance,0,LongitudinalBias),new(-SideDistance,0,LongitudinalBias),
        new(SideDistance,0,-LongitudinalBias),new(-SideDistance,0,-LongitudinalBias),
        new(0,0,EndDistance),new(0,0,-EndDistance)
    };
    public const float FreeOfSaddle=0.46f, RollPeak=0.42f, ReadyBlend=0.70f;
    public const float ReboundTime=0.18f, ReboundHeight=0.072f;
    public const float BackPitch=-86f, TuckPitch=18f, NeckBend=16f, CapeFold=-32f;
    public const string NeckBone="Neck";
    public const string NearPlume="PlumeN0", FarPlume="PlumeF0";
    public const float PlumeLift=33f, NearSweep=57f, FarSweep=48f;
    // Relative to the landing spot, facing the direction of recovery.
    public static readonly float[] RiseKeys={0,0.22f,0.46f,0.66f,0.88f,1};
    public static readonly float[] Pitch={BackPitch,-63,-18,24,9,0};
    public static readonly float[] Cape={CapeFold,-47,-53,-21,0,0};
    public static readonly float[] ArmSpread={0,-12,-24,-14,0,0};
    public static readonly float[] HandRoll={0,13,32,17,0,0};
    public static readonly float[] Spine={0,16,24,15,6,0};
    public static readonly float[] HipHeight={TouchdownHeight,0.32f,0.34f,0.48f,0.68f,0.72f};
    public static readonly float[] HipTravel={0,-0.06f,-0.13f,0.01f,0.04f,0};
    public static readonly float[] FootTuck={0,0.30f,0.82f,1,1,1};
    public static readonly Vector3[] Heels={new(-0.43f,0.133f,0.62f),new(0.36f,0.14f,0.45f)};
    public static readonly Vector3[] AirFeet={new(-0.47f,0.08f,0.56f),new(0.42f,-0.26f,0.51f)};
    public const float HeelPitch=-58f, AirFootPitch=-35f;
    public static readonly Vector3 AirPalm=new(0.85f,0.59f,0.24f);
    public static readonly Vector3 SupportPalm=new(0.69f,0.145f,-0.36f);
    public const float ArmPlant=0.52f, ArmRelease=0.80f;
    public const string Falling="落马", Grounded="倒地", Rising="起身";
    public const string Help="重击落马，起身后恢复操作";
}
