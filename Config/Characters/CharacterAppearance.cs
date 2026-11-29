using Godot;

namespace LvBuBiography;

public static class CharacterAppearance
{
    public const string MissingSkeleton = "Appearance asset has no source skeleton: ";
    public const string MissingBone = "Appearance bone is missing from the body: ";
    public const string MissingSkin = "Appearance mesh is not skinned: ";
    public const string MissingBodyPart = "Unknown body part in skin definition: ";
    public const string RestMismatch = "Appearance bind pose does not match body: ";
    public const string SkeletonParent = "..";
    public const string StartBaseArg = "--base-body";
    public const float RestTolerance = 0.002f;
    public const string BaseLabel = "身体底模", ArmorLabel = "经典战甲";
    public const string RemoveArmor = "查看底模  B", EquipArmor = "穿上服装  B";
    public const string Subtitle = "吕布  /  身体底模 · 独立战甲 · 雷霆演武";
    public const string Help = "WASD 移动  ·  Shift 跑步  ·  J / 左键 四连击  ·  空格 闪避  ·  K 雷霆斩  ·  B 服装 / 底模  ·  P 暂停  ·  Tab 演示  ·  滚轮 缩放";
}
