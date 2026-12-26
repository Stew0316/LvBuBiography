using Godot;
using System.Linq;
using F=LvBuBiography.MountedFallSettings;

namespace LvBuBiography;

public enum MountFallPhase { None, Airborne, Down, Rising, Collapsing }

public partial class CharacterActor
{
    public MountFallPhase FallPhase { get; private set; }
    public bool IsRecoveringFromFall=>FallPhase!=MountFallPhase.None;
    private float _fallTime,_fallSide;
    private Transform3D[] _fallTakeoff;
    private readonly Vector3[] _standingSoles=new Vector3[RidingSettings.Legs.Length];
    private Vector3 _fallStart,_fallFocus;
    private Basis _takeoffBasis,_floorFrame;
    private HorseMount _fallHorse;
    private int _fallNeck,_nearPlume,_farPlume;
    private float _standHeight;

    // 只在落马时让镜头从鞍座平滑跟随到地面。
    internal Vector3 FallCameraFocus(Vector3 standingFocus)=>_fallHorse==null?standingFocus:_fallFocus.Lerp(standingFocus,
        Mathf.SmoothStep(0,F.Flight,_fallTime));
    // 计算落马途中骨盆的抛物线位置。
    internal static Vector3 FallPath(Vector3 start,Vector3 ground,float t)=>
        start.Lerp(ground+Vector3.Up*F.TouchdownHeight,t)+Vector3.Up*(F.Arc*4*t*(1-t));

    // 从实际骑姿飞离马鞍并预留落点。
    private void BeginMountedFall(Vector3 floor,float heading)
    {
        _fallHorse=Mount;
        _fallFocus=Mount.GlobalPosition+RidingSettings.CameraFocus;
        _fallStart=Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_ridePelvis).Origin;
        _takeoffBasis=Visual.GlobalBasis.Orthonormalized();
        _fallTakeoff=Enumerable.Range(0,Skeleton.GetBoneCount()).Select(Skeleton.GetBonePose).ToArray();
        BindFallBones();
        _floorFrame=new Basis(Vector3.Up,heading);
        _fallSide=Mathf.Sign((floor-_fallStart).Dot(_floorFrame.X));
        _hitFeedback?.RestorePose();
        ClearMountedAttack();
        Mount=null;Velocity=Vector3.Zero;ActualSpeed=0;
        _hitStunRemaining=_knockRemaining=0;

