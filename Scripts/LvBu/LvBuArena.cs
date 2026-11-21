using Godot;
using System;
using System.Collections.Generic;
using C = LvBuBiography.LvBuDemo;
using E = LvBuBiography.LightningSlashSettings;

namespace LvBuBiography;

public partial class LvBuArena : Node3D
{
    private CharacterBody3D _player;
    private Node3D _visual;
    private Skeleton3D _skeleton;
    private Camera3D _camera;
    private Label _status;
    private Button _demoButton;
    private readonly Dictionary<string,int> _bones = new();
    private readonly Dictionary<string,Basis> _rest = new();
    private readonly Dictionary<string,Transform3D> _localRest = new();
    private float _time, _walkTime, _attack = -1, _demoTimer = C.DemoInitial, _yaw = C.CameraYaw, _pitch = C.CameraPitch, _zoom = C.CameraSize;
    private bool _thunder, _impacted, _demo, _orbit, _headView;
    private Vector3 _follow = C.CameraTarget;
    private int _attacks, _thunders;
    private float _distance;
    private LightningSlash _fx;

    public override void _Ready()
    {
        GetNodeOrNull<Node3D>(C.PreviewNode)?.Free();
        BuildEnvironment(); BuildArena(); BuildPlayer(); BuildCamera(); BuildUi();
        _fx = new LightningSlash(); AddChild(_fx);
        _demo = false;
        SetupValidation();
        if(Array.IndexOf(OS.GetCmdlineUserArgs(),C.HeadPreviewArg)>=0)ToggleHeadView();
    }
    partial void SetupValidation();
    partial void ProcessValidation();

    private static StandardMaterial3D Material(Color color, float emission = 0)
    {
        var material = new StandardMaterial3D {AlbedoColor=color, Roughness=C.Roughness, Metallic=C.Metalness};
        if (emission>0) {material.EmissionEnabled=true;material.Emission=color;material.EmissionEnergyMultiplier=emission;}
        return material;
    }

    private MeshInstance3D Mesh(Node3D parent, Mesh mesh, Vector3 position, Material material)
    {
        var node = new MeshInstance3D {Mesh=mesh,Position=position,MaterialOverride=material}; parent.AddChild(node);return node;
    }

    private CylinderMesh Cylinder(float radius,float height) => new() {TopRadius=radius,BottomRadius=radius,Height=height,RadialSegments=C.CircleSegments};

    private void Ring(Node3D parent,float radius,float y,Material material,float width=C.RingWidth)
    {
        Mesh(parent,new TorusMesh {InnerRadius=radius-width,OuterRadius=radius+width,Rings=C.CircleSegments,RingSegments=C.RingSegments},new(0,y,0),material);
    }

    private void BuildEnvironment()
    {
        var skyMaterial = new ProceduralSkyMaterial {SkyTopColor=C.SkyTop,SkyHorizonColor=C.SkyHorizon,GroundBottomColor=C.Background,GroundHorizonColor=C.SkyHorizon,SkyEnergyMultiplier=C.SkyEnergy,GroundEnergyMultiplier=C.SkyEnergy};
        var environment = new Godot.Environment {BackgroundMode=Godot.Environment.BGMode.Sky,Sky=new Sky{SkyMaterial=skyMaterial},
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=C.SkyHorizon,AmbientLightEnergy=C.AmbientEnergy,
            ReflectedLightSource=Godot.Environment.ReflectionSource.Sky,TonemapMode=Godot.Environment.ToneMapper.Filmic,
            GlowEnabled=true,GlowIntensity=C.GlowIntensity,FogEnabled=true,FogLightColor=C.Background,FogDensity=C.FogDensity};
        AddChild(new WorldEnvironment {Environment=environment});
        AddChild(new DirectionalLight3D {RotationDegrees=C.KeyRotation,LightColor=C.KeyColor,LightEnergy=C.KeyEnergy,ShadowEnabled=true});
        AddChild(new DirectionalLight3D {RotationDegrees=C.FillRotation,LightColor=E.Electric,LightEnergy=C.FillEnergy});
    }

