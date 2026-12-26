using Godot;
using C = LvBuBiography.LvBuCourtyard;
using W = LvBuBiography.WeiYanSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private CharacterActor _lvBu, _weiYan;
    private Button _attackButton, _thunderButton;
    private Label _characterSubtitle, _aiHelp;
    private readonly WeiYanCombatAi _weiYanAi = new();
    private bool _combatAiEnabled = true, _groupOpponent;
    private bool OpponentEnabled => _armyMode ? _armyOpponent : _multiGeneralMode ? _combatAiEnabled : _soldiers != null && !_duel ? _groupOpponent : _combatAiEnabled;
    private Button _aiButton;
    private StyleBoxFlat _rageFillCache;

    // 接入魏延命中和破防反馈，群战开局用 F3 可让他从场边参战。
    private void BuildWeiYan()
    {
        if(CharacterOverride!=null)return;
        _lvBu=_actor;
        var definition=(CharacterDefinition)GD.Load<CharacterDefinition>(W.DefinitionPath).Duplicate();
        // Movement follows Lv Bu's current resource, including future tuning.
        definition.WalkSpeed=_lvBu.Definition.WalkSpeed;
        definition.RunMultiplier=_lvBu.Definition.RunMultiplier;
        definition.TurnSpeed=_lvBu.Definition.TurnSpeed;
        definition.Gravity=_lvBu.Definition.Gravity;
        _weiYan=GD.Load<PackedScene>(CharacterDefaults.BaseScene).Instantiate<CharacterActor>();
        _weiYan.Name=W.NodeName;_weiYan.Definition=definition;_weiYan.Position=CompanionStart;
        AddChild(_weiYan);_weiYan.SetHeading(C.Heading);_weiYan.FillArenaRage();
        _weiYan.TrailSampled+=(inner,tip)=>{if(!_weiYan.IsWolfUltimate)_bladeFx.AddTrail(inner,tip);};
        _weiYan.SkillImpacted+=(skill,point)=>{if(skill.BladeWave)_bladeFx.Launch(_weiYan);};
        _weiYan.HitLanded+=OnCombatHit;
        _weiYan.PostureBroken+=OnPostureBreak;
        _weiYan.GrievousLanded+=OnGrievousLanded;
        _weiYan.BerserkEntered+=()=>TriggerCombatKick(BerserkFxSettings.TriggerShake);
    }

    private CharacterActor Companion=>_weiYan==null?null:(_actor==_weiYan?_lvBu:_weiYan);

    // 混战、多将增援与双骑中固定操控吕布，其他模式按吕布、魏延、赵云轮换换将。
    private void SwitchCharacter()
    {
        if(_armyMode || _duel || _multiGeneralMode || _weiYan==null || _actor.IsActing || _actor.IsCombatLocked)return;
        _actor.Velocity=Vector3.Zero;
        _actor=NextPlayableActor();
        if(_actor==_zhaoYun && _zhaoYun!=null)_zhaoYun.Visible=true;
        _demo=false;_demoTime=0;_demoAttack=-1;
        _fx?.Clear();_bladeFx?.Clear();_zhaoYunFx?.Clear();UpdateCamera();UpdateCharacterControls();
    }

    // 群战、多将增援与双骑对练各自保留 AI 开关状态，并同步演武场赵云的自动演练。
    private void SimulateCompanion(float delta,float rate)
    {
        if(_duel && _weiYan.IsMounted)
        {
            _cavalryAi.Simulate(_enemyHorse,_lvBu,_horse,delta,rate,OpponentEnabled && !_demo);
            SimulateZhaoYun(delta,rate);
            return;
        }
        if(_duel)_enemyHorse.Simulate(delta,Vector3.Zero,false,false,rate);
        if(SimulateMultiGeneral(delta,rate))return;
        if(_actor!=_weiYan && _weiYan!=null)
            _weiYanAi.Simulate(_weiYan,_soldiers?.Battle?.WeiTarget() ?? _actor,delta,rate,OpponentEnabled && !_demo,_horse,_duel?_enemyHorse:null);
        if(_actor!=_lvBu && _lvBu!=null)
            _lvBu.Simulate(delta,Vector3.Zero,false,rate);
        SimulateZhaoYun(delta,rate);
    }

    // 重置演武场各武将并按当前演武模式选择站位。
    private void ResetCompanion()
    {
        if(_weiYan==null)return;
        _weiYanAi.Reset();
        _lvBu.ResetActor(_armyMode?ArmySettings.GeneralStart:C.Start,_armyMode?Mathf.Pi*C.Half:C.Heading);
        _weiYan.Visible=true;
        _weiYan.ResetActor(CompanionStart,_armyMode?-Mathf.Pi*C.Half:C.Heading);
        ResetZhaoYun();
        UpdateCamera();
    }

    // 更新普通技能按钮的可见性、冷却文字与可用状态。
    private void UpdateOrdinarySkillButton(Button button,string id,string labelKey)
    {
        button.Visible=_actor.GetSkill(id)!=null;
        float cooldown=_actor.GetCooldownRemaining(id);
        string label=Localization.Tr(labelKey);
        button.Text=cooldown>0?Localization.Format(L.BattleCooldownFormat,label,cooldown):label;
        button.Disabled=_paused || _actor.IsDefeated || _actor.IsCombatLocked || _actor.IsActing || cooldown>0;
    }
    // 刷新当前模式的 AI 开关、技能与武将状态。
    private void UpdateCharacterControls()
    {
        UpdateGourdHud();
        _dodgeButton.Disabled=_paused || !_actor.CanDodge;
        _dodgeButton.Text=_actor.DodgeCooldownRemaining>0?Localization.Format(L.DodgeCooldown,_actor.DodgeCooldownRemaining):Localization.Tr(L.DodgeLabel);
        bool isWeiYan=_actor==_weiYan;
        bool isZhaoYun=_actor==_zhaoYun;
        bool hasNewSkills=_actor.GetSkill(LvBuSkillSettings.SweepId)!=null;
        _attackButton.Text=isZhaoYun?Localization.Tr(L.ZhaoYunAttackButton):isWeiYan?Localization.Tr(L.WeiYanAttackButton):Localization.TrText(SlashLabel);
        bool isEarthshaker=_actor.ActiveSpecialSkillId==LvBuSkillSettings.EarthshakerId;
        _thunderButton.Text=isZhaoYun?Localization.Tr(L.ZhaoYunTornadoButton):isWeiYan?Localization.Tr(L.WeiYanSkillButton):Localization.Tr(isEarthshaker?L.LvBuEarthshakerButton:hasNewSkills?L.LvBuThunderButton:L.CourtyardThunder);
        UpdateOrdinarySkillButton(_sweepButton,LvBuSkillSettings.SweepId,L.LvBuSweepButton);
        UpdateOrdinarySkillButton(_dashButton,LvBuSkillSettings.DashId,L.LvBuDashButton);
        UpdateOrdinarySkillButton(_turnSlashButton,WeiYanSkillSettings.TurnSlashId,L.WeiYanTurnSlashButton);
        UpdateOrdinarySkillButton(_groundCleaveButton,WeiYanSkillSettings.GroundCleaveId,L.WeiYanGroundCleaveButton);
        UpdateOrdinarySkillButton(_zyChargeButton,ZhaoYunUltimateSettings.DragonChargeId,L.ZhaoYunDragonChargeButton);
        UpdateOrdinarySkillButton(_zyWhirlButton,ZhaoYunUltimateSettings.WhirlSweepId,L.ZhaoYunWhirlSweepButton);
        _helpLabel.Text=_armyMode?Localization.Tr(L.ArmyActions):isZhaoYun?Localization.Tr(L.ZhaoYunHelp):isWeiYan?Localization.Tr(L.WeiYanHelp):hasNewSkills?Localization.Tr(L.LvBuHelp):Localization.TrText(HelpText);
        _ultimateButton.Visible=_rageBar.Visible=_actor.SupportsUltimate;
        _ultimateButton.Disabled=_paused || !_actor.CanUseUltimate;
        _ultimateButton.Text=isZhaoYun ? (_actor.Rage>=WarGodSettings.MaxRage?Localization.Tr(L.ZhaoYunUltReady):Localization.Format(L.ZhaoYunUltRageFormat,_actor.Rage,WarGodSettings.MaxRage)) :
            isWeiYan ? (_actor.Rage>=WarGodSettings.MaxRage?Localization.Tr(L.WeiYanUltReady):Localization.Format(L.WeiYanUltRageFormat,_actor.Rage,WarGodSettings.MaxRage)) :
            _actor.IsUltimateActive?Localization.Format(L.WarGodDurationFormat,_actor.UltimateRemaining):
            _actor.Rage>=WarGodSettings.MaxRage?Localization.Tr(L.WarGodReady):Localization.Format(L.WarGodRageFormat,_actor.Rage,WarGodSettings.MaxRage);
        _rageFillCache ??= _rageBar.GetThemeStylebox(WarGodSettings.FillStyle) as StyleBoxFlat;
        if (_rageFillCache != null)
            _rageFillCache.BgColor = isZhaoYun ? ZhaoYunUltimateSettings.RageColor : isWeiYan ? WeiYanUltimateSettings.RageColor : WarGodAuraSettings.Accent;
        _rageBar.Value=_actor.IsUltimateActive?_actor.UltimateRemaining/WarGodSettings.Duration*WarGodSettings.MaxRage:_actor.Rage;
        float cooldown=_actor.GetCooldownRemaining(_actor.ActiveSpecialSkillId);
        if(cooldown>0)_thunderButton.Text=Localization.Format(L.BattleCooldownFormat,_thunderButton.Text,cooldown);
        _attackButton.Disabled=_paused || _actor.IsDefeated || _actor.IsCombatLocked || _actor.Definition.Skills.Count==0;
        _heavyButton.Visible=!_actor.IsMounted && _actor.SupportsHeavyAttack;
        _heavyButton.Text=_actor.FindGrievousTarget()!=null?Localization.Tr(L.GrievousReadyLabel):_actor.IsChargeReady?Localization.Tr(L.HeavyChargedLabel):_actor.IsChargingHeavy?Localization.Format(L.HeavyChargingLabel,_actor.HeavyChargeRatio*HeavyAttackSettings.PercentScale):Localization.Tr(L.HeavyLabel);
        _heavyButton.Disabled=_paused || _actor.IsDefeated || (!_actor.IsChargingHeavy && !_actor.IsActing && _actor.IsCombatLocked);
        _guardButton.Visible=!_actor.IsMounted;
        _guardButton.Text=Localization.Tr(_actor.IsGuarding?L.GuardGuardingLabel:L.GuardLabel);
        _guardButton.Disabled=_paused || _actor.IsDefeated || (!_actor.IsGuarding && _actor.IsCombatLocked);
        _thunderButton.Disabled=_paused || _actor.IsDefeated || _actor.IsCombatLocked || _actor.IsActing || cooldown>0 || _actor.GetSkill(_actor.ActiveSpecialSkillId)==null;
        if(_aiButton!=null)
        {
            _aiButton.Text=Localization.Tr(OpponentEnabled?L.BattleAiOn:L.BattleAiOff);
            _aiHelp.Text=Localization.Tr(_armyMode?L.ArmyHelp:_actor.IsMounted?L.MountedCombatHelp:L.BattleHelp);
        }
        _skinButton.Disabled=_actor.Definition.DefaultSkin==null;
        _characterSubtitle.Text=isZhaoYun?Localization.Tr(L.ZhaoYunSubtitle):isWeiYan?Localization.Tr(L.WeiYanSubtitle):Localization.TrText(PreviewSubtitle);
        _status.Text+=Localization.Tr(L.CourtyardStatusSeparator)+Localization.Format(L.BattleHealthFormat,Localization.TrText(_actor.Definition.DisplayName),Mathf.Ceil(_actor.Health),_actor.EffectiveMaxHealth);
        if(_actor.IsDefeated)_status.Text+=Localization.Tr(L.CourtyardStatusSeparator)+Localization.Tr(L.BattleDefeated);
        UpdateRidingControls();UpdateHorseStats();
    }
}
