namespace LvBuBiography;

// 统一管理 Lang/*.json 中所有玩家可见文本的翻译键名。
public static class LocalizationKeys
{
    public const string LangTooltip = "lang.tooltip";
    public const string WindowTitle = "window.title";

    public const string CourtyardTitle = "courtyard.title";
    public const string CourtyardSubtitleLegacy = "courtyard.subtitle_legacy";
    public const string CourtyardDemoOn = "courtyard.demo_on";
    public const string CourtyardDemoOff = "courtyard.demo_off";
    public const string CourtyardThunder = "courtyard.thunder";
    public const string CourtyardPause = "courtyard.pause";
    public const string CourtyardResume = "courtyard.resume";
    public const string CourtyardSlow = "courtyard.slow";
    public const string CourtyardNormal = "courtyard.normal";
    public const string CourtyardZoom = "courtyard.zoom";
    public const string CourtyardOrbit = "courtyard.orbit";
    public const string CourtyardReset = "courtyard.reset";
    public const string CourtyardStatusIdle = "courtyard.status_idle";
    public const string CourtyardStatusWalk = "courtyard.status_walk";
    public const string CourtyardStatusAttack = "courtyard.status_attack";
    public const string CourtyardStatusThunder = "courtyard.status_thunder";
    public const string CourtyardStatusRun = "courtyard.status_run";
    public const string CourtyardStatusPaused = "courtyard.status_paused";
    public const string CourtyardStatusManual = "courtyard.status_manual";
    public const string CourtyardStatusDemo = "courtyard.status_demo";
    public const string CourtyardStatusSlow = "courtyard.status_slow";
    public const string CourtyardStatusSeparator = "courtyard.status_separator";
    public const string CourtyardHelp = "courtyard.help";

    public const string FarmerSubtitle = "farmer.subtitle";
    public const string FarmerSlashLabel = "farmer.slash_label";
    public const string FarmerWalkStatus = "farmer.walk_status";
    public const string FarmerSlashStatus = "farmer.slash_status";
    public const string FarmerThunderStatus = "farmer.thunder_status";
    public const string FarmerHelp = "farmer.help";

    public const string AppearanceBase = "appearance.base";
    public const string AppearanceRemoveArmor = "appearance.remove_armor";
    public const string AppearanceEquipArmor = "appearance.equip_armor";
    public const string AppearanceSubtitle = "appearance.subtitle";
    public const string AppearanceHelp = "appearance.help";
    public const string CombatComboButton = "combat.combo_button";
    public const string CombatSprintStatus = "combat.sprint_status";

    public const string CharacterLvBu = "character.lvbu";
    public const string CharacterLvBuFarmer = "character.lvbu_farmer";
    public const string CharacterWeiYan = "character.weiyan";
    public const string CharacterZhaoYun = "character.zhaoyun";
    public const string SkinLvBuClassic = "skin.lvbu_classic";
    public const string SkinLvBuFarmer = "skin.lvbu_farmer";

    public const string AttrHealth = "attr.health";
    public const string AttrMight = "attr.might";
    public const string AttrDefense = "attr.defense";
    public const string AttrPosture = "attr.posture";
    public const string AttrTenacity = "attr.tenacity";
    public const string AttrBreakPower = "attr.break_power";
    public const string AttrRecovery = "attr.recovery";

    public const string LvBuSweepButton = "lvbu.sweep_button";
    public const string LvBuDashButton = "lvbu.dash_button";
    public const string LvBuThunderButton = "lvbu.thunder_button";
    public const string LvBuEarthshakerButton = "lvbu.earthshaker_button";
    public const string LvBuPeerlessMomentum = "lvbu.peerless_momentum";
    public const string LvBuHelp = "lvbu.help";

    public const string HeavyLabel = "heavy.label";
    public const string HeavyChargingLabel = "heavy.charging_label";
    public const string HeavyChargedLabel = "heavy.charged_label";
    public const string HeavyChargingStatus = "heavy.charging_status";
    public const string HeavyChargedStatus = "heavy.charged_status";

    public const string GuardLabel = "guard.label";
    public const string GuardGuardingLabel = "guard.guarding_label";
    public const string GuardGuardingStatus = "guard.guarding_status";
    public const string GuardParryStatus = "guard.parry_status";
    public const string GuardClashStatus = "guard.clash_status";

    public const string DodgeLabel = "dodge.label";
    public const string DodgeCooldown = "dodge.cooldown";
    public const string DodgeStatus = "dodge.status";

