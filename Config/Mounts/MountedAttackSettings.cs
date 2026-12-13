using Godot;

namespace LvBuBiography;

// Grip is in world metres, relative to the pelvis in the rider's right/up/forward frame.
public readonly record struct MountedStrikePose(Vector3 Grip,Vector3 Blade,float Turn,float Lean,float Bank,float FreeHand);
public readonly record struct MountedHitWindow(float Start,float Impact,float End);
public sealed record MountedStrikeMotion(string Id,string Label,float Seconds,float Damage,ImpactWeight Weight,
    float[] Keys,MountedStrikePose[] Poses,MountedHitWindow[] Hits);

public static class MountedAttackSettings
{
    public const string ButtonLabel="马上普攻  J", StrongLabel="马上强攻  C", BusyHint="正在挥戟，收招后可下马";
    public const string ReadyHint="J / 左键 就近选侧三连斩 · C / 右键 左右双扫 · G 下马";
    public const Key StrongKey=Key.C;
    public const float PoseStep=1f/120f, BladeRadius=0.22f, SweepSpacing=0.15f;
    public const float ArmBlendIn=0.16f, RecoverySeconds=0.26f, RecoveryLiftPhase=0.48f, RecoveryBlendOut=0.72f;
    public static readonly Vector3 ElbowPole=new(0.8f,-0.25f,-0.25f), FreePalm=new(-0.42f,0.76f,0.12f);
    public static readonly float[] RecoveryKeys={0,RecoveryLiftPhase,1};
    public static readonly MountedStrikePose RecoveryLift=new(new(0.38f,0.94f,0.12f),new(0.25f,0.96f,0.10f),8,0,2,0.15f);
    // Shared endpoints keep the blade down on the right between attacks instead of returning to guard.
    private static readonly MountedStrikePose Rear=new(new(0.62f,0.43f,-0.22f),new(0.75f,-0.20f,-0.63f),32,6,8,0.35f);
    private static readonly MountedStrikePose Front=new(new(0.62f,0.60f,0.32f),new(0.73f,0.06f,0.68f),-25,2,5,0.35f);
    private static readonly MountedStrikePose Finish=new(new(0.60f,0.35f,-0.24f),new(0.68f,-0.28f,-0.68f),38,11,11,0.45f);
    public static readonly MountedStrikeMotion[] Basics={
        new("mounted_right_sweep","马上第一式 · 右扫",0.46f,20f,ImpactWeight.Light,
            new[]{0f,0.22f,0.40f,0.64f,0.86f,1},new[]{
                default(MountedStrikePose),
                new(new(0.57f,0.88f,0.04f),new(0.40f,0.72f,0.57f),-24,-4,2,0.10f),
                new(new(0.67f,0.61f,0.30f),new(0.70f,-0.06f,0.71f),-16,2,5,0.20f),
                new(new(0.73f,0.44f,0.05f),new(0.96f,-0.28f,-0.05f),16,8,9,0.35f),Rear,Rear},
            new[]{new MountedHitWindow(0.35f,0.58f,0.86f)}),
        new("mounted_right_return","马上第二式 · 回切",0.36f,20f,ImpactWeight.Light,
            new[]{0f,0.18f,0.43f,0.72f,1},new[]{Rear,
                new(new(0.65f,0.42f,-0.12f),new(0.83f,-0.22f,-0.50f),27,8,10,0.35f),
                new(new(0.74f,0.46f,0.10f),new(0.97f,-0.24f,0.08f),2,6,9,0.40f),
                new(new(0.66f,0.56f,0.30f),new(0.78f,-0.06f,0.62f),-22,3,6,0.35f),Front},
            new[]{new MountedHitWindow(0.12f,0.46f,0.82f)}),
        new("mounted_right_finish","马上第三式 · 重扫",0.60f,32f,ImpactWeight.Heavy,
            new[]{0f,0.25f,0.40f,0.61f,0.83f,1},new[]{Front,
                new(new(0.52f,1.00f,0.10f),new(0.36f,0.80f,0.48f),-32,-7,2,0.45f),
                new(new(0.65f,0.76f,0.33f),new(0.66f,0.02f,0.75f),-24,0,5,0.50f),
                new(new(0.77f,0.38f,0.13f),new(0.96f,-0.31f,0.02f),18,13,13,0.60f),Finish,Finish},
            new[]{new MountedHitWindow(0.40f,0.61f,0.86f)})
    };
    // 左侧保持右手持戟，向左转腰，左手松缰避让。沿用三段普攻的伤害和有效帧。
    public const float AimReach=5.5f, AimHeight=3.2f, CenterTolerance=0.04f;
    private static readonly MountedStrikePose LeftRear=new(new(-0.21f,0.47f,0.10f),new(-0.76f,-0.22f,-0.64f),-43,7,-9,0.94f);
    private static readonly MountedStrikePose LeftFront=new(new(-0.18f,0.63f,0.45f),new(-0.74f,0.02f,0.67f),-8,3,-6,0.87f);
    private static readonly MountedStrikePose CrossLift=new(new(0.08f,1.09f,0.24f),new(-0.06f,0.99f,0.10f),-8,-4,0,0.90f);
    public static readonly MountedStrikeMotion[] LeftBasics={
        Basics[0] with {Id="mounted_left_sweep",Label="马上第一式 · 左扫",Poses=new[]{
            default(MountedStrikePose),CrossLift,
            new(new(-0.17f,0.65f,0.46f),new(-0.74f,-0.06f,0.68f),-8,3,-6,0.92f),
            new(new(-0.27f,0.50f,0.31f),new(-0.96f,-0.29f,-0.07f),-33,10,-11,1),LeftRear,LeftRear}},
        Basics[1] with {Id="mounted_left_return",Poses=new[]{LeftRear,
            new(new(-0.22f,0.45f,0.14f),new(-0.84f,-0.23f,-0.48f),-40,8,-9,1),
            new(new(-0.27f,0.48f,0.32f),new(-0.97f,-0.26f,0.09f),-28,7,-9,1),
            new(new(-0.20f,0.58f,0.43f),new(-0.78f,-0.07f,0.62f),-12,4,-7,0.90f),LeftFront}},
        Basics[2] with {Id="mounted_left_finish",Poses=new[]{LeftFront,
            new(new(-0.04f,1.02f,0.28f),new(-0.36f,0.82f,0.47f),-4,-6,-2,1),
            new(new(-0.19f,0.74f,0.47f),new(-0.68f,0.03f,0.74f),-12,0,-6,1),
            new(new(-0.31f,0.43f,0.29f),new(-0.97f,-0.34f,0.02f),-34,13,-13,1),
            new(new(-0.24f,0.38f,0.08f),new(-0.70f,-0.31f,-0.65f),-46,12,-11,1),LeftRear}}
    };
    // 第二段换边时先从上方过渡，进入目标侧后才开始检测接触。
    private static MountedStrikeMotion CrossingReturn(MountedStrikeMotion cut)=>cut with {
        Keys=new[]{0f,0.23f,0.41f,0.64f,0.86f,1},
        Poses=new[]{cut.Poses[0],CrossLift,cut.Poses[1],cut.Poses[2],cut.Poses[3],cut.Poses[4]},
        Hits=new[]{new MountedHitWindow(0.39f,0.64f,0.91f)}
    };
    public static readonly MountedStrikeMotion CrossToLeft=CrossingReturn(LeftBasics[1]);
    public static readonly MountedStrikeMotion CrossToRight=CrossingReturn(Basics[1]);
    public static readonly MountedStrikeMotion Strong=new("mounted_double_sweep","马上强攻 · 左右双扫",1.12f,34f,ImpactWeight.Heavy,
        new[]{0f,0.16f,0.27f,0.37f,0.46f,0.56f,0.66f,0.76f,0.87f,1},new[]{
            default(MountedStrikePose),
            new(new(0.52f,0.95f,-0.08f),new(0.36f,0.93f,-0.10f),-28,-5,2,0.30f),
            new(new(0.66f,0.72f,0.28f),new(0.65f,0.02f,0.76f),-20,0,5,0.45f),
            new(new(0.73f,0.40f,0.12f),new(0.95f,-0.30f,0.10f),22,10,10,0.55f),Rear,
            new(new(0.12f,1.07f,0.25f),new(-0.10f,0.99f,0.10f),16,-4,-2,0.85f),
            new(new(-0.12f,0.75f,0.48f),new(-0.65f,0.02f,0.76f),8,2,-6,1),
            new(new(-0.23f,0.51f,0.34f),new(-0.96f,-0.29f,0.08f),-30,10,-10,1),
            new(new(-0.16f,0.55f,0.14f),new(-0.73f,-0.21f,-0.65f),-38,6,-7,0.85f),
            new(new(0.08f,0.99f,0.22f),new(-0.23f,0.97f,0.08f),-12,-2,-2,0.4f)},
        new[]{new MountedHitWindow(0.26f,0.36f,0.46f),new MountedHitWindow(0.65f,0.76f,0.88f)});
    // 将骑乘动作的标识、伤害和命中类型交给通用战斗系统。
    public static CharacterSkillDefinition CreateSkill(MountedStrikeMotion motion,bool strong)=>new() {
        Id=motion.Id,DisplayName=motion.Label,HitKind=strong?AttackKind.Skill:AttackKind.BasicAttack,
        Damage=motion.Damage,ImpactWeight=motion.Weight,ShowImpactRing=false
    };
}
