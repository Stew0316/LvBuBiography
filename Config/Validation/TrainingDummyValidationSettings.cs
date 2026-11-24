using Godot;

namespace LvBuBiography;

public static class TrainingDummyValidationSettings
{
    public const float Step = 1f / 60f, FarDistance = 8f, ElevatedHeight = 6f;
    public const int MaxFrames = 240, SettleFrames = 4;
    public const string Output = "res://Build/TrainingDummy/";
    public const string Report = "checks.json", LogPrefix = "Training dummy validation: ";
    public const string WoodImage = "wood.png", BasicImage = "basic-red.png", SkillImage = "skill-blue.png";
    public const string CaptureArg = "--capture-dummy";
    public static readonly Vector3 OtherOffset = new(-4, 0, 0);
}
