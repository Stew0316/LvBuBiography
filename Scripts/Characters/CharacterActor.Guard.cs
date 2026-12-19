using Godot;
using System;
using System.Collections.Generic;
using G = LvBuBiography.GuardSettings;
using P = LvBuBiography.PostureSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterActor
{
    public bool IsGuarding { get; private set; }
    public bool IsHoldingGuard => _guardHeld;
    public bool IsParryWindow => IsGuarding && _parryWindow > 0f;
    public bool IsParryCounterWindow => _parryCounterWindow > 0f;
    public int GuardBlockedCount { get; private set; }
    public int PerfectParryCount { get; private set; }
    public int WeaponClashCount { get; private set; }
    public event Action<Vector3> GuardBlocked, PerfectParried, WeaponClashed;

    private bool _guardHeld;
    private float _parryWindow, _parryCooldown, _parryCounterWindow, _guardSlideRemaining;
    private Vector3 _guardSlideDirection;
    private readonly HashSet<ulong> _clashedOpponents = new();
    private GuardClashFx _guardClashFx;

    // 返回当前是否处于可触发双将拼刀的步战近战挥击判定窗内。
    public bool IsClashActive
    {
        get
        {
            if (IsMounted || IsDefeated || !IsActing || ActiveSkill == null || !ActiveSkill.DealsDamage ||
                ActiveSkill.BladeWave || IsWolfUltimate || IsUltimateSequence)
                return false;
            if (ActiveSkill.HitDuringAdvance)
                return ActionPhase >= ActiveSkill.AdvanceStartPhase && ActionPhase <= ActiveSkill.AdvanceEndPhase;
            float start = Mathf.Max(0f, ActiveSkill.ImpactPhase - G.ClashWindowBefore);
            float end = Mathf.Min(D.Unit, ActiveSkill.ImpactPhase + G.ClashWindowAfter);
            return ActionPhase >= start && ActionPhase <= end;
        }
    }

    // 返回防御姿态所用的动画名，未配置专属防御动画的角色平滑回落至待机姿势。
    private string GuardClipName => !string.IsNullOrEmpty(Definition.GuardAnimation) && _clips.ContainsKey(Definition.GuardAnimation)
        ? Definition.GuardAnimation
        : Definition.IdleAnimation;

    // 按下防御键（L）或 AI 主动举防时进入防御架势；支持指定本次是否开启完美格挡判定窗。
    public bool BeginGuard(bool allowParry = true)
    {
        if (IsMounted || IsDefeated) return false;
        _guardHeld = true;
        if (IsDodging)
        {
            if (_dodgeTime >= DodgeSettings.FollowUpBufferStart) _dodgeFollowUp = DodgeFollowUp.Guard;
            return _dodgeFollowUp == DodgeFollowUp.Guard;
        }
        if (IsChargingHeavy || IsHoldingHeavy) CancelHeavyCharge(stopAudio: true);
        if (IsActing || IsCombatLocked) return false;
        EnterGuardState(armParry: allowParry);
        return true;
    }

    // 松开防御键（L）时退出防御架势并恢复待机动作。
    public void EndGuard()
    {
        _guardHeld = false;
        if (!IsGuarding) return;
        IsGuarding = false;
        _parryWindow = 0f;
        _guardSlideRemaining = 0f;
        if (Animator != null && !IsActing && !IsDefeated && !IsPostureBroken && !IsMounted && !IsRecoveringFromFall)
            Play(Definition.IdleAnimation);
    }

    // 供打断、破防、闪避转出与弹反反击调用，立即退出当前防御状态。
    private void CancelGuard(bool clearHeld = false)
    {
        if (clearHeld) _guardHeld = false;
        IsGuarding = false;
        _parryWindow = 0f;
        _guardSlideRemaining = 0f;
    }

    // 重置防御、完美格挡、拼刀计数与特效。
    private void ResetGuard()
    {
        CancelGuard(clearHeld: true);
        _parryCooldown = 0f;
        _parryCounterWindow = 0f;
        GuardBlockedCount = 0;
        PerfectParryCount = 0;
        WeaponClashCount = 0;
        _clashedOpponents.Clear();
        _guardClashFx?.Clear();
    }

    // 进入防御架势并按冷却决定是否刷新本次完美格挡判定窗。
    private void EnterGuardState(bool armParry)
    {
        IsGuarding = true;
        _basicAttackQueued = false;
        _queuedHeavySkill = null;
        _deriveWindow = 0f;
        _lastComboStep = 0;
        _nextComboIndex = 0;
        IsSprinting = false;
        ActualSpeed = 0f;
        Velocity = Vector3.Zero;
        _sprintWind?.Clear();
        if (armParry && _parryCooldown <= 0f)
        {
            _parryWindow = G.ParryWindowSeconds;
            _parryCooldown = G.ParryReArmSeconds;
        }
        Play(GuardClipName, true);
    }

    // 推进完美格挡窗、反击窗、格挡滑退与防御架势下的慢速转向。
    private bool SimulateGuard(float delta, float rate, Vector3 direction, float movementDelta)
    {
        float elapsed = delta * rate;
        _parryWindow = Mathf.Max(0f, _parryWindow - elapsed);
        _parryCooldown = Mathf.Max(0f, _parryCooldown - elapsed);
        _parryCounterWindow = Mathf.Max(0f, _parryCounterWindow - elapsed);

        if (!IsGuarding && _guardHeld && !IsActing && !IsCombatLocked && !IsDefeated && !IsMounted)
            EnterGuardState(armParry: false);
        if (!IsGuarding) return false;

        if (direction.LengthSquared() > 0f)
            SetHeading(Mathf.LerpAngle(Heading, Mathf.Atan2(direction.X, direction.Z), D.Unit - Mathf.Exp(-G.GuardTurnRate * elapsed)));

        Vector3 slide = Vector3.Zero;
        if (_guardSlideRemaining > 0f)
        {
            float next = Mathf.Max(0f, _guardSlideRemaining - elapsed);
            float dist = G.GuardKnockback * (_guardSlideRemaining * _guardSlideRemaining - next * next) /
                (G.GuardKnockbackDuration * G.GuardKnockbackDuration);
            _guardSlideRemaining = next;
            slide = _guardSlideDirection * dist / movementDelta;
        }
        Velocity = new(slide.X, IsOnFloor() ? D.FloorVelocity : Velocity.Y - Definition.Gravity * delta, slide.Z);
        MoveAndSlide();
        ActualSpeed = 0f;
        Animator.Advance(elapsed * G.GuardPlaybackSpeed);
        _sprintWind?.Advance(elapsed, false, GlobalPosition, Vector3.Zero);
        _warGodAura?.Advance(elapsed, this);
        return true;
    }

    // 检查来招是否落在正面防御扇区内（比较自身朝向与来招反方向）。
    private bool IsFrontalAttack(Vector3 attackDirection)
    {
        Vector3 incoming = new(-attackDirection.X, 0f, -attackDirection.Z);
        if (incoming.LengthSquared() <= DodgeSettings.DirectionEpsilon) return true;
        Vector3 forward = GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading);
        forward.Y = 0f;
        if (forward.LengthSquared() <= DodgeSettings.DirectionEpsilon) return true;
        return forward.Normalized().AngleTo(incoming.Normalized()) <= Mathf.DegToRad(G.GuardArcDegrees * D.Half);
    }

    // 在常规受击前拦截正面防御与完美格挡：按需求 7.1 结算生命、架势、弹反反破势与特效。
    private bool TryHandleGuard(DamageInfo hit)
    {
        if (!IsGuarding || IsPostureBroken || hit.Kind == AttackKind.HorseImpact ||
            hit.Reaction == HitReaction.ComboHold || hit.Reaction == HitReaction.ComboFinish)
            return false;
        if (!IsFrontalAttack(hit.Direction)) return false;

        Vector3 contact = hit.Position;
        var attacker = hit.Attacker as CharacterActor;
        bool validAttacker = attacker != null && GodotObject.IsInstanceValid(attacker);

        if (IsParryWindow)
        {
            PerfectParryCount++;
            _parryWindow = 0f;
            _parryCounterWindow = G.ParryCounterWindowSeconds;
            HitStopRemaining = Mathf.Max(HitStopRemaining, G.ParryHitStop);
            if (MaxPosture > 0f) Posture = Mathf.Min(MaxPosture, Posture + G.ParryPostureGain + EffectiveParryPostureBonus);
            GainParryRage();
            if (validAttacker)
            {
                attacker.HitStopRemaining = Mathf.Max(attacker.HitStopRemaining, G.ParryHitStop);
                attacker.ApplyDirectPostureDamage(G.ParryAttackerPostureDamage + EffectiveParryAttackerBreakBonus, this);
                attacker.ApplyParryRecoil(-hit.Direction);
            }
            _guardClashFx?.ShowParry(contact, hit.Direction);
            PerfectParried?.Invoke(contact);
            return true;
        }

        GuardBlockedCount++;
        bool heavyOrSkill = hit.Kind == AttackKind.Skill || hit.Weight == ImpactWeight.Heavy;
        float chipDamage = heavyOrSkill ? hit.Damage * G.HeavyChipHealthRatio : 0f;
        float beforeHealth = Health;
        if (chipDamage > 0f)
        {
            Health = Mathf.Max(0f, Health - chipDamage);
            Battle?.Record(hit.Attacker, chipDamage, beforeHealth);
            if (!IsDefeated) CheckBerserkActivation();
            if (SupportsUltimate && !IsUltimateSequence)
                Rage = Mathf.Min(WarGodSettings.MaxRage, Rage + WarGodSettings.HurtRage * G.HeavyChipHealthRatio);
        }

        HitStopRemaining = Mathf.Max(HitStopRemaining, G.GuardHitStop);
        if (validAttacker) attacker.HitStopRemaining = Mathf.Max(attacker.HitStopRemaining, G.GuardHitStop);
        _guardSlideDirection = new Vector3(hit.Direction.X, 0f, hit.Direction.Z).Normalized();
        _guardSlideRemaining = G.GuardKnockbackDuration;
        _guardClashFx?.ShowBlock(contact, hit.Direction);
        GuardBlocked?.Invoke(contact);

        if (IsDefeated)
        {
            CancelGuard(clearHeld: true);
            if (Definition.HasDefeatEffect && !IsMounted) CaptureDefeatPose();
            EndKneel();
            BreakRemaining = Posture = 0f;
            _hitFeedback?.ClearPostureBreak();
            ResetUltimate();
            InterruptAction();
            _hitStunRemaining = _knockRemaining = 0f;
            Velocity = Vector3.Zero;
            ActualSpeed = 0f;
            if (Definition.HasDefeatEffect && !IsMounted && !IsRecoveringFromFall) BeginGroundDefeat();
            Defeated?.Invoke(hit.Attacker as CharacterActor);
            return true;
        }

        if (hit.Attacker is SoldierCombatant)
        {
            LosePosture(hit);
        }
        else
        {
            float basePosture = heavyOrSkill
                ? G.HeavyBlockPostureBase
                : (hit.PostureDamage > 0f ? hit.PostureDamage : P.Light) * G.BasicBlockPostureScale;
            if (validAttacker && attacker.ActiveSkill?.Id == LvBuSkillSettings.DashId)
                basePosture *= LvBuPeerlessSettings.DashGuardBreakMultiplier;
            ApplyDirectPostureDamage(basePosture, validAttacker ? attacker : null);
        }
        return true;
    }

    // 双方近战攻击判定交汇时触发拼刀，仅抵消彼此本次命中，不影响同招式命中的旁侧目标。
    internal bool TryResolveWeaponClash(CharacterActor opponent, Vector3 fallbackPoint)
    {
        if (opponent == null || opponent == this) return false;
        ulong opponentId = opponent.GetInstanceId();
        if (_clashedOpponents.Contains(opponentId)) return true;
        if (!IsClashActive || !opponent.IsClashActive) return false;

        Vector3 myForward = GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading);
        Vector3 theirForward = opponent.GlobalBasis * Vector3.Back.Rotated(Vector3.Up, opponent.Heading);
        myForward.Y = 0f; theirForward.Y = 0f;
        Vector3 toOpponent = opponent.CombatOrigin - CombatOrigin; toOpponent.Y = 0f;
        if (myForward.LengthSquared() <= DodgeSettings.DirectionEpsilon ||
            theirForward.LengthSquared() <= DodgeSettings.DirectionEpsilon ||
            toOpponent.LengthSquared() <= DodgeSettings.DirectionEpsilon)
            return false;

        float maxAngle = Mathf.DegToRad(G.ClashMaxAngleDegrees * D.Half);
        if (myForward.Normalized().AngleTo(toOpponent.Normalized()) > maxAngle ||
            theirForward.Normalized().AngleTo((-toOpponent).Normalized()) > maxAngle)
            return false;

        _clashedOpponents.Add(opponentId);
        opponent._clashedOpponents.Add(GetInstanceId());
        WeaponClashCount++;
        opponent.WeaponClashCount++;
        HitStopRemaining = Mathf.Max(HitStopRemaining, G.ClashHitStop);
        opponent.HitStopRemaining = Mathf.Max(opponent.HitStopRemaining, G.ClashHitStop);

        Vector3 mid = (BladeTip + opponent.BladeTip) * D.Half;
        Vector3 contact = mid.DistanceTo(fallbackPoint) <= Definition.ColliderHeight ? mid : fallbackPoint;
        Vector3 normal = toOpponent.Normalized();
        _guardClashFx?.ShowClash(contact, normal);
        WeaponClashed?.Invoke(contact);
        opponent.WeaponClashed?.Invoke(contact);
        return true;
    }
}
