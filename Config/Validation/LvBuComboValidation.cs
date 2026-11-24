using Godot;

namespace LvBuBiography;

public static class LvBuComboValidation
{
    public const string CaptureArg="--capture-combo", Output="res://Build/LvBu/Combo/";
    public const string Report="RuntimeAudit.json", Prefix="COMBO_VALIDATION ", Extension=".png";
    public const string FramePrefix="Frame_", FrameFormat="D3", ShotSeparator="_";
    public const int Cycles=2, MaxFrames=600, RenderFps=30, SettleFrames=10;
    public const int PoseSettleFrames=2, VideoSettleFrames=1;
    public const float Step=1f/120f, NormalRate=1f, SlowRate=0.35f, Epsilon=0.003f;
    public const float CameraYaw=-28f, CameraPitch=18f, CameraSize=5.8f, CameraDistance=12f;
    public static readonly Vector3 Focus=new(0,1.65f,0);
    public static readonly float[] Phases={0.28f,0.44f,0.55f,0.68f};
    public static readonly float[] HeavyPhases={0.16f,0.42f,0.55f,0.66f};
    public const string Heavy="AttackHeavy", Weapon="Weapon", Hand="HandF", SupportHand="HandN";
    public const string Thrust="AttackThrust", Diagonal="AttackDiagonal", Horizontal="AttackHorizontal";
    public const string SequenceCheck="按斜劈横砍直刺重劈循环两轮", BufferCheck="只缓存一招且不跳段";
    public const string ImpactCheck="每击只触发一次出手事件", ResetCheck="复位清除缓存并回到第一招";
    public const string PauseCheck="零时间暂停保持动作与缓存", SlowCheck="慢放不改变连击顺序";
    public const string SpecialCheck="雷霆斩不混入普攻循环", IsolationCheck="不同角色连击进度独立";
    public const string ReturnCheck="停止输入后收招回到待机", GripCheck="持戟手全程保持固定握点";
    public const string TwoHandCheck="重击蓄力和下劈期间副手贴住戟杆", SingleHandCheck="前三击副手不握杆";
    public const string TracksCheck="四段完整且有限的非循环骨骼动画", BoundaryCheck="每段首尾衔接待机";
    public const string OldAttackCheck="普攻不再引用旧Attack动画", HeavyTimeCheck="重击蓄力时长高于前三击";
    public const string HandCheck="右掌为武器的直接持握骨骼", RingCheck="普攻仅第四下显示地面光圈";
    public const string SkinReport="SkinStretchAudit.json";
    public const float SkinStretchMinimum=4f, SkinEdgeMinimum=0.08f, SkinEdgeEpsilon=0.00001f;
    public const int SkinReportLimit=20;
    public static readonly Vector3 GripRest=new(0.47f,-0.28f,0.10f);
    public static readonly Vector3 PalmRest=new(-0.26f,-0.48f,0.415f);
    public static readonly Vector3 ShaftRest=new Vector3(0.278f,0.959f,0.055f).Normalized();
    public const float GripSpacing=0.28f, GripTolerance=0.012f, FreeHandGap=0.10f;
    public const float ShaftBottom=-0.66f, ShaftTop=1.33f;
}
