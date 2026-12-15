using Godot;
using C = LvBuBiography.LvBuCourtyard;
using W = LvBuBiography.WeiYanSettings;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private CharacterActor _lvBu, _weiYan;
    private Button _attackButton, _thunderButton;
    private Label _characterSubtitle, _aiHelp;
    private readonly WeiYanCombatAi _weiYanAi = new();
    private bool _combatAiEnabled = true, _groupOpponent;
    private bool OpponentEnabled => _armyMode ? _armyOpponent : _soldiers != null && !_duel ? _groupOpponent : _combatAiEnabled;
    private Button _aiButton;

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
    }

    private CharacterActor Companion=>_weiYan==null?null:(_actor==_weiYan?_lvBu:_weiYan);

    // 混战和双骑中固定操控吕布，其他模式仍可换将。
    private void SwitchCharacter()
    {
        if(_armyMode || _duel || _weiYan==null || _actor.IsActing || _actor.IsCombatLocked)return;
        _actor.Velocity=Vector3.Zero;
        _actor=Companion;
        _demo=false;_demoTime=0;_demoAttack=-1;
        _fx?.Clear();_bladeFx?.Clear();UpdateCamera();UpdateCharacterControls();
    }

    // 群战与双骑对练各自保留魏延的开关状态。
    private void SimulateCompanion(float delta,float rate)
    {
        if(_duel && _weiYan.IsMounted)
        {
            _cavalryAi.Simulate(_enemyHorse,_lvBu,_horse,delta,rate,OpponentEnabled && !_demo);
            return;
        }
        if(_duel)_enemyHorse.Simulate(delta,Vector3.Zero,false,false,rate);
        if(Companion==_weiYan && _weiYan!=null)
            _weiYanAi.Simulate(_weiYan,_soldiers?.Battle?.WeiTarget() ?? _lvBu,delta,rate,OpponentEnabled && !_demo,_horse,_duel?_enemyHorse:null);
        else Companion?.Simulate(delta,Vector3.Zero,false,rate);
    }

    // 重置两位武将并按当前演武模式选择魏延的站位。
    private void ResetCompanion()
    {
        if(_weiYan==null)return;
        _weiYanAi.Reset();
        _lvBu.ResetActor(_armyMode?ArmySettings.GeneralStart:C.Start,_armyMode?Mathf.Pi*C.Half:C.Heading);
        _weiYan.ResetActor(CompanionStart,_armyMode?-Mathf.Pi*C.Half:C.Heading);
        UpdateCamera();
    }

    private void UpdateOrdinarySkillButton(Button button,string id,string label)
    {
        button.Visible=_actor.GetSkill(id)!=null;
        float cooldown=_actor.GetCooldownRemaining(id);
        button.Text=cooldown>0?string.Format(BattleSettings.CooldownFormat,label,cooldown):label;
        button.Disabled=_paused || _actor.IsDefeated || _actor.IsCombatLocked || _actor.IsActing || cooldown>0;
    }
    // 刷新当前模式的 AI 开关、技能与武将状态。
    private void UpdateCharacterControls()
    {
        UpdateGourdHud();
        _dodgeButton.Disabled=_paused || !_actor.CanDodge;
        _dodgeButton.Text=_actor.DodgeCooldownRemaining>0?string.Format(DodgeSettings.CooldownFormat,_actor.DodgeCooldownRemaining):DodgeSettings.Label;
        bool isWeiYan=_actor==_weiYan;
        bool hasNewSkills=_actor.GetSkill(LvBuSkillSettings.SweepId)!=null;
        _attackButton.Text=isWeiYan?W.AttackLabel:SlashLabel;_thunderButton.Text=isWeiYan?W.SkillLabel:hasNewSkills?LvBuSkillSettings.ThunderLabel:C.Thunder;
        UpdateOrdinarySkillButton(_sweepButton,LvBuSkillSettings.SweepId,LvBuSkillSettings.SweepLabel);
        UpdateOrdinarySkillButton(_dashButton,LvBuSkillSettings.DashId,LvBuSkillSettings.DashLabel);
        UpdateOrdinarySkillButton(_turnSlashButton,WeiYanSkillSettings.TurnSlashId,WeiYanSkillSettings.TurnSlashLabel);
        UpdateOrdinarySkillButton(_groundCleaveButton,WeiYanSkillSettings.GroundCleaveId,WeiYanSkillSettings.GroundCleaveLabel);
        _helpLabel.Text=_armyMode?ArmySettings.Actions:isWeiYan?W.Help:hasNewSkills?LvBuSkillSettings.Help:HelpText;
        _ultimateButton.Visible=_rageBar.Visible=_actor.SupportsUltimate;
        _ultimateButton.Disabled=_paused || !_actor.CanUseUltimate;
        _ultimateButton.Text=isWeiYan ? (_actor.Rage>=WarGodSettings.MaxRage?WeiYanUltimateSettings.ReadyLabel:string.Format(WeiYanUltimateSettings.RageFormat,_actor.Rage,WarGodSettings.MaxRage)) :
            _actor.IsUltimateActive?string.Format(WarGodSettings.DurationFormat,_actor.UltimateRemaining):
            _actor.Rage>=WarGodSettings.MaxRage?WarGodSettings.ReadyLabel:string.Format(WarGodSettings.RageFormat,_actor.Rage,WarGodSettings.MaxRage);
        if(_rageBar.GetThemeStylebox(WarGodSettings.FillStyle) is StyleBoxFlat rageFill)
            rageFill.BgColor=isWeiYan?WeiYanUltimateSettings.RageColor:WarGodAuraSettings.Accent;
        _rageBar.Value=_actor.IsUltimateActive?_actor.UltimateRemaining/WarGodSettings.Duration*WarGodSettings.MaxRage:_actor.Rage;
        float cooldown=_actor.GetCooldownRemaining(_actor.Definition.SpecialSkill);
        if(cooldown>0)_thunderButton.Text=string.Format(BattleSettings.CooldownFormat,_thunderButton.Text,cooldown);
        _attackButton.Disabled=_paused || _actor.IsDefeated || _actor.IsCombatLocked || _actor.Definition.Skills.Count==0;
        _heavyButton.Visible=!_actor.IsMounted && _actor.SupportsHeavyAttack;
        _heavyButton.Text=_actor.IsChargeReady?HeavyAttackSettings.ChargedLabel:_actor.IsChargingHeavy?string.Format(HeavyAttackSettings.ChargingLabel,_actor.HeavyChargeRatio*HeavyAttackSettings.PercentScale):HeavyAttackSettings.HeavyLabel;
        _heavyButton.Disabled=_paused || _actor.IsDefeated || (!_actor.IsChargingHeavy && !_actor.IsActing && _actor.IsCombatLocked);
        _guardButton.Visible=!_actor.IsMounted;
        _guardButton.Text=_actor.IsGuarding?GuardSettings.GuardingLabel:GuardSettings.GuardLabel;
        _guardButton.Disabled=_paused || _actor.IsDefeated || (!_actor.IsGuarding && _actor.IsCombatLocked);
        _thunderButton.Disabled=_paused || _actor.IsDefeated || _actor.IsCombatLocked || _actor.IsActing || cooldown>0 || _actor.GetSkill(_actor.Definition.SpecialSkill)==null;
        if(_aiButton!=null)
        {
            _aiButton.Text=OpponentEnabled?BattleSettings.AiOn:BattleSettings.AiOff;
            _aiHelp.Text=_armyMode?ArmySettings.Help:_actor.IsMounted?MountedCombatSettings.CombatHelp:BattleSettings.Help;
        }
        _skinButton.Disabled=_actor.Definition.DefaultSkin==null;
        _characterSubtitle.Text=isWeiYan?W.Subtitle:PreviewSubtitle;
        _status.Text+=C.StatusSeparator+string.Format(BattleSettings.HealthFormat,_actor.Definition.DisplayName,Mathf.Ceil(_actor.Health),_actor.Definition.MaxHealth);
        if(_actor.IsDefeated)_status.Text+=C.StatusSeparator+BattleSettings.Defeated;
        if(isWeiYan)_status.Text=_status.Text.Replace(CharacterAppearance.BaseLabel,W.Appearance).Replace(WalkingStatus,W.WalkStatus);
        UpdateRidingControls();UpdateHorseStats();
    }
}
