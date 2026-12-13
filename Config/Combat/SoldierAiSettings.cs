using Godot;

namespace LvBuBiography;

// 距离按士卒脚下到目标碰撞体边缘计算，时间使用演武场的缩放时钟。
public static class SoldierAiSettings
{
    public enum Role { Spear, Shield, Archer, Rider }
    public readonly record struct Profile(Role Role, float Speed, float Turn, float Approach, float Reach,
        float FirstMove, float Windup, float Recovery, float Interval, float Damage, float Arc);

    // 顺序与 SoldierSettings.Units 一致。
    public static readonly Profile[] Profiles =
    {
        new(Role.Spear, 2.15f, 5.1f, 1.02f, 1.46f, 1.64f, .62f, .48f, 1.35f, 8, 80),
        new(Role.Shield, 1.93f, 5.5f, .64f, 1.02f, 1.10f, .53f, .42f, 1.25f, 7, 110),
        new(Role.Archer, 1.9f, 4.6f, 5.8f, 7.7f, 1.32f, .84f, .45f, 1.85f, 6, 48),
        new(Role.Rider, 3.25f, 3.8f, 1.34f, 1.87f, 2.05f, .70f, .56f, 1.75f, 11, 92)
    };

    public const Key Toggle = Key.T;
    public const string On = "士兵 AI  开  T", Off = "士兵 AI  关  T";
    public const float AggroRange = 20f, Retreat = 3.6f, RetreatSpeed = .75f, RetreatTime = .94f, StopTolerance = .065f;
    public const float TurnTolerance = .24f, AimTolerance = .35f, DelayAfterHit = .42f;
    public const float AvoidTime = .55f, RayHeight = 1.05f, TravelStep = .10f;
    public static readonly float[] Detours = { .52f, 1.06f, 1.54f, 1.94f };
    public const float Stride = .92f, StepBlendSpeed = 8f, Prepare = .7f, HorseBlendSpeed = 6f;
    public const string Left = "StepLeft", Right = "StepRight", LiftLeft = "LiftLeft", LiftRight = "LiftRight";
    public const string Ready = "Prepare", Strike = "Strike";
    public const float ShotSpeed = 9.6f, ShotRise = .44f, ShotLength = .69f, ShotWidth = .028f;
    public const float TailRatio = .72f, TailWidth = .014f, ArrowLife = 1.15f;
    public static readonly Vector3 Release = new(-.13f, 1.33f, .61f);
    public static readonly Color ShotColor = new("ffdc88"), TailColor = new("fff1c6ad");
    public const string ShotName = "SoldierShot";
}
