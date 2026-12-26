using Godot;
using System;
using G = LvBuBiography.GrievousSettings;
using P = LvBuBiography.PostureSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    public bool SupportsGrievous => !string.IsNullOrEmpty(Definition.GrievousSkill) && _skills.ContainsKey(Definition.GrievousSkill);
    public bool IsGrievousStriking => _grievousTarget != null && ActiveSkill != null && ActiveSkill.Id == Definition.GrievousSkill;
    public CharacterActor GrievousTarget => IsGrievousStriking ? _grievousTarget : null;
    public int GrievousLandedCount { get; private set; }
    public int GrievousReceivedCount { get; private set; }
    public event Action<CharacterActor> GrievousLanded;
    private CharacterActor _grievousTarget;
    private float _grievousAdvance;

    // 当前招式的实际前冲距离：专属重创按与敌将的距离动态贴身，其余招式使用配置值。
    private float CurrentAdvanceDistance => IsGrievousStriking ? _grievousAdvance : ActiveSkill?.AdvanceDistance ?? 0;

    // 判断当前动作是否允许直接取消并转入专属重创（普攻任意阶段或重击/派生命中后摇阶段）。
    private bool CanCancelIntoGrievous()
    {
        if (!IsActing || ActiveSkill == null) return false;
        if (Definition.BasicCombo.Contains(ActiveSkill.Id)) return true;
        bool heavyOrDerive = ActiveSkill.Id == Definition.HeavySkill || ActiveSkill.Id == Definition.ChargedHeavySkill ||
            ActiveSkill.Id == Definition.DeriveSweepSkill || ActiveSkill.Id == Definition.DeriveSlamSkill;
        return heavyOrDerive && ActionPhase >= ActiveSkill.ImpactPhase;
    }

    // 在攻击者周围查找最近的、步战且处于破防跪地中的敌将（无破防角色时 O(1) 短路避免物理查询）。
    public CharacterActor FindGrievousTarget()
    {
        if (PostureBrokenActors.Count == 0 || !SupportsGrievous || IsMounted || IsDefeated || IsPostureBroken || !IsInsideTree()) return null;
        foreach (var node in AttackResolver.TargetsInSector(this, CombatOrigin, G.TriggerRange, G.QueryArcDegrees, G.QueryHeight))
            if (node is CharacterActor { IsPostureBroken: true, IsDefeated: false, IsMounted: false } foe) return foe;
        return null;
    }

    // 敌将破防时发动专属重创：可打断普攻、重击后摇、防御与自身命中停顿，转身贴近并锁定敌将的跪地窗口。
    public bool TryBeginGrievous()
    {
        var target = FindGrievousTarget();
        if (target == null) return false;
        if (IsGuarding) CancelGuard(clearHeld: false);
        if (CanCancelIntoGrievous()) InterruptAction();
        HitStopRemaining = 0;
        if (IsActing || IsCombatLocked) return false;
        Vector3 offset = target.CombatOrigin - CombatOrigin;
        offset.Y = 0;
        if (offset.LengthSquared() > G.DirectionEpsilon) SetHeading(Mathf.Atan2(offset.X, offset.Z));
        _grievousAdvance = Mathf.Max(0, offset.Length() - (HitRadius + target.HitRadius + G.StandGap));
        _grievousTarget = target;
        if (!TryUseSkill(Definition.GrievousSkill)) { _grievousTarget = null; return false; }
        target.HoldBreakForGrievous(GetSkillDuration(Definition.GrievousSkill) * ActiveSkill.ImpactPhase + G.BreakHoldPadding);
        _hitFeedback?.ShowGrievousWindup(CombatOrigin + Vector3.Up * ContactHeight);
        return true;
    }

    // 被锁定为重创目标时延长破防跪地，确保重创命中前不会自行起身。
    internal void HoldBreakForGrievous(float seconds)
    {
        if (IsPostureBroken) BreakRemaining = Mathf.Max(BreakRemaining, seconds);
    }

    // 在重创动作的命中帧对锁定敌将单独结算一次高额伤害，不波及范围内其他目标。
    private void ResolveGrievous(CharacterSkillDefinition skill)
    {
        var target = _grievousTarget;
        if (target == null || !GodotObject.IsInstanceValid(target) || target.IsDefeated) return;
        Vector3 direction = target.CombatOrigin - CombatOrigin;
        direction.Y = 0;
        if (direction.Length() > skill.HitRange + target.HitRadius) return;
        direction = direction.LengthSquared() > G.DirectionEpsilon ? direction.Normalized() : Vector3.Back.Rotated(Vector3.Up, Heading);
        if (!AttackResolver.ApplyHit(this, target, target, skill.HitKind, SkillDamage(skill) * EffectiveGrievousDamageMultiplier, direction, ImpactWeight.Heavy, postureDamage: skill.PostureDamage))
            return;
        GrievousLandedCount++;
        HitStopRemaining = Mathf.Max(HitStopRemaining, G.AttackerHitStop);
        target.ReceiveGrievous(direction);
        GrievousLanded?.Invoke(target);
    }

    // 承受重创后播放专属受击特效；存活则结束破防、恢复部分架势并被击退，战败则交给倒地流程。
    private void ReceiveGrievous(Vector3 direction)
    {
        GrievousReceivedCount++;
        _hitFeedback?.ShowGrievous(CombatOrigin + Vector3.Up * ContactHeight, direction, IsDefeated);
        if (IsDefeated) return;
        EndKneel();
        _hitFeedback?.ClearPostureBreak();
        BreakRemaining = 0;
        Posture = Mathf.Max(Posture, MaxPosture * G.SurvivePostureRatio);
        PostureGrace = P.Protection;
        _disengage = P.Disengage;
        InterruptAction();
        _hitFeedback?.ApplyPose();
        HitStopRemaining = Mathf.Max(HitStopRemaining, G.VictimHitStop);
        _hitStunRemaining = G.VictimStun;
        _knockDuration = G.VictimKnockDuration;
        _knockDistance = G.VictimKnockback;
        _knockRemaining = _knockDuration;
        _knockDirection = direction;
    }

    // 重创期间按比例减免承受的生命伤害，保持霸体不被普通受击打断。
    private DamageInfo ReduceGrievousDamage(DamageInfo hit)
        => IsGrievousStriking ? hit with { Damage = hit.Damage * G.DamageTakenRatio } : hit;

    // 清除重创锁定，供打断、收招与复位调用。
    private void ClearGrievous()
    {
        _grievousTarget = null;
        _grievousAdvance = 0;
    }

    // 复位重创统计与锁定状态。
    private void ResetGrievous()
    {
        ClearGrievous();
        GrievousLandedCount = GrievousReceivedCount = 0;
    }
}
