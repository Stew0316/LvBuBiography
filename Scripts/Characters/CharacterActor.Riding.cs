using Godot;
using System.Linq;
using C = LvBuBiography.RidingSettings;
using T = LvBuBiography.MountTransitionSettings;
using W = LvBuBiography.CavalrySettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    public HorseMount Mount { get; private set; }
    public bool IsMounted => Mount != null && GodotObject.IsInstanceValid(Mount);
    private Transform3D[] _rideBase, _rideRest, _ridePoseScratch;
    private readonly Vector3[] _motionPoints3 = new Vector3[3];
    private readonly Vector3[] _motionPoints5 = new Vector3[5];
    private static readonly float[] SeatSettleKeys = { T.SeatArrival, T.SeatCompression, 1f };
    private int[][] _rideLegs;
    private Vector3[] _rideSoles;
    private bool _mirroredRide;
    private int[] _rideReinArm;
    private int _ridePelvis, _rideSpine, _rideCape, _rideWeaponShoulder, _rideWeaponHand;
    private Basis _rideWeaponBasis;
    private float _rideClock;
    private uint _rideLayer, _rideMask;
    private Vector3 _boardingGround, _boardingStartPelvis;
    private Vector3[] _boardingStartSoles, _boardingGroundSoles;
    private float _boardingHeading, _boardingSide;
    private bool _boardingEntering;
    private Vector3 _ridePalmLocal;
    // 返回骑乘状态下指定脚底接触点的世界坐标。
    public Vector3 RidingSoleWorld(int index)=>Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_rideLegs[index][2])*_rideSoles[index];
    public Vector3 RidingPalmWorld=>Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_rideReinArm[2])*_ridePalmLocal;

    // 进入骑乘并将角色碰撞交给坐骑。
    internal void BeginRiding(HorseMount mount)
    {
        if (IsMounted) return;
        EndKneel();
        InterruptAction();_gourdPresentation?.RestorePose();_hitFeedback?.RestorePose();
        Play(Definition.IdleAnimation,true);
        PrepareRiderRig();
        CollisionLayer=0;CollisionMask=0;
        Mount=mount;_rideClock=0;Velocity=Vector3.Zero;ActualSpeed=0;IsSprinting=false;_sprintWind?.Clear();
    }

    // 记录骑乘与倒地共用的骨架、关节、接触点及原碰撞状态。
    private void PrepareRiderRig()
    {
        _rideBase=Enumerable.Range(0,Skeleton.GetBoneCount()).Select(Skeleton.GetBonePose).ToArray();
        _rideRest=Enumerable.Range(0,Skeleton.GetBoneCount()).Select(Skeleton.GetBoneGlobalRest).ToArray();
        _mirroredRide=Skeleton.FindBone(W.AttackArm[0])>=0;
        _rideSoles=_mirroredRide?W.Soles:T.SoleLocal;
        _rideLegs=(_mirroredRide?W.Legs:C.Legs).Select(chain=>chain.Select(Skeleton.FindBone).ToArray()).ToArray();
        _rideReinArm=(_mirroredRide?W.ReinArm:C.LeftArm).Select(Skeleton.FindBone).ToArray();
        _ridePelvis=Skeleton.FindBone(C.Pelvis);_rideSpine=Skeleton.FindBone(C.Spine);_rideCape=Skeleton.FindBone(_mirroredRide?W.Cape:C.Cape);
        _mountedAttackArm=(_mirroredRide?W.AttackArm:CharacterHandedPose.RightArm).Select(Skeleton.FindBone).ToArray();
        _rideWeaponShoulder=_mountedAttackArm[0];_rideWeaponHand=_mountedAttackArm[2];
        _rideWeaponBasis=Skeleton.GetBoneGlobalPose(_rideWeaponHand).Basis;
        _ridePalmLocal=_mirroredRide?W.ReinPalm:_rideRest[_rideReinArm[2]].AffineInverse()*CharacterHandedPose.SourceGrip;
        _rideLayer=DefaultCollisionLayer;_rideMask=DefaultCollisionMask;
        PrepareRidingMeshSeams();
    }
    // 按下马类型归还碰撞和动作控制，或继续播放受击落马。
    internal void EndRiding(Vector3 position,float? fallHeading=null)
    {
        if(Mount==null)return;
        if(fallHeading.HasValue && GodotObject.IsInstanceValid(Mount)){BeginMountedFall(position,fallHeading.Value);return;}
        _hitFeedback?.RestorePose();
        ClearMountedAttack();
        float heading=GodotObject.IsInstanceValid(Mount)?Mount.Heading:Heading;Mount=null;
        CollisionLayer=DefaultCollisionLayer;CollisionMask=DefaultCollisionMask;GlobalPosition=position;Velocity=Vector3.Zero;ActualSpeed=0;
        if(_rideBase!=null){for(int i=0;i<_rideBase.Length;i++)Skeleton.SetBonePose(i,_rideBase[i]);_rideBase=null;}
        RestoreRidingMeshSeams();SetHeading(heading);Play(Definition.IdleAnimation,true);
    }
    // 恢复骑乘和倒地姿势共用的基础骨架。
    private void RestoreRidingBase()
    {
        for(int i=0;i<_rideBase.Length;i++)Skeleton.SetBonePose(i,_rideBase[i]);
    }
    // 按鞍座姿态、朝向与内倾角对齐骑手视觉节点和骨盆位置。
    private void SetRidingFrame(Vector3 pelvis,float heading,float inwardLean=0)
    {
        SetHeading(heading);
        float sourceYaw=Mathf.Atan2(Definition.SourceForward.X,Definition.SourceForward.Z);
        float horseYaw=Mathf.Atan2(C.SourceForward.X,C.SourceForward.Z);
        Visual.GlobalBasis=Mount.SaddleTransform.Basis.Orthonormalized()*new Basis(Vector3.Up,horseYaw-sourceYaw+Mathf.AngleDifference(Mount.Heading,heading));
        Vector3 facing=Vector3.Back.Rotated(Vector3.Up,Mount.Heading);
        Visual.GlobalBasis=new Basis(facing,Mathf.DegToRad(inwardLean))*Visual.GlobalBasis;
        GlobalPosition+=pelvis-Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_ridePelvis).Origin;
    }
    // 将当前骨骼全局姿态写入可复用缓冲区，避免每次 IK 求解分配全骨骼数组。
    private Transform3D[] FillRidePoseScratch()
    {
        int count = Skeleton.GetBoneCount();
        if (_ridePoseScratch == null || _ridePoseScratch.Length != count)
            _ridePoseScratch = new Transform3D[count];
        for (int i = 0; i < count; i++) _ridePoseScratch[i] = Skeleton.GetBoneGlobalPose(i);
        return _ridePoseScratch;
    }

    // 返回骑乘端坐时的骨盆世界坐标（复用单次鞍座变换查询）。
    internal Vector3 SeatedPelvis
    {
        get
        {
            var saddle = Mount.SaddleTransform;
            return saddle.Origin + saddle.Basis.Orthonormalized().Y * C.SeatPelvisClearance;
        }
    }
    // 按坐骑时钟更新骑姿、攻击、狂暴、无双战意与狭窄场地下的战败表现。
    internal void UpdateRidingPose(float elapsed)
    {
        if(!IsMounted)return;
        _rideClock+=elapsed;
        TickCooldowns(elapsed);
        TickUltimate(elapsed);
        AdvanceBerserk(elapsed);
        AdvancePeerlessMomentum(elapsed);
        AdvanceMountedAttack(elapsed);
        if(IsDefeated && Definition.HasDefeatEffect)AdvanceDefeat(elapsed);
        _mountedSkillPreviousOrigin=CombatOrigin;
        _martialFx?.Advance(elapsed,this);_warGodAura?.Advance(elapsed,this);
    }
    // 在骑姿上叠加攻击、破防伏身或战败动作，并保持脚蹬与缰绳接触。
    private void PoseRider()
    {
        _hitFeedback?.RestorePose();
        RestoreRidingBase();
        SetRidingFrame(SeatedPelvis,Mount.Heading);
        Vector3 forward=Definition.SourceForward.Normalized(),side=Vector3.Up.Cross(forward).Normalized();
        float speed=Mathf.Clamp(Mount.ActualSpeed/Mount.Profile.GallopSpeed,0,1),cycle=Mathf.Sin(Mount.GaitPhase*Mathf.Tau);
        float lean=Mathf.Lerp(C.WalkLeanDegrees,C.GallopLeanDegrees,speed)+cycle*C.RiderSwayDegrees*speed+Mathf.Sin(_rideClock*C.RiderBreathFrequency)*C.RiderBreathDegrees;
        RotateRideBone(_rideSpine,side,Mathf.DegToRad(lean));
        RotateRideBone(_rideCape,side,Mathf.DegToRad(C.CapeLiftDegrees+C.CapeRunLiftDegrees*speed));
        ApplyMountedAttackPose();
        if(IsDefeated)RotateRideBone(_rideSpine,side,Mathf.DegToRad(MountedCombatSettings.DefeatedLeanDegrees));
        else if(IsPostureBroken)RotateRideBone(_rideSpine,side,Mathf.DegToRad(PosturePoseSettings.MountedLean)*KneelAmount);
        else _hitFeedback?.ApplyPose();
        for(int leg=0;leg<_rideLegs.Length;leg++)SolveRidingFoot(leg,Mount.StirrupWorld(leg),0);
        SolveRidingPalm(MountedReinContact(Mount.ModelContactWorld(_mirroredRide?W.ReinPoint:T.RidingPalmModel)));
        Velocity=Vector3.Zero;ActualSpeed=Mount.ActualSpeed;
    }
    // 采样上下马起止时的骨盆与脚底参考位置。
    internal void PrepareMountMotion(Vector3 ground,float mountSide,bool entering)
    {
        _boardingEntering=entering;_boardingGround=ground;_boardingSide=mountSide;_boardingHeading=entering?Heading:Mount.Heading;
        // Capture the real start before creating the landing reference. Restore the seated frame afterwards.
        var original=GlobalTransform;var visual=Visual.Transform;
        _boardingStartPelvis=Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_ridePelvis).Origin;
        _boardingStartSoles=Enumerable.Range(0,_rideLegs.Length).Select(RidingSoleWorld).ToArray();
        RestoreRidingBase();SetHeading(Mount.Heading);GlobalPosition=ground;
        _boardingGroundSoles=Enumerable.Range(0,_rideLegs.Length).Select(RidingSoleWorld).ToArray();
        if(!entering)
        {
            _boardingStartPelvis=Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_ridePelvis).Origin;
            _boardingStartSoles=(Vector3[])_boardingGroundSoles.Clone();
        }
        GlobalTransform=original;Visual.Transform=visual;
        if(!entering)UpdateRidingPose(0);
    }
    // 将上下马局部路径点按登马侧与马匹朝向转换到世界坐标。
    private Vector3 MotionPoint(Vector3 point)
    {
        point.X*=_boardingSide;
        return Mount.GlobalPosition+new Basis(Vector3.Up,Mount.Heading)*point;
    }
    private Vector3 GroundPelvis=>_boardingGround+Vector3.Up*(_rideRest[_ridePelvis].Origin-Definition.SourceFoot).Y*Definition.ModelScale;
    private Vector3 TakeoffPelvis=>GroundPelvis-new Basis(Vector3.Up,Mount.Heading)*Vector3.Right*(_boardingSide*T.CrouchSide)-Vector3.Up*T.CrouchDrop;
    // 将数值归一化并钳制到指定区间的进度比例。
    private static float Between(float value,float from,float to)=>Mathf.Clamp((value-from)/(to-from),0,1);
    // 计算三次贝塞尔曲线在指定参数处的插值点。
    private static Vector3 Bezier(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
    {
        float u=1-t;return u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;
    }
    // 计算上下马翻身过程中骨盆的世界坐标轨迹。
    internal Vector3 MountMotionPelvis(float phase)
    {
        if(!_boardingEntering)return ExitPelvis(1-phase);
        if(phase<T.AlignEnd)return _boardingStartPelvis.Lerp(GroundPelvis,Mathf.SmoothStep(0,T.AlignEnd,phase));
        if(phase<T.Takeoff)return GroundPelvis.Lerp(TakeoffPelvis,Mathf.SmoothStep(T.AlignEnd,T.Takeoff,phase));
        var seated=SeatedPelvis;
        var arrival=seated+Vector3.Up*T.SeatArrivalLift;
        if(phase<T.SeatArrival)
            return Bezier(TakeoffPelvis,MotionPoint(T.FlightControlA),MotionPoint(T.FlightControlB),arrival,Between(phase,T.Takeoff,T.SeatArrival));
        _motionPoints3[0]=arrival;_motionPoints3[1]=seated-Vector3.Up*T.SeatSquash;_motionPoints3[2]=seated;
        return SampleMotion(SeatSettleKeys,_motionPoints3,phase);
    }
    // 计算下马翻身与落地缓冲阶段的骨盆世界坐标轨迹。
    private Vector3 ExitPelvis(float time)
    {
        var edge=MotionPoint(T.ExitEdge);var touchdown=GroundPelvis-Vector3.Up*T.ExitCrouch;
        if(time<T.ExitTurn)return Bezier(SeatedPelvis,MotionPoint(T.ExitControlA),MotionPoint(T.ExitControlB),edge,Between(time,0,T.ExitTurn));
        if(time<T.ExitTouchdown)
        {
            float fall=Between(time,T.ExitTurn,T.ExitTouchdown);
            var point=edge.Lerp(touchdown,fall);point.Y=Mathf.Lerp(edge.Y,touchdown.Y,fall*fall);return point;
        }
        return touchdown.Lerp(GroundPelvis,Mathf.SmoothStep(T.ExitTouchdown,1,time));
    }
    // Time-aware Hermite tangents pass through intermediate poses without stopping
    // at every key. A single continuous trajectory carries the vault's momentum.
    private static Vector3 SampleMotion(float[] keys,Vector3[] points,float time)
    {
        if(time<=keys[0])return points[0];if(time>=keys[^1])return points[^1];
        for(int i=1;i<keys.Length;i++)
        {
            if(time>keys[i])continue;
            int a=i-1,b=i;float span=keys[b]-keys[a],t=(time-keys[a])/span,t2=t*t,t3=t2*t;
            var ma=a==0?(points[b]-points[a])/span:(points[b]-points[a-1])/(keys[b]-keys[a-1]);
            var mb=b==keys.Length-1?Vector3.Zero:(points[b+1]-points[a])/(keys[b+1]-keys[a]);
            return (2*t3-3*t2+1)*points[a]+(t3-2*t2+t)*span*ma+(-2*t3+3*t2)*points[b]+(t3-t2)*span*mb;
        }
        return points[^1];
    }
    // 对标量关键帧数组执行零分配 Hermite 样条插值。
    private static float Gesture(float[] keys,float[] values,float time)
    {
        if(time<=keys[0])return values[0];
        if(time>=keys[^1])return values[^1];
        for(int i=1;i<keys.Length;i++)
        {
            if(time>keys[i])continue;
            int a=i-1,b=i;float span=keys[b]-keys[a],t=(time-keys[a])/span,t2=t*t,t3=t2*t;
            float ma=a==0?(values[b]-values[a])/span:(values[b]-values[a-1])/(keys[b]-keys[a-1]);
            float mb=b==keys.Length-1?0f:(values[b+1]-values[a])/(keys[b+1]-keys[a]);
            return (2*t3-3*t2+1)*values[a]+(t3-2*t2+t)*span*ma+(-2*t3+3*t2)*values[b]+(t3-t2)*span*mb;
        }
        return values[^1];
    }
    // 推进上下马过渡姿态、共享状态倒计时与脚镫/缰绳 IK 接触。
    internal void ApplyMountMotion(float phase,float elapsed)
    {
        if(!IsMounted)return;
        AdvanceMountedStagger(AdvanceHitFeedback(elapsed,CharacterDefaults.Unit));
        _rideClock+=elapsed;
        TickCooldowns(elapsed);
        TickUltimate(elapsed);
        AdvanceBerserk(elapsed);
        AdvancePeerlessMomentum(elapsed);
        RestoreRidingBase();
        float time=_boardingEntering?phase:1-phase;
        var keys=_boardingEntering?T.GestureKeys:T.ExitGestureKeys;
        float yaw=Gesture(keys,_boardingEntering?T.YawDegrees:T.ExitYawDegrees,time);
        float body=Gesture(keys,_boardingEntering?T.BodyLeanDegrees:T.ExitBodyLeanDegrees,time);
        float spine=Gesture(keys,_boardingEntering?T.SpineLeanDegrees:T.ExitSpineLeanDegrees,time);
        float forwardLean=Gesture(keys,_boardingEntering?T.ForwardLeanDegrees:T.ExitForwardDegrees,time);
        float heading=_boardingEntering?Mathf.LerpAngle(_boardingHeading,Mount.Heading,Mathf.SmoothStep(0,T.AlignEnd,time)):Mount.Heading;
        SetRidingFrame(MountMotionPelvis(phase),heading-_boardingSide*Mathf.DegToRad(yaw),body*_boardingSide);
        Vector3 forward=Definition.SourceForward.Normalized(),side=Vector3.Up.Cross(forward).Normalized();
        RotateRideBone(_rideSpine,side,Mathf.DegToRad(forwardLean));
        var inwardAxis=Skeleton.GlobalBasis.Orthonormalized().Inverse()*Vector3.Back.Rotated(Vector3.Up,Mount.Heading);
        RotateRideBone(_rideSpine,inwardAxis,Mathf.DegToRad(spine*_boardingSide));
        float weaponEffort=_boardingEntering?Mathf.SmoothStep(0,T.Takeoff,time)*(1-Mathf.SmoothStep(T.HandRelease,1,time)):
            Mathf.SmoothStep(0,T.ExitFreeKeys[1],time)*(1-Mathf.SmoothStep(T.ExitTouchdown,1,time));
        PoseVaultWeapon(weaponEffort);
        float cape=_boardingEntering?Mathf.SmoothStep(0,T.Takeoff,time):1-Mathf.SmoothStep(T.ExitTouchdown,1,time);
        RotateRideBone(_rideCape,side,Mathf.DegToRad(C.CapeLiftDegrees*cape+T.CapeExtraDegrees*Mathf.Sin(Mathf.Pi*time)));
        _hitFeedback?.ApplyPose();
        int support=_boardingSide>0?1:0;
        for(int leg=0;leg<_rideLegs.Length;leg++)
        {
            Vector3 contact=Mount.StirrupWorld(leg),target;
            Vector3 ground=_boardingGroundSoles[leg];
            if(_boardingEntering)
            {
                ground=_boardingStartSoles[leg].Lerp(ground,Mathf.SmoothStep(0,T.AlignEnd,time));
                if(leg==support)
                {
                    _motionPoints3[0]=ground;_motionPoints3[1]=MotionPoint(T.SupportTuck);_motionPoints3[2]=contact;
                    target=SampleMotion(T.SupportKeys,_motionPoints3,time);
                }
                else
                {
                    _motionPoints5[0]=ground;_motionPoints5[1]=MotionPoint(T.FreeTuck);_motionPoints5[2]=MotionPoint(T.FreeOver);_motionPoints5[3]=MotionPoint(T.FreeAcross);_motionPoints5[4]=contact;
                    target=SampleMotion(T.FreeKeys,_motionPoints5,time);
                }
            }
            else if(leg==support)
            {
                if(time<T.ExitTurn)target=contact.Lerp(MotionPoint(T.SupportTuck),Mathf.SmoothStep(T.ExitFootRelease,T.ExitTurn,time));
                else
                {
                    float fall=Between(time,T.ExitTurn,T.ExitTouchdown);
                    target=MotionPoint(T.SupportTuck).Lerp(ground,fall*fall);
                }
            }
            else
            {
                _motionPoints5[0]=contact;_motionPoints5[1]=MotionPoint(T.ExitFreeLift);_motionPoints5[2]=MotionPoint(T.ExitFreeOver);_motionPoints5[3]=MotionPoint(T.ExitFreeNear);_motionPoints5[4]=ground;
                target=SampleMotion(T.ExitFreeKeys,_motionPoints5,time);
            }
            float swing=_boardingEntering?Mathf.SmoothStep(T.Takeoff,T.FreeKeys[2],time)*(1-Mathf.SmoothStep(T.FreeKeys[3],T.FreePlant,time)):
                Mathf.SmoothStep(0,T.ExitFreeKeys[1],time)*(1-Mathf.SmoothStep(T.ExitTurn,T.ExitTouchdown,time));
            SolveRidingFoot(leg,target,T.SwingFootDegrees*(leg==support?0:swing));
        }
        Vector3 readyPalm=Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_rideReinArm[2])*_ridePalmLocal;
        var grip=T.SaddleGripModel;grip.Z*=_boardingSide;Vector3 saddlePalm=Mount.ModelContactWorld(grip);
        Vector3 hand;
        if(_boardingEntering)
        {
            hand=readyPalm.Lerp(saddlePalm,Mathf.SmoothStep(T.HandReachStart,T.HandReach,time));
            hand=hand.Lerp(Mount.ModelContactWorld(_mirroredRide?W.ReinPoint:T.RidingPalmModel),Mathf.SmoothStep(T.HandRelease,1,time));
        }
        else
        {
            hand=Mount.ModelContactWorld(_mirroredRide?W.ReinPoint:T.RidingPalmModel).Lerp(saddlePalm,Mathf.SmoothStep(0,T.ExitFreeKeys[1],time));
            hand=hand.Lerp(readyPalm,Mathf.SmoothStep(T.ExitHandRelease,T.ExitTouchdown,time));
        }
        SolveRidingPalm(hand);Velocity=Vector3.Zero;ActualSpeed=0;
        _martialFx?.Advance(elapsed,this);_warGodAura?.Advance(elapsed,this);
    }
    // 在上下马翻身期间外展持武手臂并保持武器竖直。
    private void PoseVaultWeapon(float weight)
    {
        // Keep the halberd outside the torso and upright while the body turns under it.
        RotateRideBone(_rideWeaponShoulder,Definition.SourceForward.Normalized(),-Mathf.DegToRad(T.WeaponArmSpreadDegrees)*weight);
        float sourceYaw=Mathf.Atan2(Definition.SourceForward.X,Definition.SourceForward.Z);
        var upright=Skeleton.GlobalBasis.Orthonormalized().Inverse()*new Basis(Vector3.Up,Mount.Heading-sourceYaw)*_rideWeaponBasis;
        var hand=Skeleton.GetBoneGlobalPose(_rideWeaponHand);
        hand.Basis=new Basis(hand.Basis.GetRotationQuaternion().Slerp(upright.GetRotationQuaternion(),weight));
        int parent=Skeleton.GetBoneParent(_rideWeaponHand);
        Skeleton.SetBonePose(_rideWeaponHand,Skeleton.GetBoneGlobalPose(parent).AffineInverse()*hand);
    }
    // 求解骑乘时脚底到马镫的两骨 IK。
    private void SolveRidingFoot(int leg,Vector3 contact,float pitch)
    {
        var pose=FillRidePoseScratch();
        Vector3 forward=Definition.SourceForward.Normalized(),side=Vector3.Up.Cross(forward).Normalized();
        var frame=new Basis(side,Vector3.Up,forward);
        var chain=_rideLegs[leg];float sign=Mathf.Sign((_rideRest[chain[0]].Origin-_rideRest[_ridePelvis].Origin).Dot(side));
        Vector3 pole=C.KneePole;pole.X*=sign;
        Basis basis=new Basis(side,Mathf.DegToRad(pitch))*_rideRest[chain[2]].Basis;
        Vector3 target=Skeleton.GlobalTransform.AffineInverse()*contact-basis*_rideSoles[leg];
        SolveHandChain(chain,target,frame*pole,basis,_rideRest,pose);ApplyRideChain(chain,pose);
    }
    // 求解骑乘时控缰手掌到缰绳锚点的两骨 IK。
    private void SolveRidingPalm(Vector3 contact)
    {
        var pose=FillRidePoseScratch();
        Vector3 forward=Definition.SourceForward.Normalized(),side=Vector3.Up.Cross(forward).Normalized();
        Basis basis=pose[_rideReinArm[2]].Basis;
        Vector3 target=Skeleton.GlobalTransform.AffineInverse()*contact-basis*_ridePalmLocal;
        SolveHandChain(_rideReinArm,target,new Basis(side,Vector3.Up,forward)*(_mirroredRide?W.Elbow:C.LeftElbowPole),basis,_rideRest,pose);ApplyRideChain(_rideReinArm,pose);
    }
    // 绕指定轴增量旋转骑乘骨架中的单个骨骼。
    private void RotateRideBone(int bone,Vector3 axis,float radians)
    {
        if(bone<0)return;
        var global=Skeleton.GetBoneGlobalPose(bone);global.Basis=new Basis(axis,radians)*global.Basis;
        int parent=Skeleton.GetBoneParent(bone);
        Skeleton.SetBonePose(bone,parent<0?global:Skeleton.GetBoneGlobalPose(parent).AffineInverse()*global);
    }
    // 将求解后的全局骨骼链姿态写回局部骨骼变换。
    private void ApplyRideChain(int[] chain,Transform3D[] pose)
    {
        foreach(int bone in chain)
        {
            int parent=Skeleton.GetBoneParent(bone);
            Skeleton.SetBonePose(bone,parent<0?pose[bone]:pose[parent].AffineInverse()*pose[bone]);
        }
    }
}
