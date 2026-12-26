using Godot;
using System;
using C = LvBuBiography.HitFeedbackSettings;
using D = LvBuBiography.CharacterDefaults;
using M = LvBuBiography.MountedCombatSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    public float HitStopRemaining { get; private set; }
    public float HitStunRemaining => _hitStunRemaining;
    public bool IsCombatLocked => IsMounted || IsPostureBroken || IsRecoveringFromFall || IsDrinking || IsDodging || IsChargingHeavy || IsCapturedByCombo || HitStopRemaining > 0 || _hitStunRemaining > 0;
    // 返回是否具备重霸体或以上抗打断等级，兼容旧有霸体查询逻辑。
    public bool HasImpactArmor => CurrentArmorTier >= ArmorTier.HeavyArmor;
    public event Action<DamageInfo> HitLanded;
    public int ReceivedHitCount { get; private set; }
    private CharacterHitFeedback _hitFeedback;
    private float _hitStunRemaining, _staggerGrace, _knockRemaining;
    private Vector3 _knockDirection;
    private Vector3 _nudgeRemaining;
    private float _knockDistance = C.KnockbackDistance, _knockDuration = C.KnockbackDuration;

    // 同步暂停或恢复受击、技能、闪避、狂暴与重击蓄力音效。
    public void PauseCombatAudio(bool paused)
    {
        _hitFeedback?.SetAudioPaused(paused);
        _groundCleaveFx?.SetAudioPaused(paused);
        _earthshakerFx?.SetAudioPaused(paused);
        _warGodAura?.SetAudioPaused(paused);
        _wolfFx?.SetAudioPaused(paused);
        _zhaoYunUltimateFx?.SetAudioPaused(paused);
        _dodgeFx?.SetAudioPaused(paused);
        _heavyChargeFx?.SetAudioPaused(paused);
        _guardClashFx?.SetAudioPaused(paused);
        _berserkAura?.SetAudioPaused(paused);
    }

    // 命中后按有效目标恢复架势，并播放已有的命中停顿和反馈。
    public void ConfirmHit(DamageInfo hit, bool stopAttacker)
    {
        if (stopAttacker && !IsDefeated)
            HitStopRemaining = Mathf.Max(HitStopRemaining, hit.Weight == ImpactWeight.Heavy ? C.HeavyStop : C.LightStop);
        RestoreOnContact(hit);
        NotifyPeerlessHit(hit);
        GainHitRage(hit.Kind);
        if (hit.Defender is SoldierCombatant { IsDefeated: true }) NotifyWarGodSoldierKill();
        // Props keep their own flash, but use the same contact sound and spark.
        if (hit.Defender is not CharacterActor) _hitFeedback?.ShowContact(hit);
        HitLanded?.Invoke(hit);
    }

    // 破防时仍保留受击反馈，但不让击退或连招捕获覆盖跪地和起身。
    private void ReactToHit(DamageInfo hit)
    {
        CancelGourd();
        CancelDodge();
        ReceivedHitCount++;
        if (IsPostureBroken && !IsDefeated)
        {
            if (IsMounted && hit.Weight == ImpactWeight.Heavy && hit.Damage >= Mount.Profile.Stability && !HasImpactArmor)
                Mount.TryUnseat(hit.Direction);
            _hitFeedback?.Receive(hit);
            return;
        }
        bool unseat = IsDefeated;
        ArmorTier armorTier = CurrentArmorTier;
        bool armorResisted = !IsDefeated && ArmorResists(hit);
        HitStopRemaining = Mathf.Max(HitStopRemaining, hit.Weight == ImpactWeight.Heavy ? C.HeavyStop : C.LightStop);
        if (!IsDefeated && !IsGrievousStriking && armorTier < ArmorTier.Unbreakable && hit.Reaction == HitReaction.ComboHold && hit.Attacker is CharacterActor captor && GodotObject.IsInstanceValid(captor))
        {
            InterruptAction(); _comboCaptor = captor;
            _hitStunRemaining = _knockRemaining = 0;
        }
        else if (!IsDefeated && !armorResisted && ((hit.Reaction == HitReaction.ComboFinish && !IsGrievousStriking) ||
            (hit.Weight == ImpactWeight.Heavy && !IsCapturedByCombo && _staggerGrace <= 0 && _hitStunRemaining <= 0)))
        {
            unseat = IsMounted && hit.Weight == ImpactWeight.Heavy && hit.Damage >= Mount.Profile.Stability && !armorResisted;
            InterruptAction();
            var push = hit.Knockback ?? (hit.Reaction == HitReaction.ComboFinish
                ? new HitKnockback(hit.Direction, WeiYanUltimateSettings.FinalKnockback, WeiYanUltimateSettings.FinalKnockDuration, WeiYanUltimateSettings.FinalStun)
                : IsMounted ? new HitKnockback(hit.Direction, M.KnockbackDistance, M.KnockbackDuration, M.HeavyStun)
                : new HitKnockback(hit.Direction, C.KnockbackDistance, C.KnockbackDuration, C.HeavyStun * PostureSettings.StatOffset /
                    (PostureSettings.StatOffset + EffectiveTenacity)));
            _hitStunRemaining = push.Stun;
            _knockDuration = push.Duration;
            float envKnockScale = EnvironmentDirector.Active?.KnockbackScale() ?? D.Unit;
            _knockDistance = (IsMounted ? push.Distance * MountedFallSettings.ReferenceStability / Mount.Profile.Stability : push.Distance) * envKnockScale;
            _knockRemaining = _knockDuration;
            _knockDirection = new Vector3(push.Direction.X, 0, push.Direction.Z).Normalized();
        }
        else if (!IsDefeated && !armorResisted && hit.Attacker is SoldierCombatant && hit.Weight == ImpactWeight.Light)
        {
            TryTriggerSoldierCrowdStagger(hit);
        }
        if (armorResisted) NotifyArmoredHit(armorTier, hit.Position);
        Mount?.ReactToRiderHit(MountedMovementLocked);
        if (unseat) Mount?.TryUnseat(hit.Direction);
        _hitFeedback?.Receive(hit, armorResisted ? ArmorRecoilScale(armorTier) : D.Unit);
    }

    // 攻击被敌方完美格挡时触发短暂失衡与后退，霸体或已破防状态不覆盖当前动作。
    internal void ApplyParryRecoil(Vector3 direction)
    {
        if (IsDefeated || IsPostureBroken || IsMounted || HasImpactArmor) return;
        InterruptAction();
        _hitStunRemaining = GuardSettings.ParryAttackerStun;
        _knockDuration = GuardSettings.ParryAttackerKnockbackDuration;
        _knockDistance = GuardSettings.ParryAttackerKnockback;
        _knockRemaining = _knockDuration;
        Vector3 push = new(direction.X, 0f, direction.Z);
        _knockDirection = push.LengthSquared() > DodgeSettings.DirectionEpsilon
            ? push.Normalized()
            : -(GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading));
    }

    // 打断当前动作、蓄力、防御、喝葫芦与连招排队，并清理未完成的招式特效。
    private void InterruptAction()
    {
        _nudgeRemaining = Vector3.Zero;
        ClearMountedAttack();
        CancelGourd();
        CancelHeavyCharge(stopAudio: true);
        CancelGuard(clearHeld: false);
        _hitFeedback?.RestorePose();
        CancelWolfUltimate();
        CancelZhaoYunUltimate();
        CancelDodge();
        ClearGrievous();
        ActiveSkill = null; _parryCounterEmpowered = false; SetDashPierceCollision(false); _basicAttackQueued = false; _nextComboIndex = 0; _lastComboStep = 0; _deriveWindow = 0f;
        _advanceHitTargets.Clear(); _advanceBlocked = false;
        _turnSlashFx?.Clear(); _groundCleaveFx?.Cancel(); _earthshakerFx?.Cancel(); _martialFx?.Clear();
        if (Animator != null && !IsMounted && !IsRecoveringFromFall) Play(Definition.IdleAnimation, true);
    }

    // 先推进架势、士兵干扰与特效时钟，再扣除本帧的命中停顿，步战与骑乘只推进一次。
    private float AdvanceHitFeedback(float delta, float rate)
    {
        _hitFeedback?.RestorePose();
        AdvancePosture(delta * rate);
        AdvanceSoldierInterference(delta * rate);
        _hitFeedback?.Advance(delta * rate);
        _guardClashFx?.Advance(delta * rate);
        float frozen = Mathf.Min(HitStopRemaining, delta * rate);
        HitStopRemaining = Mathf.Max(0, HitStopRemaining - delta * rate);
        return delta - frozen / rate;
    }

    // A trotting horse nudges a foot soldier without interrupting an action or registering a hit.
    internal bool TryNudge(Vector3 displacement)
    {
        if (IsDefeated || IsCombatLocked || HasImpactArmor) return false;
        _nudgeRemaining = displacement;
        return true;
    }

    // 推进慢跑马匹轻推位移并返回本帧实际位移增量。
    private Vector3 AdvanceNudge(float elapsed)
    {
        var before = _nudgeRemaining;
        _nudgeRemaining = before.MoveToward(Vector3.Zero, MountedImpactSettings.TrotPushSpeed * elapsed);
        return before - _nudgeRemaining;
    }

    // 按减速曲线计算受击硬直期间本帧的击退位移。
    private Vector3 KnockbackTravel(float elapsed)
    {
        float next = Mathf.Max(0, _knockRemaining - elapsed);
        float distance = _knockDistance * (_knockRemaining * _knockRemaining - next * next) /
            (_knockDuration * _knockDuration);
        return _knockDirection * distance;
    }

    // 推进受击硬直、击退剩余时间与硬直结束后的保护宽限期。
    private void AdvanceStagger(float elapsed)
    {
        if (_hitStunRemaining <= 0) { _staggerGrace = Mathf.Max(0, _staggerGrace - elapsed); return; }
        _knockRemaining = Mathf.Max(0, _knockRemaining - elapsed);
        _hitStunRemaining = Mathf.Max(0, _hitStunRemaining - elapsed);
        if (_hitStunRemaining <= 0) _staggerGrace = IsMounted ? M.StaggerGrace : C.StaggerGrace;
    }

    // 在受击硬直期间驱动步战角色的击退移动与特效更新。
    private bool SimulateStagger(float delta, float rate, float movementDelta)
    {
        float elapsed = delta * rate;
        bool stunned = _hitStunRemaining > 0;
        Vector3 movement = stunned ? KnockbackTravel(elapsed) / movementDelta : Vector3.Zero;
        AdvanceStagger(elapsed);
        if (!stunned) return false;
        Velocity = new(movement.X, IsOnFloor() ? D.FloorVelocity : Velocity.Y - Definition.Gravity * delta, movement.Z);
        MoveAndSlide(); ActualSpeed = 0;
        Animator.Advance(elapsed);
        _sprintWind?.Advance(elapsed, false, GlobalPosition, Vector3.Zero);
        _warGodAura?.Advance(elapsed, this);
        return true;
    }

    // 重置受击硬直、停顿、击退状态并清理受击与招式特效。
    private void ResetHitFeedback()
    {
        _nudgeRemaining = Vector3.Zero;
        HitStopRemaining = _hitStunRemaining = _knockRemaining = _staggerGrace = 0;
        ReceivedHitCount = 0;
        _hitFeedback?.Clear();
        _groundCleaveFx?.Cancel();
        _earthshakerFx?.Cancel();
        _wolfFx?.Clear();
        _zhaoYunUltimateFx?.Clear();
    }
}
