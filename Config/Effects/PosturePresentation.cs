using Godot;

namespace LvBuBiography;

public static class PosturePresentation
{
    public const string Sound = "res://Resource/Audio/Combat/PostureBreak.wav";
    public const float VolumeDb = -3.5f, Shake = .115f;

    // 破防金色碎片与碎环特效参数（参照 effect/src/fx/impacts/crit-hit.js 与 ice-shatter.js）。
    public const int Shards = 24, RingSegments = 8;
    public const float Lifetime = .68f, FlashWindow = .14f, FlashExtent = .62f, FlashWidth = .075f;
    public const float RingStartRadius = .32f, RingExpand = 1.05f, RingThickness = .075f, RingHeight = .04f, RingArcFill = .68f;
    public const float ArcRadius = 1.12f, Scatter = .48f, Height = .78f, Fall = 1.85f, DepthSpread = .42f;
    public const float ShardLength = .24f, ShardWidth = .062f, Twist = 5.4f, TumbleRate = 9.5f, MinScale = .28f;
    public static readonly Color Core = new("ffe97a"), BrightGold = new("ffbe24"), RichGold = new("e07b0e"), DeepAmber = new("873904");

    // 武将头顶紧贴双条（无间隙、无“生命/架势”标签文字）与左下角读数布局参数。
    public const string PlayerBar = "LvBuHealthBar", Break = "破", Status = "架势崩溃";
    public const string ValueFormat = "{0:0}/{1:0}", Meter = "架势 {0:0} / {1:0}";
    public const float BarWidth = 132f, ValueGap = 5f, ValueWidth = 62f;
    public const float ValueLeft = BarWidth + ValueGap, PanelWidth = ValueLeft + ValueWidth;
    public const float BarCenterOffset = BarWidth * .5f;
    public const float BarBorder = 1f, HealthHeight = 10f, PostureHeight = 8f;
    public const float SingleBarHeight = BarBorder * 2f + HealthHeight;
    public const float PanelHeight = BarBorder * 2f + HealthHeight + PostureHeight;
    public const float ValueRowHeight = 11f, HealthValueY = -1f, PostureValueY = 10f;
    public const float HighlightHeight = 2f, HighlightAlpha = .26f, LowerOnBreak = .46f;
    public const float SealSize = 46f, SealGap = 5f, SealRadius = 21f, Outline = 1.6f;
    public const int ValueFont = 10, SealFont = 30, TextOutline = 4, ValueOutline = 3;
    public const int MaxBarZIndex = 200, BreakZBoost = 50;
    public const float DepthZScale = 4f;
    public static readonly Color AllyHealthFill = new("248f48"), EnemyHealthFill = new("e04642");
    public static readonly Color HealthRed = EnemyHealthFill, Gold = new("ffcf4d"), Warning = new("ff5a24");
    public static readonly Color Ink = new("1d1612ee"), Track = new("382d25dd");
    public static readonly Color Seal = new("7b2314ed"), Rim = new("b89a64"), Shine = new("fff3b0");
}
