using Godot;
using U=LvBuBiography.WarGodSettings;
namespace LvBuBiography;
public partial class CharacterActor
{
    public float Rage {get;private set;}
    public float UltimateRemaining {get;private set;}
    public bool SupportsUltimate=>Definition.HasWarGodUltimate || !string.IsNullOrEmpty(Definition.UltimateSkill);
    public bool IsUltimateActive=>UltimateRemaining>0;
    public bool IsUltimateSequence=>IsWolfUltimate || IsZhaoYunUltimate || IsUltimateActive || ActiveSkill?.Id==U.AwakenId || ActiveSkill?.Id==U.FinishId;
    public bool CanUseUltimate=>SupportsUltimate && !IsDefeated && !IsActing && (IsUltimateActive || Rage>=U.MaxRage) &&
        (IsMounted?Definition.HasWarGodUltimate && CanUseMountedSkill(IsUltimateActive?U.FinishId:U.AwakenId):!IsCombatLocked);
    private float _rageFromAttack;
    private WarGodAura _warGodAura;
    private bool _castingUltimate;

    public void FillArenaRage(){if(SupportsUltimate && !IsUltimateSequence)Rage=U.MaxRage;}
    public bool TryUseUltimate()
    {
        if(!CanUseUltimate)return false;
        bool finish=IsUltimateActive;
        _castingUltimate=true;
        bool started;
        try{started=TryUseSkill(Definition.HasWarGodUltimate?(finish?U.FinishId:U.AwakenId):Definition.UltimateSkill);}
        finally{_castingUltimate=false;}
        if(!started)return false;
        if(finish)UltimateRemaining=0;
        else Rage=0;
        return true;
    }
    // 重置武神、狂狼破阵与赵云七探盘龙刺的大招怒气与特效状态。
    private void ResetUltimate()
    {
        CancelWolfUltimate();
        CancelZhaoYunUltimate();
        Rage=0;UltimateRemaining=0;_rageFromAttack=0;
        _warGodAura?.Clear();
    }
    private void TickUltimate(float delta)
    {
        UltimateRemaining=Mathf.Max(0,UltimateRemaining-delta);
    }
    private void UltimateImpact(CharacterSkillDefinition skill)
    {
        if(skill.Id==U.AwakenId){UltimateRemaining=U.Duration;_warGodAura?.Burst(this,false);}
        else if(skill.Id==U.FinishId)_warGodAura?.Burst(this,true);
    }
    public void GainHitRage(AttackKind kind)
    {
        if(!SupportsUltimate || IsDefeated || IsUltimateSequence)return;
        if(kind==AttackKind.HorseImpact)
        {
            // A collision has its own contact limit and does not consume the current attack's allowance.
            Rage=Mathf.Min(WarGodSettings.MaxRage,Rage+MountedImpactSettings.RiderRage);
            return;
        }
        float gain=Mathf.Min(kind==AttackKind.BasicAttack?U.BasicRage:U.SkillRage,U.MaxRagePerAttack-_rageFromAttack);
        _rageFromAttack+=gain;Rage=Mathf.Min(U.MaxRage,Rage+gain);
    }
    // 击破敌将架势时额外奖励怒气，武神状态与倒地时不重复累计。
    internal void GainPostureBreakRage()
    {
        if(!SupportsUltimate || IsDefeated || IsUltimateSequence)return;
        Rage=Mathf.Min(U.MaxRage,Rage+U.PostureBreakRage);
    }
    // 完美格挡成功时为防御方奖励怒气。
    internal void GainParryRage()
    {
        if(!SupportsUltimate || IsDefeated || IsUltimateSequence)return;
        Rage=Mathf.Min(U.MaxRage,Rage+GuardSettings.ParryRageGain);
    }
    public float SkillRange(CharacterSkillDefinition skill)=>skill.HitRange*(IsUltimateActive && skill.HitKind==AttackKind.BasicAttack?U.BasicRangeMultiplier:CharacterDefaults.Unit);
    // 结合武神普攻强化与残血狂暴增伤，返回招式基础伤害。
    public float SkillDamage(CharacterSkillDefinition skill)
    {
        float damage=skill.Damage>0?skill.Damage:skill.HitKind==AttackKind.BasicAttack?BattleSettings.BasicDamage:BattleSettings.SkillDamage;
        return damage*(IsUltimateActive && skill.HitKind==AttackKind.BasicAttack?U.BasicDamageMultiplier:CharacterDefaults.Unit)*BerserkDamageMultiplier;
    }
}