    private void BuildArena()
    {
        var stone=Material(C.Stone);var dark=Material(C.StoneEdge);var gold=Material(C.Gold,C.RingEmission);var muted=Material(C.MutedGold);
        Mesh(this,Cylinder(C.GroundRadius,C.ArenaHeight),new(0,-C.ArenaHeight*2,0),dark);
        Mesh(this,Cylinder(C.ArenaRadius,C.ArenaHeight),new(0,-C.ArenaHeight*C.Half,0),stone);
        Ring(this,C.ArenaRadius,C.RimY,muted,C.RingWidth*2);
        Ring(this,C.OuterRing,C.RingY,gold);Ring(this,C.InnerRing,C.RingY,muted);Ring(this,C.CenterRing,C.RingY,muted);
        for(int i=0;i<C.TickCount;i++)
        {
            float a=i*Mathf.Tau/C.TickCount;
            var tick=Mesh(this,new BoxMesh {Size=new(C.MarkWidth,C.MarkWidth,C.MarkLength)},new(Mathf.Sin(a)*C.OuterRing,C.RingY,Mathf.Cos(a)*C.OuterRing),gold);
            tick.Rotation=new(0,a,0);
        }
        var floor = new StaticBody3D();floor.AddChild(new CollisionShape3D {Shape=new CylinderShape3D{Radius=C.ArenaRadius,Height=C.ArenaHeight},Position=new(0,-C.ArenaHeight*C.Half,0)});AddChild(floor);
        for(int i=0;i<C.PillarCount;i++)
        {
            float a=i*Mathf.Tau/C.PillarCount;
            var p=new Vector3(Mathf.Sin(a)*C.PillarRadius,0,Mathf.Cos(a)*C.PillarRadius);
            // Leave the camera-facing side open.
            if(p.Z>C.InnerRing) continue;
            Mesh(this,new BoxMesh{Size=new(C.PillarWidth,C.PillarHeight,C.PillarWidth)},p+Vector3.Up*C.PillarHeight*C.Half,dark);
            Mesh(this,new BoxMesh{Size=new(C.PillarWidth+C.MarkLength,C.MarkLength,C.PillarWidth+C.MarkLength)},p+Vector3.Up*C.PillarHeight,muted);
            Mesh(this,new SphereMesh{Radius=C.LampRadius,Height=C.LampRadius*2},p+Vector3.Up*(C.PillarHeight+C.LampRadius),Material(E.Electric,E.BoltEmission));
            AddChild(new OmniLight3D {Position=p+Vector3.Up*C.PillarHeight,LightColor=E.Electric,LightEnergy=C.RingEmission,OmniRange=C.PillarHeight*2});
            if(p.Z<0)
            {
                Mesh(this,Cylinder(C.MarkWidth,C.BannerPole),p+Vector3.Up*C.BannerPole*C.Half,muted);
                var flag=Mesh(this,new BoxMesh{Size=new(C.BannerWidth,C.BannerHeight,C.MarkWidth)},p+new Vector3(C.BannerWidth*C.Half,C.BannerPole-C.BannerHeight*C.Half,0),Material(C.Crimson));
                Mesh(this,new BoxMesh{Size=new(C.MarkWidth,C.BannerHeight*C.Half,C.MarkWidth*2)},flag.Position,muted);
            }
        }
    }

    private void BuildPlayer()
    {
        _player=new CharacterBody3D();AddChild(_player);
        _player.AddChild(new CollisionShape3D {Shape=new CapsuleShape3D{Radius=C.ColliderRadius,Height=C.ColliderHeight},Position=Vector3.Up*C.ColliderHeight*C.Half});
        _visual=new Node3D {Rotation=new(0,C.ModelYaw,0)};_player.AddChild(_visual);
        var model=GD.Load<PackedScene>(C.ModelPath).Instantiate<Node3D>();model.Position=new(C.BodyCenter,0,0);_visual.AddChild(model);
        _skeleton=FindSkeleton(model);
        if(_skeleton==null) throw new InvalidOperationException(C.MissingRig);
        foreach(string name in C.RequiredBones)
        {
            int index=_skeleton.FindBone(name);if(index<0) throw new InvalidOperationException(C.MissingRig+name);
            _bones[name]=index;_rest[name]=_skeleton.GetBoneGlobalRest(index).Basis;_localRest[name]=_skeleton.GetBoneRest(index);
        }
    }
    private static Skeleton3D FindSkeleton(Node node)
    {
        if(node is Skeleton3D skeleton)return skeleton;
        foreach(Node child in node.GetChildren()){var found=FindSkeleton(child);if(found!=null)return found;}return null;
    }

    private void BuildCamera()
    {
        _camera=new Camera3D {Projection=Camera3D.ProjectionType.Orthogonal,Size=_zoom,Far=C.CameraFar,Current=true};AddChild(_camera);UpdateCamera(0);
    }

