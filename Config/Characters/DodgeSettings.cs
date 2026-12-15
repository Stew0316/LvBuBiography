using Godot;

namespace LvBuBiography;

public static class DodgeSettings
{
    public const Key Key = Godot.Key.Space;
    public const string Label = "闪避  空格", CooldownFormat = "闪避  {0:0.0}s", Status = "短闪避";
    public const float Duration = 0.4f, TravelDuration = 0.3f, Distance = 2.4f;
    public const float InvulnerableDuration = 0.14f, Cooldown = 0.5f;
    public const float PoseIn = 0.055f, PoseOut = 0.24f;
    public const float Crouch = 0.16f, LeanDegrees = 14f, FootReach = 0.25f, FootLift = 0.065f;
    public const float FollowUpBufferStart = 0.24f, RecoveryCancelPhase = 0.78f;
    public const float DirectionEpsilon = 0.0001f;
}
