namespace LvBuBiography;

public static class HorseRunSettings
{
    public const string ModelNode = "Model";
    public const string NodePath = "ChestnutHorse";
    public const string AnimationName = "Gallop";
    public const string DescendantPattern = "*";
    public const string MissingAnimationMessage = "ChestnutHorse requires Walk, Trot and Gallop animations.";
    public const float NormalRate = 1f;
    public static readonly string[] Gaits = { "Walk", "Trot", "Gallop" };
    public static readonly string[] Labels = { "慢步", "快步小跑", "疾驰" };
    public const double GaitSeconds = 3.0;
    public const double BlendSeconds = 0.12;
    public const double ClockEpsilon = 0.0000001;
    public static readonly Godot.Vector3 LabelPosition = new(0, 3.05f, 0);
    public const int LabelFontSize = 40;
    public const int LabelOutlineSize = 8;
}
