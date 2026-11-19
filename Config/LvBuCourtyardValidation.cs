using Godot;

namespace LvBuBiography;

public static class LvBuCourtyardValidation
{
    public const int SettleFrames=12, WalkFrames=90, StopFrames=6, TrailFrames=38, ImpactFrames=6;
    public const int PauseFrames=12, RecoverFrames=65, WallFrames=100, RunFrames=25, ViewFrames=8;
    public const float MinTravel=0.4f, FloorTolerance=0.1f, MotionTolerance=0.005f, Epsilon=0.0001f;
    public const float WallLimit=8.06f, RunFactor=1.3f;
    public static readonly Vector3 WallStart=new(7.9f,0.03f,0);
    public const string Overview="Overview.png", Walk="Walk.png", Slash="Slash.png", Thunder="Thunder.png", Closeup="Closeup.png", Side="SideView.png", Report="SceneAudit.json";
}
