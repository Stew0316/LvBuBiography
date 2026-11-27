using Godot;

namespace LvBuBiography;

public static class CharacterDefaults
{
    public const string BaseScene = "res://Scene/Characters/CharacterBase.tscn";
    public const string LibraryKey = "Base", RunLibraryKey = "Locomotion", PathSeparator = "/";
    public const string VisualNode = "Visual", ColliderNode = "Collision";
    public const string ConfigurationMissing = "CharacterDefinition and Model must be configured.";
    public const string RigMissing = "Character model requires Skeleton3D and AnimationPlayer.";
    public const string BoneMissing = "Character weapon bone missing: ";
    public const string ClipMissing = "Character animation missing: ";
    public const string InvalidSpeed = "Character speeds, scale and collider size must be positive.";
    public const string InvalidWalkAmplitude = "Character walk amplitudes must be positive.";
    public const string InvalidSkill = "Skill requires a unique ID, a clip, positive playback speed and ordered phases within 0..1: ";
    public const string Idle = "Idle", Walk = "Walk", Run = "Run", Weapon = "Weapon";
    public const float SourceRunSpeed = 1.2f;
    public const float WalkAnimationMaxSpeed = 2.4f, RunAnimationMaxSpeed = 1.8f;
    public const string Pelvis = "Pelvis";
    public static readonly string[] WalkArmBones = { "UpperArmN", "ForearmN", "HandN", "UpperArmF", "ForearmF", "HandF" };
    public static readonly string[] WalkLegBones = { "ThighN", "ShinN", "FootN", "ThighF", "ShinF", "FootF" };
    public const float Unit = 1f, Half = 0.5f, AnimationBlend = 0.12f, MovingThreshold = 0.015f;
    public const float WalkSpeed = 0.75f, RunMultiplier = 1.7f, SourceWalkSpeed = 0.25f;
    public const float SprintMultiplier = 1.5f, SprintAnimationMultiplier = 1.2f;
    public const string SprintStatus = "疾跑 · 1.5 倍速度";
    public const float Gravity = 12f, FloorVelocity = -0.1f, TurnSpeed = 12f;
    public const float ColliderRadius = 0.25f, ColliderHeight = 1.6f, FloorSnap = 0.25f;
    public const uint ActorLayer = 2, GroundLayer = 1;
    public const float TrailStart = 0.34f, TrailEnd = 0.49f, ImpactPhase = 0.49f, BladeInnerRatio = 0.66f;
    public static readonly Vector3 SourceForward = Vector3.Back;
}
