using Godot;
namespace LvBuBiography;
public static class GourdSettings
{
    public const Key Key = Godot.Key.H;
    // 默认演武场满口数（用于回归验证与初始演示）；剧情中可按进度在 [MinCapacity, MaxCapacity] 范围内动态提升。
    public const int Capacity = 10;
    public const int MinCapacity = 1;
    public const int MaxCapacity = 16;
    public const int InitialCapacity = Capacity;
    public const float HealRatio = 0.4f, UseDuration = 0.8f, LevelSpeed = 2.5f;
    public const float HealBarDuration = 0.16f, HealGlowAlpha = 0.55f;
    public const string Icon = "res://Resource/UI/Gourd/HealingGourd.png", Shader = "res://Config/Effects/GourdHud.gdshader";
    public const string LevelParameter = "fill_level", OutlineParameter = "outline_width";
    public const string Label = "葫芦  H", Count = "{0} / {1}", Health = "生命 {0:0} / {1:0}";
    public const string Drinking = "正在饮用", Empty = "已饮尽", Full = "生命已满", Ready = "回复生命", Busy = "暂不可用";
    public const string Tooltip = "H / 点击饮用 · 回复40%最大生命\n使用0.8秒，受击打断，成功才消耗\nR重新开始时补满";
    public const float Left = 26, Bottom = 198, Width = 210, Height = 190, IconWidth = 96, IconHeight = 120, OutlineWidth = 0.044f;
    public const string WaveTimeParameter = "wave_time", MotionParameter = "motion_strength";
    public const float MotionResponse = 5f, SipEffectDuration = 2f;
    public const string DrinkAgeParameter = "drink_age";
    public const int FontSize = 17, SmallSize = 14;
    public static readonly Color Text = new("e9e7de"), Track = new("252525cc"), HealthColor = new("85ac80"), HealPreviewColor = new("8ee69c");
}
