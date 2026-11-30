using Godot;
namespace LvBuBiography;
[GlobalClass]
public partial class GourdPoseProfile : Resource
{
    [Export] public string UpperArm { get; set; } = string.Empty;
    [Export] public string Forearm { get; set; } = string.Empty;
    [Export] public string Hand { get; set; } = string.Empty;
    [Export] public string Head { get; set; } = string.Empty;
    [Export] public Vector3 MouthOffset { get; set; }
    [Export] public Vector3 PalmOffset { get; set; }
    [Export] public Vector3 ElbowPole { get; set; }
    [Export] public Vector3 HandRotationDegrees { get; set; }
    [Export] public bool UseHingeArm { get; set; }
    [Export] public float WristLimitDegrees { get; set; }
    [Export] public float TiltDegrees { get; set; }
    [Export] public float HeadTiltDegrees { get; set; }
}
