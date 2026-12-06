using Godot;
namespace LvBuBiography;

public static class MountTransitionSettings
{
    public const float MountDuration=1.05f, DismountDuration=0.95f;
    public const string MountingLabel="上马中", DismountingLabel="下马中", BrakingLabel="正在停马", ReturningLabel="落点受阻，返回马鞍", ReturningToGroundLabel="上马受阻，返回地面";
    public const string BusyHint="正在上下马，请稍候", ApproachHint="靠近马身侧面，按 G 上马";
    // A compact action-game vault: anticipation, one uninterrupted airborne arc, seat compression.
    public const float AlignEnd=0.10f, Takeoff=0.22f, SeatArrival=0.76f, SeatCompression=0.85f;
    public const float CrouchSide=0.26f, CrouchDrop=0.10f, SeatArrivalLift=0.045f, SeatSquash=0.025f;
    public static readonly Vector3 FlightControlA=new(0.98f,2.32f,-0.06f), FlightControlB=new(0.15f,2.20f,-0.08f);
    public const float SupportLiftStart=Takeoff, SupportPlant=0.79f, FreeLiftStart=Takeoff, FreePlant=0.90f;
    public static readonly float[] SupportKeys={Takeoff,0.46f,SupportPlant};
    public static readonly Vector3 SupportTuck=new(0.70f,1.56f,0.02f);
    public static readonly float[] FreeKeys={Takeoff,0.40f,0.56f,0.70f,FreePlant};
    public static readonly Vector3 FreeTuck=new(1.00f,1.47f,-0.35f), FreeOver=new(0.06f,2.24f,-0.46f), FreeAcross=new(-0.56f,1.90f,-0.28f);
    public static readonly float[] GestureKeys={0,AlignEnd,Takeoff,0.43f,0.65f,SeatArrival,1};
    public static readonly float[] YawDegrees={0,24,62,44,18,0,0};
    public static readonly float[] BodyLeanDegrees={0,6,19,22,12,0,0};
    public static readonly float[] SpineLeanDegrees={0,5,16,18,8,0,0};
    public static readonly float[] ForwardLeanDegrees={0,6,12,16,14,8,RidingSettings.WalkLeanDegrees};
    public const float HandReachStart=0.20f, HandReach=0.43f, HandRelease=0.67f;
    public const string WeaponShoulder="UpperArmN", WeaponHand="HandN";
    public const float WeaponArmSpreadDegrees=18f;
    public const float SwingFootDegrees=-28f, CapeExtraDegrees=6f;
    // Dismount has its own flip, gravity-like drop, and bent-knee landing.
    public const float ExitTurn=0.43f, ExitFootRelease=0.07f, ExitHandRelease=0.46f, ExitTouchdown=0.78f;
    public const float ExitCrouch=0.11f;
    public static readonly Vector3 ExitControlA=new(0.10f,2.06f,0), ExitControlB=new(0.62f,2.08f,-0.10f), ExitEdge=new(0.86f,1.91f,-0.04f);
    public static readonly float[] ExitGestureKeys={0,0.18f,ExitTurn,0.62f,ExitTouchdown,1};
    public static readonly float[] ExitYawDegrees={0,20,36,22,8,0};
    public static readonly float[] ExitBodyLeanDegrees={0,12,19,7,0,0};
    public static readonly float[] ExitSpineLeanDegrees={0,12,14,8,0,0};
    public static readonly float[] ExitForwardDegrees={RidingSettings.WalkLeanDegrees,13,18,12,18,0};
    public static readonly float[] ExitFreeKeys={0,0.14f,0.26f,ExitTurn,ExitTouchdown};
    public static readonly Vector3 ExitFreeLift=new(-0.56f,2.14f,-0.30f), ExitFreeOver=new(-0.03f,2.24f,-0.46f), ExitFreeNear=new(1.12f,1.48f,-0.25f);
    public const float MaxBoardingTravel=2.5f, BoardPathStep=0.20f, QueryRadius=0.42f, QueryHeight=1.6f, QueryCenterHeight=0.95f;
    public const float RetryClearance=0.04f, StopSpeed=0.04f;
    public const int PathSamples=18;
    // Measured boot contact points in their respective foot-bone local spaces (N, F).
    public static readonly Vector3[] SoleLocal={new(-0.05769f,0.050238f,-0.054379f),new(-0.05619f,0.07171f,-0.037738f)};
    // Horse model-space contacts: raised tread, plus the saddle's hand hold.
    public static readonly Vector3[] StirrupModel={new(-0.18f,1.50f,-0.72f),new(-0.18f,1.50f,0.72f)};
    public static readonly Vector3 SaddleGripModel=new(-0.42f,2.25f,0.42f), RidingPalmModel=new(-0.62f,2.35f,0.22f);
    public static readonly string[] RidingSeamMeshes={"Classic_Armor","Classic_Cape"};
    public const string CapeBonePrefix="Cape", ThighBonePrefix="Thigh", ShinBonePrefix="Shin", FootBonePrefix="Foot";
    public const float SeamOwnershipWeight=0.2f;
    public const float ContactTolerance=0.025f;
}
