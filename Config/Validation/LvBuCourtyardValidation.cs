using Godot;

namespace LvBuBiography;

public static class LvBuCourtyardValidation
{
    public const int SettleFrames=12, WalkFrames=90, StopFrames=6, TrailFrames=27, ImpactFrames=5;
    public const int PauseFrames=12, RecoverFrames=65, WallFrames=100, RunFrames=25, ViewFrames=8;
    public const float MinTravel=0.4f, FloorTolerance=0.1f, MotionTolerance=0.005f, Epsilon=0.0001f;
    public const float WallLimit=8.06f, RunFactor=1.3f;
    public const float OriginalWalkSpeed=0.55f, ExpectedAttackSeconds=1f, TimingTolerance=0.06f, VariantAttackSpeed=2f, VariantWalkSpeed=0.9f;
    public const int VariantFrames=50;
    public const float ExpectedBasicSeconds=0.72f;
    public const int ComboVariantFrames=32;
    public const string VariantName="配置复用检查";
    public static readonly Vector3 VariantPosition = new(-3f,0.03f,1.2f);
    public static readonly Vector3 WallStart=new(7.9f,0.03f,0);
    public const string Overview="Overview.png", Walk="Walk.png", Slash="Slash.png", Thunder="Thunder.png", Closeup="Closeup.png", Side="SideView.png", Report="SceneAudit.json";
}
