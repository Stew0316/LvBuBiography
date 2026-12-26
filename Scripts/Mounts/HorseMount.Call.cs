using Godot;
using C=LvBuBiography.HorseCallSettings;
using D=LvBuBiography.CharacterDefaults;
using R=LvBuBiography.RidingSettings;

namespace LvBuBiography;

public partial class HorseMount
{
    public bool IsCalling=>_caller!=null;
    public bool CallBlocked {get;private set;}
    public HorseCallAreaConfig CallArea => _callArea;
    private CharacterActor _caller;
    private HorseCallAreaConfig _callArea = HorseCallAreaConfig.CreateCourtyardDefault();
    private float _callClock,_routeDelay,_blockedTime,_callPace;
    private Vector3 _goal,_trackedPosition;
    private Vector3? _via;
    private bool _waitingForRoute;

    internal SoldierDisplay Formation { get; set; }

    // 供任意新关卡注入召马起跑点与地表高度规则（野外场景可传 HorseCallAreaConfig.CreateOpenField）。
    public void ConfigureCallArea(HorseCallAreaConfig area)
        => _callArea = area ?? HorseCallAreaConfig.CreateCourtyardDefault();

    // 召马过程中让会移动的士卒避开马身、马头和上马位置，实际移动仍检测碰撞。
    internal Vector3 PassageFor(Vector3 position, float radius)
    {
        if (!IsCalling) return Vector3.Zero;
        Vector3 start = Flat(GlobalPosition), end = Flat(_via ?? _goal);
        Vector3 point = Flat(position);
        Vector3 line = (end - start).Normalized();
        if (line.IsZeroApprox()) return Vector3.Zero;
        end += line * SoldierGroupSettings.HeadRoom;
        Vector3 away = point - Geometry3D.GetClosestPointToSegment(point, start, end);
        if (away.Length() > radius + SoldierGroupSettings.Passage) return Vector3.Zero;
        return away.IsZeroApprox() ? Vector3.Up.Cross(line) : away.Normalized();
    }

    // 从场外或马匹当前的位置选择可达的召马路线。
    public bool TryCall(CharacterActor actor,Camera3D camera)
    {
        if(!CanInteract(actor) || CanMount(actor))return false;
        _caller=actor;
        _callClock=_blockedTime=_speed=0;
        _waitingForRoute=CallBlocked=false;
        // A horse already in the yard always departs from its real location.
        if(Visible)
        {
            if(PlanApproach(GlobalPosition))return true;
        }
        else
        {
            foreach(var offset in _callArea.ApproachOffsets)
            {
                float sx = _callArea.RelativeToCaller ? actor.GlobalPosition.X + offset.X : offset.X;
                float sz = _callArea.RelativeToCaller ? actor.GlobalPosition.Z + offset.Y : offset.Y;
                float sy = _callArea.UseEntranceSill ? _callArea.OuterFloorY : _callArea.GroundHeightSampler(sx, sz);
                var start=new Vector3(sx, sy + C.GroundGap, sz);
                if(!OutsideView(camera,start) || !PlanApproach(start))continue;
                var direction=(_via??_goal)-start;
                Rotation=Vector3.Up*ModelYaw(direction);
                GlobalPosition=start;
                ResetPhysicsInterpolation();
                CollisionLayer=D.ActorLayer;CollisionMask=D.GroundLayer|D.ActorLayer;
                Visible=true;
                return true;
            }
        }
        EndCall(true);
        return false;
    }

    // 将水平前向向量换算为匹配马匹源朝向的偏航角。
    private static float ModelYaw(Vector3 forward)=>Mathf.Atan2(forward.X,forward.Z)-Mathf.Atan2(R.SourceForward.X,R.SourceForward.Z);
    // 将三维向量投影到水平面以忽略高度分量。
    private static Vector3 Flat(Vector3 v)=>new(v.X,0,v.Z);

    // 判断指定召马出生点是否完全位于当前摄像机视野之外。
    private static bool OutsideView(Camera3D camera,Vector3 start)
    {
        var point=start+Vector3.Up*R.LabelPosition.Y*D.Half;
        if(camera.Projection==Camera3D.ProjectionType.Perspective && camera.IsPositionBehind(point))return true;
        var screen=camera.GetViewport().GetVisibleRect();
        var center=camera.UnprojectPosition(point);
        if(camera.Projection==Camera3D.ProjectionType.Perspective)
            return !screen.HasPoint(center);
        // Orthographic projection. Include the head and tail even while turning.
        float pixelsPerMetre=screen.Size.Y/camera.Size;
        var up=camera.GlobalBasis.Y;
        float vertical=R.LabelPosition.Y*D.Half*Mathf.Abs(up.Y)+C.ScreenPadding*Flat(up).Length();
        return !screen.Intersects(new Rect2(center,Vector2.Zero).GrowIndividual(
            C.ScreenPadding*pixelsPerMetre,vertical*pixelsPerMetre,C.ScreenPadding*pixelsPerMetre,vertical*pixelsPerMetre));
    }

