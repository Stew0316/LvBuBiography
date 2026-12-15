using Godot;

namespace LvBuBiography;

// 步战独立重攻击、长按蓄力、六段普攻与两套派生连招的按键、时序与视觉配置。
public static class HeavyAttackSettings
{
    public const Key HeavyKey = Key.K;
    public const MouseButton HeavyMouse = MouseButton.Right;

    public const string UppercutId = "halberd_uppercut", SpinSweepId = "halberd_spin_sweep";
    public const string HeavyStrikeId = "halberd_heavy_strike", ChargedHeavyId = "halberd_charged_heavy";
    public const string DeriveSweepId = "halberd_derive_sweep", DeriveSlamId = "halberd_derive_slam";
    public const string ChargeClip = "AttackChargeHold";

    // 按住超过 ChargeStart 进入蓄力姿态，达到 FullCharge 完成蓄力，达到 MaxCharge 自动斩出。
    public const float ChargeStartSeconds = 0.22f, FullChargeSeconds = 0.68f, MaxChargeSeconds = 1.15f;
    public const float DeriveWindowSeconds = 0.45f, ChargeTurnRate = 4.5f, ChargePlaybackSpeed = 1.0f;

    // 派生触发规则：第 2 段接重击触发旋风横扫（轻→轻→重），第 3～5 段接重击触发裂空突劈（轻→轻→轻→重）。
    public const int DeriveSweepStep = 2, DeriveSlamMinStep = 3, DeriveSlamMaxStep = 5;

    public const string HeavyLabel = "重击 / 蓄力  K", ChargingLabel = "蓄力中  {0:0}%", ChargedLabel = "蓄力已满 · 松开斩出";
    public const string ChargingStatus = "重击蓄力", ChargedReadyStatus = "蓄力已满";
    public const string ChargeSound = "res://Resource/Audio/Combat/CleaveCharge.wav";
    public const string ReadySound = "res://Resource/Audio/Combat/HitHeavy.wav";
    public const float ChargeVolumeDb = -8f, ReadyVolumeDb = -6f, ReadyPitchScale = 1.55f;

    // 聚能环与蓄力火花（参照 effect/src/fx/arcane/spell-charge.js 与 melee/heavy-cleave.js）。
    public const string FxNodeName = "HeavyChargeFx";
    public const int RingSegments = 20, GatherSparks = 14, BodyEmbers = 8;
    public const float RingBaseRadius = 0.96f, RingMinRadius = 0.42f, InnerRingScale = 0.68f, RingWidth = 0.075f, RingHeight = 0.12f;
    public const float EmberRadius = 0.52f, EmberHeight = 1.65f, EmberLength = 0.24f, EmberWidth = 0.028f, EmberSpeed = 1.75f;
    public const float ReadyFlashLife = 0.24f, ReadyFlashRadius = 0.58f, ReadyFlashWidth = 0.07f;
    public const float SparkOuterRadius = 0.66f, SparkLength = 0.16f, SparkWidth = 0.022f, SparkSpeed = 2.6f;
    public const float TipGlowRadius = 0.13f, TipReadyRadius = 0.21f, PulseFrequency = 16f;
    public const float TipPulseBase = 0.85f, TipPulseRange = 0.22f, TipCoreAlpha = 0.92f, PercentScale = 100f;
    public static readonly Color ChargeGold = new("f4a61a"), ChargeHot = new("ffe680"), ChargeEmber = new("e86414");
}