    private Label Label(Control parent,string text,Vector2 position,int size,Color color)
    {
        var label=new Label {Text=text,Position=position,MouseFilter=Control.MouseFilterEnum.Ignore};
        label.AddThemeFontSizeOverride("font_size",size);label.AddThemeColorOverride("font_color",color);parent.AddChild(label);return label;
    }
    private Button Button(Control parent,string text,Vector2 position,Action action)
    {
        var button=new Button {Text=text,Position=position,Size=new(C.UiWidth,C.ButtonHeight),FocusMode=Control.FocusModeEnum.None};
        var style=new StyleBoxFlat {BgColor=C.Ink,BorderColor=C.MutedGold,BorderWidthLeft=C.BorderSize,BorderWidthRight=C.BorderSize,BorderWidthTop=C.BorderSize,BorderWidthBottom=C.BorderSize,
            CornerRadiusTopLeft=C.CornerRadius,CornerRadiusTopRight=C.CornerRadius,CornerRadiusBottomLeft=C.CornerRadius,CornerRadiusBottomRight=C.CornerRadius};
        button.AddThemeStyleboxOverride("normal",style);var hover=(StyleBoxFlat)style.Duplicate();hover.BorderColor=C.Gold;button.AddThemeStyleboxOverride("hover",hover);
        button.AddThemeFontSizeOverride("font_size",C.ButtonSize);button.Pressed+=action;parent.AddChild(button);return button;
    }

