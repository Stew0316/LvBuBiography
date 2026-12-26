using Godot;
using System.Linq;
using M=LvBuBiography.MountedAttackSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    public bool IsMountedAttacking=>IsMounted && _mountedAttackStep>=0 && ActiveSkill!=null;
    public bool IsMountedStrongAttack=>IsMountedAttacking && _mountedStrong;
    public bool IsMountedRecovering=>IsMountedAttacking && _mountedRecovering;
    public bool MountedStrongQueued=>_mountedQueuedStrong;
    public float MountedFreeHand=>IsMountedAttacking?_mountedPose.FreeHand:0;
    private bool MountedInputReady=>IsMounted && Mount.State==MountState.Seated && !IsDefeated &&
        !IsPostureBroken && !IsDrinking && !IsDodging && !IsCapturedByCombo && _hitStunRemaining<=0;
    public bool CanUseMountedBasicAttack=>MountedInputReady && (IsActing?
        IsMountedAttacking && !IsMountedCasting && !_mountedStrong && !_basicAttackQueued && !_mountedQueuedStrong:HitStopRemaining<=0);
    public bool CanUseMountedStrongAttack=>MountedInputReady && (IsActing?
        IsMountedAttacking && !IsMountedCasting && !_mountedStrong && !_basicAttackQueued && !_mountedQueuedStrong:HitStopRemaining<=0);
    private int _mountedAttackStep=-1, _mountedHitWindow=-1;
    private float _mountedRecoveryTime;
    private int[] _mountedAttackArm;
    private Vector3 _mountedPalmLocal, _mountedPreviousInner, _mountedPreviousTip;
    private bool _mountedStrong,_mountedRecovering,_mountedQueuedStrong,_mountedFromIdle,_mountedHasSample,_mountedWindowImpacted;
    private MountedStrikePose _mountedEntryPose,_mountedPose,_mountedRecoveryPose;
    private bool _mountedLeft;
    private MountedStrikeMotion _mountedCut;
    private CharacterSkillDefinition[] _mountedSkills,_mountedLeftSkills;
    private CharacterSkillDefinition _mountedStrongSkill;
    private MountedStrikeMotion[] MountedBasics=>_mirroredRide?CavalrySettings.Basics:M.Basics;
    private MountedStrikeMotion MountedHeavy=>_mirroredRide?CavalrySettings.Heavy:M.Strong;
    private MountedStrikeMotion MountedMotion=>_mountedSkillMotion??(_mountedStrong?MountedHeavy:_mountedCut);

    // 每段起手按马的实际朝向选边，优先活着的敌将，只有训练目标时才看木桩。
    private bool ChooseLeftCut(bool fallback)
    {
        var origin=CombatOrigin;
        var targets=AttackResolver.TargetsInSector(this,origin,M.AimReach,Mathf.RadToDeg(Mathf.Tau),M.AimHeight);
        Node3D closest=null;
        float best=float.PositiveInfinity;
        foreach(var target in targets)
        {
            if(target is CharacterActor { IsRecoveringFromFall:true } || !target.IsVisibleInTree())continue;
            var delta=AttackResolver.TargetOrigin(target)-origin;
            delta.Y=0;
            float distance=delta.LengthSquared();
            if(distance>M.AimReach*M.AimReach || (target is TrainingDummy && closest!=null && closest is not TrainingDummy))continue;
            if(closest is TrainingDummy && target is not TrainingDummy || distance<best)
            {
                closest=target;
                best=distance;
            }
        }
        if(closest==null)return fallback;
        var right=Vector3.Back.Rotated(Vector3.Up,Mount.Heading).Cross(Vector3.Up);
        float side=(AttackResolver.TargetOrigin(closest)-origin).Dot(right);
        return Mathf.Abs(side)<=M.CenterTolerance?fallback:side<0;
    }

    // 为本段固定招式和目标侧，换边接第二刀时增加越过马颈的过渡。
    private CharacterSkillDefinition BeginMountedCut(int step)
    {
        bool wasLeft=_mountedLeft;
        _mountedLeft=!_mirroredRide && ChooseLeftCut(step>0 && wasLeft);
        var motions=_mountedLeft?M.LeftBasics:MountedBasics;
        _mountedCut=motions[step];
        if(step==1 && wasLeft!=_mountedLeft)_mountedCut=_mountedLeft?M.CrossToLeft:M.CrossToRight;
        if(_mountedLeft)return (_mountedLeftSkills??=motions.Select(m=>M.CreateSkill(m,false)).ToArray())[step];
        return (_mountedSkills??=motions.Select(m=>M.CreateSkill(m,false)).ToArray())[step];
    }

    // 发起普攻，已在挥击时只缓存一次输入。
    private bool TryMountedBasicAttack()
    {
        if(!CanUseMountedBasicAttack)return false;
        if(IsMountedAttacking){_basicAttackQueued=true;return true;}
        StartMountedMotion(0,false,null);return true;
    }
    // 发起双扫强攻或在普攻之后接强攻。
    public bool TryUseMountedStrongAttack()
    {
        if(!CanUseMountedStrongAttack)return false;
        if(IsMountedAttacking){_mountedQueuedStrong=true;return true;}
        StartMountedMotion(0,true,null);return true;
    }
    // 初始化本段计时、起手姿势、命中记录和招式。
    private void StartMountedMotion(int step,bool strong,MountedStrikePose? entry,CharacterSkillDefinition skill=null,MountedStrikeMotion cast=null)
    {
        _mountedStrongSkill??=M.CreateSkill(MountedHeavy,true);
        _mountedPalmLocal=_rideRest[_rideWeaponHand].AffineInverse()*(_mirroredRide?_rideRest[_weaponBone].Origin:CharacterHandedPose.RightPalm);
        _mountedAttackStep=step;_mountedStrong=strong;_mountedFromIdle=!entry.HasValue;_mountedEntryPose=entry??default;
        _mountedRecovering=false;_mountedRecoveryTime=0;_actionTime=0;ActionPhase=0;
        _basicAttackQueued=false;_mountedQueuedStrong=false;_mountedHitWindow=-1;_mountedHasSample=false;
        _advanceHitTargets.Clear();_rageFromAttack=0;_advanceBlocked=false;_impacted=false;
        _mountedSkillMotion=cast;_mountedSkillPreviousOrigin=CombatOrigin;
        ActiveSkill=skill??(strong?_mountedStrongSkill:BeginMountedCut(step));
        if(skill?.CooldownSeconds>0)_cooldowns[skill.Id]=skill.CooldownSeconds*EffectiveCooldownScale;
        SkillStarted?.Invoke(ActiveSkill);
    }
    // 清空连段、方向锁定和命中记录。
    private void ClearMountedAttack()
    {
        if(_mountedAttackStep>=0)ActiveSkill=null;
        _mountedLeft=false;_mountedCut=null;
        _mountedAttackStep=-1;_mountedHitWindow=-1;_mountedRecoveryTime=0;_mountedSkillMotion=null;
        _mountedStrong=_mountedRecovering=_mountedQueuedStrong=_mountedHasSample=false;
        _basicAttackQueued=false;_advanceHitTargets.Clear();ActionPhase=0;
    }
    // 推进骑乘攻击时钟，处理硬直、衔接和收势。
    private void AdvanceMountedAttack(float elapsed)
    {
        // The horse keeps moving through hit feedback; the action clock consumes hit stop.
        float remaining=AdvanceHitFeedback(elapsed,CharacterDefaults.Unit);
        AdvanceMountedStagger(remaining);
        bool posed=false;
        while(remaining>RidingSettings.Epsilon && IsMountedAttacking)
        {
            if(_mountedRecovering)
            {
                float step=Mathf.Min(remaining,M.RecoverySeconds-_mountedRecoveryTime);
                remaining-=step;_mountedRecoveryTime+=step;PoseRider();posed=true;
                if(_mountedRecoveryTime>=M.RecoverySeconds)
                {
                    bool basic=_basicAttackQueued,strong=_mountedQueuedStrong;
                    ClearMountedAttack();
                    if(basic || strong)StartMountedMotion(0,strong,null);
                    posed=false;
                }
                continue;
            }
            var motion=MountedMotion;
            float tick=Mathf.Min(remaining,Mathf.Min(M.PoseStep,motion.Seconds-_actionTime));remaining-=tick;
            float previous=ActionPhase;_actionTime=Mathf.Min(motion.Seconds,_actionTime+tick);ActionPhase=_actionTime/motion.Seconds;
            PoseRider();posed=true;
            if(IsMountedCasting)ResolveMountedSkill(previous);
            else ResolveMountedContact(motion,previous);
            if(_actionTime>=motion.Seconds)
            {
                // Switch directly at the shared blade pose. Recovery is a separate exit, never a link between cuts.
                if(_mountedQueuedStrong && !_mountedStrong)StartMountedMotion(0,true,_mountedPose);
                else if(_basicAttackQueued && !_mountedStrong && _mountedAttackStep<MountedBasics.Length-1)
                    StartMountedMotion(_mountedAttackStep+1,false,_mountedPose);
                else {_mountedRecovering=true;_mountedRecoveryTime=0;_mountedRecoveryPose=_mountedPose;_mountedHasSample=false;}
                posed=false;
            }
        }
        if(!posed)PoseRider();
    }
    // 按实际刀刃轨迹检测本次挥击并采样拖尾。
    private void ResolveMountedContact(MountedStrikeMotion motion,float previous)
    {
        bool sampled=false;
        for(int window=0;window<motion.Hits.Length;window++)
        {
            var hit=motion.Hits[window];
            if(ActionPhase<hit.Start || previous>=hit.End)continue;
            if(_mountedHitWindow!=window)
            {_mountedHitWindow=window;_mountedHasSample=false;_mountedWindowImpacted=false;_advanceHitTargets.Clear();}
            var inner=BladeInner;var tip=BladeTip;
            AttackResolver.ResolveBladeSweep(this,ActiveSkill,_mountedHasSample?_mountedPreviousInner:inner,
                _mountedHasSample?_mountedPreviousTip:tip,inner,tip,_advanceHitTargets);
            TrailSampled?.Invoke(inner,tip);_mountedPreviousInner=inner;_mountedPreviousTip=tip;_mountedHasSample=true;sampled=true;
            if(!_mountedWindowImpacted && ActionPhase>=hit.Impact)
            {_mountedWindowImpacted=true;SkillImpacted?.Invoke(ActiveSkill,tip);}
        }
        if(!sampled)_mountedHasSample=false;
    }
    private readonly MountedStrikePose[] _recoveryPosesScratch = new MountedStrikePose[3];

    // 零分配读取骑战关键帧姿态（支持覆盖第 0 帧而不克隆原数组）。
    private static MountedStrikePose PoseAt(MountedStrikePose[] poses, MountedStrikePose? firstOverride, int index)
        => index == 0 && firstOverride.HasValue ? firstOverride.Value : poses[index];

    // 零分配插值握点、刀刃方向和上身动作（直接索引关键帧数组，无 LINQ/数组拷贝）。
    private static MountedStrikePose SampleMountedPose(float[] keys, MountedStrikePose[] poses, MountedStrikePose? firstOverride, float phase)
    {
        int last = keys.Length - 1;
        if (phase <= keys[0])
        {
            var p = PoseAt(poses, firstOverride, 0);
            return new(p.Grip, p.Blade, p.Turn, p.Lean, p.Bank, Mathf.Clamp(p.FreeHand, 0f, 1f));
        }
        if (phase >= keys[last])
        {
            var p = PoseAt(poses, firstOverride, last);
            return new(p.Grip, p.Blade, p.Turn, p.Lean, p.Bank, Mathf.Clamp(p.FreeHand, 0f, 1f));
        }
        for (int i = 1; i <= last; i++)
        {
            if (phase > keys[i]) continue;
            int a = i - 1, b = i;
            float span = keys[b] - keys[a], t = (phase - keys[a]) / span, t2 = t * t, t3 = t2 * t;
            float h00 = 2f * t3 - 3f * t2 + 1f;
            float h10 = (t3 - 2f * t2 + t) * span;
            float h01 = -2f * t3 + 3f * t2;
            float h11 = (t3 - t2) * span;
            var pa = PoseAt(poses, firstOverride, a);
            var pb = PoseAt(poses, firstOverride, b);
            var pPrev = a > 0 ? PoseAt(poses, firstOverride, a - 1) : pa;
            var pNext = b < last ? PoseAt(poses, firstOverride, b + 1) : pb;
            float invSpanA = a == 0 ? 1f / span : 1f / (keys[b] - keys[a - 1]);
            float invSpanB = b < last ? 1f / (keys[b + 1] - keys[a]) : 0f;

            Vector3 mGripA = (a == 0 ? pb.Grip - pa.Grip : pb.Grip - pPrev.Grip) * invSpanA;
            Vector3 mGripB = b < last ? (pNext.Grip - pa.Grip) * invSpanB : Vector3.Zero;
            Vector3 grip = h00 * pa.Grip + h10 * mGripA + h01 * pb.Grip + h11 * mGripB;

            Vector3 mBladeA = (a == 0 ? pb.Blade - pa.Blade : pb.Blade - pPrev.Blade) * invSpanA;
            Vector3 mBladeB = b < last ? (pNext.Blade - pa.Blade) * invSpanB : Vector3.Zero;
            Vector3 blade = h00 * pa.Blade + h10 * mBladeA + h01 * pb.Blade + h11 * mBladeB;

            float InterpScalar(float va, float vb, float vPrev, float vNext)
            {
                float ma = (a == 0 ? vb - va : vb - vPrev) * invSpanA;
                float mb = b < last ? (vNext - va) * invSpanB : 0f;
                return h00 * va + h10 * ma + h01 * vb + h11 * mb;
            }
            float turn = InterpScalar(pa.Turn, pb.Turn, pPrev.Turn, pNext.Turn);
            float lean = InterpScalar(pa.Lean, pb.Lean, pPrev.Lean, pNext.Lean);
            float bank = InterpScalar(pa.Bank, pb.Bank, pPrev.Bank, pNext.Bank);
            float freeHand = Mathf.Clamp(InterpScalar(pa.FreeHand, pb.FreeHand, pPrev.FreeHand, pNext.FreeHand), 0f, 1f);
            return new(grip, blade, turn, lean, bank, freeHand);
        }
        var end = PoseAt(poses, firstOverride, last);
        return new(end.Grip, end.Blade, end.Turn, end.Lean, end.Bank, Mathf.Clamp(end.FreeHand, 0f, 1f));
    }

    // 以持械一侧和角色前方建立局部坐标系。
    private Basis MountedPoseFrame()
    {
        Vector3 forward=Definition.SourceForward.Normalized(),right=Vector3.Up.Cross(forward);
        right*=Mathf.Sign((_rideRest[_mountedAttackArm[0]].Origin-_rideRest[_rideReinArm[0]].Origin).Dot(right));
        return new Basis(right,Vector3.Up,forward);
    }
    // 依据挥击姿态调节控缰手的位置。
    private Vector3 MountedReinContact(Vector3 reins)
    {
        if(!IsMountedAttacking)return reins;
        var pelvis=Skeleton.GetBoneGlobalPose(_ridePelvis).Origin;
        var free=Skeleton.GlobalTransform*(pelvis+MountedPoseFrame()*M.FreePalm/Definition.ModelScale);
        return reins.Lerp(free,_mountedPose.FreeHand);
    }
    // 叠加转腰、侧倾与持械手臂的骨骼姿势。
    private void ApplyMountedAttackPose()
    {
        if(!IsMountedAttacking)return;
        var frame=MountedPoseFrame();
        var neutral=Skeleton.GetBoneGlobalPose(_mountedAttackArm[2]);
        var palm=neutral*_mountedPalmLocal;var pelvis=Skeleton.GetBoneGlobalPose(_ridePelvis).Origin;
        var weapon=Skeleton.GetBoneGlobalPose(_weaponBone);
        Vector3 neutralDirection=(weapon*_bladeTipLocal-palm).Normalized();
        var neutralPose=new MountedStrikePose(frame.Inverse()*(palm-pelvis)*Definition.ModelScale,frame.Inverse()*neutralDirection,0,0,0,0);
        float weight;
        if(_mountedRecovering)
        {
            float phase=_mountedRecoveryTime/M.RecoverySeconds;
            _recoveryPosesScratch[0]=_mountedRecoveryPose;_recoveryPosesScratch[1]=M.RecoveryLift;_recoveryPosesScratch[2]=neutralPose;
            _mountedPose=SampleMountedPose(M.RecoveryKeys,_recoveryPosesScratch,null,phase);
            weight=1-Mathf.SmoothStep(M.RecoveryBlendOut,1,phase);
        }
        else
        {
            var motion=MountedMotion;
            _mountedPose=SampleMountedPose(motion.Keys,motion.Poses,_mountedFromIdle?neutralPose:_mountedEntryPose,ActionPhase);
            weight=_mountedFromIdle?Mathf.SmoothStep(0,M.ArmBlendIn,ActionPhase):1;
        }
        float sign=Mathf.Sign(frame.X.Dot(Vector3.Up.Cross(frame.Z)));
        RotateRideBone(_rideSpine,Vector3.Up,Mathf.DegToRad(_mountedPose.Turn)*sign);
        RotateRideBone(_rideSpine,Vector3.Up.Cross(frame.Z),Mathf.DegToRad(_mountedPose.Lean));
        RotateRideBone(_rideSpine,frame.Z,Mathf.DegToRad(_mountedPose.Bank)*sign);
        Vector3 grip=pelvis+frame*_mountedPose.Grip/Definition.ModelScale;
        Vector3 direction=(frame*_mountedPose.Blade).Normalized();
        Basis hand=new Basis(new Quaternion(neutralDirection,direction))*neutral.Basis;
        var pose=FillRidePoseScratch();
        SolveHandChain(_mountedAttackArm,grip-hand*_mountedPalmLocal,frame*M.ElbowPole,hand,_rideRest,pose);
        foreach(int bone in _mountedAttackArm)
        {
            int parent=Skeleton.GetBoneParent(bone);
            var local=parent<0?pose[bone]:pose[parent].AffineInverse()*pose[bone];
            Skeleton.SetBonePose(bone,Skeleton.GetBonePose(bone).InterpolateWith(local,weight));
        }
    }
}
