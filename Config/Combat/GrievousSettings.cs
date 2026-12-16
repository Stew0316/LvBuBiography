using Godot;

namespace LvBuBiography;

// 第四阶段：破防后的专属重创、重创受击反馈与破防窗口特效参数。
public static class GrievousSettings
{
    // 触发：以攻击者为圆心搜索破防敌将，贴身站位留出的身体间隙。
    public const float TriggerRange = 3.2f, QueryArcDegrees = 360f, QueryHeight = 3f, StandGap = .18f;
    // 锁定：重创命中前持续保持敌将的破防跪地，避免窗口在出招途中结束。
    public const float BreakHoldPadding = .2f;
    // 重创期间攻击者霸体，受到的生命与架势伤害按比例大幅减免，且不会因此破防。
    public const float DamageTakenRatio = .25f, PostureFloor = 1f;
    // 敌将存活：恢复部分架势并被击退，获得与破防起身相同的保护时间。
    public const float SurvivePostureRatio = .35f, VictimKnockback = 2.1f, VictimKnockDuration = .42f, VictimStun = .72f;
    // 命中停顿、受击后仰、闪白与镜头冲击。
    public const float AttackerHitStop = .16f, VictimHitStop = .2f, Shake = .2f;
    public const float VictimLeanDegrees = 26f, VictimRecoil = .42f, VictimFlash = .3f;
    public const float DirectionEpsilon = .0001f;

    // 重创起手与命中专属音效（由 Build/Tools/generate_combat_audio.py 合成）。
    public const string Sound = "res://Resource/Audio/Combat/GrievousHit.wav";
    public const string WindupSound = "res://Resource/Audio/Combat/GrievousWindup.wav";
    public const float VolumeDb = -1.2f, WindupVolumeDb = -3.0f;

    // 重创起手聚势闪光（参照 effect/src/fx/melee/heavy-cleave.js 的高举刃芒）。
    public const float WindupGlintLife = .52f, WindupGlintExtent = .76f, WindupGlintWidth = .095f;
    public const float WindupRingStart = .95f, WindupRingEnd = .28f, WindupRingThickness = .075f, WindupRingLift = .06f;
    public const int WindupRingSegments = 24;
    public static readonly Color WindupCore = new("fff6cc"), WindupEdge = new("ff9b26");

    // 重创命中特效（参照 effect/src/fx/impacts/crit-hit.js 与 melee/heavy-cleave.js）。
    public const float Lifetime = .68f, StarWindow = .14f, SlashWindow = .32f;
    public const int StarSpikes = 8, ShockSegments = 28, CrackCount = 6, Embers = 22;
    public const float StarExtent = .95f, StarWidth = .11f, StarAltRatio = .62f;
    public const float SlashLength = 1.65f, SlashWidth = .12f, SlashTilt = .62f;
    public const float ShockStartRadius = .25f, ShockExpand = 2.35f, ShockThickness = .15f, ShockHeight = .05f;
    public const float FatalShockScale = 1.5f, CrackReach = 1.85f, CrackWidth = .065f, CrackHeight = .035f, CrackJitter = .22f;
    public const float EmberTravel = 1.75f, EmberLift = 1.15f, EmberGravity = 3.2f, EmberLength = .22f, EmberWidth = .048f;
    public static readonly Color StarCore = new("fffdf2"), StarRim = new("ffb830");
    public static readonly Color SlashCore = new("fff1c9"), SlashEdge = new("e2331d");
    public static readonly Color ShockInner = new("ffb02e"), ShockOuter = new("7a1408");
    public static readonly Color CrackHot = new("ffe27a"), CrackCool = new("7a1408");
    public static readonly Color EmberHot = new("ffd35a"), EmberCool = new("c2240f");

    // 破防窗口：敌将脚下随剩余时间收缩的金色重创提示环与上升金芒。
    public const int WindowSegments = 36, WindowMotes = 10;
    public const float WindowRadius = 1.08f, WindowMinRadius = .54f, WindowThickness = .075f, WindowInnerRim = .03f, WindowLift = .04f;
    public const float WindowPulseRate = 10f, WindowPulseAmount = .08f, WindowAlpha = .88f;
    public const float WindowMoteHeight = 1.35f, WindowMoteSpeed = .85f, WindowMoteSize = .052f, WindowMoteAlpha = .78f;
    public static readonly Color WindowColor = new("ffcf4d"), WindowUrgent = new("ff5a24"), WindowHighlight = new("fff3b0");
}
