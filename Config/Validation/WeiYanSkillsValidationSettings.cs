using Godot;

namespace LvBuBiography;

public static class WeiYanSkillsValidationSettings
{
    public const string Argument = "--validate-weiyan-skills", CaptureArgument = "--capture-weiyan-skills";
    public const string Output = "res://Build/WeiYan/TurnSlash/", Report = "Validation.json";
    public const string WindupImage = "Windup.png", SpinImage = "Spin.png", ImpactImage = "Impact.png";
    public const string Pelvis = "Pelvis", Hand = "HandL", Weapon = "Weapon";
    public const string Headless = "headless";
    public const float Delta = 1f / 60f, Damage = 30f, Cooldown = 0f, Duration = 1.4f;
    public const float Tolerance = 0.03f, Range = 2.7f, Arc = 360f;
    public const float WindupPhase = 0.3f, SpinPhase = 0.53f, ImpactPhase = 0.7f;
    public const float CloseDistance = 2f, MeleeDistance = 1.8f, MediumDistance = 4f, EscapeDistance = 4.5f;
    public const int Settle = 12, Sync = 3, Steps = 100, DecisionLimit = 240, PauseFrames = 12;
    public static readonly Vector3 Start = new(0,0.03f,0), Away = new(9,0.03f,8), OutsideDetection = new(0,0.03f,25);
    public static readonly Vector3 WallPosition = new(0,1.5f,1), WallSize = new(4,3,0.25f);
    public static readonly Vector3 CameraOffset = new(6,6,9), Focus = new(0,1,0);
    public const float CameraSize = 8f;

    // Report identifiers.
    public const string ConfiguredSkill = "configured_skill";
    public const string IndependentAnimation = "independent_animation";
    public const string LeftHandWeaponParent = "left_hand_weapon_parent";
    public const string NoWindupDamage = "no_windup_damage_";
    public const string SingleHit = "single_hit_";
    public const string NoSelfDamage = "no_self_damage";
    public const string CooldownBlocksRepeat = "cooldown_blocks_repeat";
    public const string WaveCooldownIndependent = "wave_cooldown_independent";
    public const string PauseFreezesCooldown = "pause_freezes_cooldown";
    public const string SlowMotionScalesCooldown = "slow_motion_scales_cooldown";
    public const string EscapingRangeAvoidsHit = "escaping_range_avoids_hit";
    public const string WallBlocksTurnSlash = "wall_blocks_turn_slash";
    public const string AiDoesNotCastThroughWall = "ai_does_not_cast_through_wall";
    public const string FullBodyTurn = "full_body_turn";
    public const string HeadingLockedDuringSpin = "heading_locked_during_spin";
    public const string IdleRestoresPelvis = "idle_restores_pelvis";
    public const string ResetInterruptRestoresPose = "reset_interrupt_restores_pose";
    public const string DefeatInterruptRestoresPose = "defeat_interrupt_restores_pose";
    public const string AiFrontChoosesCombo = "ai_front_chooses_combo";
    public const string AiMediumChoosesWave = "ai_medium_chooses_wave";
    public const string AiRearChoosesTurnSlash = "ai_rear_chooses_turn_slash";
    public const string AiDoesNotTrackDuringAttack = "ai_does_not_track_during_attack";
    public const string AiRecoveryOpening = "ai_recovery_opening";
    public const string AiIgnoresOutOfDetection = "ai_ignores_out_of_detection";
    public const string AiRearHasReactionDelay = "ai_rear_has_reaction_delay";
    public const string AiPausePreservesReaction = "ai_pause_preserves_reaction";
    public const string AiReactsAfterDelay = "ai_reacts_after_delay";
    public const string AiCooldownFallsBack = "ai_cooldown_falls_back";
    public const string DisabledAiDoesNotAttack = "disabled_ai_does_not_attack";
    public const string WeiyanSkillButtonVisible = "weiyan_skill_button_visible";
    public const string KeyCastsTurnSlash = "key_casts_turn_slash";
    public const string ButtonBlocksDuringAction = "button_blocks_during_action";
    public const string ButtonCastsTurnSlash = "button_casts_turn_slash";
    public const string PausedInputDoesNotCast = "paused_input_does_not_cast";
    public const string LvbuHidesWeiyanButton = "lvbu_hides_weiyan_button";
}
