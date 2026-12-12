using Godot;

namespace LvBuBiography;

public static class HorseCallSettings
{
    public const string Button="召马  G", OnTheWay="马匹赶来中";
    public const string Hint="按 G 召马，马停稳后再按 G 上马";
    public const string RunningHint="马正赶来，可以继续移动";
    public const string BlockedHint="马匹无法靠近，请到空地再按 G";
    public const float ArrivalTime=4f, MaxTime=9f, RetryDelay=0.28f;
    public const float MinPace=2.15f, RampAllowance=0.7f;
    public const float TurnRate=3.65f, TurnTolerance=0.075f, SlowTurnSpeed=1.35f;
    public const float ShoulderGap=1.65f, StopTolerance=0.045f, CornerTolerance=0.18f;
    public const float FollowDistance=0.65f, StuckTime=0.30f, GiveUpTime=1.5f;
    public const float GroundGap=0.012f, MaxStep=0.31f, StrideRamp=1.1f;
    public const float RouteMargin=0.065f, ScreenPadding=2.2f;
    public const float EntranceLane=4.2f, InsideGate=3.95f;
    public static readonly int[] SideSigns={1,-1};
    public static readonly float[] LaneOffsets={0,-EntranceLane,EntranceLane};
    public static readonly float[] BypassOffsets={2.1f,-2.1f,3.4f,-3.4f};
    public static readonly float[] BypassFractions={0.5f,0.7f,0.3f};
    // Exterior points on the open side of the courtyard. Only use a point
    // if the whole horse fits beyond the edge of the current camera.
    public static readonly Vector2[] Approaches={
        new(-11,14),new(7,17),new(12,15),new(-5,17),
        new(-15,16),new(2.5f,20),new(15,18),new(-8,20),new(9,20),new(-19,19),new(19,19)
    };
}
