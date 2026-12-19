using Godot;

namespace LvBuBiography;

// 方天画戟与朴刀共用：刀光、闪电、火花、落点光圈和瞬时灯光。
public static class LightningSlashSettings
{
    public const bool DefaultShowImpactRing = true;
    public static readonly Color VertexTint = Colors.White;
    public const float BasicFlashEnergy = 1f, FlashHeight = 1f;
    public const float TrailOpacityMultiplier = 0.5f, TrailCoreOpacityMultiplier = 2f;
    public const float ChannelWidthMultiplier = 2f, HaloOpacityMultiplier = 0.5f, SparkWidthMultiplier = 0.5f;
    public const float SparkVerticalBias = 0.5f, SparkMinimumSpeedMultiplier = 0.5f;
    public const float BranchSpread = 1f, BranchFall = -1f;
    public static readonly Color Electric = new("58a6ff"), ElectricHalo = new("4630c0"), Core = new("e4f6ff");
    public const float TrailLife = 0.28f, TrailBreakGap = 0.08f, FxLife = 0.75f, BoltRefresh = 0.045f, BoltHeight = 7f, BoltJitter = 0.32f;
    public const int TrailMax = 22, BoltSegments = 12, BranchCount = 4, SparkCount = 24;
    public const float BoltWidth = 0.025f, HaloWidth = 0.1f, BoltEmission = 3.5f, HaloEmission = 1.1f;
    public const float SparkSpeed = 3.2f, SparkGravity = 5f, SparkLength = 0.12f;
    public const float ImpactRingMax = 2f, FlashEnergy = 4f, FlashRange = 6f;
    public const float ImpactHeight = 0.016f;
    public const int ImpactRingSegments = 128, RandomSeed = 187;
    public const float Half = 0.5f;
}
