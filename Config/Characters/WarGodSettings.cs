using Godot;
namespace LvBuBiography;
public static class WarGodSettings
{
    public const string AwakenId="war_god_awaken", FinishId="war_god_finish";
    public const Key Key=Godot.Key.F;
    public const string ReadyLabel="武神降临  F", FinishLabel="终结重劈  F";
    public const string RageFormat="武神降临 F  {0:0}/{1:0}", DurationFormat="终结重劈 F  {0:0.0}s";
    public const string RageStatus="怒气 {0:0}/{1:0}", ActiveStatus="武神降临 · 剩余 {0:0.0}s";
    public const float MaxRage=100f, Duration=8f, BasicRage=8f, SkillRage=12f, HurtRage=5f, PostureBreakRage=25f, MaxRagePerAttack=24f;
    public const float BasicDamageMultiplier=1.6f, BasicRangeMultiplier=1.4f;
    public const float CameraKick=0.075f, FinishCameraKick=0.12f, ShakeLife=0.24f, ShakeFrequency=65f;
    public static readonly Vector2 RageBarSize=new(140,18);
    public const string FillStyle="fill", BackgroundStyle="background";
}
