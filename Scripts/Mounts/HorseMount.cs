using Godot;
using System;
using System.Linq;
using C = LvBuBiography.RidingSettings;
using D = LvBuBiography.CharacterDefaults;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class HorseMount : CharacterBody3D
{
    public CharacterActor Rider { get; private set; }
    public AnimationPlayer Animator { get; private set; }
    public Skeleton3D Skeleton { get; private set; }
    public float ActualSpeed { get; private set; }
    public float Heading => Rotation.Y + Mathf.Atan2(C.SourceForward.X,C.SourceForward.Z);
    public string Gait { get; private set; } = C.IdleClip;
    public string GaitLabel => Localization.Tr(Gait==C.IdleClip?L.RidingIdle:Gait==HorseRunSettings.Gaits[0]?L.RidingWalk:Gait==HorseRunSettings.Gaits[1]?L.RidingTrot:L.RidingGallop);
    public float GaitPhase => Animator.CurrentAnimationLength>0?(float)(Animator.CurrentAnimationPosition/Animator.CurrentAnimationLength):0;
    public Transform3D SaddleTransform => Skeleton.GlobalTransform * Skeleton.GetBoneGlobalPose(_body) * _seatOffset;
    private Transform3D _seatOffset, _spawn;
    private int _body;
    private float _speed;
    private HorseImpactDust _impactDust;
    private Label3D _label;
    private string _idleKey;

    // 初始化物理状态、默认模型、马匹提示和冲撞特效。
    public override void _Ready()
    {
        RestoreStamina();
        _spawn=Transform;
        CollisionLayer=D.ActorLayer;CollisionMask=D.GroundLayer|D.ActorLayer;FloorSnapLength=C.FloorSnap;
        _impactDust=new HorseImpactDust();AddChild(_impactDust);
        _label=new Label3D {Position=C.LabelPosition,Font=Localization.UiFont,FontSize=HorseRunSettings.LabelFontSize,OutlineSize=HorseRunSettings.LabelOutlineSize,Billboard=BaseMaterial3D.BillboardModeEnum.Enabled};
        AddChild(_label);_label.Text=Localization.Tr(L.RidingApproach);
        Localization.LanguageChanged+=RefreshLocalizedLabel;
        _model=GetNode<Node3D>(HorseRunSettings.ModelNode);
        _defaultModel=GD.Load<PackedScene>(_model.SceneFilePath);
        BindModel();
    }

    // 节点离树时取消语言切换事件监听并安全解绑骑手与召马状态。
    public override void _ExitTree()
    {
        Localization.LanguageChanged-=RefreshLocalizedLabel;
        EndCall(false);
        if(Rider!=null && IsInstanceValid(Rider))ReleaseRider(GlobalPosition);
        else Rider=null;
    }

    // 切换语言后即时刷新坐骑头顶的 3D 状态提示。
    private void RefreshLocalizedLabel()
    {
        if(_label==null)return;
        _label.Text=IsTransitioning?StateLabel:Rider==null?Localization.Tr(L.RidingApproach):Localization.Tr(L.RidingStatusPrefix)+StateLabel;
    }

    private Node3D _model;
    private PackedScene _defaultModel;

    // 按配置更换模型，重新绑定鞍座、骨骼和动画，保留原有碰撞体与交互状态。
    private void BindModel()
    {
        var scene=Profile.RidingModel??_defaultModel;
        if(_model.SceneFilePath!=scene.ResourcePath)
        {
            var next=scene.Instantiate<Node3D>();
            next.Name=_model.Name;
            next.Transform=_model.Transform;
            RemoveChild(_model);
            _model.QueueFree();
            _model=next;
            AddChild(_model);
            _enemyTackApplied=false;
        }
        else if(Animator!=null)return;
        Animator=_model.FindChildren(HorseRunSettings.DescendantPattern,nameof(AnimationPlayer),true,false).OfType<AnimationPlayer>().FirstOrDefault();
        Skeleton=_model.FindChildren(HorseRunSettings.DescendantPattern,nameof(Skeleton3D),true,false).OfType<Skeleton3D>().FirstOrDefault();
        _body=Skeleton?.FindBone(C.BodyBone)??-1;
        if(Animator==null || _body<0 || HorseRunSettings.Gaits.Any(name=>!Animator.HasAnimation(name)))throw new InvalidOperationException(C.MissingRig);
        ConfigureCombatBody();
        _bodyRestInverse=Skeleton.GetBoneGlobalRest(_body).AffineInverse();
        _seatOffset=_bodyRestInverse*new Transform3D(Basis.Identity,C.SeatModelPosition);
        Animator.CallbackModeProcess=AnimationMixer.AnimationCallbackModeProcess.Manual;
        foreach(var name in HorseRunSettings.Gaits)Animator.GetAnimation(name).LoopMode=Animation.LoopModeEnum.Linear;
        BuildStandingAnimation();
        PlayGait(C.IdleClip,true);
    }

    // 为当前骨架创建站立动画，步态结束后四蹄重新落地。
    private void BuildStandingAnimation()
    {
        var idle=new Animation {Length=C.IdleDuration,LoopMode=Animation.LoopModeEnum.Linear};
        string path=Animator.GetNode(Animator.RootNode).GetPathTo(Skeleton);
        for(int bone=0;bone<Skeleton.GetBoneCount();bone++)
        {
            string name=Skeleton.GetBoneName(bone);var rest=Skeleton.GetBoneRest(bone);
            int position=idle.AddTrack(Animation.TrackType.Position3D), rotation=idle.AddTrack(Animation.TrackType.Rotation3D);
            var trackPath=new NodePath(path+C.BoneSeparator+name);
            idle.TrackSetPath(position,trackPath);idle.TrackSetPath(rotation,trackPath);
            idle.PositionTrackInsertKey(position,0,rest.Origin);
            int moving=Array.IndexOf(C.IdleBones,name);
            if(moving<0)
            {
                idle.RotationTrackInsertKey(rotation,0,rest.Basis.GetRotationQuaternion());
                continue;
            }
            float amount=moving==0?C.IdleNeckDegrees:moving==1?C.IdleHeadDegrees:C.IdleTailDegrees;
            Vector3 axis=Skeleton.GetBoneGlobalRest(bone).Basis.Inverse()*Vector3.Back;
            for(int sample=0;sample<=C.IdleSamples;sample++)
            {
                float phase=(float)sample/C.IdleSamples;
                float angle=Mathf.DegToRad(amount)*Mathf.Sin(Mathf.Tau*(phase-moving*C.IdlePhaseLag));
                idle.RotationTrackInsertKey(rotation,phase*C.IdleDuration,(rest.Basis*new Basis(axis.Normalized(),angle)).GetRotationQuaternion());
            }
        }
        var library=new AnimationLibrary();library.AddAnimation(C.IdleClip,idle);Animator.AddAnimationLibrary(C.IdleLibrary,library);
        _idleKey=C.IdleLibrary+D.PathSeparator+C.IdleClip;
    }
    // 按需切换当前模型的步态并处理过渡。
    private void PlayGait(string gait,bool immediate=false)
    {
        if(!immediate && Gait==gait)return;
        Gait=gait;Animator.Play(gait==C.IdleClip?_idleKey:gait,immediate?0:C.AnimationBlend);Animator.Advance(0);
    }
    // 判断步行角色和坐骑的当前状态是否允许交互。
    public bool CanInteract(CharacterActor actor)=>State==MountState.Empty && !IsCalling && actor!=null &&
        actor.Definition.UseRightHand && !actor.IsDefeated && !actor.IsCombatLocked && !actor.IsActing && !actor.IsUltimateActive;
    // 检查角色能否从当前位置上马。
    public bool CanMount(CharacterActor actor)=>CanInteract(actor) && WithinMountRange(actor);
    // 检查上马距离和人马之间的遮挡。
    internal bool WithinMountRange(CharacterActor actor)
    {
        if(!Visible || Rider!=null)return false;
        Vector3 offset=actor.GlobalPosition-GlobalPosition;
        if(Mathf.Abs(offset.Y)>C.MountHeightTolerance)return false;
        offset.Y=0;
        if(offset.Length()>C.MountDistance)return false;
        using var ray=PhysicsRayQueryParameters3D.Create(actor.GlobalPosition+Vector3.Up,GlobalPosition+Vector3.Up,D.GroundLayer|D.ActorLayer);
        ray.Exclude=new Godot.Collections.Array<Rid>{actor.GetRid(),GetRid()};
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count==0;
    }
    // 尝试开始翻身上马。
    public bool TryMount(CharacterActor actor)=>TryStartMount(actor);
    // 请求制动或开始下马。
    public bool TryDismount()=>RequestDismount();
    // 解除骑乘绑定，将骑手交给普通下马或受击落马流程。
    private void ReleaseRider(Vector3 position,float? fallHeading=null)
    {
        _contacts.Clear();_impactLabelTime=0;
        var actor=Rider;Rider=null;State=MountState.Empty;_transitionTime=0;_speed=0;ActualSpeed=0;Velocity=Vector3.Zero;
        CollisionLayer=D.ActorLayer;
        PlayGait(C.IdleClip,true);actor.EndRiding(position,fallHeading);_label.Text=Localization.Tr(L.RidingApproach);
    }
    // 寻找地面可站立且路径畅通的下马位置。
    public bool FindDismountPosition(out Vector3 position)
    {
        position=GlobalPosition;if(Rider==null)return false;
        using var shape=new CapsuleShape3D {Radius=Rider.Definition.ColliderRadius,Height=Rider.Definition.ColliderHeight};
        using var query=new PhysicsShapeQueryParameters3D {Shape=shape,CollisionMask=D.GroundLayer|D.ActorLayer,Margin=C.QueryMargin,Exclude=new Godot.Collections.Array<Rid>{Rider.GetRid()}};
        var frame=new Basis(Vector3.Up,Heading);
        foreach(var offset in C.ExitOffsets.Where(v=>Mathf.Abs(v.X)>C.Epsilon).OrderBy(v=>Mathf.Sign(v.X)==_boardingSide?0:1))
        {
            Vector3 spot=GlobalPosition+frame*offset;
            using var ray=PhysicsRayQueryParameters3D.Create(spot+Vector3.Up*C.DismountRayHeight,spot-Vector3.Up*C.DismountRayDepth,D.GroundLayer);
            var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
            if(hit.Count==0 || hit[C.HitNormalKey].AsVector3().Y<C.GroundNormalMin)continue;
            var floor=hit[C.HitPositionKey].AsVector3();
            if(Mathf.Abs(floor.Y-GlobalPosition.Y)>C.DismountMaxDrop)continue;
            spot=floor+Vector3.Up*C.DismountClearance;
            query.Transform=new Transform3D(Basis.Identity,spot+Vector3.Up*shape.Height*D.Half);
            if(GetWorld3D().DirectSpaceState.IntersectShape(query).Count>0)continue;
            // A clear landing capsule alone could still be across a thin wall.
            using var access=PhysicsRayQueryParameters3D.Create(GlobalPosition+Vector3.Up,spot+Vector3.Up,D.GroundLayer|D.ActorLayer);
            access.Exclude=new Godot.Collections.Array<Rid>{GetRid(),Rider.GetRid()};
            if(GetWorld3D().DirectSpaceState.IntersectRay(access).Count>0)continue;
            position=spot;return true;
        }
        return false;
    }
    // 恢复坐骑初始状态，可让它留在场外等待召唤。
    public void ResetMount(bool waitForCall=false)
    {
        EndCall(false);RestoreStamina();
        _impactDust?.Clear();
        if(Rider!=null)ReleaseRider(Rider.GlobalPosition);
        Visible=!waitForCall;CollisionLayer=waitForCall?0:D.ActorLayer;
        CollisionMask=waitForCall?0:D.GroundLayer|D.ActorLayer;
        State=MountState.Empty;LastExitBlocked=false;_transitionTime=0;Transform=_spawn;Velocity=Vector3.Zero;_speed=ActualSpeed=0;PlayGait(C.IdleClip,true);
    }
    // 推进召马、上下马、移动碰撞、耐力和骑姿。
    public void Simulate(float delta,Vector3 direction,bool gallop,bool walk,float rate)
    {
        if(!Visible || delta<=0 || rate<=0)return;
        if(Rider!=null && !IsInstanceValid(Rider)){Rider=null;State=MountState.Empty;}
        float elapsed=delta*rate;_impactDust.Advance(elapsed);
        _impactLabelTime=Mathf.Max(0,_impactLabelTime-elapsed);
        if(IsCalling){AdvanceStamina(elapsed,false);AdvanceCall(elapsed);return;}
        if(AdvanceTransition(elapsed)){AdvanceStamina(elapsed,false);return;}
        direction.Y=0;direction=direction.LimitLength();
        if(Rider==null || State==MountState.Stopping || Rider.MountedMovementLocked)direction=Vector3.Zero;
        if(Rider?.MountedMovementLocked==true)_speed=0;
        float chargeDistance=0;
        bool charging=Rider!=null && Rider.TryGetMountedCharge(elapsed,out chargeDistance);
        bool moving=direction.LengthSquared()>C.Epsilon;
        gallop=gallop && !Exhausted;
        float target=moving?(gallop?Profile.GallopSpeed:walk?Profile.WalkSpeed:Profile.TrotSpeed):0;
        _speed=Mathf.MoveToward(_speed,target,(target<_speed?Profile.Braking:Profile.Acceleration)*elapsed);
        if(moving && !charging)
        {
            float desired=Mathf.Atan2(direction.X,direction.Z);
            float change=Mathf.Clamp(Mathf.AngleDifference(Heading,desired),-Profile.TurnSpeed*elapsed,Profile.TurnSpeed*elapsed);
            Rotation+=Vector3.Up*change;
        }
        Vector3 forward=Vector3.Back.Rotated(Vector3.Up,Heading);
        // Slow down during a tight reversal instead of skating sideways.
        float alignment=moving?Mathf.Max(0,forward.Dot(direction)):D.Unit;
        Vector3 travel=forward*_speed*alignment*rate;
        if(charging)travel=forward*chargeDistance/delta;
        // The impact frame may end with zero travel. Use the incoming speed,
        // limited by actual approach, so pushing against a wall cannot build momentum.
        float impactSpeed=charging?chargeDistance/elapsed:Mathf.Min(_speed*alignment,ActualSpeed+Profile.Acceleration*elapsed);
        if(Rider!=null)travel+=Rider.MountedKnockback(elapsed)/delta;
        Velocity=new(travel.X,IsOnFloor()?C.FloorVelocity:Velocity.Y-C.Gravity*elapsed,travel.Z);
        Vector3 before=GlobalPosition;MoveAndSlide();Vector3 distance=GlobalPosition-before;distance.Y=0;
        ActualSpeed=distance.Length()/elapsed;
        if(ActualSpeed>C.MovingThreshold)LastExitBlocked=false;
        AdvanceStamina(elapsed,moving && gallop && !charging && ActualSpeed>=C.GallopThreshold);
        ResolveHorseContacts(forward,impactSpeed);
        if(charging)
        {
            _speed=Mathf.Min(ActualSpeed,Profile.GallopSpeed);
            for(int i=0;i<GetSlideCollisionCount();i++)
                if(Mathf.Abs(GetSlideCollision(i).GetNormal().Y)<LvBuSkillSettings.WallNormalThreshold)Rider?.BlockMountedCharge();
        }
        AdvanceGait(elapsed);
        Rider?.UpdateRidingPose(elapsed);
        ApplyRiderRecoil();
        if(State==MountState.Stopping && _speed<=MountTransitionSettings.StopSpeed && ActualSpeed<=MountTransitionSettings.StopSpeed)StartDismount();
        string nextLabel=Rider==null?Localization.Tr(L.RidingApproach):Localization.Tr(L.RidingStatusPrefix)+StateLabel;
        if(_label.Text!=nextLabel)_label.Text=nextLabel;
    }
    // 根据实际速度匹配步态与步频。
    private void AdvanceGait(float elapsed)
    {
        string gait=ActualSpeed<C.MovingThreshold?C.IdleClip:
            Rider?.MountedMovementLocked==true || ActualSpeed<C.TrotThreshold?HorseRunSettings.Gaits[0]:
            ActualSpeed<C.GallopThreshold?HorseRunSettings.Gaits[1]:HorseRunSettings.Gaits[2];
        PlayGait(gait);
        float stride=gait==HorseRunSettings.Gaits[0]?C.WalkStride:gait==HorseRunSettings.Gaits[1]?C.TrotStride:C.GallopStride;
        float animationRate=gait==C.IdleClip?D.Unit:Mathf.Clamp(ActualSpeed*(float)Animator.CurrentAnimationLength/stride,C.MinAnimationRate,C.MaxAnimationRate);
        Animator.Advance(elapsed*animationRate);
    }
}
