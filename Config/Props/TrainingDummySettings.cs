using Godot;

namespace LvBuBiography;

public static class TrainingDummySettings
{
    public const string ScenePath = "res://Scene/Props/TrainingDummy.tscn";
    public const string ShaderPath = "res://Config/Props/TrainingDummyWood.gdshader";
    public const string NodeName = "TrainingDummy", ColorParameter = "hit_color", AmountParameter = "hit_amount";
    public const string WoodParameter = "wood_color";
    public const string Label = "练功木桩", Help = "木桩：普攻命中变红 · 技能命中变蓝";
    public static readonly Color Wood = new("9d6636"), BasicHit = new("ff2424"), SkillHit = new("1679ff");
    public const float FlashDuration = 0.45f, FlashHold = 0.22f;
    public const float Radius = 0.38f, Height = 2.1f, TopRadius = 0.32f;
    public const float ArmRadius = 0.13f, ArmLength = 1.35f, ArmHeight = 1.4f;
    public const float BaseRadius = 0.53f, BaseHeight = 0.18f;
    public const int RadialSegments = 20, Rings = 1;
    public const float SpawnDistance = 1.8f, LabelHeight = 2.5f, LabelPixelSize = 0.005f;
    public const int LabelFontSize = 32, LabelOutlineSize = 6;
    public static Vector3 Spawn => new Vector3(LvBuCourtyard.Start.X, 0, LvBuCourtyard.Start.Z)
        + Vector3.Back.Rotated(Vector3.Up, LvBuCourtyard.Heading) * SpawnDistance;
}
