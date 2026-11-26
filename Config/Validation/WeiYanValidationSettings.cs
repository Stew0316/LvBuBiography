using Godot;
namespace LvBuBiography;
public static class WeiYanValidationSettings
{
    public const string Argument="--validate-weiyan";
    public const string Output="res://Build/WeiYan/";
    public const string Report="RuntimeValidation.json", Overview="Arena.png", Face="Face.png", Run="Run.png";
    public const string Prefix="WEIYAN_VALIDATION ";
    public const int SettleFrames=12, MoveFrames=18, StopFrames=12, ViewFrames=4;
    public const float Tolerance=0.04f, StandTolerance=0.005f, FullSize=4.4f, FaceSize=0.9f, Distance=8f;
    public static readonly Vector3 FullFocus=new(0,1.35f,0), FaceFocus=new(0,1.97f,0), ViewDirection=new(0.25f,0.08f,1);
}
