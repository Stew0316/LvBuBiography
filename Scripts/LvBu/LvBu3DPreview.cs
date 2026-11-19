using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using C = LvBuBiography.LvBuCourtyard;
using M = LvBuBiography.LvBuClassicModel;

namespace LvBuBiography;

// 从 Three Kingdoms 的三维预览迁入；保留原始蒙皮动画与镜头，接入本项目技能。
public partial class LvBu3DPreview : Node3D
{
    private CharacterBody3D _actor;
    private Node3D _turn;
    private Skeleton3D _skeleton;
    private AnimationPlayer _animation;
    private Camera3D _camera;
    private LightningSlash _fx;
    private Label _status;
    private Button _demoButton, _pauseButton, _slowButton;
    private readonly Dictionary<string,string> _clips = new();
    private readonly List<ShaderMaterial> _flags = new();
    private string _clip;
    private bool _demo=true, _paused, _slow, _attacking, _thunder, _impacted;
    private float _demoTime, _attackTime, _actualSpeed, _stageClock;
    private float _heading=C.Heading, _cameraYaw=C.CameraYaw, _zoom=C.CameraSize;
    private int _demoAttack=-1, _weaponBone, _attacks, _thunders, _trailSamples, _impacts;
    private Vector3 _bladeTipLocal, _bladeInnerLocal;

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
        BuildActor();BuildCamera();BuildInterface();
        _fx=new LightningSlash();AddChild(_fx);
        SetupValidation();
    }
    partial void SetupValidation();

    private void BuildActor()
    {
        _actor=new CharacterBody3D {Position=C.Start,CollisionLayer=C.ActorLayer,CollisionMask=C.GroundLayer,FloorSnapLength=C.FloorSnap};AddChild(_actor);
        _actor.AddChild(new CollisionShape3D {Position=Vector3.Up*C.ColliderHeight*C.Half,Shape=new CapsuleShape3D {Radius=C.ColliderRadius,Height=C.ColliderHeight}});
        _turn=new Node3D();_actor.AddChild(_turn);
        var model=GD.Load<PackedScene>(M.ModelPath).Instantiate<Node3D>();
        model.Scale=Vector3.One*M.Scale;model.Position=-M.SourceFoot*M.Scale;_turn.AddChild(model);
        _skeleton=Descendants(model).OfType<Skeleton3D>().First();
        _animation=Descendants(model).OfType<AnimationPlayer>().First();
        _animation.CallbackModeProcess=AnimationMixer.AnimationCallbackModeProcess.Manual;
        foreach(string key in M.Clips)
        {
            _clips[key]=_animation.GetAnimationList().First(n=>n.ToString().EndsWith(key,StringComparison.OrdinalIgnoreCase));
            _animation.GetAnimation(_clips[key]).LoopMode=key==M.Attack?Animation.LoopModeEnum.None:Animation.LoopModeEnum.Linear;
        }
        _weaponBone=_skeleton.FindBone(M.Weapon);
        _bladeTipLocal=_skeleton.GetBoneGlobalRest(_weaponBone).AffineInverse()*M.SourceBladeTip;
        _bladeInnerLocal=_bladeTipLocal*M.BladeInnerRatio;
        UpdateHeading();SetClip(M.Idle,true);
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
    private void UpdateCamera()
    {
        float yaw=Mathf.DegToRad(_cameraYaw),pitch=Mathf.DegToRad(C.CameraPitch);
        Vector3 focus=_zoom<C.FollowThreshold?_actor.Position+C.CloseFocus:C.CameraFocus;
        _camera.Position=focus+new Vector3(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch))*C.CameraDistance;
        _camera.Size=_zoom;_camera.LookAt(focus);
    }
    private void UpdateHeading()=>_turn.Rotation=new(0,_heading-Mathf.Atan2(M.SourceForward.X,M.SourceForward.Z),0);
    private void SetClip(string clip,bool restart=false)
    {
        if(_clip==clip && !restart)return;
        _clip=clip;if(restart)_animation.Stop();
        _animation.Play(_clips[clip],restart?0:M.AnimationBlend);_animation.Advance(0);
    }
    private void Attack(bool thunder=false)
    {
        if(_attacking || _paused)return;
        _attacking=true;_attackTime=0;_thunder=thunder;_impacted=false;
        _attacks++;if(thunder)_thunders++;
        SetClip(M.Attack,true);
    }
    private void ResetActor(bool demo)
    {
        _actor.Position=C.Start;_actor.Velocity=Vector3.Zero;
        _heading=C.Heading;UpdateHeading();_attacking=false;_attackTime=0;
        _demo=demo;_demoTime=0;_demoAttack=-1;_paused=false;_slow=false;
        _cameraYaw=C.CameraYaw;_zoom=C.CameraSize;UpdateCamera();SetClip(M.Idle,true);_fx.Clear();
    }
    private static bool Down(Key a,Key b)=>Input.IsPhysicalKeyPressed(a)||Input.IsPhysicalKeyPressed(b);
    public override void _PhysicsProcess(double delta)
    {
        if(_animation==null)return;
        float dt=(float)delta;
        var input=new Vector2((Down(Key.D,Key.Right)?1:0)-(Down(Key.A,Key.Left)?1:0),(Down(Key.S,Key.Down)?1:0)-(Down(Key.W,Key.Up)?1:0));
        if(input.LengthSquared()>0)_demo=false;
        _fx.ProcessMode=_paused?ProcessModeEnum.Disabled:ProcessModeEnum.Inherit;
        float rate=_slow?C.SlowRate:1;_fx.PlaybackRate=rate;
        if(!_paused)
        {
            Vector3 direction=Vector3.Zero;
            if(_demo)
            {
                _demoTime+=dt*rate;float phase=_demoTime%C.DemoLength;
                if(phase>=C.DemoMoveStart && phase<C.DemoMoveEnd)direction=C.DemoDirection;
                if(phase>=C.DemoReturnStart && phase<C.DemoReturnEnd)direction=-C.DemoDirection;
                for(int i=0;i<C.DemoAttackTimes.Length;i++)
                {
                    int marker=(int)(_demoTime/C.DemoLength)*C.DemoAttackTimes.Length+i;
                    if(phase>=C.DemoAttackTimes[i] && marker>_demoAttack)
                    {_demoAttack=marker;_heading=C.DemoHeadings[i];UpdateHeading();Attack(i==C.DemoAttackTimes.Length-1);}
                }
            }
            else if(input.LengthSquared()>0)
            {
                Vector3 right=_camera.GlobalBasis.X,down=_camera.GlobalBasis.Z;right.Y=down.Y=0;
                direction=(right.Normalized()*input.X+down.Normalized()*input.Y).Normalized();
            }
            float speed=C.WalkSpeed*(Input.IsPhysicalKeyPressed(Key.Shift)?C.RunMultiplier:1)*rate;
            Vector3 velocity=_attacking?Vector3.Zero:direction*speed;
            _actor.Velocity=new(velocity.X,_actor.IsOnFloor()?C.FloorVelocity:_actor.Velocity.Y-C.Gravity*dt,velocity.Z);
            Vector3 before=_actor.Position;_actor.MoveAndSlide();
            Vector3 travel=_actor.Position-before;travel.Y=0;_actualSpeed=travel.Length()/dt;
            if(!_attacking && direction.LengthSquared()>0)
            {_heading=Mathf.LerpAngle(_heading,Mathf.Atan2(direction.X,direction.Z),1-Mathf.Exp(-C.TurnSpeed*dt));UpdateHeading();}
            if(_attacking)
            {
                _animation.Advance(dt*rate);_attackTime+=dt*rate;
                float length=(float)_animation.GetAnimation(_clips[M.Attack]).Length;
                UpdateSkill(_attackTime/length);
                if(_attackTime>=length){_attacking=false;SetClip(M.Idle);}
            }
            else
            {
                bool moving=_actualSpeed>M.MovingThreshold;SetClip(moving?M.Walk:M.Idle);
                _animation.Advance(moving?dt*_actualSpeed/(M.SourceWalkSpeed*M.Scale):dt*rate);
            }
            _stageClock+=dt*rate;
            foreach(var flag in _flags)flag.SetShaderParameter(C.WindParameter,_stageClock);
        }
        if(_zoom<C.FollowThreshold)UpdateCamera();
        _status.Text=string.Join(C.StatusSeparator,_paused?C.PausedStatus:_attacking?(_thunder?C.ThunderStatus:C.AttackStatus):_clip==M.Walk?C.WalkStatus:C.IdleStatus,_demo?C.DemoStatus:C.ManualStatus,_slow?C.SlowStatus:C.Normal);
        _demoButton.Text=_demo?C.DemoOn:C.DemoOff;_pauseButton.Text=_paused?C.Resume:C.Pause;_slowButton.Text=_slow?C.Normal:C.Slow;
    }
    private void UpdateSkill(float phase)
    {
        // 用旧版 Weapon 的蒙皮变换采样刃尖，拖尾与挥戟动画始终保持同一时序。
        Transform3D weapon=_skeleton.GlobalTransform*_skeleton.GetBoneGlobalPose(_weaponBone);
        Vector3 tip=weapon*_bladeTipLocal,inner=weapon*_bladeInnerLocal;
        if(phase>=M.SweepStart && phase<=M.SweepEnd){_fx.AddTrail(inner,tip);_trailSamples++;}
        if(!_impacted && phase>=M.ImpactPhase)
        {_impacted=true;_impacts++;_fx.Strike(new(tip.X,_actor.GlobalPosition.Y,tip.Z),_thunder);}
    }
    public override void _UnhandledInput(InputEvent input)
    {
        if(input is InputEventKey key && key.Pressed && !key.Echo)
        {
            switch(key.PhysicalKeycode)
            {
                case Key.J:_demo=false;Attack();break;
                case Key.K:case Key.Space:_demo=false;Attack(true);break;
                case Key.P:_paused=!_paused;break;
                case Key.R:ResetActor(false);break;
                case Key.Tab:_demo=!_demo;if(_demo)ResetActor(true);break;
                case Key.Escape:GetTree().Quit();break;
            }
        }
        if(input is InputEventMouseButton mouse && mouse.Pressed)
        {
            if(mouse.ButtonIndex==MouseButton.Left){_demo=false;Attack();}
            if(mouse.ButtonIndex==MouseButton.WheelUp)_zoom=Mathf.Max(C.MinZoom,_zoom-C.ZoomStep);
            if(mouse.ButtonIndex==MouseButton.WheelDown)_zoom=Mathf.Min(C.MaxZoom,_zoom+C.ZoomStep);
            UpdateCamera();
        }
    }
    private static Theme ChineseTheme(int size)=>new() {DefaultFont=new SystemFont {FontNames=C.Fonts},DefaultFontSize=size};
    private void BuildInterface()
    {
        var canvas=new CanvasLayer();AddChild(canvas);
        var root=new Control {MouseFilter=Control.MouseFilterEnum.Ignore};canvas.AddChild(root);root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var titlePanel=new PanelContainer {Position=C.TitlePosition,MouseFilter=Control.MouseFilterEnum.Ignore};root.AddChild(titlePanel);
        titlePanel.AddThemeStyleboxOverride(C.PanelStyle,new StyleBoxFlat {BgColor=C.TitlePanel,ContentMarginLeft=C.BodySize,ContentMarginRight=C.Margin,ContentMarginTop=C.ButtonGap,ContentMarginBottom=C.MarginY});
        var title=new VBoxContainer();titlePanel.AddChild(title);
        title.AddChild(new Label {Text=C.Title,Theme=ChineseTheme(C.TitleSize),Modulate=C.TitleColor});
        title.AddChild(new Label {Text=C.Subtitle,Theme=ChineseTheme(C.BodySize),Modulate=C.SubtitleColor});
        var panel=new PanelContainer();root.AddChild(panel);panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        panel.OffsetLeft=C.PanelSide;panel.OffsetRight=-C.PanelSide;panel.OffsetTop=-C.PanelHeight;panel.OffsetBottom=-C.PanelBottom;
        panel.AddThemeStyleboxOverride(C.PanelStyle,new StyleBoxFlat {BgColor=C.Panel,BorderColor=C.BorderColor,BorderWidthTop=C.Border,ContentMarginLeft=C.Margin,ContentMarginRight=C.Margin,ContentMarginTop=C.MarginY,ContentMarginBottom=C.MarginY,CornerRadiusTopLeft=C.Corner,CornerRadiusTopRight=C.Corner});
        var rows=new VBoxContainer();rows.AddThemeConstantOverride(C.Separation,C.RowGap);panel.AddChild(rows);
        var buttons=new HBoxContainer();buttons.AddThemeConstantOverride(C.Separation,C.ButtonGap);rows.AddChild(buttons);
        _demoButton=AddButton(buttons,C.DemoOn,()=>{_demo=!_demo;if(_demo)ResetActor(true);});
        AddButton(buttons,C.Slash,()=>{_demo=false;Attack();});AddButton(buttons,C.Thunder,()=>{_demo=false;Attack(true);});
        _pauseButton=AddButton(buttons,C.Pause,()=>_paused=!_paused);_slowButton=AddButton(buttons,C.Slow,()=>_slow=!_slow);
        AddButton(buttons,C.Zoom,()=>{_zoom=_zoom>C.FollowThreshold?C.NearSize:C.CameraSize;UpdateCamera();});
        AddButton(buttons,C.Orbit,()=>{_cameraYaw+=C.CameraQuarterTurn;UpdateCamera();});AddButton(buttons,C.Reset,()=>ResetActor(false));
        _status=new Label {Theme=ChineseTheme(C.BodySize),Modulate=C.StatusColor};rows.AddChild(_status);
        rows.AddChild(new Label {Text=C.Help,Theme=ChineseTheme(C.HelpSize),Modulate=C.HelpColor});
    }
    private static Button AddButton(HBoxContainer row,string text,Action action)
    {
        var button=new Button {Text=text,Theme=ChineseTheme(C.BodySize),CustomMinimumSize=C.ButtonMinimum,FocusMode=Control.FocusModeEnum.None};
        button.Pressed+=action;row.AddChild(button);return button;
    }
}