    private void BuildUi()
    {
        var layer=new CanvasLayer();AddChild(layer);var root=new Control{MouseFilter=Control.MouseFilterEnum.Ignore};root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);layer.AddChild(root);
        var theme=new Theme {DefaultFont=new SystemFont {FontNames=C.Fonts},DefaultFontSize=C.BodySize};root.Theme=theme;
        var panel=new ColorRect {Color=new Color(C.Background,C.PanelOpacity),Position=new(0,0),Size=new(C.UiWidth+C.UiMargin*2,C.Window.Y),MouseFilter=Control.MouseFilterEnum.Ignore};root.AddChild(panel);
        Label(root,C.Eyebrow,new(C.UiMargin,C.UiTop),C.SmallSize,C.Gold);
        Label(root,C.Title,new(C.UiMargin,C.UiTop+C.RowGap),C.TitleSize,C.Text);
        Label(root,C.Subtitle,new(C.UiMargin,C.HeaderLineY),C.SubtitleSize,C.Gold);
        Label(root,C.Description,new(C.UiMargin,C.DescriptionY+C.RowGap),C.BodySize,C.Muted);
        _status=Label(root,C.Ready,new(C.UiMargin,C.StatusY+C.RowGap*2),C.SmallSize,E.Electric);
        Label(root,C.Help,new(C.UiMargin,C.ControlsY+C.RowGap*2),C.BodySize,C.Text);
        Button(root,C.AttackButton,new(C.UiMargin,C.ButtonY+C.RowGap),()=>{_demo=false;StartAttack(false);RefreshDemo();});
        Button(root,C.ThunderButton,new(C.UiMargin,C.ButtonY+C.RowGap*2),()=>{_demo=false;StartAttack(true);RefreshDemo();});
        _demoButton=Button(root,C.DemoOff,new(C.UiMargin,C.ButtonY+C.RowGap*3),()=>{_demo=!_demo;_demoTimer=0;RefreshDemo();});
        Button(root,C.ViewButton,new(C.UiMargin,C.ButtonY+C.RowGap*4),Reset);
        var footer=Label(root,C.Footer,new(C.UiMargin,C.Window.Y-C.UiMargin),C.SmallSize,C.Muted);
    }
    private void RefreshDemo()=>_demoButton.Text=_demo?C.DemoOn:C.DemoOff;

    public override void _UnhandledInput(InputEvent @event)
    {
        if(@event is InputEventMouseButton mouse)
        {
            if(mouse.ButtonIndex==MouseButton.Right)_orbit=mouse.Pressed;
            if(!mouse.Pressed)return;
            if(mouse.ButtonIndex==MouseButton.Left){_demo=false;RefreshDemo();StartAttack(false);}
            if(mouse.ButtonIndex==MouseButton.WheelUp)_zoom=Mathf.Max(_headView?C.HeadMinZoom:C.MinZoom,_zoom-C.ZoomStep);
            if(mouse.ButtonIndex==MouseButton.WheelDown)_zoom=Mathf.Min(C.MaxZoom,_zoom+C.ZoomStep);
        }
        if(@event is InputEventMouseMotion motion && _orbit)
        {_yaw-=motion.Relative.X*C.OrbitSensitivity;_pitch=Mathf.Clamp(_pitch+motion.Relative.Y*C.OrbitSensitivity,C.MinPitch,C.MaxPitch);}
        if(@event is InputEventKey key && key.Pressed && !key.Echo)
        {
            if(key.PhysicalKeycode==Key.J){_demo=false;RefreshDemo();StartAttack(false);}
            if(key.PhysicalKeycode==Key.Space || key.PhysicalKeycode==Key.K){_demo=false;RefreshDemo();StartAttack(true);}
            if(key.PhysicalKeycode==Key.R)Reset();
            if(key.PhysicalKeycode==Key.H)ToggleHeadView();
        }
    }

    private void Reset()
    {
        _headView=false;
        _player.Position=Vector3.Zero;_player.Velocity=Vector3.Zero;_visual.Rotation=Vector3.Zero;_yaw=C.CameraYaw;_pitch=C.CameraPitch;_zoom=C.CameraSize;_attack=-1;_demo=false;RefreshDemo();
    }
    private void ToggleHeadView()
    {
        _headView=!_headView;_zoom=_headView?C.HeadCameraSize:C.CameraSize;
        _pitch=_headView?C.HeadCameraPitch:C.CameraPitch;
        _follow=_player.Position+(_headView?C.HeadCameraTarget:C.CameraTarget);
        UpdateCamera(0);
    }
    private void StartAttack(bool thunder)
    {
        if(_attack>=0)return;_attack=0;_thunder=thunder;_impacted=false;_attacks++;if(thunder)_thunders++;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt=(float)delta;_time+=dt;ProcessValidation();
        var input=new Vector2((Down(Key.D,Key.Right)?1:0)-(Down(Key.A,Key.Left)?1:0),(Down(Key.S,Key.Down)?1:0)-(Down(Key.W,Key.Up)?1:0));
        if(input.LengthSquared()>1)input=input.Normalized();
        bool moving=input.LengthSquared()>0;
        if(moving){_demo=false;RefreshDemo();}
        Vector3 direction=new Basis(Vector3.Up,_yaw)*new Vector3(input.X,0,input.Y);
        float speed=C.Speed*(Input.IsPhysicalKeyPressed(Key.Shift)?C.RunMultiplier:1)*(_attack>=0?C.AttackMoveMultiplier:1);
        var velocity=_player.Velocity;velocity.X=Mathf.MoveToward(velocity.X,direction.X*speed,C.Acceleration*dt);velocity.Z=Mathf.MoveToward(velocity.Z,direction.Z*speed,C.Acceleration*dt);velocity.Y-=C.Gravity*dt;_player.Velocity=velocity;
        var before=_player.Position;_player.MoveAndSlide();
        Vector3 pos=_player.Position;var flat=new Vector2(pos.X,pos.Z);if(flat.Length()>C.ArenaBound){flat=flat.Normalized()*C.ArenaBound;_player.Position=new(flat.X,pos.Y,flat.Y);}
        _distance+=_player.Position.DistanceTo(before);
        if(moving && _attack<0)_visual.Rotation=new(0,Mathf.LerpAngle(_visual.Rotation.Y,Mathf.Atan2(direction.X,direction.Z),Mathf.Min(1,C.TurnSpeed*dt)),0);
        if(moving)_walkTime+=dt*C.WalkFrequency*(speed/C.Speed);
        if(_demo){_demoTimer-=dt;if(_demoTimer<=0){StartAttack(true);_demoTimer=C.DemoInterval;}}
        Animate(dt,moving);
        UpdateCamera(dt);
        _status.Text=_attack>=0?(_thunder?C.Thunder:C.Slashing):moving?C.Moving:C.Ready;
    }
    private static bool Down(Key first,Key second)=>Input.IsPhysicalKeyPressed(first)||Input.IsPhysicalKeyPressed(second);

    private void Pose(string name,Vector3 radians)
    {
        var basis=_rest[name];var rotation=Basis.FromEuler(radians);_skeleton.SetBonePoseRotation(_bones[name],(_localRest[name].Basis*basis.Inverse()*rotation*basis).GetRotationQuaternion());
    }

    private void Animate(float dt,bool moving)
    {
        foreach(var entry in _bones){var rest=_localRest[entry.Key];_skeleton.SetBonePoseRotation(entry.Value,rest.Basis.GetRotationQuaternion());_skeleton.SetBonePosePosition(entry.Value,rest.Origin);}
        float breath=Mathf.Sin(_time*C.BreathFrequency), walk=moving?Mathf.Sin(_walkTime):0;
        _skeleton.SetBonePosePosition(_bones[C.Hips],_localRest[C.Hips].Origin+Vector3.Up*(breath*C.BreathAmount+Mathf.Abs(walk)*C.WalkBob));
        Pose(C.LegL,new(walk*C.WalkLegAngle,0,0));Pose(C.LegR,new(-walk*C.WalkLegAngle,0,0));
        Pose(C.FootL,new(-Mathf.Max(0,walk)*C.WalkKnee,0,0));Pose(C.FootR,new(-Mathf.Max(0,-walk)*C.WalkKnee,0,0));
        Pose(C.ArmL,new(-walk*C.WalkArm,0,0));Pose(C.ArmR,new(walk*C.WalkArm,0,0));
        Pose(C.Cape,new(Mathf.Sin(_time*C.ClothFrequency)*C.ClothAmount+Mathf.Abs(walk)*C.ClothAmount,0,0));
        Pose(C.PlumeL,new(0,0,Mathf.Sin(_time*C.ClothFrequency)*C.PlumeAmount));
        Pose(C.PlumeR,new(0,0,-Mathf.Sin(_time*C.ClothFrequency-C.PlumeLag)*C.PlumeAmount));
        if(_attack<0)return;
        _attack+=dt;
        float length=_thunder?C.ThunderDuration:C.AttackDuration;
        float recover=1-Mathf.SmoothStep(C.SweepEnd,length,_attack);
        float wind=Mathf.SmoothStep(0,C.WindupEnd,_attack);
        float cut=Mathf.SmoothStep(C.WindupEnd,C.SweepEnd,_attack);
        float twist=Mathf.Lerp(C.AttackTorsoWind*wind,C.AttackTorsoEnd,cut)*recover;
        Pose(C.Chest,new(C.AttackLean*cut*recover,twist,0));Pose(C.Head,new(0,-twist*C.Half,0));
        Pose(C.ArmR,new(C.AttackArmLift*wind*recover,0,C.AttackArmRoll*wind*recover));
        Pose(C.HandR,new(C.HandLift*wind*recover,0,Mathf.Lerp(C.AttackWeaponWind*wind,C.AttackWeaponEnd,cut)*recover));
        Pose(C.ArmL,new(-C.AttackLean*wind*recover,0,-C.AttackArmRoll*cut*recover));
        _skeleton.SetBonePosePosition(_bones[C.Hips],_localRest[C.Hips].Origin+new Vector3(0,C.AttackCrouch*wind*recover,C.AttackLunge*cut*recover));
        if(_attack>=C.WindupEnd && _attack<=C.SweepEnd)
        {
            Transform3D weapon=_skeleton.GlobalTransform*_skeleton.GetBoneGlobalPose(_bones[C.Weapon]);
            Vector3 tip=weapon*new Vector3(0,C.BladeReach,0),inner=weapon*new Vector3(0,C.BladeLower,0);
            _fx.AddTrail(inner,tip);
        }
        if(!_impacted && _attack>=C.SweepEnd-E.TrailLife*C.Half)
        {
            _impacted=true;
            Vector3 forward=_visual.GlobalBasis*Vector3.Back;
            _fx.Strike(_player.GlobalPosition+forward*C.ThunderDistance+_visual.GlobalBasis*Vector3.Right*C.ThunderSideOffset,_thunder);
        }
        if(_attack>length)_attack=-1;
    }

    private void UpdateCamera(float dt)
    {
        _follow=_follow.Lerp(_player.Position+(_headView?C.HeadCameraTarget:C.CameraTarget),Mathf.Min(1,C.CameraFollow*dt));
        _camera.Position=_follow+new Vector3(Mathf.Sin(_yaw)*Mathf.Cos(_pitch),Mathf.Sin(_pitch),Mathf.Cos(_yaw)*Mathf.Cos(_pitch))*C.CameraDistance;
        _camera.LookAt(_follow);_camera.Size=_zoom;
        // Shift the stage right to leave a quiet column for the controls.
        _camera.HOffset=-C.BodyCenter*C.UiWidth/C.UiMargin*_zoom/C.CameraSize;
    }

}
