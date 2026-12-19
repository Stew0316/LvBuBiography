using Godot;

namespace LvBuBiography;

// 第五阶段：残血狂暴气场特效参数（参照 effect/src/fx/status/rage.js 的双拍心跳、焦红裂地与上升热浪火星）。
public static class BerserkFxSettings
{
    public const string NodeName = "BerserkAura";
    public const string RoarSound = "res://Resource/Audio/Combat/BerserkRoar.wav";
    public const float RoarVolumeDb = -1.8f;
    public const float TriggerShake = 0.12f;
    public const float MoveSpeedShare = 0.65f;

    // 1.2s 心跳双拍周期（LUB=0.05s, DUB=0.29s），驱动地面红晕、裂纹炽热度与上升火星。
    public const float CycleSeconds = 1.2f, LubAt = 0.05f, DubAt = 0.29f, BeatWidth = 0.07f, DubWeight = 0.65f, CycleWrapOffset = 1.5f;
    public const float BurstLife = 0.48f, BurstStartRadius = 0.35f, BurstExpand = 1.65f, BurstThickness = 0.16f;
    public const int RingSegments = 28, CrackCount = 6, EmberCount = 14, WispCount = 8;
    public const float GroundLift = 0.045f, RingRadius = 0.92f, RingPulse = 0.12f, RingThickness = 0.18f;
    public const float CrackLength = 1.18f, CrackWidth = 0.055f, CrackJitter = 0.26f, CrackBaseScale = 0.85f, CrackBeatScale = 0.15f;
    public const float EmberRadius = 0.78f, EmberHeight = 2.05f, EmberSize = 0.068f, EmberSway = 0.12f;
    public const float EmberRiseRate = 0.95f, EmberAngleScale = 1.3f, EmberSpinRate = 0.8f;
    public const float EmberDistBase = 0.65f, EmberDistVar = 0.35f, EmberDistPhase = 1.7f;
    public const float WispRadius = 0.68f, WispHeight = 1.85f, WispWidth = 0.045f, WispLength = 0.34f;
    public const float WispSwayFreq = 8f, WispSwayStep = 2f, WispAlphaScale = 0.72f;
    public const float BaseAlpha = 0.78f, BeatAlphaBoost = 0.22f;

    public static readonly Color DeepCrimson = new("7a0c18");
    public static readonly Color BrightCrimson = new("e82632");
    public static readonly Color HeatOrange = new("ff7a28");
    public static readonly Color EmberGold = new("ffd274");
    public static readonly Color BadgeColor = new("ff6452");
}
