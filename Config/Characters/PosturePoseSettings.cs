namespace LvBuBiography;

// 跪姿高度与后移量使用场景单位。腿部目标按各自骨长求解。
public static class PosturePoseSettings
{
    public const float ArmReach = -32f, GripPitch = 52f;
    public const float DropSeconds = .34f, RiseSeconds = .38f;
    public const float HipHeight = .47f, SitBack = .055f;
    public const float FootBack = .88f, FootDown = .78f, StepForward = 1.05f;
    public const float SpineLean = 30f, NeckLean = 13f, CapeLift = 18f, AnklePitch = 57f, MountedLean = 31f;
}
