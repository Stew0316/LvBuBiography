using Godot;
namespace LvBuBiography;
public static class GourdPoseSettings
{
    public const float RaiseEnd = 0.34f, LowerStart = 0.72f, TiltStart = 0.18f, TiltEnd = 0.45f;
    public const float LowerRadius = 0.065f, LowerHeight = 0.13f, UpperRadius = 0.042f, UpperHeight = 0.085f;
    public const float UpperCenter = 0.097f, NeckCenter = 0.148f, NeckHeight = 0.04f, NeckRadius = 0.018f;
    public const float GripHeight = 0.065f, LipHeight = 0.168f, CordRadius = 0.034f, CordWidth = 0.008f;
    public const int GripIterations = 6;
    public const int Segments = 20, Rings = 10;
    public const float Roughness = 0.45f, Metalness = 0.45f;
    public static readonly Color BodyColor = new("98521f"), CordColor = new("6d2020"), NeckColor = new("997441");
    public const string NodeName = "GourdDrinkPresentation", PropName = "DrinkingGourd";
}
