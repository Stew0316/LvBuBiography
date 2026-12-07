using Godot;
using System;
using C = LvBuBiography.HitFeedbackSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterActor
{
    public float HitStopRemaining { get; private set; }
    public float HitStunRemaining => _hitStunRemaining;
    public bool IsCombatLocked => IsMounted || IsDrinking || IsDodging || IsCapturedByCombo || HitStopRemaining > 0 || _hitStunRemaining > 0;
    public bool HasImpactArmor => (Definition.HasWarGodUltimate && IsUltimateSequence) || (ActiveSkill != null &&
        ActiveSkill.ArmorEndPhase > ActiveSkill.ArmorStartPhase &&
        ActionPhase >= ActiveSkill.ArmorStartPhase && ActionPhase <= ActiveSkill.ArmorEndPhase);
    public event Action<DamageInfo> HitLanded;
    public int ReceivedHitCount { get; private set; }
    private CharacterHitFeedback _hitFeedback;
    private float _hitStunRemaining, _staggerGrace, _knockRemaining;
    private Vector3 _knockDirection;
    private float _knockDistance = C.KnockbackDistance, _knockDuration = C.KnockbackDuration;

    public void PauseCombatAudio(bool paused)
    {
        _hitFeedback?.SetAudioPaused(paused);
        _groundCleaveFx?.SetAudioPaused(paused);
        _wolfFx?.SetAudioPaused(paused);
        _dodgeFx?.SetAudioPaused(paused);
    }

    public void ConfirmHit(DamageInfo hit, bool stopAttacker)
    {
        if (stopAttacker && !IsDefeated)
            HitStopRemaining = Mathf.Max(HitStopRemaining, hit.Weight == ImpactWeight.Heavy ? C.HeavyStop : C.LightStop);
        GainHitRage(hit.Kind);
        // Props keep their own flash, but use the same contact sound and spark.
        if (hit.Defender is not CharacterActor) _hitFeedback?.ShowContact(hit);
        HitLanded?.Invoke(hit);
    }

    private void ReactToHit(DamageInfo hit)
    {
        CancelGourd();
        CancelDodge();
        ReceivedHitCount++;
        HitStopRemaining = Mathf.Max(HitStopRemaining, hit.Weight == ImpactWeight.Heavy ? C.HeavyStop : C.LightStop);
        if (!IsDefeated && hit.Reaction == HitReaction.ComboHold && GodotObject.IsInstanceValid(hit.Attacker))
        {
            InterruptAction(); _comboCaptor = hit.Attacker;
            _hitStunRemaining = _knockRemaining = 0;
        }
        else if (!IsDefeated && (hit.Reaction == HitReaction.ComboFinish ||
            (hit.Weight == ImpactWeight.Heavy && !IsCapturedByCombo && !HasImpactArmor && _staggerGrace <= 0 && _hitStunRemaining <= 0)))
        {
            InterruptAction();
            bool finish = hit.Reaction == HitReaction.ComboFinish;
            _hitStunRemaining = finish ? WeiYanUltimateSettings.FinalStun : C.HeavyStun;
            _knockDuration = finish ? WeiYanUltimateSettings.FinalKnockDuration : C.KnockbackDuration;
            _knockDistance = finish ? WeiYanUltimateSettings.FinalKnockback : C.KnockbackDistance;
            _knockRemaining = _knockDuration;
            _knockDirection = new Vector3(hit.Direction.X, 0, hit.Direction.Z).Normalized();
        }
        _hitFeedback?.Receive(hit);
    }

    private void InterruptAction()
    {
        ClearMountedAttack();
        CancelGourd();
        _hitFeedback?.RestorePose();
        CancelWolfUltimate();
        CancelDodge();
        ActiveSkill = null; _basicAttackQueued = false; _nextComboIndex = 0;
        _advanceHitTargets.Clear(); _advanceBlocked = false;
        _turnSlashFx?.Clear(); _groundCleaveFx?.Cancel(); _martialFx?.Clear();
        if (Animator != null) Play(Definition.IdleAnimation, true);
    }

    // Returns the part of this tick not consumed by impact freeze; all action clocks share it.
    private float AdvanceHitFeedback(float delta, float rate)
    {
        _hitFeedback?.RestorePose();
        _hitFeedback?.Advance(delta * rate);
        float frozen = Mathf.Min(HitStopRemaining, delta * rate);
        HitStopRemaining = Mathf.Max(0, HitStopRemaining - delta * rate);
        return delta - frozen / rate;
    }

    private bool SimulateStagger(float delta, float rate, float movementDelta)
    {
        float elapsed = delta * rate;
        if (_hitStunRemaining <= 0) { _staggerGrace = Mathf.Max(0, _staggerGrace - elapsed); return false; }
        float next = Mathf.Max(0, _knockRemaining - elapsed);
        float distance = _knockDistance * (_knockRemaining * _knockRemaining - next * next) /
            (_knockDuration * _knockDuration);
        Vector3 movement = _knockDirection * distance / movementDelta;
        Velocity = new(movement.X, IsOnFloor() ? D.FloorVelocity : Velocity.Y - Definition.Gravity * delta, movement.Z);
        MoveAndSlide(); ActualSpeed = 0;
        _knockRemaining = next;
        _hitStunRemaining = Mathf.Max(0, _hitStunRemaining - elapsed);
        if (_hitStunRemaining <= 0) _staggerGrace = C.StaggerGrace;
        Animator.Advance(elapsed);
        _sprintWind?.Advance(elapsed, false, GlobalPosition, Vector3.Zero);
        _warGodAura?.Advance(elapsed, this);
        return true;
    }

    private void ResetHitFeedback()
    {
        HitStopRemaining = _hitStunRemaining = _knockRemaining = _staggerGrace = 0;
        ReceivedHitCount = 0;
        _hitFeedback?.Clear();
        _groundCleaveFx?.Cancel();
        _wolfFx?.Clear();
    }
}
