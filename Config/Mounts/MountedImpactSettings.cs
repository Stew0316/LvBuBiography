namespace LvBuBiography;

// Speeds use the existing gait thresholds. Distances are in world metres.
public static class MountedImpactSettings
{
    public const float MinForwardDot=0.45f, RearmTravel=1.4f, RearmGap=0.55f;
    public const float TrotPushMin=0.28f, TrotPushMax=0.60f, TrotPushSpeed=3.5f;
    public const float MinimumPowerFraction=0.4f, ReferencePower=30f, RiderRage=4f;
    public const float KnockbackMin=1.7f, KnockbackMax=2.2f, KnockbackSeconds=0.28f;
    public const float StunMin=0.34f, StunMax=0.52f;
    public const float ForwardWeight=0.7f;
    public const float LabelDuration=0.32f;
    public const string PushLabel="推挤", ImpactLabel="冲撞";
}
