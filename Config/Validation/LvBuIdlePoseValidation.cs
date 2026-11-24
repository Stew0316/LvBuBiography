using Godot;

namespace LvBuBiography;

public static class LvBuIdlePoseValidation
{
    public const string CaptureArg="--capture-idle", Output="res://Build/LvBu/IdlePose/";
    public const string Before="Before.png", After="After.png", Report="RuntimeAudit.json", Prefix="IDLE_POSE_VALIDATION ";
    public const string AngleCheck="持戟手向外转过配置角度", SideCheck="握点从胸前向身体外侧移动";
    public const string GripCheck="待机握点与戟保持一致", TransitionCheck="四击起手收招衔接新待机";
    public const string ImpactCheck="各招出手姿势保持原样", LocomotionCheck="行走跑步动作保持原样";
    public const int SettleFrames=3;
    public const float CameraSize=6f, AngleTolerance=0.1f, PositionTolerance=0.001f, RotationTolerance=0.003f, ImpactPhase=0.5f;
    public static readonly Vector3 Focus=new(0,1.3f,0);
}