    public const string WarGodReady = "wargod.ready";
    public const string WarGodFinish = "wargod.finish";
    public const string WarGodRageFormat = "wargod.rage_format";
    public const string WarGodDurationFormat = "wargod.duration_format";
    public const string WarGodRageStatus = "wargod.rage_status";
    public const string WarGodActiveStatus = "wargod.active_status";

    public const string WeiYanSwitchButton = "weiyan.switch_button";
    public const string WeiYanHelp = "weiyan.help";
    public const string WeiYanWalkStatus = "weiyan.walk_status";
    public const string WeiYanAppearance = "weiyan.appearance";
    public const string WeiYanSubtitle = "weiyan.subtitle";
    public const string WeiYanAttackButton = "weiyan.attack_button";
    public const string WeiYanSkillButton = "weiyan.skill_button";
    public const string WeiYanTurnSlashButton = "weiyan.turn_slash_button";
    public const string WeiYanGroundCleaveButton = "weiyan.ground_cleave_button";
    public const string WeiYanUltReady = "weiyan.ult_ready";
    public const string WeiYanUltRageFormat = "weiyan.ult_rage_format";

    public const string ZhaoYunHelp = "zhaoyun.help";
    public const string ZhaoYunWalkStatus = "zhaoyun.walk_status";
    public const string ZhaoYunAppearance = "zhaoyun.appearance";
    public const string ZhaoYunSubtitle = "zhaoyun.subtitle";
    public const string ZhaoYunAttackButton = "zhaoyun.attack_button";
    public const string ZhaoYunDragonChargeButton = "zhaoyun.dragon_charge_button";
    public const string ZhaoYunWhirlSweepButton = "zhaoyun.whirl_sweep_button";
    public const string ZhaoYunTornadoButton = "zhaoyun.tornado_button";
    public const string ZhaoYunUltReady = "zhaoyun.ult_ready";
    public const string ZhaoYunUltRageFormat = "zhaoyun.ult_rage_format";

    public const string GourdLabel = "gourd.label";
    public const string GourdCount = "gourd.count";
    public const string GourdHealth = "gourd.health";
    public const string GourdDrinking = "gourd.drinking";
    public const string GourdEmpty = "gourd.empty";
    public const string GourdFull = "gourd.full";
    public const string GourdReady = "gourd.ready";
    public const string GourdBusy = "gourd.busy";
    public const string GourdTooltip = "gourd.tooltip";

    public const string PostureBreakSeal = "posture.break_seal";
    public const string PostureBrokenStatus = "posture.broken_status";
    public const string GrievousReadyLabel = "grievous.ready_label";
    public const string BerserkBadge = "ai.berserk_badge";
    public const string BerserkNameFormat = "ai.berserk_name_format";
    public const string PostureValueFormat = "posture.value_format";
    public const string PostureMeter = "posture.meter";

    public const string BattleCooldownFormat = "battle.cooldown_format";
    public const string BattleHealthFormat = "battle.health_format";
    public const string BattleDefeated = "battle.defeated";
    public const string BattleAiOn = "battle.ai_on";
    public const string BattleAiOff = "battle.ai_off";
    public const string BattleHelp = "battle.help";

    public const string SoldierOpen = "soldier.open";
    public const string SoldierClose = "soldier.close";
    public const string SoldierAiOn = "soldier.ai_on";
    public const string SoldierAiOff = "soldier.ai_off";
    public const string SoldierKills = "soldier.kills";
    public const string SoldierStreak = "soldier.streak";
    public const string SoldierBest = "soldier.best";

    public const string ArmyEnter = "army.enter";
    public const string ArmyLeave = "army.leave";
    public const string ArmyExpand = "army.expand";
    public const string ArmyCollapse = "army.collapse";
    public const string ArmyGoal = "army.goal";
    public const string ArmyHelp = "army.help";
    public const string ArmyActions = "army.actions";
    public const string ArmyRedName = "army.red_name";
    public const string ArmyBlueName = "army.blue_name";
    public const string ArmyUnits = "army.units";
    public const string ArmyWin = "army.win";
    public const string ArmyLoss = "army.loss";
    public const string ArmyWinCause = "army.win_cause";
    public const string ArmyLossCause = "army.loss_cause";
    public const string ArmySummary = "army.summary";
    public const string ArmyRestart = "army.restart";
    public const string ArmyTitle = "army.title";
    public const string ArmyRedBanner = "army.red_banner";
    public const string ArmyBlueBanner = "army.blue_banner";

    public const string MultiGeneralEnter = "multi_general.enter";
    public const string MultiGeneralLeave = "multi_general.leave";
    public const string MultiGeneralReinforceTitle = "multi_general.reinforce_title";
    public const string MultiGeneralReinforceSub = "multi_general.reinforce_sub";

