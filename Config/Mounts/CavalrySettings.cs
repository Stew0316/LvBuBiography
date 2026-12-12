using Godot;

namespace LvBuBiography;

public static class CavalrySettings
{
    public const Key DuelKey=Key.F4;
    public const string StartDuel="骑兵对练  F4", LeaveDuel="返回步战  F4";
    public const string EnemyNode="WeiYanHorse", HorseScene="res://Config/Mounts/ChestnutHorse.tscn";
    public const string DuelHelp="F3 开关魏延 AI · R 重开骑战 · F4 返回步战";
    public const string DuelOpponent="对手  {0}  ·  {1}   冲撞 {2:0}   稳定 {3:0}";
    public const float CameraYaw=-20f;
    public const string MissingMount="骑兵对练缺少坐骑或骑手配置";
    public static readonly Vector3 PlayerStart=new(4.45f,0.03f,0.72f), EnemyStart=new(-4.45f,0.03f,-0.72f);
    public const float PlayerHeading=-Mathf.Pi*0.5f, EnemyHeading=Mathf.Pi*0.5f;
    public const float Opening=0.85f, ChargeRange=4.2f, HitDistance=2.05f, WindupLead=0.95f;
    public const float StrikeAngle=0.92f, Recover=0.85f, HeavyRecover=1.35f;
    public const float TurnClearance=0.94f, TurnRange=0.46f, StopGap=0.1f, PursuitLimit=22f;
    public const int HeavyInterval=3;
    public static readonly Color EnemyHorseTint=new("88949d");

    // Wei Yan's authored pose has the blade on L and the reins on R.
    public const string Cape="Cape", Plume="Plume";
    public static readonly string[][] Legs={new[]{"ThighR","ShinR","FootR"},new[]{"ThighL","ShinL","FootL"}};
    public static readonly string[] ReinArm={"UpperArmR","ForearmR","HandR"}, AttackArm={"UpperArmL","ForearmL","HandL"};
    public static readonly Vector3[] Soles={new(0,0.064f,0.13f),new(0,0.064f,0.13f)};
    public static readonly Vector3 ReinPalm=new(0,0.075f,0), ReinPoint=new(-0.57f,2.4f,-0.26f);
    public static readonly Vector3 Elbow=new(-0.7f,-0.3f,-0.2f);
    public static readonly Vector3 AirPalm=new(-0.78f,0.56f,0.15f), SupportPalm=new(-0.66f,0.16f,-0.32f);
    public const float FallPlumeLift=25f;
    public static readonly float[] FallCape={-13,-31,-48,-21,0,0};

    public static readonly MountedStrikeMotion Cut=new("mounted_wolf_cut","马上横斩",0.78f,22f,ImpactWeight.Light,
        new[]{0f,0.26f,0.42f,0.55f,0.72f,1f},new[]{
            default(MountedStrikePose),
            new(new(0.7f,0.84f,0.32f),new(0.8f,0.52f,0.45f),28,-4,5,0.1f),
            new(new(0.55f,0.52f,0.69f),new(0.67f,-0.28f,0.72f),12,7,4,0.2f),
            new(new(0.16f,0.46f,0.88f),new(0.10f,-0.36f,1),-14,10,4,0.35f),
            new(new(-0.23f,0.43f,0.67f),new(-0.82f,-0.32f,0.54f),-40,10,-6,0.6f),
            new(new(-0.13f,0.57f,0.45f),new(-0.88f,0.05f,0.44f),-33,6,-5,0.5f)},
        new[]{new MountedHitWindow(0.37f,0.55f,0.76f)});
    public static readonly MountedStrikeMotion Heavy=new("mounted_wolf_heavy","马上重劈",1.15f,52f,ImpactWeight.Heavy,
        new[]{0f,0.27f,0.46f,0.62f,0.75f,1f},new[]{
            default(MountedStrikePose),
            new(new(0.54f,1.2f,0.21f),new(0.5f,0.88f,-0.25f),22,-9,4,0.1f),
            new(new(0.48f,1.27f,0.34f),new(0.45f,0.76f,0.46f),14,-5,5,0.1f),
            new(new(0.27f,0.59f,0.86f),new(0.18f,-0.18f,1),-10,12,6,0.3f),
            new(new(0.08f,0.33f,0.87f),new(-0.16f,-0.5f,0.98f),-22,17,0,0.4f),
            new(new(-0.08f,0.37f,0.68f),new(-0.55f,-0.47f,0.7f),-30,10,0,0.35f)},
        new[]{new MountedHitWindow(0.56f,0.68f,0.79f)});
    public static readonly MountedStrikeMotion[] Basics={Cut};
}
