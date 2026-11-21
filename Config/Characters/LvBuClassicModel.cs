using Godot;

namespace LvBuBiography;

// Three Kingdoms 原版模型：材质、权重及三段动作随 GLB 原样复制。
public static class LvBuClassicModel
{
    public const string ModelPath = "res://Resource/Characters/LvBu/LvBu.glb";
    public const string ActionsPath = "res://Resource/Animations/ClassicHumanoid.tres";
    public const string AlignmentNode = "ClassicAlignment";
    public const string Idle = "Idle", Walk = "Walk", Attack = "Attack";
    public const string Head = "Head", Foot = "FootN", Weapon = "Weapon";
    public const string MissingAnimation = "Classic LvBu animation missing: ";
    public const string AutoDemoArg = "--auto-demo";
    public const float Scale = 1.4f, SourceWalkSpeed = 0.25f, AnimationBlend = 0.12f;
    public const float MovingThreshold = 0.015f;
    public static readonly Vector3 SourceFoot = new(-0.11f, -0.998f, 0.04f);
    public static readonly Vector3 SourceForward = new(0.85f, 0f, 0.527f);
    // 从原 GLB 中全权重绑定 Weapon 的顶点取得，坐标为 Godot 模型空间。
    public static readonly Vector3 SourceBladeTip = new(0.8279445f, 0.99470234f, 0.16781011f);
    public const float BladeInnerRatio = 0.66f;
    public const float SweepStart = 0.34f, SweepEnd = 0.49f, ImpactPhase = 0.49f;
    public static readonly string[] Clips = { Idle, Walk, Attack };
    public static readonly string[] Bones = {
        "Root", "Pelvis", "Spine", "Chest", "Neck", Head,
        "UpperArmN", "ForearmN", "HandN", "UpperArmF", "ForearmF", "HandF", Weapon,
        "ThighN", "ShinN", Foot, "ThighF", "ShinF", "FootF",
        "Cape0", "Cape1", "Cape2", "PlumeN0", "PlumeN1", "PlumeN2", "PlumeN3",
        "PlumeF0", "PlumeF1", "PlumeF2"
    };
}
