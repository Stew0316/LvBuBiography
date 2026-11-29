using Godot;

namespace LvBuBiography;

public static class WeiYanTurnSlashFxSettings
{
    public static readonly Color Body = new("32d98b"), Core = new("e0ffed");
    public static readonly Color EmissionTint = Colors.White;
    public const float Emission = 1.3f, SlashHeight = 1.18f;
    public const float Width = 0.34f, CoreWidth = 0.045f, TailDegrees = 250f;
    public const float EchoScale = 0.86f, EchoOpacity = 0.28f, FlashLife = 0.18f;
    public const float StartAngle = 0.6f;
    public const int Segments = 64;
}
