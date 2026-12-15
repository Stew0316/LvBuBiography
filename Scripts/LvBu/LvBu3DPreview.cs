using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using C = LvBuBiography.LvBuCourtyard;
using D = LvBuBiography.CharacterDefaults;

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
    private CharacterActor _actor;
    private Camera3D _camera;
    private LightningSlash _fx;
    private BladeWave _bladeFx;
    private TrainingDummy _dummy;
    private HorseMount _horse;
    private Label _status;
    private Button _demoButton, _pauseButton, _slowButton;
    private Button _skinButton;
    private Button _sweepButton, _dashButton, _heavyButton, _guardButton;
    private Button _turnSlashButton;
    private Button _groundCleaveButton, _dodgeButton;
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
        GetNodeOrNull<Node>(C.PreviewNode)?.Free();
        GetWindow().Title=C.WindowTitle;
        GetWindow().ContentScaleSize=C.Window;GetWindow().Size=C.Window;
        var stage=GD.Load<PackedScene>(C.StagePath).Instantiate<Node3D>();AddChild(stage);
        foreach(var mesh in Descendants(stage).OfType<MeshInstance3D>())
            if(mesh.MaterialOverride is ShaderMaterial material && material.Shader.Code.Contains(C.WindParameter))_flags.Add(material);
        var world=Descendants(stage).OfType<WorldEnvironment>().First();
        world.Environment.GlowEnabled=true;world.Environment.GlowIntensity=C.GlowIntensity;
        _horse=GetNodeOrNull<HorseMount>(HorseRunSettings.NodePath);
        _soldiers=GetNodeOrNull<SoldierDisplay>(SoldierSettings.Display);
        _horse?.ResetMount(waitForCall:true);
        BuildActor();BuildWeiYan();BuildCamera();BuildInterface();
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
    }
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
            if((!player.IsMounted || player.IsMountedCasting) && !ultimate && (skill.Lightning || !player.IsUltimateActive))_fx.Strike(point,skill.Lightning,skill.ShowImpactRing);
            if(ultimate && player==_actor){_ultimateShake=WarGodSettings.ShakeLife;_ultimateShakeStrength=skill.Id==WarGodSettings.FinishId?WarGodSettings.FinishCameraKick:WarGodSettings.CameraKick;}
            _impacts++;
        };
        _actor.SkillStarted+=skill=>{_attacks++;if(skill.Lightning)_thunders++;};
        _actor.HitLanded+=OnCombatHit;
        _actor.PostureBroken+=OnPostureBreak;
        _actor.PerfectParried+=_=>TriggerCombatKick(GuardSettings.ParryShake);
        _actor.WeaponClashed+=_=>TriggerCombatKick(GuardSettings.ClashShake);
    }
    // 复用演武场震屏时钟，破防时保留正在播放的更强冲击。
    private void OnPostureBreak() => TriggerCombatKick(PosturePresentation.Shake);
    // 触发短暂横向震屏用于破防、完美格挡与拼刀等关键交锋反馈。
    private void TriggerCombatKick(float strength)
    {
        _ultimateShakeStrength=_ultimateShake>0?Mathf.Max(_ultimateShakeStrength,strength):strength;
        _ultimateShake=WarGodSettings.ShakeLife;
    }
    // 统计受控武将的士卒命中，保留原有重击震屏。
    private void OnCombatHit(DamageInfo hit)
    {
        if(hit.Attacker==_actor && hit.Defender is SoldierCombatant unit)CountSoldierHit(unit);
        if(hit.Weight==ImpactWeight.Heavy && (hit.Attacker==_actor || hit.Defender==_actor))
            _hitShake=HitFeedbackSettings.CameraLife;
    }
    private static IEnumerable<Node> Descendants(Node node)
    {
        yield return node;
        foreach(Node child in node.GetChildren())foreach(Node found in Descendants(child))yield return found;
    }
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
        if(_armyMode && _zoom>=C.FollowThreshold)
            focus+=((_weiYan.CombatOrigin-_lvBu.CombatOrigin).Slide(Vector3.Up)*ArmySettings.CameraLead).LimitLength(ArmySettings.MaxLead);
        if(_duel && _zoom>=C.FollowThreshold)
        {
            var enemy=_weiYan.IsMounted?_enemyHorse.GlobalPosition+RidingSettings.CameraFocus:_weiYan.GlobalPosition+C.CloseFocus;
            if(_weiYan.IsRecoveringFromFall)enemy=_weiYan.FallCameraFocus(enemy);
            focus=focus.Lerp(enemy,D.Half);
        }
        _camera.Position=focus+new Vector3(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch))*C.CameraDistance;
        _camera.Size=_zoom;_camera.LookAt(focus);
    }
    private void Attack(bool thunder=false)
    {
        if(_paused)return;
        if(thunder)_actor.TryUseSkill(_actor.Definition.SpecialSkill);
        else if(_actor.Definition.BasicCombo.Count>0)_actor.TryUseBasicAttack();
        else _actor.TryUseSkill(C.SlashSkill);
    }
    private void UseUltimate()
    {
        if(_paused)return;
        _demo=false;_actor.TryUseUltimate();
    }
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
        if(demo || _duel) LeaveArmies();
        _horse?.ResetMount(waitForCall:true);_enemyHorse?.ResetMount(waitForCall:true);_dismountBlocked=false;
        _actor.ResetActor(C.Start,C.Heading);
        ResetCompanion();ResetDuel(demo);
        _soldiers?.SetBattle(_lvBu,_weiYan,_armyMode);
        _soldiers?.ResetPatrol(_duel);
        ResetArmyHud();
        _actor.FillArenaRage();_lvBu?.FillArenaRage();_weiYan?.FillArenaRage();
        _ultimateShake=0;
        _hitShake=0;
        _dummy.ResetFeedback();
        _dummy.Position=DummyStart;
        _demo=demo;_demoTime=0;_demoAttack=-1;_paused=false;_slow=false;
        ResetScore();
        _cameraYaw=_duel?CavalrySettings.CameraYaw:_armyMode?ArmySettings.CameraYaw:C.CameraYaw;_zoom=C.CameraSize;UpdateCamera();_fx.Clear();_bladeFx.Clear();
    }
    private static bool Down(Key a,Key b)=>Input.IsPhysicalKeyPressed(a)||Input.IsPhysicalKeyPressed(b);
    private static Vector2 ReadMoveAxes()=>new((Down(Key.D,Key.Right)?1:0)-(Down(Key.A,Key.Left)?1:0),(Down(Key.S,Key.Down)?1:0)-(Down(Key.W,Key.Up)?1:0));
    private Vector3 MoveDirection(Vector2 axes)
    {
        if(axes.LengthSquared()<=0)return Vector3.Zero;
        Vector3 right=_camera.GlobalBasis.X,down=_camera.GlobalBasis.Z;right.Y=down.Y=0;
        return (right.Normalized()*axes.X+down.Normalized()*axes.Y).Normalized();
    }
    private void UseDodge()
    {
        if(_paused)return;
        _demo=false;_actor.TryDodge(MoveDirection(ReadMoveAxes()));
    }
    // 同步武将和士卒的战斗时钟、架势状态与震屏，混战结束后只播放收招和退场。
    public override void _PhysicsProcess(double delta)
    {
        if(_actor?.Animator==null)return;
        if(_viewSoldiers){_soldiers.Advance((float)delta,true);return;}
        if (BattleEnded) { AdvanceResult((float)delta); return; }
        _actor.PauseCombatAudio(_paused);Companion?.PauseCombatAudio(_paused);
        float dt=(float)delta;
        var input=ReadMoveAxes();
        if(input.LengthSquared()>0)_demo=false;
        _fx.ProcessMode=_paused?ProcessModeEnum.Disabled:ProcessModeEnum.Inherit;
        _bladeFx.ProcessMode=_fx.ProcessMode;
        float rate=_slow?C.SlowRate:1;_fx.PlaybackRate=rate;_bladeFx.PlaybackRate=rate;
        if(_soldierAiButton!=null)_soldierAiButton.Disabled=_duel;
        AdvanceScore(_paused?0:dt*rate);
        if(!_duel && !_paused)_soldiers?.Advance(dt*rate,false,_demo?null:_actor);
        _dummy.ProcessMode=ProcessModeEnum.Inherit;_dummy.PlaybackRate=_paused?0:rate;
        if(!_paused)
        {
            Vector3 direction=Vector3.Zero;
            if(_demo)
            {
                _demoTime+=dt*rate;float phase=_demoTime%C.DemoLength;
                if(phase>=C.DemoMoveStart && phase<C.DemoMoveEnd)direction=C.DemoDirection;
                if(phase>=C.DemoReturnStart && phase<C.DemoReturnEnd)direction=-C.DemoDirection;
                var attackTimes=_actor==_weiYan?WeiYanSettings.DemoAttackTimes:_actor.Definition.BasicCombo.Count>0?C.DemoAttackTimes:C.SingleDemoAttackTimes;
                var headings=_actor==_weiYan?WeiYanSettings.DemoHeadings:_actor.Definition.BasicCombo.Count>0?C.DemoHeadings:C.SingleDemoHeadings;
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
        }
        if(!_paused)_ultimateShake=Mathf.Max(0,_ultimateShake-dt*rate);
        UpdateCamera();
        if(_ultimateShake>0)
            _camera.Position+=_camera.GlobalBasis.X*(Mathf.Sin(_ultimateShake*WarGodSettings.ShakeFrequency)*_ultimateShakeStrength*_ultimateShake/WarGodSettings.ShakeLife);
        if(!_paused)_hitShake=Mathf.Max(0,_hitShake-dt*rate);
        if(_hitShake>0)_camera.Position+=_camera.GlobalBasis.Y*(Mathf.Sin(_hitShake*HitFeedbackSettings.CameraFrequency)*HitFeedbackSettings.CameraStrength*_hitShake/HitFeedbackSettings.CameraLife);
        string attackStatus=string.IsNullOrEmpty(_actor.ActiveSkill?.DisplayName)?SlashingStatus:_actor.ActiveSkill.DisplayName;
        _status.Text=string.Join(C.StatusSeparator,_actor.EquippedSkin?.DisplayName??CharacterAppearance.BaseLabel,_paused?C.PausedStatus:_actor.IsPostureBroken?PosturePresentation.Status:_actor.IsGuarding?GuardSettings.GuardingStatus:_actor.IsChargeReady?HeavyAttackSettings.ChargedReadyStatus:_actor.IsChargingHeavy?HeavyAttackSettings.ChargingStatus:_actor.IsDodging?DodgeSettings.Status:_actor.IsActing?(_actor.ActiveSkill.Lightning?LightningStatus:attackStatus):_actor.IsRunning?C.RunStatus:_actor.IsWalking?WalkingStatus:C.IdleStatus,_demo?C.DemoStatus:C.ManualStatus,_slow?C.SlowStatus:C.Normal);
        if(_actor.IsMounted)_status.Text=string.Join(C.StatusSeparator,RidingSettings.RidingStatus+_horse.StateLabel,_paused?C.PausedStatus:_actor.IsPostureBroken?PosturePresentation.Status:C.ManualStatus,_slow?C.SlowStatus:C.Normal);
        if(_actor.IsRecoveringFromFall)_status.Text=string.Join(C.StatusSeparator,
            _actor.FallPhase switch {MountFallPhase.Airborne=>MountedFallSettings.Falling,
                MountFallPhase.Rising=>MountedFallSettings.Rising,_=>MountedFallSettings.Grounded},
            _paused?C.PausedStatus:_slow?C.SlowStatus:C.Normal);
        if (_armyMode) RefreshArmies();
        _skinButton.Text=_actor.EquippedSkin==null?CharacterAppearance.EquipArmor:CharacterAppearance.RemoveArmor;
        UpdateCharacterControls();
        _demoButton.Text=_demo?C.DemoOn:C.DemoOff;_pauseButton.Text=_paused?C.Resume:C.Pause;_slowButton.Text=_slow?C.Normal:C.Slow;
    }
    // M 切换阵营混战，结算时仅允许重开、返回和退出。
    public override void _UnhandledInput(InputEvent input)
    {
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
            if(key.PhysicalKeycode==WeiYanSettings.SwitchKey){SwitchCharacter();return;}
            if(key.PhysicalKeycode==WeiYanSkillSettings.TurnSlashKey && _actor.GetSkill(WeiYanSkillSettings.TurnSlashId)!=null){UseOrdinarySkill(WeiYanSkillSettings.TurnSlashId);return;}
            if(key.PhysicalKeycode==WeiYanSkillSettings.GroundCleaveKey && _actor.GetSkill(WeiYanSkillSettings.GroundCleaveId)!=null){UseOrdinarySkill(WeiYanSkillSettings.GroundCleaveId);return;}
            if(key.PhysicalKeycode==LvBuSkillSettings.SweepKey){UseOrdinarySkill(LvBuSkillSettings.SweepId);return;}
            if(key.PhysicalKeycode==LvBuSkillSettings.DashKey){UseOrdinarySkill(LvBuSkillSettings.DashId);return;}
            if(key.PhysicalKeycode==LvBuSkillSettings.ThunderKey){_demo=false;Attack(true);return;}
            if(key.PhysicalKeycode==WarGodSettings.Key){UseUltimate();return;}
            if(key.PhysicalKeycode==DodgeSettings.Key){UseDodge();return;}
            if(key.PhysicalKeycode==GourdSettings.Key){UseGourd();return;}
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
    private static Theme ChineseTheme(int size)=>new() {DefaultFont=new SystemFont {FontNames=C.Fonts},DefaultFontSize=size};
    // 创建双方武将生命与架势条、战绩和控制面板，混战时可收起坐骑与对练设置。
    private void BuildInterface()
    {
        var canvas=new CanvasLayer();AddChild(canvas);
        var root=new Control {MouseFilter=Control.MouseFilterEnum.Ignore};canvas.AddChild(root);root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if(_soldiers!=null)root.AddChild(new SoldierHealthBars {Name=SoldierSettings.BarsName,
            Soldiers=_soldiers,Camera=_camera,MouseFilter=Control.MouseFilterEnum.Ignore});
        if(_lvBu!=null)root.AddChild(new CharacterHealthBar {Name=PosturePresentation.PlayerBar,Actor=_lvBu,Camera=_camera});
        if(_weiYan!=null)root.AddChild(new CharacterHealthBar {Name=BattleSettings.HealthBarNode,Actor=_weiYan,Camera=_camera});
        var titlePanel=new PanelContainer {Position=C.TitlePosition,MouseFilter=Control.MouseFilterEnum.Ignore};root.AddChild(titlePanel);
        titlePanel.AddThemeStyleboxOverride(C.PanelStyle,new StyleBoxFlat {BgColor=C.TitlePanel,ContentMarginLeft=C.BodySize,ContentMarginRight=C.Margin,ContentMarginTop=C.ButtonGap,ContentMarginBottom=C.MarginY});
        var title=new VBoxContainer();titlePanel.AddChild(title);
        var heading=new HBoxContainer();
        title.AddChild(heading);
        _arenaTitle=new Label {Text=C.Title,Theme=ChineseTheme(C.TitleSize),Modulate=C.TitleColor,
            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        heading.AddChild(_arenaTitle);
        if(_soldiers!=null)
        {
            _optionsButton=AddButton(heading,ArmySettings.Expand,ToggleArmyOptions);
            _optionsButton.Hide();
        }
        _characterSubtitle=new Label {Text=PreviewSubtitle,Theme=ChineseTheme(C.BodySize),Modulate=C.SubtitleColor};title.AddChild(_characterSubtitle);
        _trainingHelp=new Label {Text=TrainingDummySettings.Help,Theme=ChineseTheme(C.HelpSize),Modulate=C.HelpColor};
        title.AddChild(_trainingHelp);
        _optionsPanel=new VBoxContainer();
        title.AddChild(_optionsPanel);
        titlePanel.MinimumSizeChanged+=titlePanel.ResetSize;
        if(_weiYan!=null)
        {
            _aiButton=AddButton(_optionsPanel,BattleSettings.AiOn,ToggleAi);
            _aiHelp=new Label {Text=BattleSettings.Help,Theme=ChineseTheme(C.HelpSize),Modulate=C.HelpColor};
            _optionsPanel.AddChild(_aiHelp);
        }
        BuildHorseStats(_optionsPanel);
        BuildRidingControls(title);
        var panel=new PanelContainer();root.AddChild(panel);panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        panel.OffsetLeft=C.PanelSide;panel.OffsetRight=-C.PanelSide;panel.OffsetTop=-LvBuSkillSettings.PanelHeight;panel.OffsetBottom=-C.PanelBottom;
        panel.AddThemeStyleboxOverride(C.PanelStyle,new StyleBoxFlat {BgColor=C.Panel,BorderColor=C.BorderColor,BorderWidthTop=C.Border,ContentMarginLeft=C.Margin,ContentMarginRight=C.Margin,ContentMarginTop=C.MarginY,ContentMarginBottom=C.MarginY,CornerRadiusTopLeft=C.Corner,CornerRadiusTopRight=C.Corner});
        var rows=new VBoxContainer();rows.AddThemeConstantOverride(C.Separation,C.RowGap);panel.AddChild(rows);
        var buttons=new HBoxContainer();buttons.AddThemeConstantOverride(C.Separation,C.ButtonGap);rows.AddChild(buttons);
        _demoButton=AddButton(buttons,C.DemoOn,()=>{_demo=!_demo;if(_demo)ResetActor(true);});
        var skills=new HBoxContainer();skills.AddThemeConstantOverride(C.Separation,C.ButtonGap);rows.AddChild(skills);
        _dodgeButton=AddButton(skills,DodgeSettings.Label,UseDodge);
        _attackButton=AddButton(skills,SlashLabel,()=>{_demo=false;Attack();});
        _heavyButton=new Button {Text=HeavyAttackSettings.HeavyLabel,Theme=ChineseTheme(C.BodySize),CustomMinimumSize=C.ButtonMinimum,FocusMode=Control.FocusModeEnum.None};
        _heavyButton.ButtonDown+=()=>{if(!_paused){_demo=false;_actor.BeginHeavyAttack();}};
        _heavyButton.ButtonUp+=()=>{if(!_paused)_actor.ReleaseHeavyAttack();};
        skills.AddChild(_heavyButton);
        _guardButton=new Button {Text=GuardSettings.GuardLabel,Theme=ChineseTheme(C.BodySize),CustomMinimumSize=C.ButtonMinimum,FocusMode=Control.FocusModeEnum.None};
        _guardButton.ButtonDown+=()=>{if(!_paused && !_actor.IsMounted){_demo=false;_actor.BeginGuard();}};
        _guardButton.ButtonUp+=()=>_actor.EndGuard();
        skills.AddChild(_guardButton);
        _turnSlashButton=AddButton(skills,WeiYanSkillSettings.TurnSlashLabel,()=>UseOrdinarySkill(WeiYanSkillSettings.TurnSlashId));
        _groundCleaveButton=AddButton(skills,WeiYanSkillSettings.GroundCleaveLabel,()=>UseOrdinarySkill(WeiYanSkillSettings.GroundCleaveId));
        _sweepButton=AddButton(skills,LvBuSkillSettings.SweepLabel,()=>UseOrdinarySkill(LvBuSkillSettings.SweepId));
        _dashButton=AddButton(skills,LvBuSkillSettings.DashLabel,()=>UseOrdinarySkill(LvBuSkillSettings.DashId));
        _thunderButton=AddButton(skills,LvBuSkillSettings.ThunderLabel,()=>{_demo=false;Attack(true);});
        _ultimateButton=AddButton(skills,WarGodSettings.ReadyLabel,UseUltimate);
        _rageBar=new ProgressBar {MaxValue=WarGodSettings.MaxRage,ShowPercentage=false,CustomMinimumSize=WarGodSettings.RageBarSize,MouseFilter=Control.MouseFilterEnum.Ignore,SizeFlagsVertical=Control.SizeFlags.ShrinkCenter};
        _rageBar.AddThemeStyleboxOverride(WarGodSettings.FillStyle,new StyleBoxFlat {BgColor=WarGodAuraSettings.Accent});
        _rageBar.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle,new StyleBoxFlat {BgColor=C.Panel});skills.AddChild(_rageBar);
        _pauseButton=AddButton(buttons,C.Pause,()=>_paused=!_paused);_slowButton=AddButton(buttons,C.Slow,()=>_slow=!_slow);
        AddButton(buttons,C.Zoom,()=>{_zoom=_zoom>C.FollowThreshold?C.NearSize:C.CameraSize;UpdateCamera();});
        AddButton(buttons,C.Orbit,()=>{_cameraYaw+=C.CameraQuarterTurn;UpdateCamera();});
        _skinButton=AddButton(buttons,CharacterAppearance.RemoveArmor,ToggleSkin);AddButton(buttons,C.Reset,()=>ResetActor(false));
        if(_weiYan!=null)_switchButton=AddButton(buttons,WeiYanSettings.SwitchLabel,SwitchCharacter);
        if(_soldiers!=null){BuildSoldierControls(canvas,buttons);BuildScore(root);BuildArmyHud(root,buttons);}
        _status=new Label {Theme=ChineseTheme(C.BodySize),Modulate=C.StatusColor};rows.AddChild(_status);
        _helpLabel=new Label {Text=LvBuSkillSettings.Help,Theme=ChineseTheme(C.HelpSize),Modulate=C.HelpColor};rows.AddChild(_helpLabel);
        BuildGourdHud(root);
        UpdateCharacterControls();
    }
    private void ToggleSkin(){if(_actor.Definition.DefaultSkin!=null)_actor.EquipSkin(_actor.EquippedSkin==null?_actor.Definition.DefaultSkin:null);}
    private static Button AddButton(BoxContainer row,string text,Action action)
    {
        var button=new Button {Text=text,Theme=ChineseTheme(C.BodySize),CustomMinimumSize=C.ButtonMinimum,FocusMode=Control.FocusModeEnum.None};
        button.Pressed+=action;row.AddChild(button);return button;
    }
}
