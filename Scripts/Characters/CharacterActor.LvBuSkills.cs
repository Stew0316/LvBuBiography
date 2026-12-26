using Godot;
using System.Collections.Generic;
using E = LvBuBiography.HalberdEarthshakerSettings;
using P = LvBuBiography.LvBuPeerlessSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterActor
{
    public bool SupportsPeerlessMomentum => Definition.HasWarGodUltimate;
    public int PeerlessStacks { get; private set; }
    public bool IsParryCounterEmpowered => _parryCounterEmpowered && IsActing;
    public float PeerlessDamageMultiplier => D.Unit + PeerlessStacks * P.DamagePerStack;
    public float PeerlessPostureBreakMultiplier => D.Unit + PeerlessStacks * P.PostureBreakPerStack;
    public float PeerlessRageMultiplier => D.Unit + PeerlessStacks * P.RageGainPerStack;
    public float ParryCounterDamageMultiplier => IsParryCounterEmpowered ? P.ParryCounterDamageMultiplier : D.Unit;

    public int EarthshakerCoreHits { get; private set; }
    public int EarthshakerShockwaveHits { get; private set; }
    public float SweepPostureRestoredTotal { get; private set; }

    private LvBuEarthshakerFx _earthshakerFx;
    private bool _parryCounterEmpowered;
    private bool _dashPiercing;
    private float _peerlessDecayTimer;

    // 破阵突刺期间临时屏蔽角色胶囊体碰撞，实现穿人破阵且仍保留地面与墙体阻挡。
    private void SetDashPierceCollision(bool enabled)
    {
        if (_dashPiercing == enabled) return;
        _dashPiercing = enabled;
        if (enabled) CollisionMask &= ~D.ActorLayer;
        else if (!IsDefeated && !IsMounted) CollisionMask |= D.ActorLayer;
    }

    // 结算吕布 C 技「横扫千军」：宽幅重击击退并按命中敌人数额外恢复自身架势。
    private void ResolveHalberdSweepImpact(CharacterSkillDefinition skill)
    {
        Vector3 forward = GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading);
        forward.Y = 0f;
        forward = forward.LengthSquared() > MultiGeneralSettings.DirectionEpsilon ? forward.Normalized() : Vector3.Back;

        int hits = 0;
        float damage = SkillDamage(skill);
        foreach (var node in AttackResolver.TargetsInSector(this, CombatOrigin, SkillRange(skill), skill.HitArcDegrees, skill.HitHeight))
        {
            Vector3 push = AttackResolver.TargetOrigin(node) - CombatOrigin;
            push.Y = 0f;
            push = push.LengthSquared() > MultiGeneralSettings.DirectionEpsilon ? push.Normalized() : forward;
            var knock = new HitKnockback(push, P.SweepKnockback, P.SweepKnockDuration, P.SweepStun);
            if (AttackResolver.ApplyHit(this, node, (IAttackTarget)node, AttackKind.Skill, damage, push,
                skill.ImpactWeight, stopAttacker: true, knockback: knock, postureDamage: skill.PostureDamage))
            {
                hits++;
            }
        }
        if (hits > 0 && MaxPosture > 0f)
        {
            float restore = Mathf.Min(P.SweepMaxPostureRestore, hits * P.SweepPosturePerHit);
            float before = Posture;
            RestorePostureAmount(restore);
            SweepPostureRestoredTotal += Mathf.Max(0f, Posture - before);
        }
    }

    // 结算吕布新 Q 技「震天戟 · 裂岳砸地」：内圈高破势重砸 + 360° 外圈震荡波击退周围敌兵与敌将。
    private void ResolveEarthshakerImpact(CharacterSkillDefinition skill)
    {
        Vector3 forward = GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading);
        forward.Y = 0f;
        forward = forward.LengthSquared() > MultiGeneralSettings.DirectionEpsilon ? forward.Normalized() : Vector3.Back;
        Vector3 impactCenter = CombatOrigin + forward * E.ImpactForwardOffset;
        _earthshakerFx?.Strike(impactCenter);

        var hitIds = new HashSet<ulong>();
        float coreDamage = SkillDamage(skill);
        int castCoreHits = 0;
        int castShockHits = 0;

        // 1. 内圈正面重砸：满额伤害 + 高破势，击穿敌将架势。
        foreach (var node in AttackResolver.TargetsInSector(this, CombatOrigin, SkillRange(skill), skill.HitArcDegrees, skill.HitHeight))
        {
            if (!hitIds.Add(node.GetInstanceId())) continue;
            Vector3 push = AttackResolver.TargetOrigin(node) - CombatOrigin;
            push.Y = 0f;
            push = push.LengthSquared() > MultiGeneralSettings.DirectionEpsilon ? push.Normalized() : forward;
            var knock = new HitKnockback(push, E.CoreKnockback, E.KnockDuration, E.CoreStun);
            if (AttackResolver.ApplyHit(this, node, (IAttackTarget)node, AttackKind.Skill, coreDamage, push, ImpactWeight.Heavy,
                stopAttacker: true, knockback: knock, postureDamage: skill.PostureDamage))
            {
                EarthshakerCoreHits++;
                castCoreHits++;
            }
        }

        // 2. 外圈 360° 震地冲击波：震退贴脸小兵并压制侧后方敌将，避免已受内圈命中的目标重复承伤。
        float outerDamage = coreDamage * E.OuterDamageRatio;
        foreach (var node in AttackResolver.TargetsInSector(this, impactCenter, E.ShockwaveRadius, E.ShockwaveArcDegrees, skill.HitHeight))
        {
            if (!hitIds.Add(node.GetInstanceId())) continue;
            Vector3 push = AttackResolver.TargetOrigin(node) - impactCenter;
            push.Y = 0f;
            push = push.LengthSquared() > MultiGeneralSettings.DirectionEpsilon ? push.Normalized() : forward;
            var knock = new HitKnockback(push, E.OuterKnockback, E.KnockDuration, E.OuterStun);
            if (AttackResolver.ApplyHit(this, node, (IAttackTarget)node, AttackKind.Skill, outerDamage, push, ImpactWeight.Heavy,
                stopAttacker: false, knockback: knock, postureDamage: E.OuterPostureDamage))
            {
                EarthshakerShockwaveHits++;
                castShockHits++;
            }
        }

        if (castCoreHits > 0 || castShockHits > 0)
            HitStopRemaining = Mathf.Max(HitStopRemaining, E.ImpactHitStop);
    }

    // 吕布有效命中敌将或士兵时叠加一层「无双战意」并刷新衰减倒计时，上限受技能树加成扩展。
    internal void NotifyPeerlessHit(DamageInfo hit)
    {
        if (!SupportsPeerlessMomentum || IsDefeated) return;
        if (hit.Defender is not (CharacterActor or SoldierCombatant)) return;
        PeerlessStacks = Mathf.Min(EffectivePeerlessMaxStacks, PeerlessStacks + 1);
        _peerlessDecayTimer = P.StackDecayDelay;
    }

    // 推进「无双战意」脱战衰减计时，超时后每秒回落 1 层。
    private void AdvancePeerlessMomentum(float elapsed)
    {
        if (!SupportsPeerlessMomentum || PeerlessStacks <= 0) return;
        if (IsDefeated)
        {
            PeerlessStacks = 0;
            _peerlessDecayTimer = 0f;
            return;
        }
        _peerlessDecayTimer -= elapsed;
        if (_peerlessDecayTimer > 0f) return;
        PeerlessStacks = Mathf.Max(0, PeerlessStacks - 1);
        _peerlessDecayTimer = PeerlessStacks > 0 ? P.StackDecayInterval : 0f;
    }

    // 复位吕布专属技能统计、弹反强化标记与「无双战意」层数。
    private void ResetLvBuSkills()
    {
        EarthshakerCoreHits = 0;
        EarthshakerShockwaveHits = 0;
        SweepPostureRestoredTotal = 0f;
        PeerlessStacks = 0;
        _peerlessDecayTimer = 0f;
        _parryCounterEmpowered = false;
        SetDashPierceCollision(false);
        _earthshakerFx?.Cancel();
    }
}
