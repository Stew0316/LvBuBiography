using Godot;
namespace LvBuBiography;
public static class LvBuSkillsValidationSettings
{
    public const string Argument="--validate-lvbu-skills", CaptureArgument="--capture-lvbu-skills";
    public const string Output="res://Build/LvBu/Skills/", Report="Validation.json";
    public const string SweepImage="Sweep.png", DashImage="Dash.png";
    public const int Settle=12, Sync=3, Steps=90, Pause=12;
    public const float Delta=1f/60f, Tolerance=0.05f, SweepCooldown=4f, DashCooldown=8f, ThunderCooldown=10f;
    public const float SideDistance=2.5f, BehindDistance=2.5f, FrontDistance=3f;
    public const float SweepCapturePhase=0.55f, DashCapturePhase=0.47f;
    public static readonly Vector3 Start=new(0,0.03f,-2), Away=new(8,0.03f,8);
    public static readonly Vector3 WallPosition=new(0,1.5f,-0.6f), WallSize=new(4,3,0.3f);
}
