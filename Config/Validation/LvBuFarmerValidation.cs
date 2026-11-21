using Godot;

namespace LvBuBiography;

public static class LvBuFarmerValidation
{
    public const string CaptureArg="--capture-farmer";
    public const string Output="res://Build/LvBu/HanFarmer/";
    public const string Report="RuntimeAudit.json", Overview="Arena_Farmer.png", Front="Arena_Front.png", Side="Arena_Side.png", Back="Arena_Back.png", Thunder="Arena_Thunder.png", Base="Arena_Base.png", Comparison="Arena_Comparison.png";
    public const string Identity="Farmer_Identity", Body="Body_Surface", Wrap="Body_Underwrap";
    public const string Windup="Arena_Windup.png";
    public const string Pudao="Farmer_Pudao", PudaoPath="res://Resource/Characters/LvBu/HanFarmer/FarmerPudao.glb";
    public const int PudaoImpactFrame=36;
    public const int BodyParts=3, OutfitParts=5, ToggleRepeats=6, AttackFrames=20;
    public const float PortraitSize=4.8f, FrontYaw=17.2f, SideYaw=107.2f, BackYaw=197.2f;
    public static readonly Vector3 ComparisonPosition=new(1.4f,0.03f,1.2f);
}
