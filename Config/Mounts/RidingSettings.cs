using Godot;

namespace LvBuBiography;

// Basic riding: distances are world metres unless explicitly in model space.
public static class RidingSettings
{
    public const Key InteractKey = Key.G, WalkKey = Key.Ctrl;
    public const string MountLabel = "上马  G", DismountLabel = "下马  G";
    public const string Approach = "靠近马匹，按 G 上马", MountedHint = "骑乘练习中 · G 下马后恢复步战", MountedAi = "骑乘练习 · 对练暂停";
    public const string Blocked = "旁边没有安全落脚点，请移动马匹后再下马";
    public const string GroundHelp = "  ·  G 上下马";
    public const string RidingHelp = "WASD / 方向键 骑行 · Shift 疾驰 · Ctrl 慢步 · G 下马 · P 暂停 · R 复位";
    public const string RidingStatus = "骑乘 · ", IdleLabel = "站立", WalkLabel = "慢步", TrotLabel = "小跑", GallopLabel = "疾驰";
    public const string BodyBone = "Body", IdleClip = "Idle", IdleLibrary = "Standing", BoneSeparator = ":";
    public const string MissingRig = "Horse mount requires a skeleton, Body bone and Walk/Trot/Gallop clips.";
    public const string Pelvis = "Pelvis", Spine = "Spine", Cape = "Cape0";
    public static readonly string[][] Legs = { new[]{"ThighN","ShinN","FootN"}, new[]{"ThighF","ShinF","FootF"} };
    public static readonly string[] LeftArm = { "UpperArmF", "ForearmF", "HandF" };
    public static readonly Vector3 SourceForward = Vector3.Left;
    public static readonly Vector3 SeatModelPosition = new(0.0f, 2.02f, 0.0f);
    public const float SeatPelvisClearance = 0.09f;
    public const float MountDistance = 2.45f, MountHeightTolerance = 0.65f;
    public const float WalkSpeed = 1.15f, TrotSpeed = 3.1f, GallopSpeed = 6.5f;
    public const float Acceleration = 6f, Braking = 9f, TurnSpeed = 2.8f;
    public const float MovingThreshold = 0.08f, TrotThreshold = 1.8f, GallopThreshold = 4.0f;
    // Full-cycle travel = planted hoof sweep / stance fraction, at model scale 0.85.
    public const float WalkStride = 0.68f, TrotStride = 1.82143f, GallopStride = 3.808f;
    public const float MinAnimationRate = 0.2f, MaxAnimationRate = 4.5f;
    public const float Gravity = 12f, FloorVelocity = -0.1f, FloorSnap = 0.3f;
    public const float AnimationBlend = 0.18f, Epsilon = 0.00001f;
    public const float IdleDuration = 4f, IdleNeckDegrees = 0.8f, IdleHeadDegrees = 1.2f, IdleTailDegrees = 2.5f;
    public const int IdleSamples = 24;
    public static readonly string[] IdleBones = { "Neck", "Head", "Tail0", "Tail1", "Tail2" };
    public const float IdlePhaseLag = 0.18f;
    public static readonly Vector3 CameraFocus = new(0, 2.0f, 0);
    public static readonly Vector3 LabelPosition = new(0, 3.9f, 0);
    public const float DismountSide = 1.55f, DismountEnd = 2.55f, DismountRayHeight = 2f, DismountRayDepth = 3f;
    public const float DismountClearance = 0.06f, DismountMaxDrop = 0.65f, GroundNormalMin = 0.85f, QueryMargin = 0.02f;
    public const string HitPositionKey = "position", HitNormalKey = "normal";
    public static readonly Vector3[] ExitOffsets = { new(DismountSide,0,0),new(-DismountSide,0,0),new(DismountSide,0,-0.7f),new(-DismountSide,0,-0.7f),new(0,0,-DismountEnd),new(0,0,DismountEnd) };
    // Rider targets are in the source character's side/up/forward frame, relative to pelvis.
    public static readonly Vector3 FootTarget = new(0.40f,-0.31f,0.075f);
    public static readonly Vector3 KneePole = new(0.65f,-0.2f,1f);
    public static readonly Vector3 LeftWristTarget = new(0.12f,0.36f,0.38f);
    public static readonly Vector3 LeftElbowPole = new(0.7f,-0.3f,-0.2f);
    public const float WalkLeanDegrees = 3f, GallopLeanDegrees = 12f, RiderSwayDegrees = 2f;
    public const float CapeLiftDegrees = 26f, CapeRunLiftDegrees = 13f, RiderBreathDegrees = 0.6f;
    public const float RiderBreathFrequency = 1.8f;
}
