using Godot;
using System.Linq;
using C=LvBuBiography.RidingSettings;
using T=LvBuBiography.MountTransitionSettings;
using D=LvBuBiography.CharacterDefaults;
using L=LvBuBiography.LocalizationKeys;
namespace LvBuBiography;

public enum MountState { Empty, Mounting, Seated, Stopping, Dismounting, ReturningToSeat, ReturningToGround }

public partial class HorseMount
{
    public MountState State {get;private set;}
    public bool IsTransitioning=>State!=MountState.Empty && State!=MountState.Seated;
    public bool LastExitBlocked {get;private set;}
    public float TransitionProgress=>Mathf.Clamp(_transitionTime/(State==MountState.Mounting || State==MountState.ReturningToGround?T.MountDuration:T.DismountDuration),0,1);
    public float SeatedBlend=>State==MountState.Mounting || State==MountState.ReturningToGround?TransitionProgress:State==MountState.Dismounting || State==MountState.ReturningToSeat?1-TransitionProgress:Rider!=null?1:0;
    public string StateLabel=>State==MountState.Mounting?Localization.Tr(L.MountMounting):State==MountState.Stopping?Localization.Tr(L.MountBraking):State==MountState.Dismounting?Localization.Tr(L.MountDismounting):State==MountState.ReturningToSeat?Localization.Tr(L.MountReturning):State==MountState.ReturningToGround?Localization.Tr(L.MountReturningGround):RiderStateLabel;
    private Transform3D _bodyRestInverse = Transform3D.Identity;
    // 将马匹模型空间接触点转换为世界坐标（复用已缓存的躯干逆 Rest 变换）。
    public Vector3 ModelContactWorld(Vector3 point)=>Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_body)*_bodyRestInverse*point;
    // 获取指定侧马镫在世界空间中的位置。
    public Vector3 StirrupWorld(int leg)=>ModelContactWorld(T.StirrupModel[leg]);
    private float _transitionTime, _boardingSide=1;
    private Vector3 _landingPoint, _mountStartGround;

    // 检查上马条件与路径畅通后开始角色上马过渡。
    private bool TryStartMount(CharacterActor actor)
    {
        if(!CanMount(actor) || !FindBoardingPoint(actor,out var ground,out float side))return false;
        Rider=actor;_speed=ActualSpeed=0;Velocity=Vector3.Zero;PlayGait(C.IdleClip,true);
        CollisionLayer=D.ActorLayer|AttackSettings.TargetLayer;
        _mountStartGround=actor.GlobalPosition;_boardingSide=side;_transitionTime=0;LastExitBlocked=false;
        actor.BeginRiding(this);actor.PrepareMountMotion(ground,side,true);
        if(!TransitionPathClear(actor))
        { ReleaseRider(_mountStartGround);return false; }
        State=MountState.Mounting;actor.ApplyMountMotion(0,0);_label.Text=Localization.Tr(L.MountMounting);return true;
    }
    // 响应下马请求，马匹高速行进时先制动再执行下马。
    private bool RequestDismount()
    {
        if(Rider==null || IsTransitioning || !Rider.CanDismount)return false;
        if(!FindDismountPosition(out _)){LastExitBlocked=true;return false;}
        LastExitBlocked=false;
        if(_speed>T.StopSpeed || ActualSpeed>T.StopSpeed)State=MountState.Stopping;
        else StartDismount();
        return IsTransitioning;
    }
    // 选定安全落点并启动骑手下马过渡动作。
    private void StartDismount()
    {
        if(!FindDismountPosition(out _landingPoint)){State=MountState.Seated;LastExitBlocked=true;return;}
        _boardingSide=Mathf.Sign((new Basis(Vector3.Up,Heading).Inverse()*(_landingPoint-GlobalPosition)).X);
        Rider.PrepareMountMotion(_landingPoint,_boardingSide,false);
        if(!TransitionPathClear(Rider)){State=MountState.Seated;LastExitBlocked=true;return;}
        _transitionTime=0;State=MountState.Dismounting;PlayGait(C.IdleClip,true);Rider.UpdateRidingPose(0);
    }
    // 推进上下马及受阻回退的状态与过渡动画。
    private bool AdvanceTransition(float elapsed)
    {
        if(State!=MountState.Mounting && State!=MountState.ReturningToGround && State!=MountState.Dismounting && State!=MountState.ReturningToSeat)return false;
        if(Rider==null || !IsInstanceValid(Rider)){Rider=null;State=MountState.Empty;return false;}
        _speed=ActualSpeed=0;Velocity=Vector3.Zero;PlayGait(C.IdleClip);Animator.Advance(elapsed);
        bool mounting=State==MountState.Mounting || State==MountState.ReturningToGround;
        float duration=mounting?T.MountDuration:T.DismountDuration;
        if(!mounting && State==MountState.Dismounting && (!LandingClear(Rider,_landingPoint) || !TransitionPoseClear(Rider,Rider.MountMotionPelvis(1-Mathf.Min(1,(_transitionTime+elapsed)/duration)))))
        {State=MountState.ReturningToSeat;LastExitBlocked=true;}
        if(mounting && State==MountState.Mounting)
        {
            float next=Mathf.Min(1,(_transitionTime+elapsed)/duration);
            if(!TransitionPoseClear(Rider,Rider.MountMotionPelvis(next)))
            {State=MountState.ReturningToGround;LastExitBlocked=true;}
        }
        bool returning=State==MountState.ReturningToSeat || State==MountState.ReturningToGround;
        _transitionTime=Mathf.Clamp(_transitionTime+(returning?-elapsed:elapsed),0,duration);
        float phase=_transitionTime/duration;
        Rider.ApplyMountMotion(mounting?phase:1-phase,elapsed);
        string transitionLabel=StateLabel;
        if(_label.Text!=transitionLabel)_label.Text=transitionLabel;
        if(returning && _transitionTime<=0)
        {
            if(mounting)
            {
                if(LandingClear(Rider,_mountStartGround))ReleaseRider(_mountStartGround);
                else if(FindDismountPosition(out var safe))ReleaseRider(safe);
                else ReleaseRider(_mountStartGround);
            }
            else {State=MountState.Seated;Rider.UpdateRidingPose(0);}
        }
        else if(!returning && _transitionTime>=duration)
        {
            if(mounting){State=MountState.Seated;Rider.UpdateRidingPose(0);}
            else if(LandingClear(Rider,_landingPoint))ReleaseRider(_landingPoint);
            else {State=MountState.ReturningToSeat;LastExitBlocked=true;}
        }
        return true;
    }
    // 在马匹两侧查找距离最近且可达的安全上马地面位置。
    private bool FindBoardingPoint(CharacterActor actor,out Vector3 point,out float side)
    {
        point=Vector3.Zero;side=1;
        var frame=new Basis(Vector3.Up,Heading);
        foreach(var offset in C.ExitOffsets.Where(v=>Mathf.Abs(v.X)>C.Epsilon).OrderBy(v=>(GlobalPosition+frame*v).DistanceSquaredTo(actor.GlobalPosition)))
        {
            if(!ResolveGround(actor,GlobalPosition+frame*offset,out var candidate))continue;
            if(candidate.DistanceTo(actor.GlobalPosition)>T.MaxBoardingTravel || !GroundPathClear(actor,candidate))continue;
            point=candidate;side=Mathf.Sign(offset.X);return true;
        }
        return false;
    }
    // 向下发射射线解析候选点的安全可站立地面坐标。
    private bool ResolveGround(CharacterActor actor,Vector3 spot,out Vector3 ground)
    {
        ground=spot;
        using var ray=PhysicsRayQueryParameters3D.Create(spot+Vector3.Up*C.DismountRayHeight,spot-Vector3.Up*C.DismountRayDepth,D.GroundLayer);
        var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
        if(hit.Count==0 || hit[C.HitNormalKey].AsVector3().Y<C.GroundNormalMin)return false;
        var floor=hit[C.HitPositionKey].AsVector3();
        if(Mathf.Abs(floor.Y-GlobalPosition.Y)>C.DismountMaxDrop)return false;
        ground=floor+Vector3.Up*C.DismountClearance;
        return LandingClear(actor,ground);
    }
    // 检测落点胶囊空间无阻挡且下方存在有效可站立地面。
    private bool LandingClear(CharacterActor actor,Vector3 point)
    {
        using var shape=new CapsuleShape3D {Radius=actor.Definition.ColliderRadius,Height=actor.Definition.ColliderHeight};
        using var query=new PhysicsShapeQueryParameters3D {Shape=shape,CollisionMask=D.GroundLayer|D.ActorLayer,Margin=C.QueryMargin,Exclude=new Godot.Collections.Array<Rid>{actor.GetRid()},Transform=new Transform3D(Basis.Identity,point+Vector3.Up*shape.Height*D.Half)};
        if(GetWorld3D().DirectSpaceState.IntersectShape(query).Count>0)return false;
        using var floorRay=PhysicsRayQueryParameters3D.Create(point+Vector3.Up*C.DismountClearance,point-Vector3.Up*(C.DismountClearance+T.RetryClearance),D.GroundLayer);
        var floor=GetWorld3D().DirectSpaceState.IntersectRay(floorRay);
        return floor.Count>0 && floor[C.HitNormalKey].AsVector3().Y>=C.GroundNormalMin;
    }
    // 沿角色走向马侧上马点的地面路径分段检测是否无障碍。
    private bool GroundPathClear(CharacterActor actor,Vector3 end)
    {
        int samples=Mathf.Max(1,Mathf.CeilToInt(actor.GlobalPosition.DistanceTo(end)/T.BoardPathStep));
        using var shape=new CapsuleShape3D {Radius=T.QueryRadius,Height=T.QueryHeight};
        using var query=new PhysicsShapeQueryParameters3D {Shape=shape,CollisionMask=D.GroundLayer|D.ActorLayer,Margin=C.QueryMargin,Exclude=new Godot.Collections.Array<Rid>{actor.GetRid()}};
        for(int i=0;i<=samples;i++)
        {
            query.Transform=new Transform3D(Basis.Identity,actor.GlobalPosition.Lerp(end,(float)i/samples)+Vector3.Up*T.QueryCenterHeight);
            if(GetWorld3D().DirectSpaceState.IntersectShape(query).Count>0)return false;
        }
        return true;
    }
    // 检测角色处于指定骨盆高度位置时的上下马姿态是否无碰撞。
    private bool TransitionPoseClear(CharacterActor actor,Vector3 pelvis)
    {
        float pelvisHeight=(actor.Skeleton.GetBoneGlobalRest(actor.Skeleton.FindBone(C.Pelvis)).Origin-actor.Definition.SourceFoot).Y*actor.Definition.ModelScale;
        using var shape=new CapsuleShape3D {Radius=T.QueryRadius,Height=T.QueryHeight};
        using var query=new PhysicsShapeQueryParameters3D {Shape=shape,CollisionMask=D.GroundLayer|D.ActorLayer,Margin=C.QueryMargin,Exclude=new Godot.Collections.Array<Rid>{actor.GetRid(),GetRid()},Transform=new Transform3D(Basis.Identity,pelvis+Vector3.Up*(T.QueryCenterHeight-pelvisHeight))};
        return GetWorld3D().DirectSpaceState.IntersectShape(query).Count==0;
    }
    // 沿整条上下马骨盆轨迹采样检测过渡路径是否畅通。
    private bool TransitionPathClear(CharacterActor actor)
    {
        for(int sample=0;sample<=T.PathSamples;sample++)
            if(!TransitionPoseClear(actor,actor.MountMotionPelvis((float)sample/T.PathSamples)))return false;
        return true;
    }
}
