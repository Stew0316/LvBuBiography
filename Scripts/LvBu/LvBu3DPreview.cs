using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using C = LvBuBiography.LvBuCourtyard;
using D = LvBuBiography.CharacterDefaults;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

// 从 Three Kingdoms 的三维预览迁入；保留原始蒙皮动画与镜头，接入本项目技能。
public partial class LvBu3DPreview : Node3D
{
    [Export] public CharacterDefinition CharacterOverride { get; set; }
    [Export] public string PreviewSubtitle { get; set; } = CharacterAppearance.Subtitle;
    [Export] public string SlashLabel { get; set; } = C.Slash;
    [Export] public string WalkingStatus { get; set; } = C.WalkStatus;
    [Export] public string SlashingStatus { get; set; } = C.AttackStatus;
    [Export] public string LightningStatus { get; set; } = C.ThunderStatus;
    [Export] public string HelpText { get; set; } = CharacterAppearance.Help;
    [Export] public bool StartNear { get; set; }
    private Node3D _courtyardStage;
    private CharacterActor _actor;
    private Camera3D _camera;
    private LightningSlash _fx;
    private BladeWave _bladeFx;
    private TrainingDummy _dummy;
    private HorseMount _horse;
    private Label _status;
    private Button _demoButton, _pauseButton, _slowButton;
    private Button _zoomButton, _orbitButton, _resetButton;
    private OptionButton _languagePicker;
    private Button _skinButton;
    private Button _sweepButton, _dashButton, _heavyButton, _guardButton;
    private Button _turnSlashButton;
    private Button _groundCleaveButton, _zyChargeButton, _zyWhirlButton, _dodgeButton;
    private float _hitShake;
    private Label _helpLabel;
    private Button _ultimateButton;
    private ProgressBar _rageBar;
    private float _ultimateShake, _ultimateShakeStrength;
    private readonly List<ShaderMaterial> _flags = new();
    private bool _demo, _paused, _slow;
    private float _demoTime, _stageClock;
    private float _cameraYaw=C.CameraYaw, _zoom=C.CameraSize;
    private int _demoAttack=-1, _attacks, _thunders, _trailSamples, _impacts;

    // 装入演武院、武将、士卒展示和调试验证入口。
    public override void _Ready()
    {
        Localization.EnsureInitialized();
        GetNodeOrNull<Node>(C.PreviewNode)?.Free();
        GetWindow().Title=Localization.Tr(L.WindowTitle);
        GetWindow().ContentScaleSize=C.Window;GetWindow().Size=C.Window;
        var stage=GD.Load<PackedScene>(C.StagePath).Instantiate<Node3D>();AddChild(stage);
        _courtyardStage=stage;
        foreach(var mesh in Descendants(stage).OfType<MeshInstance3D>())
            if(mesh.MaterialOverride is ShaderMaterial material && material.Shader!=null && material.Shader.Code.Contains(C.WindParameter))_flags.Add(material);
        var world=Descendants(stage).OfType<WorldEnvironment>().FirstOrDefault();
        if(world?.Environment!=null){world.Environment.GlowEnabled=true;world.Environment.GlowIntensity=C.GlowIntensity;}
        _horse=GetNodeOrNull<HorseMount>(HorseRunSettings.NodePath);
        _soldiers=GetNodeOrNull<SoldierDisplay>(SoldierSettings.Display);
        _horse?.ResetMount(waitForCall:true);
        BuildActor();BuildWeiYan();BuildZhaoYun();BuildCamera();BuildInterface();
        Localization.LanguageChanged+=RefreshLocalizedUi;
        _dummy=GD.Load<PackedScene>(TrainingDummySettings.ScenePath).Instantiate<TrainingDummy>();
        _dummy.Name=TrainingDummySettings.NodeName;_dummy.Position=DummyStart;AddChild(_dummy);
        _fx=new LightningSlash();AddChild(_fx);
        _bladeFx=new BladeWave {Name=BladeWaveSettings.NodeName};AddChild(_bladeFx);
        if(StartNear){_zoom=C.NearSize;UpdateCamera();}
        if(OS.GetCmdlineUserArgs().Contains(CharacterAppearance.StartBaseArg))
        {ToggleSkin();_zoom=C.NearSize;UpdateCamera();}
        SetupModularValidation();
        SetupFarmerValidation();
        SetupValidation();
        SetupRunValidation();
        SetupComboValidation();
        SetupIdlePoseValidation();
        SetupWeiYanValidation();
        SetupWeiYanCombatValidation();
        SetupBattleValidation();
        SetupSkillsValidation();
        SetupUltimateValidation();
        SetupWeiYanSkillsValidation();
        SetupCombatFeedbackValidation();
        SetupWolfUltimateValidation();
        SetupDodgeValidation();
        SetupGourdValidation();
        SetupRidingValidation();
        SetupMountedCombatValidation();
        SetupMountedImpactValidation();
        SetupMountedFallValidation();
        SetupHorseCallValidation();
        SetupCavalryValidation();
        SetupPostureValidation();
        SetupPhase2Validation();
        SetupPhase3Validation();
        SetupPhase4Validation();
        SetupPhase5Validation();
        SetupPhase6Validation();
        SetupPhase7Validation();
        SetupPhase8Validation();
        SetupLvBuKitValidation();
        SetupLocalizationValidation();
    }

