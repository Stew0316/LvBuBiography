using Godot;
using System;
using G = LvBuBiography.GourdSettings;
namespace LvBuBiography;
public partial class CharacterActor
{
    public int GourdCharges { get; private set; } = G.Capacity;
    public bool IsDrinking { get; private set; }
    public float GourdProgress => IsDrinking ? Mathf.Clamp(_gourdTime / G.UseDuration, 0, CharacterDefaults.Unit) : 0;
    public bool CanDrink => !IsDefeated && !IsActing && !IsCombatLocked && GourdCharges > 0 && Health < EffectiveMaxHealth;
    // Optional rig-specific presentation subscribes here; healing never depends on bones or clips.
    public event Action<bool> GourdUseChanged;
    public event Action<float, float> HealthHealed;
    private float _gourdTime;
    private GourdDrinkPresentation _gourdPresentation;
    public bool TryDrinkGourd()
    {
        if (!CanDrink) return false;
        IsDrinking = true; _gourdTime = 0;
        _basicAttackQueued = false; _nextComboIndex = 0;
        IsSprinting = false; ActualSpeed = 0; Velocity = Vector3.Zero;
        Play(Definition.IdleAnimation, true); GourdUseChanged?.Invoke(true);
        return true;
    }
    private void CancelGourd()
    {
        if (!IsDrinking) return;
        IsDrinking = false; _gourdTime = 0; GourdUseChanged?.Invoke(false);
    }
    private void ResetGourd() { CancelGourd(); GourdCharges = G.Capacity; }
    private bool SimulateGourd(float delta, float rate)
    {
        if (!IsDrinking) return false;
        Velocity = new(0, IsOnFloor() ? CharacterDefaults.FloorVelocity : Velocity.Y - Definition.Gravity * delta, 0);
        MoveAndSlide(); ActualSpeed = 0;
        Animator.Advance(delta * rate * Definition.IdlePlaybackSpeed);
        _sprintWind?.Advance(delta * rate, false, GlobalPosition, Vector3.Zero);
        _warGodAura?.Advance(delta * rate, this);
        _gourdTime += delta * rate;
        _gourdPresentation?.Apply(GourdProgress);
        if (_gourdTime >= G.UseDuration)
        {
            float before = Health;
            Health = Mathf.Min(EffectiveMaxHealth, Health + EffectiveMaxHealth * (G.HealRatio + EffectiveGourdHealBonus));
            GourdCharges--; CancelGourd();
            if (Health > before) HealthHealed?.Invoke(before, Health);
        }
        return true;
    }
}
