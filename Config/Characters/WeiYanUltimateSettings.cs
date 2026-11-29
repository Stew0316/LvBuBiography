using Godot;
namespace LvBuBiography;

public static class WeiYanUltimateSettings
{
    public const string SkillId = "weiyan_wolf_rush", ReadyLabel = "狂狼破阵  F", RageFormat = "狂狼破阵 F  {0:0}/{1:0}";
    public const float Windup = 0.6f, DashEnd = 0.88f, SecondHit = 1.12f, CrossStart = 1.45f, FinalHit = 1.68f, Duration = 3.08f;
    public const float DashDistance = 4.2f, FollowStart = 0.96f, FollowDistance = 0.25f;
    public const float FirstRange = 1.8f, FirstArc = 85f, FollowRange = 2.3f, FollowArc = 110f;
    public const float FirstDamageRatio = 0.25f, SecondDamageRatio = 0.25f, FinalDamageRatio = 0.5f;
    public const float TravelSample = 0.25f, MaxCaptureDistance = 3.2f;
    public const float FinalStun = 0.48f, FinalKnockback = 0.9f, FinalKnockDuration = 0.32f;
    public const float AiInitialDelay = 8f, AiInterval = 18f, AiRange = 5.2f;
    public static readonly Color RageColor = new("3b9e81");
}