    // 节点离树时取消语言切换、成长、环境与增援事件监听并落盘未保存的成长进度。
    public override void _ExitTree()
    {
        Localization.LanguageChanged -= RefreshLocalizedUi;
        CleanupProgressionEvents();
        if (_environment != null) _environment.EnvironmentChanged -= RefreshEnvironmentUi;
        if (_reinforcements != null) _reinforcements.WaveTriggered -= OnReinforcementWaveTriggered;
        if (GodotObject.IsInstanceValid(_lvBu)) _lvBu.BindProgression(null);
    }

    // 切换语言后即时刷新窗口标题、面板按钮、下拉框与所有 HUD 文案。
    private void RefreshLocalizedUi()
    {
        GetWindow().Title=Localization.Tr(L.WindowTitle);
        Localization.SyncLanguagePicker(_languagePicker);
        if(_arenaTitle!=null)_arenaTitle.Text=Localization.Tr(_armyMode?L.ArmyTitle:L.CourtyardTitle);
        if(_zoomButton!=null)_zoomButton.Text=Localization.Tr(L.CourtyardZoom);
        if(_orbitButton!=null)_orbitButton.Text=Localization.Tr(L.CourtyardOrbit);
        if(_resetButton!=null)_resetButton.Text=Localization.Tr(L.CourtyardReset);
        if(_switchButton!=null)_switchButton.Text=Localization.Tr(L.WeiYanSwitchButton);
        RefreshLocalizedArmies();
        RefreshLocalizedMultiGeneral();
        RefreshLocalizedSoldiers();
        RefreshLocalizedCavalry();
        RefreshLocalizedGourd();
        RefreshLocalizedProgression();
        RefreshLocalizedEnvironment();
        RefreshLocalizedHud();
        UpdateStatusAndButtons();
    }

    // 按当前角色状态、演武模式和语言刷新状态栏与底部控制按钮文字。
    private void UpdateStatusAndButtons()
    {
        if(_status==null || _actor==null)return;
        bool isWeiYan=_actor==_weiYan;
        bool isZhaoYun=_actor==_zhaoYun;
        string separator=Localization.Tr(L.CourtyardStatusSeparator);
        string skinLabel=_actor.EquippedSkin!=null
            ? Localization.TrText(_actor.EquippedSkin.DisplayName)
            : Localization.Tr(isZhaoYun?L.ZhaoYunAppearance:isWeiYan?L.WeiYanAppearance:L.AppearanceBase);
        string walkLabel=isZhaoYun?Localization.Tr(L.ZhaoYunWalkStatus):isWeiYan?Localization.Tr(L.WeiYanWalkStatus):Localization.TrText(WalkingStatus);
        string attackStatus=string.IsNullOrEmpty(_actor.ActiveSkill?.DisplayName)
            ? Localization.TrText(SlashingStatus)
            : Localization.TrText(_actor.ActiveSkill.DisplayName);
        _status.Text=string.Join(separator,
            skinLabel,
            _paused?Localization.Tr(L.CourtyardStatusPaused)
                :_actor.IsPostureBroken?Localization.Tr(L.PostureBrokenStatus)
                :_actor.IsGuarding?Localization.Tr(L.GuardGuardingStatus)
                :_actor.IsChargeReady?Localization.Tr(L.HeavyChargedStatus)
                :_actor.IsChargingHeavy?Localization.Tr(L.HeavyChargingStatus)
                :_actor.IsDodging?Localization.Tr(L.DodgeStatus)
                :_actor.IsActing?(_actor.ActiveSkill?.Lightning==true?Localization.TrText(LightningStatus):attackStatus)
                :_actor.IsRunning?Localization.Tr(L.CourtyardStatusRun)
                :_actor.IsWalking?walkLabel
                :Localization.Tr(L.CourtyardStatusIdle),
            Localization.Tr(_demo?L.CourtyardStatusDemo:L.CourtyardStatusManual),
            Localization.Tr(_slow?L.CourtyardStatusSlow:L.CourtyardNormal));
        if(_actor.IsMounted && GodotObject.IsInstanceValid(_actor.Mount))_status.Text=string.Join(separator,
            Localization.Tr(L.RidingStatusPrefix)+_actor.Mount.StateLabel,
            _paused?Localization.Tr(L.CourtyardStatusPaused)
                :_actor.IsPostureBroken?Localization.Tr(L.PostureBrokenStatus)
                :Localization.Tr(L.CourtyardStatusManual),
            Localization.Tr(_slow?L.CourtyardStatusSlow:L.CourtyardNormal));
        if(_actor.IsRecoveringFromFall)_status.Text=string.Join(separator,
            Localization.Tr(_actor.FallPhase switch
            {
                MountFallPhase.Airborne=>L.MountedFallFalling,
                MountFallPhase.Rising=>L.MountedFallRising,
                _=>L.MountedFallGrounded
            }),
            Localization.Tr(_paused?L.CourtyardStatusPaused:_slow?L.CourtyardStatusSlow:L.CourtyardNormal));
        _skinButton.Text=Localization.Tr(_actor.EquippedSkin==null?L.AppearanceEquipArmor:L.AppearanceRemoveArmor);
        UpdateCharacterControls();
        _demoButton.Text=Localization.Tr(_demo?L.CourtyardDemoOn:L.CourtyardDemoOff);
        _pauseButton.Text=Localization.Tr(_paused?L.CourtyardResume:L.CourtyardPause);
        _slowButton.Text=Localization.Tr(_slow?L.CourtyardNormal:L.CourtyardSlow);
        if(_progressionBadge!=null)_progressionBadge.Visible=_combatHud==null && !_duel && !_demo;
    }
    partial void SetupLocalizationValidation();
    partial void SetupLvBuKitValidation();
    partial void SetupPhase8Validation();
    partial void SetupPhase7Validation();
    partial void SetupPhase6Validation();
    partial void SetupPhase5Validation();
    partial void SetupPhase4Validation();
    partial void SetupPhase3Validation();
    partial void SetupPhase2Validation();
    partial void SetupPostureValidation();
    partial void SetupValidation();
    partial void SetupMountedImpactValidation();
    partial void SetupMountedFallValidation();
    partial void SetupHorseCallValidation();
    partial void SetupModularValidation();
    partial void SetupFarmerValidation();
    partial void SetupRunValidation();
    partial void SetupComboValidation();
    partial void SetupIdlePoseValidation();
    partial void SetupWeiYanValidation();
    partial void SetupWeiYanCombatValidation();
    partial void SetupBattleValidation();
    partial void SetupSkillsValidation();
    partial void SetupUltimateValidation();
    partial void SetupWeiYanSkillsValidation();
    partial void SetupCombatFeedbackValidation();
    partial void SetupWolfUltimateValidation();
    partial void SetupDodgeValidation();
    partial void SetupGourdValidation();

