using Godot;
using C=LvBuBiography.MountedSkillSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    private MountedStrikeMotion _mountedSkillMotion;
    private Vector3 _mountedSkillPreviousOrigin;
    public bool IsMountedCasting=>IsMountedAttacking && _mountedSkillMotion!=null;
    public Vector3 CombatOrigin=>Mount?.GlobalPosition??GlobalPosition;

    public bool CanUseMountedSkill(string id)=>MountedInputReady && !IsActing && HitStopRemaining<=0 &&
        GetCooldownRemaining(id)<=0 && C.ForSkill(GetSkill(id))!=null;

    private bool TryMountedSkill(string id)
    {
        if(!CanUseMountedSkill(id))return false;
        var skill=GetSkill(id);
        var motion=C.ForSkill(skill);
        StartMountedMotion(0,false,null,skill,motion);
        return true;
    }

    // The horse remains the only physics body moving the pair. Sample the same
    // action clock as the cast, including hit stop and playback rate.
    internal bool TryGetMountedCharge(float elapsed,out float distance)
    {
        distance=0;
        if(!IsMountedCasting || _mountedRecovering || ActiveSkill.Id!=LvBuSkillSettings.DashId)return false;
        var skill=ActiveSkill;
        float next=Mathf.Min(CharacterDefaults.Unit,(_actionTime+Mathf.Max(0,elapsed-HitStopRemaining))/MountedMotion.Seconds);
        float Travel(float phase)=>Mathf.SmoothStep(0,CharacterDefaults.Unit,
            Mathf.Clamp((phase-skill.AdvanceStartPhase)/(skill.AdvanceEndPhase-skill.AdvanceStartPhase),0,CharacterDefaults.Unit));
        if(!_advanceBlocked)distance=(Travel(next)-Travel(ActionPhase))*C.ChargeDistance;
        return true;
    }

    internal void BlockMountedCharge()=>_advanceBlocked=true;

    private void ResolveMountedSkill(float previous)
    {
        var skill=ActiveSkill;
        if(ActionPhase>=skill.TrailStartPhase && previous<skill.TrailEndPhase)
            TrailSampled?.Invoke(BladeInner,BladeTip);
        if(skill.HitDuringAdvance && ActionPhase>=skill.AdvanceStartPhase && previous<skill.AdvanceEndPhase)
            AttackResolver.ResolveTravel(this,skill,_mountedSkillPreviousOrigin,_advanceHitTargets);
        if(_impacted || ActionPhase<skill.ImpactPhase)return;
        _impacted=true;
        UltimateImpact(skill);
        if(skill.Id==LvBuSkillSettings.EarthshakerId)ResolveEarthshakerImpact(skill);
        else if(skill.Id!=WarGodSettings.FinishId && !skill.HitDuringAdvance)AttackResolver.Resolve(this,skill);
        var tip=BladeTip;
        SkillImpacted?.Invoke(skill,new(tip.X,CombatOrigin.Y,tip.Z));
    }
}
