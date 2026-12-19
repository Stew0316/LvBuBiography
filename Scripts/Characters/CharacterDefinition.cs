using Godot;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 身体、服装、头冠、武器分别引用；同一人物的换装复用骨架、动作与技能。
[GlobalClass]
public partial class CharacterDefinition : Resource
{
    [Export] public HorseProfile DefaultMount { get; set; }
    [Export] public GourdPoseProfile GourdPose { get; set; }
    [Export] public float MaxHealth { get; set; } = BattleSettings.MaxHealth;
    [Export] public float Might { get; set; }
    [Export] public float Defense { get; set; }
    [Export] public float MaxPosture { get; set; }
    [Export] public float Tenacity { get; set; }
    [Export] public float BreakPower { get; set; }
    [Export] public float PostureRecovery { get; set; }
    // 武将 AI 性格档案与常态进攻自带的基础霸体等级（如典韦自带轻霸体）。
    [Export] public GeneralPersonality AiPersonality { get; set; } = GeneralPersonality.Default;
    [Export] public ArmorTier BaseAttackArmor { get; set; } = ArmorTier.None;
    [Export] public DefeatStyle Defeat { get; set; }
    public bool HasDefeatEffect => Defeat != DefeatStyle.None;
    [Export] public bool HasWarGodUltimate { get; set; }
    [Export] public string UltimateSkill { get; set; } = string.Empty;
    [Export] public string SpecialSkill { get; set; } = CharacterCombat.DefaultSpecialSkill;
    [Export] public string DisplayName { get; set; } = string.Empty;
    [Export] public PackedScene Model { get; set; }
    [Export] public CharacterSkinDefinition DefaultSkin { get; set; }
    [Export] public PackedScene WeaponModel { get; set; }
    [Export] public PackedScene HeadgearModel { get; set; }
    [Export] public Godot.Collections.Array<StringName> HeadgearHiddenBodyParts { get; set; } = new();
    [Export] public AnimationLibrary Actions { get; set; }
    [Export] public AnimationLibrary RunActions { get; set; }
    [Export] public AnimationLibrary CombatActions { get; set; }
    [Export] public Godot.Collections.Array<string> BasicCombo { get; set; } = new();
    [Export] public string HeavySkill { get; set; } = string.Empty;
    [Export] public string ChargedHeavySkill { get; set; } = string.Empty;
    [Export] public string DeriveSweepSkill { get; set; } = string.Empty;
    [Export] public string DeriveSlamSkill { get; set; } = string.Empty;
    // 敌将破防后靠近按重攻击键发动的专属重创招式。
    [Export] public string GrievousSkill { get; set; } = string.Empty;
    [Export] public StringName ChargeAnimation { get; set; } = string.Empty;
    [Export] public StringName GuardAnimation { get; set; } = string.Empty;
    [Export] public float ModelScale { get; set; } = D.Unit;
    [Export] public Vector3 SourceFoot { get; set; }
    [Export] public Vector3 SourceForward { get; set; } = D.SourceForward;
    [Export] public StringName WeaponBone { get; set; } = D.Weapon;
    [Export] public Vector3 SourceBladeTip { get; set; }
    [Export] public StringName IdleWeaponArmBone { get; set; } = CharacterIdlePose.WeaponArm;
    [Export] public float IdleWeaponArmOutwardDegrees { get; set; }
    [Export] public bool UseRightHand { get; set; }
    [Export] public float BladeInnerRatio { get; set; } = D.BladeInnerRatio;
    [Export] public StringName IdleAnimation { get; set; } = D.Idle;
    [Export] public StringName WalkAnimation { get; set; } = D.Walk;
    [Export] public StringName RunAnimation { get; set; } = D.Run;
    [Export] public float IdlePlaybackSpeed { get; set; } = D.Unit;
    [Export] public float AttackSpeed { get; set; } = D.Unit;
    [Export] public float AnimationBlend { get; set; } = D.AnimationBlend;
    [Export] public float SourceWalkSpeed { get; set; } = D.SourceWalkSpeed;
    [Export] public float SourceRunSpeed { get; set; } = D.SourceRunSpeed;
    [Export] public float WalkSpeed { get; set; } = D.WalkSpeed;
    [Export] public float WalkArmAmplitude { get; set; } = D.Unit;
    [Export] public float WalkLegAmplitude { get; set; } = D.Unit;
    [Export] public float WalkBobAmplitude { get; set; } = D.Unit;
    [Export] public float WalkFootLiftHeight { get; set; }
    [Export] public float RunArmAmplitude { get; set; } = D.Unit;
    [Export] public float RunLegAmplitude { get; set; } = D.Unit;
    [Export] public float RunBobAmplitude { get; set; } = D.Unit;
    [Export] public float WalkAnimationMaxSpeed { get; set; } = D.WalkAnimationMaxSpeed;
    [Export] public float RunAnimationMaxSpeed { get; set; } = D.RunAnimationMaxSpeed;
    [Export] public float RunMultiplier { get; set; } = D.RunMultiplier;
    [Export] public float SprintMultiplier { get; set; } = D.SprintMultiplier;
    [Export] public float TurnSpeed { get; set; } = D.TurnSpeed;
    [Export] public float Gravity { get; set; } = D.Gravity;
    [Export] public float ColliderRadius { get; set; } = D.ColliderRadius;
    [Export] public float ColliderHeight { get; set; } = D.ColliderHeight;
    [Export] public float FloorSnap { get; set; } = D.FloorSnap;
    [Export] public Godot.Collections.Array<CharacterSkillDefinition> Skills { get; set; } = new();
}
