using Godot;

namespace LvBuBiography;

// 第三阶段：普通格挡、完美格挡、拼刀与金属火星特效的统一配置。
public static class GuardSettings
{
    public const Key GuardKey = Key.L;
    public const string GuardClip = "GuardHold";
    public const string FxNodeName = "GuardClashFx";

    // 防御判定角度与完美格挡窗口。
    public const float GuardArcDegrees = 150f;
    public const float ParryWindowSeconds = 0.18f;
    public const float ParryReArmSeconds = 0.28f;
    public const float ParryCounterWindowSeconds = 0.45f;
    public const float GuardTurnRate = 8.0f;
    public const float GuardPlaybackSpeed = 1.0f;
    public const float GuardRecoveryScale = 0.35f;

    // 普通格挡结算：挡普攻不扣血、只扣架势；挡重击/技能扣部分生命、只扣少量架势。
    public const float BasicBlockPostureScale = 1.0f;
    public const float HeavyChipHealthRatio = 0.30f;
    public const float HeavyBlockPostureBase = 8.0f;
    public const float GuardHitStop = 0.055f;
    public const float GuardKnockback = 0.24f;
    public const float GuardKnockbackDuration = 0.10f;

    // 完美格挡结算：零血损、回架势、回怒气、高额反破势并令攻击方短暂失衡。
    public const float ParryPostureGain = 12f;
    public const float ParryRageGain = 10f;
    public const float ParryAttackerPostureDamage = 28f;
    public const float ParryAttackerStun = 0.28f;
    public const float ParryAttackerKnockback = 0.34f;
    public const float ParryAttackerKnockbackDuration = 0.14f;
    public const float ParryHitStop = 0.085f;
    public const float ParryShake = 0.14f;

    // 拼刀判定：双方近战挥击判定交汇时互消本次命中，不锁镜头、不扣血不扣架势。
    public const float ClashWindowBefore = 0.14f;
    public const float ClashWindowAfter = 0.10f;
    public const float ClashMaxAngleDegrees = 135f;
    public const float ClashHitStop = 0.065f;
    public const float ClashShake = 0.10f;

    // 音效路径与音量（来自 Config/Audio/CombatAudio.json）。
    public const string BlockSound = "res://Resource/Audio/Combat/GuardBlock.wav";
    public const string ParrySound = "res://Resource/Audio/Combat/ParryClink.wav";
    public const string ClashSound = "res://Resource/Audio/Combat/ClashClang.wav";
    public const float BlockVolumeDb = -4f, ParryVolumeDb = -2f, ClashVolumeDb = -2f;

    // 特效参数（参照 effect/src/fx/impacts/parry.js 与 shield-block.js）。
    public const int MaxEvents = 6;
    public const float BlockLife = 0.28f, ParryLife = 0.42f, ClashLife = 0.36f;
    public const float StarFlashRatio = 0.26f, EdgeFlashRatio = 0.18f;
    public const float BlockStarSize = 0.32f, ParryStarSize = 0.62f, ClashStarSize = 0.54f;
    public const float StarArmWidth = 0.18f, EdgeFlashLength = 0.72f, EdgeFlashWidth = 0.045f;
    public const float EdgeAngleA = -0.62f, EdgeAngleB = 0.62f;
    public const int BlockSparks = 12, ParrySparks = 22, ClashSparks = 16;
    public const int RingSegments = 12;
    public const float RingStartRadius = 0.18f, RingExpandParry = 0.78f, RingExpandClash = 0.56f, RingExpandBlock = 0.44f;
    public const float RingWidth = 0.065f, RingArcFill = 0.62f;
    public const float SparkSpeedMin = 1.6f, SparkSpeedMax = 3.8f, SparkLength = 0.22f, SparkWidth = 0.028f;
    public const float SparkLift = 1.5f, SparkGravity = 5.4f;
    public static readonly Color CoreWhite = new("fffdf2");
    public static readonly Color ParryGold = new("ffd84a"), ParryDeep = new("c47d14");
    public static readonly Color ClashGold = new("ffe272"), ClashOrange = new("ff8b26");
    public static readonly Color BlockCyan = new("82d8ff"), BlockRim = new("3588d8"), BlockSpark = new("ffde68");

    // 界面标签与状态提示。
    public const string GuardLabel = "防御 / 弹反  L";
    public const string GuardingLabel = "防御中  L";
    public const string GuardingStatus = "架戟防御";
    public const string ParryStatus = "完美格挡";
    public const string ClashStatus = "拼刀交锋";
}
