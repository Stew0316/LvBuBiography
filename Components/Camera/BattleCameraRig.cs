using Godot;
using C = LvBuBiography.LvBuCourtyard;

namespace LvBuBiography;

// 通用正交俯视角战斗镜头组件：支持偏航/俯仰/缩放、重击纵震、破防/拼刀/大招横震与相机相对移动投影，适用于演武场及任意城池关卡。
[GlobalClass]
public partial class BattleCameraRig : Camera3D
{
    [Export] public float YawDegrees { get; set; } = C.CameraYaw;
    [Export] public float PitchDegrees { get; set; } = C.CameraPitch;
    [Export] public float Zoom { get; set; } = C.CameraSize;
    [Export] public float Distance { get; set; } = C.CameraDistance;

    public float HitShakeRemaining { get; set; }
    public float CombatKickRemaining { get; set; }
    public float CombatKickStrength { get; set; }

    // 初始化正交镜头默认裁切面并激活为当前主摄像机。
    public override void _Ready()
    {
        Projection = ProjectionType.Orthogonal;
        Near = C.CameraNear;
        Far = C.CameraFar;
        Current = true;
    }

    // 触发短暂横向冲击震屏（用于破防、完美格挡、拼刀、大招、增援等关键反馈），保留更强震幅。
    public void TriggerCombatKick(float strength)
    {
        CombatKickStrength = CombatKickRemaining > 0f ? Mathf.Max(CombatKickStrength, strength) : strength;
        CombatKickRemaining = WarGodSettings.ShakeLife;
    }

    // 触发重击命中时的短促纵向震屏。
    public void TriggerHitShake() => HitShakeRemaining = HitFeedbackSettings.CameraLife;

    // 立即清零所有正在进行的震屏时钟。
    public void ResetShake()
    {
        CombatKickRemaining = 0f;
        CombatKickStrength = 0f;
        HitShakeRemaining = 0f;
    }

    // 按战斗时钟衰减纵横向震屏计时。
    public void AdvanceShake(float elapsed)
    {
        if (elapsed <= 0f) return;
        if (CombatKickRemaining > 0f) CombatKickRemaining = Mathf.Max(0f, CombatKickRemaining - elapsed);
        if (HitShakeRemaining > 0f) HitShakeRemaining = Mathf.Max(0f, HitShakeRemaining - elapsed);
    }

    // 根据目标焦点定位镜头并叠加当前纵横向震屏偏移。
    public void ApplyFocus(Vector3 focus)
    {
        float yaw = Mathf.DegToRad(YawDegrees);
        float pitch = Mathf.DegToRad(PitchDegrees);
        Position = focus + new Vector3(
            Mathf.Sin(yaw) * Mathf.Cos(pitch),
            Mathf.Sin(pitch),
            Mathf.Cos(yaw) * Mathf.Cos(pitch)) * Distance;
        Size = Zoom;
        LookAt(focus);
        if (CombatKickRemaining > 0f)
        {
            Position += GlobalBasis.X * (Mathf.Sin(CombatKickRemaining * WarGodSettings.ShakeFrequency)
                * CombatKickStrength * CombatKickRemaining / WarGodSettings.ShakeLife);
        }
        if (HitShakeRemaining > 0f)
        {
            Position += GlobalBasis.Y * (Mathf.Sin(HitShakeRemaining * HitFeedbackSettings.CameraFrequency)
                * HitFeedbackSettings.CameraStrength * HitShakeRemaining / HitFeedbackSettings.CameraLife);
        }
    }

    // 将二维键盘/摇杆移动轴按当前摄像机水平朝向投影为世界空间单位移动方向。
    public Vector3 ProjectMoveDirection(Vector2 axes)
    {
        if (axes.LengthSquared() <= 0f) return Vector3.Zero;
        Vector3 right = GlobalBasis.X;
        Vector3 down = GlobalBasis.Z;
        right.Y = down.Y = 0f;
        return (right.Normalized() * axes.X + down.Normalized() * axes.Y).Normalized();
    }
}