    public const string DummyLabel = "dummy.label";
    public const string DummyHelp = "dummy.help";

    public const string HorseStaminaFormat = "horse.stamina_format";
    public const string HorseExhausted = "horse.exhausted";
    public const string HorseStatsFormat = "horse.stats_format";
    public const string HorseSelectorFormat = "horse.selector_format";
    public const string HorseOpponentHint = "horse.opponent_hint";
    public const string HorseChooseHint = "horse.choose_hint";
    public static readonly string[] HorseRunGaits = { "horse.run_walk", "horse.run_trot", "horse.run_gallop" };

    public const string RidingMountLabel = "riding.mount_label";
    public const string RidingDismountLabel = "riding.dismount_label";
    public const string RidingApproach = "riding.approach";
    public const string RidingBlocked = "riding.blocked";
    public const string RidingGroundHelp = "riding.ground_help";
    public const string RidingHelp = "riding.help";
    public const string RidingStatusPrefix = "riding.status_prefix";
    public const string RidingIdle = "riding.idle";
    public const string RidingWalk = "riding.walk";
    public const string RidingTrot = "riding.trot";
    public const string RidingGallop = "riding.gallop";

    public const string MountMounting = "mount_transition.mounting";
    public const string MountDismounting = "mount_transition.dismounting";
    public const string MountBraking = "mount_transition.braking";
    public const string MountReturning = "mount_transition.returning";
    public const string MountReturningGround = "mount_transition.returning_ground";
    public const string MountBusyHint = "mount_transition.busy_hint";
    public const string MountApproachHint = "mount_transition.approach_hint";

    public const string HorseCallButton = "horse_call.button";
    public const string HorseCallOnTheWay = "horse_call.on_the_way";
    public const string HorseCallHint = "horse_call.hint";
    public const string HorseCallRunningHint = "horse_call.running_hint";
    public const string HorseCallBlockedHint = "horse_call.blocked_hint";

    public const string MountedAttackButton = "mounted_attack.button";
    public const string MountedAttackStrong = "mounted_attack.strong";
    public const string MountedAttackBusyHint = "mounted_attack.busy_hint";
    public const string MountedAttackReadyHint = "mounted_attack.ready_hint";

    public const string MountedSkillDashButton = "mounted_skill.dash_button";
    public const string MountedSkillThunderButton = "mounted_skill.thunder_button";
    public const string MountedSkillEarthshakerButton = "mounted_skill.earthshaker_button";
    public const string MountedSkillBusyHint = "mounted_skill.busy_hint";
    public const string MountedSkillReadyHint = "mounted_skill.ready_hint";

    public const string MountedCombatHit = "mounted_combat.hit";
    public const string MountedCombatCaptured = "mounted_combat.captured";
    public const string MountedCombatDefeated = "mounted_combat.defeated";
    public const string MountedCombatStaggerHint = "mounted_combat.stagger_hint";
    public const string MountedCombatCapturedHint = "mounted_combat.captured_hint";
    public const string MountedCombatHelp = "mounted_combat.help";

    public const string MountedFallFalling = "mounted_fall.falling";
    public const string MountedFallGrounded = "mounted_fall.grounded";
    public const string MountedFallRising = "mounted_fall.rising";
    public const string MountedFallHelp = "mounted_fall.help";

    public const string MountedImpactPush = "mounted_impact.push";
    public const string MountedImpactImpact = "mounted_impact.impact";

    public const string CavalryStartDuel = "cavalry.start_duel";
    public const string CavalryLeaveDuel = "cavalry.leave_duel";
    public const string CavalryDuelHelp = "cavalry.duel_help";
    public const string CavalryDuelOpponent = "cavalry.duel_opponent";

    public const string ArenaTitle = "arena.title";
    public const string ArenaSubtitle = "arena.subtitle";
    public const string ArenaEyebrow = "arena.eyebrow";
    public const string ArenaDescription = "arena.description";
    public const string ArenaHelp = "arena.help";
    public const string ArenaFooter = "arena.footer";
    public const string ArenaReady = "arena.ready";
    public const string ArenaMoving = "arena.moving";
    public const string ArenaSlashing = "arena.slashing";
    public const string ArenaThunder = "arena.thunder";
    public const string ArenaDemoOn = "arena.demo_on";
    public const string ArenaDemoOff = "arena.demo_off";
    public const string ArenaAttackButton = "arena.attack_button";
    public const string ArenaThunderButton = "arena.thunder_button";
    public const string ArenaViewButton = "arena.view_button";
}
