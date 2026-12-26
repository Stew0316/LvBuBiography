using Godot;
using System;
using G = LvBuBiography.GourdSettings;
namespace LvBuBiography;
public partial class CharacterActor
{
    public int GourdCapacity { get; private set; } = G.InitialCapacity;
    public int GourdCharges { get; private set; } = G.InitialCapacity;
    public bool IsDrinking { get; private set; }
    public float GourdProgress => IsDrinking ? Mathf.Clamp(_gourdTime / G.UseDuration, 0, CharacterDefaults.Unit) : 0;
    public bool CanDrink => !IsDefeated && !IsActing && !IsGuarding && !IsCombatLocked && GourdCharges > 0 && Health < EffectiveMaxHealth;
    // Optional rig-specific presentation subscribes here; healing never depends on bones or clips.
    public event Action<bool> GourdUseChanged;
    public event Action<float, float> HealthHealed;
    private float _gourdTime;
    private GourdDrinkPresentation _gourdPresentation;

    // 按剧情或成长进度动态调整回复容器最大口数（红心刻度珠数量同步变化），可选是否同时补满。
    public void SetGourdCapacity(int capacity, bool refill = false)
    {
        int clamped = Mathf.Clamp(capacity, G.MinCapacity, G.MaxCapacity);
        int delta = clamped - GourdCapacity;
        GourdCapacity = clamped;
        if (refill)
            GourdCharges = GourdCapacity;
        else if (delta > 0)
            GourdCharges = Mathf.Min(GourdCapacity, GourdCharges + delta);
        else
            GourdCharges = Mathf.Min(GourdCharges, GourdCapacity);
    }

    // 尝试开始饮药回复（消耗一次充能，受击或动作锁定期间不可触发）。
    public bool TryDrinkGourd()
    {
        if (!CanDrink) return false;
        CancelHeavyCharge(stopAudio: true);
        IsDrinking = true; _gourdTime = 0;
        _basicAttackQueued = false; _nextComboIndex = 0;
        IsSprinting = false; ActualSpeed = 0; Velocity = Vector3.Zero;
        Play(Definition.IdleAnimation, true); GourdUseChanged?.Invoke(true);
        return true;
    }

    // 中断当前饮药动作且不消耗充能。
    private void CancelGourd()
    {
        if (!IsDrinking) return;
        IsDrinking = false; _gourdTime = 0; GourdUseChanged?.Invoke(false);
    }

    // 重置角色时按当前配置的最大口数补满回复充能。
    private void ResetGourd() { CancelGourd(); GourdCharges = GourdCapacity; }
    // 推进饮药期间的站立动作、葫芦表现与读条完成后的回血结算。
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
