using Godot;

namespace LvBuBiography;

public static class HorseImpactDustSettings
{
    public static readonly Color Sand=new("e6c797"), Shadow=new("ab8665");
    public const int MaxBursts=8, Puffs=12, Segments=8;
    public const float Lifetime=0.46f, TrotScale=0.52f, Opacity=0.78f;
    public const float Spread=1.24f, Drift=0.45f, Lift=0.42f, GroundOffset=0.10f;
    public const float Radius=0.24f, Growth=0.40f, Flatten=0.66f, Variation=0.24f, Phase=2.4f;
}