    // 结束当前召马流程并重置速度、路线与待机步态。
    private void EndCall(bool blocked)
    {
        _caller=null;_via=null;CallBlocked=blocked;
        _speed=ActualSpeed=0;Velocity=Vector3.Zero;
        PlayGait(R.IdleClip);
    }

    // 规划时允许主动避让的编队让路，墙体、待命士卒和其他角色仍然阻挡路线。
    private bool PlanApproach(Vector3 start)
    {
        var target=_caller.GlobalPosition;
        var excluded=new Godot.Collections.Array<Rid>{GetRid()};
        if(Formation?.AiEnabled==true)
            foreach(var unit in Formation.Combatants)excluded.Add(unit.GetRid());
        var sight=new Godot.Collections.Array<Rid>(excluded){_caller.GetRid()};
        using var box=new BoxShape3D();
        using var query=new PhysicsShapeQueryParameters3D{
            Shape=box,CollisionMask=D.GroundLayer|D.ActorLayer,Margin=R.QueryMargin,
            Exclude=excluded};
        var space=GetWorld3D().DirectSpaceState;
        bool Clear(Vector3 a,Vector3 b)
        {
            var line=Flat(b-a);
            if(line.LengthSquared()<R.Epsilon)return false;
            var frame=new Basis(Vector3.Up,ModelYaw(line));
            // Sweep the full oriented body along this straight leg. The bottom
            // strip is reserved for the raised entrance stone, stepped over below.
            box.Size=new Vector3(LocalBody.Size.X+line.Length(),LocalBody.Size.Y-C.MaxStep,
                LocalBody.Size.Z+C.RouteMargin);
            var mid=Flat(a+line*D.Half);
            float groundY=_callArea.UseEntranceSill?0f:_callArea.GroundHeightSampler(mid.X,mid.Z);
            var center=new Vector3(mid.X,groundY,mid.Z)+frame*_bodyCenter+Vector3.Up*(C.MaxStep*D.Half);
            query.Transform=new Transform3D(frame,center);
            return space.IntersectShape(query,1).Count==0;
        }
        bool FinishFrom(Vector3 last,bool turn)
        {
            var line=Flat(target-last);
            float length=line.Length();
            if(length<=C.ShoulderGap)return false;
            float tangent=Mathf.Asin(C.ShoulderGap/length);
            foreach(int side in C.SideSigns)
            {
                var stop=last+line.Rotated(Vector3.Up,tangent*side)*Mathf.Cos(tangent);
                stop.Y=target.Y;
                if(!Clear(last,stop))continue;
                using var ray=PhysicsRayQueryParameters3D.Create(target+Vector3.Up,stop+Vector3.Up,D.GroundLayer|D.ActorLayer);
                ray.Exclude=sight;
                if(space.IntersectRay(ray).Count!=0)continue;
                _via=turn?last:null;_goal=stop;_trackedPosition=target;_routeDelay=C.RetryDelay;
                float travel=Flat(last-start).Length()+Flat(stop-last).Length();
                float remaining=Mathf.Max(C.ArrivalTime-_callClock-C.RampAllowance,C.RetryDelay);
                _callPace=Mathf.Clamp(travel/remaining,C.MinPace,Profile.GallopSpeed);
                return true;
            }
            return false;
        }
        if(FinishFrom(start,false))return true;
        if(_callArea.UseEntranceSill && start.Z>_callArea.EntranceZ)
            foreach(float x in _callArea.GateLaneOffsets)
            {
                var lane=new Vector3(x,0,_callArea.InsideGateZ);
                if(Clear(start,lane) && FinishFrom(lane,true))return true;
            }
        var lateral=Vector3.Up.Cross(Flat(target-start).Normalized());
        foreach(float fraction in C.BypassFractions)
        foreach(float width in C.BypassOffsets)
        {
            var bend=start.Lerp(target,fraction)+lateral*width;
            bend.Y=_callArea.UseEntranceSill?0f:_callArea.GroundHeightSampler(bend.X,bend.Z);
            if(Clear(start,bend) && FinishFrom(bend,true))return true;
        }
        return false;
    }