    // 创建主控角色并连接技能、命中与破防反馈。
    private void BuildActor()
    {
        _actor=GD.Load<PackedScene>(D.BaseScene).Instantiate<CharacterActor>();
        _actor.Definition=CharacterOverride??GD.Load<CharacterDefinition>(C.CharacterPath);_actor.Position=C.Start;AddChild(_actor);
        if(_actor.Definition.DefaultMount!=null)_horse?.EquipProfile(_actor.Definition.DefaultMount);
        _actor.SetHeading(C.Heading);
        _actor.FillArenaRage();
        var player=_actor;
        _actor.TrailSampled+=(inner,tip)=>{if(!player.IsUltimateSequence)_fx.AddTrail(inner,tip);_trailSamples++;};
        _actor.SkillImpacted+=(skill,point)=>
        {
            if(skill.Id==WeiYanUltimateSettings.SkillId)return;
            bool ultimate=skill.Id==WarGodSettings.AwakenId || skill.Id==WarGodSettings.FinishId;
            bool earthshaker=skill.Id==LvBuSkillSettings.EarthshakerId;
            if((!player.IsMounted || player.IsMountedCasting) && !ultimate && !earthshaker && (skill.Lightning || !player.IsUltimateActive))_fx.Strike(point,skill.Lightning,skill.ShowImpactRing);
            if(earthshaker && player==_actor)TriggerCombatKick(HalberdEarthshakerSettings.CameraKick);
            if(ultimate && player==_actor){_ultimateShake=WarGodSettings.ShakeLife;_ultimateShakeStrength=skill.Id==WarGodSettings.FinishId?WarGodSettings.FinishCameraKick:WarGodSettings.CameraKick;}
            _impacts++;
        };
        _actor.SkillStarted+=skill=>{_attacks++;if(skill.Lightning)_thunders++;};
        _actor.HitLanded+=OnCombatHit;
        _actor.PostureBroken+=OnPostureBreak;
        _actor.GrievousLanded+=OnGrievousLanded;
        _actor.PerfectParried+=_=>TriggerCombatKick(GuardSettings.ParryShake);
        _actor.WeaponClashed+=_=>TriggerCombatKick(GuardSettings.ClashShake);
    }
    // 复用演武场震屏时钟，破防时保留正在播放的更强冲击。
    private void OnPostureBreak() => TriggerCombatKick(PosturePresentation.Shake);
    // 专属重创命中时触发比破防更强的震屏。
    private void OnGrievousLanded(CharacterActor victim) => TriggerCombatKick(GrievousSettings.Shake);
    // 触发短暂横向震屏用于破防、完美格挡与拼刀等关键交锋反馈。
    private void TriggerCombatKick(float strength)
    {
        _ultimateShakeStrength=_ultimateShake>0?Mathf.Max(_ultimateShakeStrength,strength):strength;
        _ultimateShake=WarGodSettings.ShakeLife;
    }
    // 统计受控武将的士卒命中与敌将连击，保留原有重击震屏。
    private void OnCombatHit(DamageInfo hit)
    {
        if(hit.Attacker==_actor && hit.Defender is SoldierCombatant unit)CountSoldierHit(unit);
        NotifyHudComboHit(hit);
        if(hit.Weight==ImpactWeight.Heavy && (hit.Attacker==_actor || hit.Defender==_actor))
            _hitShake=HitFeedbackSettings.CameraLife;
    }
    // 递归遍历节点及其所有后代节点。
    private static IEnumerable<Node> Descendants(Node node)
    {
        yield return node;
        foreach(Node child in node.GetChildren())foreach(Node found in Descendants(child))yield return found;
    }
    // 创建演武场正交摄像机并初始化视角。
    private void BuildCamera()
    {
        _camera=new Camera3D {Current=true,Projection=Camera3D.ProjectionType.Orthogonal,Near=C.CameraNear,Far=C.CameraFar};
        AddChild(_camera);UpdateCamera();
    }
    // 演武跟随武将，混战向敌将偏移少许，双骑对练保留中点镜头。
    private void UpdateCamera()
    {
        float yaw=Mathf.DegToRad(_cameraYaw),pitch=Mathf.DegToRad(C.CameraPitch);
        Vector3 focus=_zoom<C.FollowThreshold || _duel?_actor.Position+C.CloseFocus:
            _soldiers!=null?_actor.Position+SoldierGroupSettings.CameraOffset:C.CameraFocus;
        if(_actor.IsMounted)focus=(_actor.GlobalPosition+C.CloseFocus).Lerp(_horse.GlobalPosition+RidingSettings.CameraFocus,_horse.SeatedBlend);
        if(_actor.IsRecoveringFromFall)focus=_actor.FallCameraFocus(focus);
        if((_armyMode || _multiGeneralMode) && _zoom>=C.FollowThreshold)
            focus+=((ActiveEnemyGeneralCentroid()-_lvBu.CombatOrigin).Slide(Vector3.Up)*ArmySettings.CameraLead).LimitLength(ArmySettings.MaxLead);
        if(_duel && _zoom>=C.FollowThreshold)
        {
            var enemy=_weiYan.IsMounted?_enemyHorse.GlobalPosition+RidingSettings.CameraFocus:_weiYan.GlobalPosition+C.CloseFocus;
            if(_weiYan.IsRecoveringFromFall)enemy=_weiYan.FallCameraFocus(enemy);
            focus=focus.Lerp(enemy,D.Half);
        }
        _camera.Position=focus+new Vector3(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch))*C.CameraDistance;
        _camera.Size=_zoom;_camera.LookAt(focus);
    }
    // 发起当前角色的普攻连击或战前装备的主动绝技。
    private void Attack(bool thunder=false)
    {
        if(_paused)return;
        if(thunder)_actor.TryUseSkill(_actor.ActiveSpecialSkillId);
        else if(_actor.Definition.BasicCombo.Count>0)_actor.TryUseBasicAttack();
        else _actor.TryUseSkill(C.SlashSkill);
    }
    // 释放当前主控角色的觉醒大招。
    private void UseUltimate()
    {
        if(_paused)return;
        _demo=false;_actor.TryUseUltimate();
    }
    // 释放指定的普通主动技能，骑乘横扫时改用马上强攻。
    private void UseOrdinarySkill(string id)
    {
        if(_actor.IsMounted && id==LvBuSkillSettings.SweepId){UseMountedStrongAttack();return;}
        if(_paused)return;
        _demo=false;
        _actor.TryUseSkill(id);
    }
    // 重开当前玩法，切换到演示或双骑时退出阵营混战。
    private void ResetActor(bool demo)
    {
        if(demo || _duel) { LeaveArmies(); _multiGeneralMode=false; }
        _horse?.ResetMount(waitForCall:true);_enemyHorse?.ResetMount(waitForCall:true);
        _actor.ResetActor(C.Start,C.Heading);
        ResetCompanion();ResetDuel(demo);
        _soldiers?.SetBattle(_lvBu,_multiGeneralMode && _zhaoYun!=null ? _zhaoYun : _weiYan,_armyMode);
        _soldiers?.ResetPatrol(_duel);
        SetupMultiGeneralEncounter();
        ResetEnvironmentProps();
        ResetArmyHud();
        _actor.FillArenaRage();_lvBu?.FillArenaRage();_weiYan?.FillArenaRage();_zhaoYun?.FillArenaRage();
        _ultimateShake=0;
        _hitShake=0;
        _dummy.ResetFeedback();
        _dummy.Position=DummyStart;
        _demo=demo;_demoTime=0;_demoAttack=-1;_paused=false;_slow=false;
        ResetScore();
        ResetCombatHud();
        _cameraYaw=_duel?CavalrySettings.CameraYaw:_armyMode?ArmySettings.CameraYaw:C.CameraYaw;_zoom=C.CameraSize;UpdateCamera();_fx.Clear();_bladeFx.Clear();_zhaoYunFx?.Clear();
    }
    // 判断两个按键中是否至少有一个当前被按下。
    private static bool Down(Key a,Key b)=>Input.IsPhysicalKeyPressed(a)||Input.IsPhysicalKeyPressed(b);
    // 读取键盘方向输入并返回二维移动轴向量。
    private static Vector2 ReadMoveAxes()=>new((Down(Key.D,Key.Right)?1:0)-(Down(Key.A,Key.Left)?1:0),(Down(Key.S,Key.Down)?1:0)-(Down(Key.W,Key.Up)?1:0));
    // 按当前摄像机水平朝向将输入轴转换为世界空间移动方向。
    private Vector3 MoveDirection(Vector2 axes)
    {
        if(axes.LengthSquared()<=0)return Vector3.Zero;
        Vector3 right=_camera.GlobalBasis.X,down=_camera.GlobalBasis.Z;right.Y=down.Y=0;
        return (right.Normalized()*axes.X+down.Normalized()*axes.Y).Normalized();
    }
    // 朝当前输入方向触发闪避动作。
    private void UseDodge()
    {
        if(_paused)return;
        _demo=false;_actor.TryDodge(MoveDirection(ReadMoveAxes()));
    }
    // 同步暂停或恢复角色音效、特效节点和训练木人桩时钟。
    private void ApplyCombatFreezeState(bool frozen, float rate)
    {
        _actor?.PauseCombatAudio(frozen);
        Companion?.PauseCombatAudio(frozen);
        _zhaoYun?.PauseCombatAudio(frozen);
        var mode = frozen ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
        if (_fx != null) { _fx.ProcessMode = mode; _fx.PlaybackRate = rate; }
        if (_bladeFx != null) { _bladeFx.ProcessMode = mode; _bladeFx.PlaybackRate = rate; }
        if (_zhaoYunFx != null) { _zhaoYunFx.ProcessMode = mode; _zhaoYunFx.PlaybackRate = rate; }
        if (_dummy != null) { _dummy.ProcessMode = ProcessModeEnum.Inherit; _dummy.PlaybackRate = frozen ? 0f : rate; }
    }

    // 同步武将和士卒的战斗时钟、架势状态与震屏，混战结束后只播放收招和退场。
    public override void _PhysicsProcess(double delta)
    {
        if(_actor?.Animator==null)return;
        float rate=_slow?C.SlowRate:1;
        if(_viewSoldiers){ApplyCombatFreezeState(true,rate);_soldiers.Advance((float)delta,true);return;}
        AdvanceProgressionToast((float)delta);
        if(_progressionOpen){ApplyCombatFreezeState(true,rate);SyncEnvironmentPanelVisibility();return;}
        if (BattleEnded) { AdvanceResult((float)delta); return; }
        ApplyCombatFreezeState(_paused,rate);
        float dt=(float)delta;
        var input=ReadMoveAxes();
        if(input.LengthSquared()>0)_demo=false;
        if(_soldierAiButton!=null)_soldierAiButton.Disabled=_duel;
        AdvanceScore(_paused?0:dt*rate);
        if(!_duel && !_paused)_soldiers?.Advance(dt*rate,false,_demo?null:_actor);
        SyncEnvironmentPanelVisibility();
        if(!_paused)
        {
            Vector3 direction=Vector3.Zero;
            if(_demo)
            {
                _demoTime+=dt*rate;float phase=_demoTime%C.DemoLength;
                if(phase>=C.DemoMoveStart && phase<C.DemoMoveEnd)direction=C.DemoDirection;
                if(phase>=C.DemoReturnStart && phase<C.DemoReturnEnd)direction=-C.DemoDirection;
                var attackTimes=_actor==_zhaoYun?ZhaoYunSettings.DemoAttackTimes:_actor==_weiYan?WeiYanSettings.DemoAttackTimes:_actor.Definition.BasicCombo.Count>0?C.DemoAttackTimes:C.SingleDemoAttackTimes;
                var headings=_actor==_zhaoYun?ZhaoYunSettings.DemoHeadings:_actor==_weiYan?WeiYanSettings.DemoHeadings:_actor.Definition.BasicCombo.Count>0?C.DemoHeadings:C.SingleDemoHeadings;
                for(int i=0;i<attackTimes.Length;i++)
                {
                    int marker=(int)(_demoTime/C.DemoLength)*attackTimes.Length+i;
                    if(phase>=attackTimes[i] && marker>_demoAttack)
                    {_demoAttack=marker;_actor.SetHeading(headings[i]);Attack(i==attackTimes.Length-1);}
                }
            }
            else if(input.LengthSquared()>0)
            {
                direction=MoveDirection(input);
            }
            _horse?.Simulate(dt,_actor.IsMounted?direction:Vector3.Zero,Input.IsPhysicalKeyPressed(Key.Shift),Input.IsPhysicalKeyPressed(RidingSettings.WalkKey),rate);
            _actor.Simulate(dt,direction,Input.IsPhysicalKeyPressed(Key.Shift),rate);
            SimulateCompanion(dt,rate);

            _stageClock+=dt*rate;
            foreach(var flag in _flags)flag.SetShaderParameter(C.WindParameter,_stageClock);
            AdvanceEnvironment(dt*rate);
        }
        AdvanceCombatHud(_paused?0f:dt*rate);
        if(!_paused)_ultimateShake=Mathf.Max(0,_ultimateShake-dt*rate);
        UpdateCamera();
        if(_ultimateShake>0)
            _camera.Position+=_camera.GlobalBasis.X*(Mathf.Sin(_ultimateShake*WarGodSettings.ShakeFrequency)*_ultimateShakeStrength*_ultimateShake/WarGodSettings.ShakeLife);
        if(!_paused)_hitShake=Mathf.Max(0,_hitShake-dt*rate);
        if(_hitShake>0)_camera.Position+=_camera.GlobalBasis.Y*(Mathf.Sin(_hitShake*HitFeedbackSettings.CameraFrequency)*HitFeedbackSettings.CameraStrength*_hitShake/HitFeedbackSettings.CameraLife);
        if (_armyMode) RefreshArmies();
        UpdateStatusAndButtons();
    }
    // M 切换阵营混战，结算时仅允许重开、返回和退出。
    public override void _UnhandledInput(InputEvent input)
    {
        if(_progressionOpen)
        {
            if(input is InputEventKey {Pressed:true,Echo:false} modalKey &&
               (modalKey.PhysicalKeycode==ProgressionSettings.ToggleKey || modalKey.PhysicalKeycode==Key.Escape))
                SetProgressionPanelVisible(false);
            return;
        }
        if (!_viewSoldiers && _soldiers!=null && input is InputEventKey {Pressed:true,Echo:false} mode &&
            mode.PhysicalKeycode==ArmySettings.Toggle) { ToggleArmies();return; }
        if(BattleEnded)
        {
            if(input is InputEventKey {Pressed:true,Echo:false} end)
            {
                if(end.PhysicalKeycode==Key.R)ResetActor(false);
                if(end.PhysicalKeycode==Key.Escape)GetTree().Quit();
            }
            return;
        }
        if(_soldiers!=null && input is InputEventKey {Pressed:true,Echo:false} viewKey &&
           (viewKey.PhysicalKeycode==SoldierSettings.ViewKey || (_viewSoldiers && viewKey.PhysicalKeycode==Key.Escape)))
        {ToggleSoldiers();return;}
        if(_viewSoldiers)return;
        if(input is InputEventKey heavyRelease && !heavyRelease.Pressed && heavyRelease.PhysicalKeycode==HeavyAttackSettings.HeavyKey)
        {if(!_paused && !_actor.IsMounted)_actor.ReleaseHeavyAttack();return;}
        if(input is InputEventKey guardRelease && !guardRelease.Pressed && guardRelease.PhysicalKeycode==GuardSettings.GuardKey)
        {_actor.EndGuard();return;}
        if(input is InputEventKey key && key.Pressed && !key.Echo)
        {
            if(_actor.IsMounted && (key.PhysicalKeycode==MountedAttackSettings.StrongKey || key.PhysicalKeycode==HeavyAttackSettings.HeavyKey)){UseMountedStrongAttack();return;}
            if(key.PhysicalKeycode==HeavyAttackSettings.HeavyKey){if(!_paused){_demo=false;_actor.BeginHeavyAttack();}return;}
            if(key.PhysicalKeycode==GuardSettings.GuardKey){if(!_paused && !_actor.IsMounted){_demo=false;_actor.BeginGuard();}return;}
            if(key.PhysicalKeycode==RidingSettings.InteractKey){ToggleMount();return;}
            if(key.PhysicalKeycode==BattleSettings.AiKey){ToggleAi();return;}
            if(_soldiers!=null && key.PhysicalKeycode==SoldierAiSettings.Toggle){ToggleSoldierAi();return;}
            if(key.PhysicalKeycode==CavalrySettings.DuelKey){ToggleDuel();return;}
            if(key.PhysicalKeycode==MultiGeneralSettings.ToggleKey){ToggleMultiGeneralMode();return;}
            if(key.PhysicalKeycode==ProgressionSettings.ToggleKey){ToggleProgressionPanel();return;}
            if(key.PhysicalKeycode==EnvironmentSettings.TogglePanelKey){ToggleEnvironmentPanel();return;}
            if(key.PhysicalKeycode==EnvironmentSettings.TeleportFieldKey){ToggleTerrainFieldTeleport();return;}
            if(key.PhysicalKeycode==WeiYanSettings.SwitchKey){SwitchCharacter();return;}
            if(key.PhysicalKeycode==WeiYanSkillSettings.TurnSlashKey && _actor.GetSkill(WeiYanSkillSettings.TurnSlashId)!=null){UseOrdinarySkill(WeiYanSkillSettings.TurnSlashId);return;}
            if(key.PhysicalKeycode==WeiYanSkillSettings.GroundCleaveKey && _actor.GetSkill(WeiYanSkillSettings.GroundCleaveId)!=null){UseOrdinarySkill(WeiYanSkillSettings.GroundCleaveId);return;}
            if(key.PhysicalKeycode==ZhaoYunUltimateSettings.DragonChargeKey && _actor.GetSkill(ZhaoYunUltimateSettings.DragonChargeId)!=null){UseOrdinarySkill(ZhaoYunUltimateSettings.DragonChargeId);return;}
            if(key.PhysicalKeycode==ZhaoYunUltimateSettings.WhirlSweepKey && _actor.GetSkill(ZhaoYunUltimateSettings.WhirlSweepId)!=null){UseOrdinarySkill(ZhaoYunUltimateSettings.WhirlSweepId);return;}
            if(key.PhysicalKeycode==LvBuSkillSettings.SweepKey){UseOrdinarySkill(LvBuSkillSettings.SweepId);return;}
            if(key.PhysicalKeycode==LvBuSkillSettings.DashKey){UseOrdinarySkill(LvBuSkillSettings.DashId);return;}
            if(key.PhysicalKeycode==LvBuSkillSettings.ThunderKey){_demo=false;Attack(true);return;}
            if(key.PhysicalKeycode==WarGodSettings.Key){UseUltimate();return;}
            if(key.PhysicalKeycode==DodgeSettings.Key){UseDodge();return;}
            if(key.PhysicalKeycode==GourdSettings.Key){UseGourd();return;}
            if(HandleCombatHudHotkeys(key.PhysicalKeycode))return;
            switch(key.PhysicalKeycode)
            {
                case Key.J:_demo=false;Attack();break;
                case Key.P:_paused=!_paused;break;
                case Key.R:ResetActor(false);break;
                case Key.Tab:_demo=!_demo;if(_demo)ResetActor(true);break;
                case Key.B:ToggleSkin();break;
                case Key.Escape:GetTree().Quit();break;
            }
        }
        if(input is InputEventMouseButton mouse)
        {
            if(mouse.ButtonIndex==MouseButton.Left && mouse.Pressed){_demo=false;Attack();}
            if(mouse.ButtonIndex==HeavyAttackSettings.HeavyMouse)
            {
                if(mouse.Pressed)
                {
                    if(_actor.IsMounted)UseMountedStrongAttack();
                    else if(!_paused){_demo=false;_actor.BeginHeavyAttack();}
                }
                else if(!_paused && !_actor.IsMounted)_actor.ReleaseHeavyAttack();
            }
        }
    }
    // 创建绑定共享跨语言字体的控件主题。
    private static Theme ChineseTheme(int size)=>Localization.CreateTheme(size);
    // 创建双方武将生命与架势条、战绩、语言切换和控制面板，混战时可收起坐骑与对练设置。
    private void BuildInterface()
    {
        var canvas=new CanvasLayer();AddChild(canvas);
        var root=new Control {MouseFilter=Control.MouseFilterEnum.Ignore};canvas.AddChild(root);root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if(_soldiers!=null)root.AddChild(new SoldierHealthBars {Name=SoldierSettings.BarsName,
            Soldiers=_soldiers,Camera=_camera,MouseFilter=Control.MouseFilterEnum.Ignore});
        if(_lvBu!=null)root.AddChild(new CharacterHealthBar {Name=PosturePresentation.PlayerBar,Actor=_lvBu,Camera=_camera,ControlledActor=()=>_actor});
        if(_weiYan!=null)root.AddChild(new CharacterHealthBar {Name=BattleSettings.HealthBarNode,Actor=_weiYan,Camera=_camera,ControlledActor=()=>_actor});
        BuildZhaoYunHud(root);
        var titlePanel=new PanelContainer {Position=C.TitlePosition,MouseFilter=Control.MouseFilterEnum.Ignore};root.AddChild(titlePanel);
        _legacyTitlePanel=titlePanel;
        titlePanel.AddThemeStyleboxOverride(C.PanelStyle,new StyleBoxFlat {BgColor=C.TitlePanel,ContentMarginLeft=C.BodySize,ContentMarginRight=C.Margin,ContentMarginTop=C.ButtonGap,ContentMarginBottom=C.MarginY});
        var title=new VBoxContainer();titlePanel.AddChild(title);
        var heading=new HBoxContainer();
        heading.AddThemeConstantOverride(C.Separation,C.ButtonGap);
        title.AddChild(heading);
        _arenaTitle=new Label {Text=Localization.Tr(L.CourtyardTitle),Theme=ChineseTheme(C.TitleSize),Modulate=C.TitleColor,
            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        heading.AddChild(_arenaTitle);
        _languagePicker=Localization.CreateLanguagePicker(C.HelpSize);
        heading.AddChild(_languagePicker);
        if(_soldiers!=null)
        {
            _optionsButton=AddButton(heading,Localization.Tr(L.ArmyExpand),ToggleArmyOptions);
            _optionsButton.Hide();
        }
        _characterSubtitle=new Label {Text=Localization.TrText(PreviewSubtitle),Theme=ChineseTheme(C.BodySize),Modulate=C.SubtitleColor};title.AddChild(_characterSubtitle);
        _trainingHelp=new Label {Text=Localization.Tr(L.DummyHelp),Theme=ChineseTheme(C.HelpSize),Modulate=C.HelpColor};
        title.AddChild(_trainingHelp);
        _optionsPanel=new VBoxContainer();
        title.AddChild(_optionsPanel);
        titlePanel.MinimumSizeChanged+=titlePanel.ResetSize;
        if(_weiYan!=null)
        {
            _aiButton=AddButton(_optionsPanel,Localization.Tr(L.BattleAiOn),ToggleAi);
            _aiHelp=new Label {Text=Localization.Tr(L.BattleHelp),Theme=ChineseTheme(C.HelpSize),Modulate=C.HelpColor};
            _optionsPanel.AddChild(_aiHelp);
        }
        BuildHorseStats(_optionsPanel);
        BuildRidingControls(title);
        var panel=new PanelContainer();root.AddChild(panel);panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        _legacyBottomPanel=panel;
        panel.OffsetLeft=C.PanelSide;panel.OffsetRight=-C.PanelSide;panel.OffsetTop=-LvBuSkillSettings.PanelHeight;panel.OffsetBottom=-C.PanelBottom;
        panel.AddThemeStyleboxOverride(C.PanelStyle,new StyleBoxFlat {BgColor=C.Panel,BorderColor=C.BorderColor,BorderWidthTop=C.Border,ContentMarginLeft=C.Margin,ContentMarginRight=C.Margin,ContentMarginTop=C.MarginY,ContentMarginBottom=C.MarginY,CornerRadiusTopLeft=C.Corner,CornerRadiusTopRight=C.Corner});
        var rows=new VBoxContainer();rows.AddThemeConstantOverride(C.Separation,C.RowGap);panel.AddChild(rows);
        var buttons=new HBoxContainer();buttons.AddThemeConstantOverride(C.Separation,C.ButtonGap);rows.AddChild(buttons);
        _demoButton=AddButton(buttons,Localization.Tr(L.CourtyardDemoOn),()=>{_demo=!_demo;if(_demo)ResetActor(true);});
        var skills=new HBoxContainer();skills.AddThemeConstantOverride(C.Separation,C.ButtonGap);rows.AddChild(skills);
        _dodgeButton=AddButton(skills,Localization.Tr(L.DodgeLabel),UseDodge);
        _attackButton=AddButton(skills,Localization.TrText(SlashLabel),()=>{_demo=false;Attack();});
        _heavyButton=new Button {Text=Localization.Tr(L.HeavyLabel),Theme=ChineseTheme(C.BodySize),CustomMinimumSize=C.ButtonMinimum,FocusMode=Control.FocusModeEnum.None};
        _heavyButton.ButtonDown+=()=>{if(!_paused){_demo=false;_actor.BeginHeavyAttack();}};
        _heavyButton.ButtonUp+=()=>{if(!_paused)_actor.ReleaseHeavyAttack();};
        skills.AddChild(_heavyButton);
        _guardButton=new Button {Text=Localization.Tr(L.GuardLabel),Theme=ChineseTheme(C.BodySize),CustomMinimumSize=C.ButtonMinimum,FocusMode=Control.FocusModeEnum.None};
        _guardButton.ButtonDown+=()=>{if(!_paused && !_actor.IsMounted){_demo=false;_actor.BeginGuard();}};
        _guardButton.ButtonUp+=()=>_actor.EndGuard();
        skills.AddChild(_guardButton);
        _turnSlashButton=AddButton(skills,Localization.Tr(L.WeiYanTurnSlashButton),()=>UseOrdinarySkill(WeiYanSkillSettings.TurnSlashId));
        _groundCleaveButton=AddButton(skills,Localization.Tr(L.WeiYanGroundCleaveButton),()=>UseOrdinarySkill(WeiYanSkillSettings.GroundCleaveId));
        _zyChargeButton=AddButton(skills,Localization.Tr(L.ZhaoYunDragonChargeButton),()=>UseOrdinarySkill(ZhaoYunUltimateSettings.DragonChargeId));
        _zyWhirlButton=AddButton(skills,Localization.Tr(L.ZhaoYunWhirlSweepButton),()=>UseOrdinarySkill(ZhaoYunUltimateSettings.WhirlSweepId));
        _sweepButton=AddButton(skills,Localization.Tr(L.LvBuSweepButton),()=>UseOrdinarySkill(LvBuSkillSettings.SweepId));
        _dashButton=AddButton(skills,Localization.Tr(L.LvBuDashButton),()=>UseOrdinarySkill(LvBuSkillSettings.DashId));
        _thunderButton=AddButton(skills,Localization.Tr(L.LvBuThunderButton),()=>{_demo=false;Attack(true);});
        _ultimateButton=AddButton(skills,Localization.Tr(L.WarGodReady),UseUltimate);
        _rageBar=new ProgressBar {MaxValue=WarGodSettings.MaxRage,ShowPercentage=false,CustomMinimumSize=WarGodSettings.RageBarSize,MouseFilter=Control.MouseFilterEnum.Ignore,SizeFlagsVertical=Control.SizeFlags.ShrinkCenter};
        _rageBar.AddThemeStyleboxOverride(WarGodSettings.FillStyle,new StyleBoxFlat {BgColor=WarGodAuraSettings.Accent});
        _rageBar.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle,new StyleBoxFlat {BgColor=C.Panel});skills.AddChild(_rageBar);
        _pauseButton=AddButton(buttons,Localization.Tr(L.CourtyardPause),()=>_paused=!_paused);
        _slowButton=AddButton(buttons,Localization.Tr(L.CourtyardSlow),()=>_slow=!_slow);
        _zoomButton=AddButton(buttons,Localization.Tr(L.CourtyardZoom),()=>{_zoom=_zoom>C.FollowThreshold?C.NearSize:C.CameraSize;UpdateCamera();});
        _orbitButton=AddButton(buttons,Localization.Tr(L.CourtyardOrbit),()=>{_cameraYaw+=C.CameraQuarterTurn;UpdateCamera();});
        _skinButton=AddButton(buttons,Localization.Tr(L.AppearanceRemoveArmor),ToggleSkin);
        _resetButton=AddButton(buttons,Localization.Tr(L.CourtyardReset),()=>ResetActor(false));
        if(_weiYan!=null)_switchButton=AddButton(buttons,Localization.Tr(L.WeiYanSwitchButton),SwitchCharacter);
        BuildMultiGeneralHud(root,buttons);
        if(_soldiers!=null){BuildSoldierControls(canvas,buttons);BuildScore(root);BuildArmyHud(root,buttons);}
        BuildProgression(root);
        BuildEnvironment(_courtyardStage,root);
        _status=new Label {Theme=ChineseTheme(C.BodySize),Modulate=C.StatusColor};rows.AddChild(_status);
        _helpLabel=new Label {Text=Localization.Tr(L.LvBuHelp),Theme=ChineseTheme(C.HelpSize),Modulate=C.HelpColor};rows.AddChild(_helpLabel);
        BuildGourdHud(root);
        BuildCombatHud(root);
        UpdateStatusAndButtons();
    }
    // 切换当前角色默认皮肤的穿戴或卸下状态。
    private void ToggleSkin(){if(_actor.Definition.DefaultSkin!=null)_actor.EquipSkin(_actor.EquippedSkin==null?_actor.Definition.DefaultSkin:null);}
    // 在指定按钮行中创建统一样式的交互按钮并绑定回调。
    private static Button AddButton(BoxContainer row,string text,Action action)
    {
        var button=new Button {Text=text,Theme=ChineseTheme(C.BodySize),CustomMinimumSize=C.ButtonMinimum,FocusMode=Control.FocusModeEnum.None};
        button.Pressed+=action;row.AddChild(button);return button;
    }
}
