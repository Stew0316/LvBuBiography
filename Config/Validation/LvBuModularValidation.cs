using Godot;

namespace LvBuBiography;

public static class LvBuModularValidation
{
    public const string CaptureArg="--capture-modular";
    public const string Output="res://Build/LvBu/Modular/";
    public const string Body="Body_Surface", Wrap="Body_Underwrap", Scalp="Body_Scalp";
    public const string Overview="Arena_Armor.png", Base="Arena_Base.png", Front="Arena_BaseFront.png", Side="Arena_BaseSide.png", Back="Arena_BaseBack.png", Thunder="Arena_BaseThunder.png", Compare="Arena_Comparison.png", Report="RuntimeAudit.json";
    public const int OutfitParts=3, HeadgearParts=2, BodyParts=4, ToggleRepeats=6, AttackFrames=20;
    public const float PortraitSize=4.8f, PortraitYaw=17.2f, SideYaw=107.2f, BackYaw=197.2f;
    public const float CompareZoom=7.8f;
    public static readonly Vector3 ComparisonStart=new(1.15f,0.03f,1.2f);
}