    // 计算召马行进途中的地面贴合高度（演武院支持跨过南门矮石坎，野外场景直接采样地形高度）。
    private float CallHeight(Vector3 position,Basis frame)
    {
        if(!_callArea.UseEntranceSill)
            return _callArea.GroundHeightSampler(position.X, position.Z) + C.GroundGap;
        // Only the low sill at the open entrance is climbable. Keep the box
        // clear from first forehoof to last hind hoof, then descend smoothly.
        float distance=position.Z-_callArea.EntranceZ;
        float depth=Mathf.Abs(frame.X.Z)*_bodyHalfSize.X+Mathf.Abs(frame.Z.Z)*_bodyHalfSize.Z;
        float gap=Mathf.Abs(distance+(frame*_bodyCenter).Z)-depth-_callArea.EntranceHalfDepth;
        return C.GroundGap+Mathf.Lerp(_callArea.EntranceTopY,distance>0?_callArea.OuterFloorY:0,Mathf.SmoothStep(0,C.StrideRamp,gap));
    }

    // 逐帧推进召马寻路、转向、奔跑接近与受阻判定。
    private void AdvanceCall(float elapsed)
    {
        _callClock+=elapsed;_routeDelay-=elapsed;
        if(!IsInstanceValid(_caller) || !_caller.IsInsideTree() || _caller.IsDefeated || _caller.IsMounted)
        {EndCall(false);return;}
        if(_callClock>C.MaxTime || _blockedTime>C.GiveUpTime){EndCall(true);return;}
        bool moved=Flat(_caller.GlobalPosition-_trackedPosition).Length()>C.FollowDistance;
        // The caller can run to meet the horse before it reaches the planned stop.
        if(moved && WithinMountRange(_caller) && FindBoardingPoint(_caller,out _,out _))
        {EndCall(false);return;}
        if(_routeDelay<=0 && (moved || _waitingForRoute || _blockedTime>C.StuckTime))
        {
            _routeDelay=C.RetryDelay;
            _waitingForRoute=!PlanApproach(GlobalPosition);
        }
        if(_waitingForRoute)
        {
            _blockedTime+=elapsed;ActualSpeed=_speed=0;AdvanceGait(elapsed);
            return;
        }
        if(_via.HasValue && Flat(_via.Value-GlobalPosition).Length()<=C.CornerTolerance)_via=null;
        var line=Flat((_via??_goal)-GlobalPosition);
        float remaining=line.Length();
        if(!_via.HasValue && remaining<=C.StopTolerance)
        {
            if(moved && PlanApproach(GlobalPosition))return;
            EndCall(!WithinMountRange(_caller) || !FindBoardingPoint(_caller,out _,out _));
            return;
        }
        float change=Mathf.Clamp(Mathf.AngleDifference(Rotation.Y,ModelYaw(line)),-C.TurnRate*elapsed,C.TurnRate*elapsed);
        var turn=new Basis(Vector3.Up,Rotation.Y+change);
        bool turning=Mathf.Abs(change)>R.Epsilon &&
            !TestMove(new Transform3D(turn,GlobalPosition+Vector3.Up*C.GroundGap),Vector3.Zero,recoveryAsCollision:true);
        if(turning)Rotation+=Vector3.Up*change;
        float error=Mathf.Abs(Mathf.AngleDifference(Rotation.Y,ModelYaw(line)));
        float corner=_via.HasValue?C.SlowTurnSpeed:0;
        float pace=Mathf.Min(_callPace,Mathf.Sqrt(corner*corner+Profile.Braking*remaining*2));
        if(error>C.TurnTolerance)pace=0;
        _speed=Mathf.MoveToward(_speed,pace,(pace<_speed?Profile.Braking:Profile.Acceleration)*elapsed);
        var motion=error>C.TurnTolerance?Vector3.Zero:line.Normalized()*Mathf.Min(_speed*elapsed,remaining);
        var before=GlobalPosition;
        motion.Y=CallHeight(before+motion,GlobalBasis)-before.Y;
        MoveAndCollide(motion);
        ActualSpeed=Flat(GlobalPosition-before).Length()/elapsed;
        if(ActualSpeed>R.MovingThreshold || (turning && error>C.TurnTolerance))_blockedTime=0;
        else _blockedTime+=elapsed;
        AdvanceGait(elapsed);
    }
}
