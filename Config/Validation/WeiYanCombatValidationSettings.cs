using Godot;
namespace LvBuBiography;
public static class WeiYanCombatValidationSettings
{
    public const int BasicCount=3, TotalSkillCount=5;
    public const string SkillSetCheck="three_basics_two_skills";
    public const string Argument="--validate-weiyan-combat", Output="res://Build/WeiYan/Combat/";
    public const string Report="RuntimeValidation.json", Overview="CombatOverview.png", Wave="BladeWave.png", Hit="BladeWaveHit.png";
    public const int Settle=12, Limit=240, Short=3, Pause=12, Flight=10;
    public const float Tolerance=0.04f, CameraSize=9f, FrameTolerance=0.08f, OffAxis=3.5f, BeyondRange=9f;
    public static readonly Vector3 Start=new(0,0.03f,-2.5f), Near=new(0,0.03f,-0.8f), Far=new(0,0.03f,2.5f);
    public static readonly Vector3 WallPosition=new(0,1.5f,-0.6f), WallSize=new(4,3,0.3f), CameraOffset=new(7,8,11), Focus=new(0,1,0);
    public const float SkillWindupPhase=0.30f;
    public const string SkillWindupShot="SkillWindup.png";
    public const string WallName="CombatTestWall";
}

