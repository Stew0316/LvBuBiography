using Godot;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 身体、服装、头冠、武器分别引用；同一人物的换装复用骨架、动作与技能。
[GlobalClass]
public partial class CharacterDefinition : Resource
{
    [Export] public string DisplayName { get; set; } = string.Empty;
    [Export] public PackedScene Model { get; set; }
    [Export] public CharacterSkinDefinition DefaultSkin { get; set; }
    [Export] public PackedScene WeaponModel { get; set; }
    [Export] public PackedScene HeadgearModel { get; set; }
    [Export] public Godot.Collections.Array<StringName> HeadgearHiddenBodyParts { get; set; } = new();
    [Export] public AnimationLibrary Actions { get; set; }
    [Export] public float ModelScale { get; set; } = D.Unit;
    [Export] public Vector3 SourceFoot { get; set; }
    [Export] public Vector3 SourceForward { get; set; } = D.SourceForward;
    [Export] public StringName WeaponBone { get; set; } = D.Weapon;
    [Export] public Vector3 SourceBladeTip { get; set; }
    [Export] public float BladeInnerRatio { get; set; } = D.BladeInnerRatio;
    [Export] public StringName IdleAnimation { get; set; } = D.Idle;
    [Export] public StringName WalkAnimation { get; set; } = D.Walk;
    [Export] public float IdlePlaybackSpeed { get; set; } = D.Unit;
    [Export] public float AnimationBlend { get; set; } = D.AnimationBlend;
    [Export] public float SourceWalkSpeed { get; set; } = D.SourceWalkSpeed;
    [Export] public float WalkSpeed { get; set; } = D.WalkSpeed;
    [Export] public float RunMultiplier { get; set; } = D.RunMultiplier;
    [Export] public float TurnSpeed { get; set; } = D.TurnSpeed;
    [Export] public float Gravity { get; set; } = D.Gravity;
    [Export] public float ColliderRadius { get; set; } = D.ColliderRadius;
    [Export] public float ColliderHeight { get; set; } = D.ColliderHeight;
    [Export] public float FloorSnap { get; set; } = D.FloorSnap;
    [Export] public Godot.Collections.Array<CharacterSkillDefinition> Skills { get; set; } = new();
}
