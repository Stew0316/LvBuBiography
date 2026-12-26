using Godot;
using H = LvBuBiography.HeavyAttackSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterActor
{
    public bool IsHoldingHeavy => _holdingHeavy;
    public bool IsChargingHeavy { get; private set; }
    public bool IsChargeReady => IsChargingHeavy && _heavyHoldTime >= H.FullChargeSeconds;
    public float HeavyChargeRatio => IsChargingHeavy
        ? Mathf.Clamp((_heavyHoldTime - H.ChargeStartSeconds) / (H.FullChargeSeconds - H.ChargeStartSeconds), 0f, D.Unit)
        : 0f;
    public bool HeavyAttackQueued => !string.IsNullOrEmpty(_queuedHeavySkill);
    public bool SupportsHeavyAttack => !string.IsNullOrEmpty(Definition.HeavySkill) && _skills.ContainsKey(Definition.HeavySkill);
    public bool SupportsHeavyCharge => !string.IsNullOrEmpty(Definition.ChargedHeavySkill) && _skills.ContainsKey(Definition.ChargedHeavySkill)
        && !string.IsNullOrEmpty(Definition.ChargeAnimation) && _clips.ContainsKey(Definition.ChargeAnimation);

    private bool _holdingHeavy, _chargeReadyTriggered;
    private float _heavyHoldTime, _deriveWindow;
    private int _lastComboStep;
    private string _queuedHeavySkill;
    private HeavyChargeFx _heavyChargeFx;

    // 按当前或刚结束的普攻段数匹配派生连招：2 段接旋风横扫，3～5 段接裂空突劈，其余为独立重攻击。
    private string ResolveHeavyOrDerive(int comboStep)
    {
        if (comboStep == H.DeriveSweepStep && !string.IsNullOrEmpty(Definition.DeriveSweepSkill) && _skills.ContainsKey(Definition.DeriveSweepSkill))
            return Definition.DeriveSweepSkill;
        if (comboStep >= H.DeriveSlamMinStep && comboStep <= H.DeriveSlamMaxStep && !string.IsNullOrEmpty(Definition.DeriveSlamSkill) && _skills.ContainsKey(Definition.DeriveSlamSkill))
            return Definition.DeriveSlamSkill;
        return Definition.HeavySkill;
    }

    // 按下重攻击键（K 或鼠标右键）时，附近敌将破防则优先发动专属重创；否则普攻中缓存派生，派生窗口内直接派生，待机时开始重击或蓄力计时。
    public bool BeginHeavyAttack()
    {
        if (IsMounted) return TryUseMountedStrongAttack();
        if (IsDefeated || !SupportsHeavyAttack) return false;
        if (!IsDodging && TryBeginGrievous()) return true;
        if (IsDodging)
        {
            if (_dodgeTime >= DodgeSettings.FollowUpBufferStart) _dodgeFollowUp = DodgeFollowUp.Heavy;
            return _dodgeFollowUp == DodgeFollowUp.Heavy;
        }
        if (IsGuarding)
        {
            if (!IsParryCounterWindow) return false;
            CancelGuard(clearHeld: false);
            return TryUseSkill(Definition.HeavySkill);
        }
        if (IsActing)
        {
            int idx = Definition.BasicCombo.IndexOf(ActiveSkill.Id);
            if (idx < 0 || HeavyAttackQueued) return false;
            _basicAttackQueued = false;
            _queuedHeavySkill = ResolveHeavyOrDerive(idx + 1);
            return true;
        }
        if (IsCombatLocked || _holdingHeavy) return false;
        if (_deriveWindow > 0f && _lastComboStep > 0)
        {
            string derive = ResolveHeavyOrDerive(_lastComboStep);
            if (derive != Definition.HeavySkill)
            {
                _deriveWindow = 0f;
                _lastComboStep = 0;
                return TryUseSkill(derive);
            }
        }
        if (!SupportsHeavyCharge) return TryUseSkill(Definition.HeavySkill);
        _holdingHeavy = true;
        _heavyHoldTime = 0f;
        IsChargingHeavy = false;
        _chargeReadyTriggered = false;
        _deriveWindow = 0f;
        _lastComboStep = 0;
        return true;
    }

    // 松开重攻击键时，按蓄力时长释放蓄力重击或普通独立重攻击。
    public bool ReleaseHeavyAttack()
    {
        if (!_holdingHeavy) return false;
        bool charged = _heavyHoldTime >= H.FullChargeSeconds && SupportsHeavyCharge;
        CancelHeavyCharge(stopAudio: true);
        return TryUseSkill(charged ? Definition.ChargedHeavySkill : Definition.HeavySkill);
    }

    // 取消重击蓄力与排队中的派生输入，供受击、破防、战败和复位调用。
    private void CancelHeavyCharge(bool stopAudio = true)
    {
        _holdingHeavy = false;
        IsChargingHeavy = false;
        _heavyHoldTime = 0f;
        _chargeReadyTriggered = false;
        _queuedHeavySkill = null;
        if (stopAudio) _heavyChargeFx?.StopCharge();
    }

    // 重置蓄力与派生连招窗口状态。
    private void ResetHeavyAttack()
    {
        CancelHeavyCharge(stopAudio: true);
        _deriveWindow = 0f;
        _lastComboStep = 0;
        _heavyChargeFx?.Clear();
    }

    // 推进派生窗口与蓄力计时，蓄力期间允许慢速微调朝向，超时自动释放蓄力重击。
    private bool SimulateHeavyCharge(float delta, float rate, Vector3 direction)
    {
        float elapsed = delta * rate;
        _heavyChargeFx?.Advance(elapsed, this);
        if (!IsActing && _deriveWindow > 0f)
        {
            _deriveWindow = Mathf.Max(0f, _deriveWindow - elapsed);
            if (_deriveWindow <= 0f) _lastComboStep = 0;
        }
        if (!_holdingHeavy) return false;
        if (IsActing)
        {
            CancelHeavyCharge(stopAudio: true);
            return false;
        }
        _heavyHoldTime += elapsed;
        if (!IsChargingHeavy && _heavyHoldTime >= H.ChargeStartSeconds)
        {
            IsChargingHeavy = true;
            _nextComboIndex = 0;
            _basicAttackQueued = false;
            IsSprinting = false;
            ActualSpeed = 0f;
            Velocity = Vector3.Zero;
            _sprintWind?.Clear();
            Play(Definition.ChargeAnimation, true);
            _heavyChargeFx?.StartCharge(this);
        }
        if (!IsChargingHeavy) return false;

        if (direction.LengthSquared() > 0f)
            SetHeading(Mathf.LerpAngle(Heading, Mathf.Atan2(direction.X, direction.Z), 1f - Mathf.Exp(-H.ChargeTurnRate * elapsed)));
        Velocity = new(0f, IsOnFloor() ? D.FloorVelocity : Velocity.Y - Definition.Gravity * delta, 0f);
        MoveAndSlide();
        ActualSpeed = 0f;
        Animator.Advance(elapsed * H.ChargePlaybackSpeed);

        if (!_chargeReadyTriggered && _heavyHoldTime >= H.FullChargeSeconds)
        {
            _chargeReadyTriggered = true;
            _heavyChargeFx?.NotifyChargeReady(this);
        }
        if (_heavyHoldTime >= H.MaxChargeSeconds)
            ReleaseHeavyAttack();
        return true;
    }

    // 在普攻收招时检查是否接续缓存的派生连招或普通重攻击。
    private bool TryConsumeQueuedHeavy()
    {
        if (string.IsNullOrEmpty(_queuedHeavySkill)) return false;
        string skillId = _queuedHeavySkill;
        _queuedHeavySkill = null;
        return TryUseSkill(skillId);
    }
}
