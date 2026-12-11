using Godot;
using System;
using System.Linq;
using C = LvBuBiography.RidingSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class HorseMount : CharacterBody3D
{
    public CharacterActor Rider { get; private set; }
    public AnimationPlayer Animator { get; private set; }
    public Skeleton3D Skeleton { get; private set; }
    public float ActualSpeed { get; private set; }
    public float Heading => Rotation.Y + Mathf.Atan2(C.SourceForward.X,C.SourceForward.Z);
    public string Gait { get; private set; } = C.IdleClip;
    public string GaitLabel => Gait==C.IdleClip?C.IdleLabel:Gait==HorseRunSettings.Gaits[0]?C.WalkLabel:Gait==HorseRunSettings.Gaits[1]?C.TrotLabel:C.GallopLabel;
    public float GaitPhase => Animator.CurrentAnimationLength>0?(float)(Animator.CurrentAnimationPosition/Animator.CurrentAnimationLength):0;
    public Transform3D SaddleTransform => Skeleton.GlobalTransform * Skeleton.GetBoneGlobalPose(_body) * _seatOffset;
    private Transform3D _seatOffset, _spawn;
    private int _body;
    private float _speed;
    private Label3D _label;
    private string _idleKey;

    public override void _Ready()
    {
        _spawn=Transform;
        Animator=FindChildren(HorseRunSettings.DescendantPattern,nameof(AnimationPlayer),true,false).OfType<AnimationPlayer>().FirstOrDefault();
        Skeleton=FindChildren(HorseRunSettings.DescendantPattern,nameof(Skeleton3D),true,false).OfType<Skeleton3D>().FirstOrDefault();
        _body=Skeleton?.FindBone(C.BodyBone)??-1;
        if(Animator==null || _body<0 || HorseRunSettings.Gaits.Any(name=>!Animator.HasAnimation(name)))throw new InvalidOperationException(C.MissingRig);
        CollisionLayer=D.ActorLayer;CollisionMask=D.GroundLayer|D.ActorLayer;FloorSnapLength=C.FloorSnap;
        _seatOffset=Skeleton.GetBoneGlobalRest(_body).AffineInverse()*new Transform3D(Basis.Identity,C.SeatModelPosition);
        Animator.CallbackModeProcess=AnimationMixer.AnimationCallbackModeProcess.Manual;
        foreach(var name in HorseRunSettings.Gaits)Animator.GetAnimation(name).LoopMode=Animation.LoopModeEnum.Linear;
        BuildStandingAnimation();
        _label=new Label3D {Position=C.LabelPosition,FontSize=HorseRunSettings.LabelFontSize,OutlineSize=HorseRunSettings.LabelOutlineSize,Billboard=BaseMaterial3D.BillboardModeEnum.Enabled};
        AddChild(_label);PlayGait(C.IdleClip,true);_label.Text=C.Approach;
    }

    // Key every bone so returning from a gait restores four planted legs.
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
            float amount=moving<0?0:moving==0?C.IdleNeckDegrees:moving==1?C.IdleHeadDegrees:C.IdleTailDegrees;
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
    private void PlayGait(string gait,bool immediate=false)
    {
        if(!immediate && Gait==gait)return;
        Gait=gait;Animator.Play(gait==C.IdleClip?_idleKey:gait,immediate?0:C.AnimationBlend);Animator.Advance(0);
    }
    public bool CanMount(CharacterActor actor)
    {
        if(Rider!=null || actor==null || actor.IsMounted || actor.IsDefeated || actor.IsActing || actor.IsCombatLocked || !actor.Definition.UseRightHand || actor.IsUltimateActive)return false;
        Vector3 offset=actor.GlobalPosition-GlobalPosition;
        if(Mathf.Abs(offset.Y)>C.MountHeightTolerance)return false;
        offset.Y=0;
        if(offset.Length()>C.MountDistance)return false;
        using var ray=PhysicsRayQueryParameters3D.Create(actor.GlobalPosition+Vector3.Up,GlobalPosition+Vector3.Up,D.GroundLayer|D.ActorLayer);
        ray.Exclude=new Godot.Collections.Array<Rid>{actor.GetRid(),GetRid()};
        return GetWorld3D().DirectSpaceState.IntersectRay(ray).Count==0;
    }
    public bool TryMount(CharacterActor actor)=>TryStartMount(actor);
    public bool TryDismount()=>RequestDismount();
    private void ReleaseRider(Vector3 position)
    {
        var actor=Rider;Rider=null;State=MountState.Empty;_transitionTime=0;_speed=0;ActualSpeed=0;Velocity=Vector3.Zero;
        PlayGait(C.IdleClip,true);actor.EndRiding(position);_label.Text=C.Approach;
    }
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
    public void ResetMount()
    {
        if(Rider!=null)ReleaseRider(Rider.GlobalPosition);
        State=MountState.Empty;LastExitBlocked=false;_transitionTime=0;Transform=_spawn;Velocity=Vector3.Zero;_speed=ActualSpeed=0;PlayGait(C.IdleClip,true);
    }
    public void Simulate(float delta,Vector3 direction,bool gallop,bool walk,float rate)
    {
        if(delta<=0 || rate<=0)return;
        float elapsed=delta*rate;if(AdvanceTransition(elapsed))return;direction.Y=0;direction=direction.LimitLength();
        if(Rider==null || State==MountState.Stopping)direction=Vector3.Zero;
        float chargeDistance=0;
        bool charging=Rider!=null && Rider.TryGetMountedCharge(elapsed,out chargeDistance);
        bool moving=direction.LengthSquared()>C.Epsilon;
        float target=moving?(gallop?C.GallopSpeed:walk?C.WalkSpeed:C.TrotSpeed):0;
        _speed=Mathf.MoveToward(_speed,target,(target<_speed?C.Braking:C.Acceleration)*elapsed);
        if(moving && !charging)
        {
            float desired=Mathf.Atan2(direction.X,direction.Z);
            float change=Mathf.Clamp(Mathf.AngleDifference(Heading,desired),-C.TurnSpeed*elapsed,C.TurnSpeed*elapsed);
            Rotation+=Vector3.Up*change;
        }
        Vector3 forward=Vector3.Back.Rotated(Vector3.Up,Heading);
        // Slow down during a tight reversal instead of skating sideways.
        float alignment=moving?Mathf.Max(0,forward.Dot(direction)):D.Unit;
        Vector3 travel=forward*_speed*alignment*rate;
        if(charging)travel=forward*chargeDistance/delta;
        Velocity=new(travel.X,IsOnFloor()?C.FloorVelocity:Velocity.Y-C.Gravity*elapsed,travel.Z);
        Vector3 before=GlobalPosition;MoveAndSlide();Vector3 distance=GlobalPosition-before;distance.Y=0;
        ActualSpeed=distance.Length()/elapsed;
        if(charging)
        {
            _speed=Mathf.Min(ActualSpeed,C.GallopSpeed);
            for(int i=0;i<GetSlideCollisionCount();i++)
                if(Mathf.Abs(GetSlideCollision(i).GetNormal().Y)<LvBuSkillSettings.WallNormalThreshold)Rider.BlockMountedCharge();
        }
        string gait=ActualSpeed<C.MovingThreshold?C.IdleClip:ActualSpeed<C.TrotThreshold?HorseRunSettings.Gaits[0]:ActualSpeed<C.GallopThreshold?HorseRunSettings.Gaits[1]:HorseRunSettings.Gaits[2];
        PlayGait(gait);
        float stride=gait==HorseRunSettings.Gaits[0]?C.WalkStride:gait==HorseRunSettings.Gaits[1]?C.TrotStride:C.GallopStride;
        float animationRate=gait==C.IdleClip?D.Unit:Mathf.Clamp(ActualSpeed*(float)Animator.CurrentAnimationLength/stride,C.MinAnimationRate,C.MaxAnimationRate);
        Animator.Advance(elapsed*animationRate);
        Rider?.UpdateRidingPose(elapsed);
        if(State==MountState.Stopping && _speed<=MountTransitionSettings.StopSpeed)StartDismount();
        _label.Text=Rider==null?C.Approach:C.RidingStatus+StateLabel;
    }
}
