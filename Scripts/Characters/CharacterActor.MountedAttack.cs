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
        !IsDrinking && !IsDodging && !IsCapturedByCombo && _hitStunRemaining<=0;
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
    private CharacterSkillDefinition[] _mountedSkills;
    private CharacterSkillDefinition _mountedStrongSkill;
    private MountedStrikeMotion[] MountedBasics=>_mirroredRide?CavalrySettings.Basics:M.Basics;
    private MountedStrikeMotion MountedHeavy=>_mirroredRide?CavalrySettings.Heavy:M.Strong;
    private MountedStrikeMotion MountedMotion=>_mountedSkillMotion??(_mountedStrong?MountedHeavy:MountedBasics[_mountedAttackStep]);

    private bool TryMountedBasicAttack()
    {
        if(!CanUseMountedBasicAttack)return false;
        if(IsMountedAttacking){_basicAttackQueued=true;return true;}
        StartMountedMotion(0,false,null);return true;
    }
    public bool TryUseMountedStrongAttack()
    {
        if(!CanUseMountedStrongAttack)return false;
        if(IsMountedAttacking){_mountedQueuedStrong=true;return true;}
        StartMountedMotion(0,true,null);return true;
    }
    private void StartMountedMotion(int step,bool strong,MountedStrikePose? entry,CharacterSkillDefinition skill=null,MountedStrikeMotion cast=null)
    {
        _mountedSkills??=MountedBasics.Select(m=>M.CreateSkill(m,false)).ToArray();
        _mountedStrongSkill??=M.CreateSkill(MountedHeavy,true);
        _mountedPalmLocal=_rideRest[_rideWeaponHand].AffineInverse()*(_mirroredRide?_rideRest[_weaponBone].Origin:CharacterHandedPose.RightPalm);
        _mountedAttackStep=step;_mountedStrong=strong;_mountedFromIdle=!entry.HasValue;_mountedEntryPose=entry??default;
        _mountedRecovering=false;_mountedRecoveryTime=0;_actionTime=0;ActionPhase=0;
        _basicAttackQueued=false;_mountedQueuedStrong=false;_mountedHitWindow=-1;_mountedHasSample=false;
        _advanceHitTargets.Clear();_rageFromAttack=0;_advanceBlocked=false;_impacted=false;
        _mountedSkillMotion=cast;_mountedSkillPreviousOrigin=CombatOrigin;
        ActiveSkill=skill??(strong?_mountedStrongSkill:_mountedSkills[step]);
        if(skill?.CooldownSeconds>0)_cooldowns[skill.Id]=skill.CooldownSeconds;
        SkillStarted?.Invoke(ActiveSkill);
    }
    private void ClearMountedAttack()
    {
        if(_mountedAttackStep>=0)ActiveSkill=null;
        _mountedAttackStep=-1;_mountedHitWindow=-1;_mountedRecoveryTime=0;_mountedSkillMotion=null;
        _mountedStrong=_mountedRecovering=_mountedQueuedStrong=_mountedHasSample=false;
        _basicAttackQueued=false;_advanceHitTargets.Clear();ActionPhase=0;
    }
    private void AdvanceMountedAttack(float elapsed)
    {
        // The horse keeps moving through hit feedback; the action clock consumes hit stop.
        float remaining=AdvanceHitFeedback(elapsed,CharacterDefaults.Unit);
        AdvanceMountedStagger(remaining);
        while(remaining>RidingSettings.Epsilon && IsMountedAttacking)
        {
            if(_mountedRecovering)
            {
                float step=Mathf.Min(remaining,M.RecoverySeconds-_mountedRecoveryTime);
                remaining-=step;_mountedRecoveryTime+=step;PoseRider();
                if(_mountedRecoveryTime>=M.RecoverySeconds)
                {
                    bool basic=_basicAttackQueued,strong=_mountedQueuedStrong;
                    ClearMountedAttack();
                    if(basic || strong)StartMountedMotion(0,strong,null);
                }
                continue;
            }
            var motion=MountedMotion;
            float tick=Mathf.Min(remaining,Mathf.Min(M.PoseStep,motion.Seconds-_actionTime));remaining-=tick;
            float previous=ActionPhase;_actionTime=Mathf.Min(motion.Seconds,_actionTime+tick);ActionPhase=_actionTime/motion.Seconds;
            PoseRider();
            if(IsMountedCasting)ResolveMountedSkill(previous);
            else ResolveMountedContact(motion,previous);
            if(_actionTime>=motion.Seconds)
            {
                // Switch directly at the shared blade pose. Recovery is a separate exit, never a link between cuts.
                if(_mountedQueuedStrong && !_mountedStrong)StartMountedMotion(0,true,_mountedPose);
                else if(_basicAttackQueued && !_mountedStrong && _mountedAttackStep<MountedBasics.Length-1)
                    StartMountedMotion(_mountedAttackStep+1,false,_mountedPose);
                else {_mountedRecovering=true;_mountedRecoveryTime=0;_mountedRecoveryPose=_mountedPose;_mountedHasSample=false;}
            }
        }
        PoseRider();
    }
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
    private static MountedStrikePose SampleMountedPose(float[] keys,MountedStrikePose[] poses,float phase)=>new(
        SampleMotion(keys,poses.Select(p=>p.Grip).ToArray(),phase),
        SampleMotion(keys,poses.Select(p=>p.Blade).ToArray(),phase),
        Gesture(keys,poses.Select(p=>p.Turn).ToArray(),phase),
        Gesture(keys,poses.Select(p=>p.Lean).ToArray(),phase),
        Gesture(keys,poses.Select(p=>p.Bank).ToArray(),phase),
        Mathf.Clamp(Gesture(keys,poses.Select(p=>p.FreeHand).ToArray(),phase),0,1));

    private Basis MountedPoseFrame()
    {
        Vector3 forward=Definition.SourceForward.Normalized(),right=Vector3.Up.Cross(forward);
        right*=Mathf.Sign((_rideRest[_mountedAttackArm[0]].Origin-_rideRest[_rideReinArm[0]].Origin).Dot(right));
        return new Basis(right,Vector3.Up,forward);
    }
    private Vector3 MountedReinContact(Vector3 reins)
    {
        if(!IsMountedAttacking)return reins;
        var pelvis=Skeleton.GetBoneGlobalPose(_ridePelvis).Origin;
        var free=Skeleton.GlobalTransform*(pelvis+MountedPoseFrame()*M.FreePalm/Definition.ModelScale);
        return reins.Lerp(free,_mountedPose.FreeHand);
    }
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
            _mountedPose=SampleMountedPose(M.RecoveryKeys,new[]{_mountedRecoveryPose,M.RecoveryLift,neutralPose},phase);
            weight=1-Mathf.SmoothStep(M.RecoveryBlendOut,1,phase);
        }
        else
        {
            var motion=MountedMotion;var poses=(MountedStrikePose[])motion.Poses.Clone();
            poses[0]=_mountedFromIdle?neutralPose:_mountedEntryPose;
            _mountedPose=SampleMountedPose(motion.Keys,poses,ActionPhase);
            weight=_mountedFromIdle?Mathf.SmoothStep(0,M.ArmBlendIn,ActionPhase):1;
        }
        float sign=Mathf.Sign(frame.X.Dot(Vector3.Up.Cross(frame.Z)));
        RotateRideBone(_rideSpine,Vector3.Up,Mathf.DegToRad(_mountedPose.Turn)*sign);
        RotateRideBone(_rideSpine,Vector3.Up.Cross(frame.Z),Mathf.DegToRad(_mountedPose.Lean));
        RotateRideBone(_rideSpine,frame.Z,Mathf.DegToRad(_mountedPose.Bank)*sign);
        Vector3 grip=pelvis+frame*_mountedPose.Grip/Definition.ModelScale;
        Vector3 direction=(frame*_mountedPose.Blade).Normalized();
        Basis hand=new Basis(new Quaternion(neutralDirection,direction))*neutral.Basis;
        var pose=Enumerable.Range(0,Skeleton.GetBoneCount()).Select(Skeleton.GetBoneGlobalPose).ToArray();
        SolveHandChain(_mountedAttackArm,grip-hand*_mountedPalmLocal,frame*M.ElbowPole,hand,_rideRest,pose);
        foreach(int bone in _mountedAttackArm)
        {
            int parent=Skeleton.GetBoneParent(bone);
            var local=parent<0?pose[bone]:pose[parent].AffineInverse()*pose[bone];
            Skeleton.SetBonePose(bone,Skeleton.GetBonePose(bone).InterpolateWith(local,weight));
        }
    }
}
