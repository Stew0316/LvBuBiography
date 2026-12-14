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
    public static readonly Color Core = new("fff4ad"), BrightGold = new("ffd24a"), RichGold = new("f09c1f"), DeepAmber = new("9e4908");

    // 武将头顶双条与左下角读数布局参数。
    public const string PlayerBar = "LvBuHealthBar", Break = "破", Status = "架势崩溃";
    public const string HealthTag = "生命", PostureTag = "架势", ValueFormat = "{0:0}/{1:0}", Meter = "架势 {0:0} / {1:0}";
    public const float TagWidth = 32f, ColumnGap = 5f, BarWidth = 122f, ValueWidth = 68f;
    public const float BarLeft = TagWidth + ColumnGap, ValueLeft = BarLeft + BarWidth + ColumnGap;
    public const float PanelWidth = ValueLeft + ValueWidth, BarCenterOffset = BarLeft + BarWidth * .5f;
    public const float RowHeight = 16f, RowGap = 2f, PanelHeight = RowHeight * 2f + RowGap;
    public const float BarHeight = 10f, BarBorder = 1f, BarTopOffset = (RowHeight - BarHeight) * .5f;
    public const float HighlightHeight = 2f, HighlightAlpha = .28f, LowerOnBreak = .46f;
    public const float SealSize = 46f, SealGap = 5f, SealRadius = 21f, Outline = 1.6f;
    public const int RowFont = 12, SealFont = 30, TextOutline = 4;
    public static readonly Color HealthRed = new("e04642"), Gold = new("ffcf4d"), Warning = new("ff5a24");
    public static readonly Color Ink = new("1d1612ee"), Track = new("382d25dd");
    public static readonly Color Seal = new("7b2314ed"), Rim = new("b89a64"), Shine = new("fff3b0");
}
