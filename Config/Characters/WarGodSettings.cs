using Godot;

namespace LvBuBiography;

// 吕布大招「武神降临」三段重做参数：开大威压震场、武神形态攻速/移速/破势/以战养战、二段焚天裂地终结。
public static class WarGodSettings
{
    public const string AwakenId = "war_god_awaken", FinishId = "war_god_finish";
    public const Key Key = Godot.Key.F;
    public const string ReadyLabel = "武神降临  F", FinishLabel = "焚天裂地  F";
    public const string RageFormat = "武神降临 F  {0:0}/{1:0}", DurationFormat = "焚天裂地 F  {0:0.0}s";
    public const string RageStatus = "怒气 {0:0}/{1:0}", ActiveStatus = "武神降临 · 剩余 {0:0.0}s";

    // 怒气获取与基础/延长持续时长上限。
    public const float MaxRage = 100f, Duration = 9f, MaxExtendedDuration = 14f;
    public const float BasicRage = 8f, SkillRage = 12f, HurtRage = 5f, PostureBreakRage = 25f, MaxRagePerAttack = 24f;

    // 1. 开大瞬间「武神威压震场」：范围伤害、高破势、震退小兵、打断起手并瞬回 50% 架势。
    public const float AwakenRadius = 4.8f, AwakenArcDegrees = 360f, AwakenHeight = 3.2f;
    public const float AwakenDamage = 120f, AwakenPostureDamage = 75f;
    public const float AwakenPostureRestoreRatio = 0.50f;
    public const float AwakenKnockback = 2.4f, AwakenKnockDuration = 0.30f, AwakenStun = 0.35f;
    public const float AwakenHitStop = 0.08f;

    // 2. 武神持续期间：普攻伤害/范围强化、攻速/移速提速、破势强化与击杀/破防以战养战。
    public const float BasicDamageMultiplier = 1.6f, BasicRangeMultiplier = 1.4f;
    public const float AttackSpeedMultiplier = 1.20f, MoveSpeedMultiplier = 1.15f;
    public const float PostureBreakMultiplier = 1.35f;
    public const float KillDurationExtend = 0.40f, KillHealAmount = 22f;
    public const float BreakDurationExtend = 1.50f, BreakHealAmount = 55f;

    // 3. 二段终结「无双 · 焚天裂地」与震屏/音效参数。
    public const float FinishKnockback = 2.8f, FinishKnockDuration = 0.34f, FinishStun = 0.45f;
    public const float FinishHitStop = 0.11f;
    public const float CameraKick = 0.34f, FinishCameraKick = 0.52f, ShakeLife = 0.28f, ShakeFrequency = 65f;
    public const string AwakenSound = "res://Resource/Audio/Combat/BerserkRoar.wav";
    public const string FinishSound = "res://Resource/Audio/Combat/GroundSlam.wav";
    public const float SoundVolumeDb = -2.0f;

    public static readonly Vector2 RageBarSize = new(140, 18);
    public const string FillStyle = "fill", BackgroundStyle = "background";
}