        // Reserve the verified landing spot with the actor capsule so another actor
        // cannot step into it during flight. The rig travels from the actual saddle pose.
        GlobalPosition=floor;
        CollisionMask=_rideMask;
        CollisionLayer=_rideLayer & ~AttackSettings.TargetLayer;
        SetHeading(heading);
        RestoreRidingBase();
        _standHeight=(Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_ridePelvis).Origin).Y-floor.Y;
        for(int i=0;i<_rideLegs.Length;i++)_standingSoles[i]=RidingSoleWorld(i);
        _fallTime=0;FallPhase=MountFallPhase.Airborne;
        PoseMountedFall();
    }

    // 绑定颈部和冠羽，倒地时按躯干角度展开。
    private void BindFallBones()
    {
        _fallNeck=Skeleton.FindBone(F.NeckBone);
        _nearPlume=Skeleton.FindBone(_mirroredRide?CavalrySettings.Plume:F.NearPlume);
        _farPlume=Skeleton.FindBone(F.FarPlume);
    }

    // 推进着地、回弹和起身，致命一击只推进到躺稳。
    private void AdvanceMountedFall(float elapsed)
    {
        if(IsDefeated && _fallTime>=F.Flight+F.ReboundTime)return;
        var previous=_fallTime;
        _fallTime+=elapsed;
        if(previous>=F.Flight+F.ReboundTime && _fallTime<F.Flight+F.Down)return;
        if((FallPhase==MountFallPhase.Airborne || FallPhase==MountFallPhase.Collapsing) && _fallTime>=F.Flight)
        {
            FallPhase=MountFallPhase.Down;
            if(IsDefeated && Definition.HasDefeatEffect)CollisionLayer=CollisionMask=0;
            if(IsInstanceValid(_fallHorse))_fallHorse.ShowLandingDust(GlobalPosition,_floorFrame.Z);
            _hitFeedback?.PlayLanding(GlobalPosition);
        }
        if(!IsDefeated && _fallTime>=F.Flight+F.Down)
        {
            FallPhase=MountFallPhase.Rising;
            if(_fallTime>=F.Flight+F.Down+F.Rise)
            {
                EndMountedFall();
                _staggerGrace=HitFeedbackSettings.StaggerGrace;
                Play(Definition.IdleAnimation,true);
                return;
            }
        }
        PoseMountedFall();
    }

    // 恢复站姿、网格和碰撞，使复位和普通起身共用清理逻辑。
    private void EndMountedFall()
    {
        if(!IsRecoveringFromFall)return;
        FallPhase=MountFallPhase.None;
        CollisionLayer=DefaultCollisionLayer;CollisionMask=DefaultCollisionMask;
        Visual.Position=Vector3.Zero;SetHeading(Heading);
        if(_rideBase!=null)RestoreRidingBase();
        RestoreRidingMeshSeams();
        _rideBase=null;_fallTakeoff=null;_fallHorse=null;
    }

    // 混合起始姿势与地面支撑姿势，步战先屈膝后向后倒，骑战沿抛物线落地。
    private void PoseMountedFall()
    {
        float air=Mathf.Clamp(_fallTime/F.Flight,0,1);
        float rise=IsDefeated?0:Mathf.Clamp((_fallTime-F.Flight-F.Down)/F.Rise,0,1);
        float leave=Mathf.SmoothStep(0,F.FreeOfSaddle,air);
        float ready=Mathf.SmoothStep(F.ReadyBlend,1,rise);
        bool onFoot=_fallHorse==null;
        float drop=onFoot?Gesture(DefeatSettings.Times,DefeatSettings.Tilt,air):Mathf.SmoothStep(0,1,air);
        float rebound=Mathf.Sin(Mathf.Pi*Mathf.Clamp((_fallTime-F.Flight)/F.ReboundTime,0,1));
        float roll=air<F.RollPeak?Mathf.SmoothStep(0,F.RollPeak,air):1-Mathf.SmoothStep(F.RollPeak,1,air);
        if(onFoot)roll=Gesture(DefeatSettings.Times,DefeatSettings.Buckle,air);
        float pitch=Gesture(F.RiseKeys,F.Pitch,rise)*drop;
        float spine=Gesture(F.RiseKeys,F.Spine,rise)+F.TuckPitch*roll;
        Vector3 pelvis=air<1?FallPath(_fallStart,GlobalPosition,air):
            GlobalPosition+Vector3.Up*(Mathf.Lerp(Gesture(F.RiseKeys,F.HipHeight,rise),_standHeight,ready)+F.ReboundHeight*rebound)+
            _floorFrame.Z*Gesture(F.RiseKeys,F.HipTravel,rise);
        if(onFoot && air<1)
        {
            float sink=Gesture(DefeatSettings.Times,DefeatSettings.Sink,air);
            pelvis=_fallStart.Lerp(GlobalPosition+Vector3.Up*F.TouchdownHeight,sink);
        }
        bool weiYanDown=IsDefeated && _mirroredRide;
        if(weiYanDown)pelvis-=Vector3.Up*(DefeatSettings.WeiYanBodyDrop*drop);
        RestoreRidingBase();SetHeading(Heading);
        Visual.GlobalBasis=new Basis(_floorFrame.Z,Mathf.DegToRad(-_fallSide*F.RollDegrees*roll))*
            new Basis(_floorFrame.X,Mathf.DegToRad(pitch))*_takeoffBasis.Slerp(Visual.GlobalBasis.Orthonormalized(),leave);
        Visual.GlobalPosition+=pelvis-Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_ridePelvis).Origin;

        var side=Vector3.Up.Cross(Definition.SourceForward.Normalized());
        RotateRideBone(_rideSpine,side,Mathf.DegToRad(spine));
        RotateRideBone(_fallNeck,side,Mathf.DegToRad(F.NeckBend*drop*(1-ready)));
        float brush=Mathf.Max(0,pitch/F.BackPitch);
        float plumeLift=Mathf.DegToRad(F.PlumeLift*brush);
        RotateRideBone(_nearPlume,side,_mirroredRide?Mathf.DegToRad(CavalrySettings.FallPlumeLift*brush):plumeLift);
        RotateRideBone(_farPlume,side,plumeLift);
        if(!_mirroredRide)RotateRideBone(_nearPlume,Vector3.Up,Mathf.DegToRad(F.NearSweep*brush));
        RotateRideBone(_farPlume,Vector3.Up,Mathf.DegToRad(F.FarSweep*brush));
        RotateRideBone(_rideCape,side,Mathf.DegToRad(Gesture(F.RiseKeys,_mirroredRide?CavalrySettings.FallCape:F.Cape,rise)*drop));
        var armAxis=_mirroredRide?-Definition.SourceForward.Normalized():Definition.SourceForward.Normalized();
        RotateRideBone(_rideWeaponShoulder,armAxis,Mathf.DegToRad(Gesture(F.RiseKeys,F.ArmSpread,rise)));
        RotateRideBone(_rideWeaponHand,armAxis,Mathf.DegToRad(Gesture(F.RiseKeys,F.HandRoll,rise)));
        float plant=Mathf.SmoothStep(F.ArmPlant,1,air);
        float tuck=Gesture(F.RiseKeys,F.FootTuck,rise);
        for(int i=0;i<_rideLegs.Length;i++)
        {
            Vector3 heel=GlobalPosition+_floorFrame*F.Heels[i];
            if(weiYanDown)heel+=Vector3.Up*DefeatSettings.WeiYanHeelLift;
            Vector3 support=heel.Lerp(_standingSoles[i],tuck);
            Vector3 foot=(pelvis+_floorFrame*F.AirFeet[i]).Lerp(support,plant);
            if(onFoot)foot=_standingSoles[i].Lerp(heel,drop);
            float footPitch=onFoot?F.HeelPitch*drop:Mathf.Lerp(F.AirFootPitch,F.HeelPitch*(1-tuck),plant);
            SolveRidingFoot(i,foot,footPitch-pitch);
        }
        Vector3 palm=(pelvis+_floorFrame*(_mirroredRide?CavalrySettings.AirPalm:F.AirPalm))
            .Lerp(GlobalPosition+_floorFrame*(_mirroredRide?CavalrySettings.SupportPalm:F.SupportPalm),plant);
        var free=RidingPalmWorld;
        SolveRidingPalm(palm.Lerp(free,Mathf.SmoothStep(F.ArmPlant,F.ArmRelease,rise)));
        // Blend local joint rotations, never scale the limbs or detach the held prop.
        if(leave<1 || ready>0)
            for(int i=0;i<_rideBase.Length;i++)
            {
                var pose=Skeleton.GetBonePose(i);
                Skeleton.SetBonePose(i,leave<1?_fallTakeoff[i].InterpolateWith(pose,leave):pose.InterpolateWith(_rideBase[i],ready));
            }
    }
}
