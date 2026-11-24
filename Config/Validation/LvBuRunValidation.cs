using Godot;

namespace LvBuBiography;

public static class LvBuRunValidation
{
    public const string CaptureArg="--capture-run", Output="res://Build/LvBu/Run/";
    public const string Report="RuntimeAudit.json", Shot="Run_", Extension=".png", Spine="Spine";
    public const string Classic="Classic", Farmer="Farmer", Prefix="RUN_VALIDATION ";
    public const string ClipCheck="独立循环Run动画", LoopCheck="循环首尾连续", FiniteCheck="骨骼轨道数值有效";
    public const string WalkCheck="普通移动使用Walk", RunCheck="Shift切换Run且速度正确", ReleaseCheck="松开Shift回到Walk";
    public const string StopCheck="停止移动返回Idle并恢复躯干", AttackCheck="跑步可切入攻击", RecoverCheck="攻击结束恢复站姿";
    public const string PauseCheck="暂停冻结跑步", WallCheck="跑步撞墙停止踏步", ResetCheck="复位清除跑步姿势";
    public const string IsolatedCheck="角色实例不修改共享动作资源";
    public const float Duration=0.8f, PortraitSize=5.2f, SideYaw=107.2f, SidePitch=18f, FootWeight=0.35f;
    public const int TransitionFrames=20, RunFrames=32, Screenshots=24;
    public static readonly Vector3 PreviewFocus=new(0,1.2f,0);
    public static readonly string[] Feet={"FootN","FootF"};
}
