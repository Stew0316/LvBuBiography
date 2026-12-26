using Godot;
using A = LvBuBiography.SoldierAiSettings;
using S = LvBuBiography.SoldierSettings;

namespace LvBuBiography;

public partial class SoldierCombatant
{
    private int _left, _right, _liftLeft, _liftRight, _prepare, _strike;
    private float _step, _walkWeight;
    private float _lastLeft = -1f, _lastRight = -1f, _lastLiftLeft = -1f, _lastLiftRight = -1f, _lastPrepare = -1f, _lastStrike = -1f;

    // 按名称取得动作形态键，保留原有的呼吸和骑乘形态。
    private void BindMotion()
    {
        _left = _model.FindBlendShapeByName(A.Left);
        _right = _model.FindBlendShapeByName(A.Right);
        _liftLeft = _model.FindBlendShapeByName(A.LiftLeft);
        _liftRight = _model.FindBlendShapeByName(A.LiftRight);
        _prepare = _model.FindBlendShapeByName(A.Ready);
        _strike = _model.FindBlendShapeByName(A.Strike);
    }

    // 停步或被打断时回到当前兵种的基础姿态。
    private void RestMotion()
    {
        _step = _walkWeight = 0;
        DisplayMotion(0, 0, 0);
    }

    // 用实际位移推进步态，后撤时倒放，碰到阻挡时逐步停稳。
    private void AnimateMotion(float dt, float distance)
    {
        if (!_mounted)
        {
            _step = Mathf.PosMod(_step + distance * Mathf.Tau / A.Stride, Mathf.Tau);
            _walkWeight = Mathf.MoveToward(_walkWeight, distance == 0 ? 0 : S.Full, A.StepBlendSpeed * dt);
        }
        ApplyMotion();
    }

    // 将准备、命中和收招拆开，让玩家能看清攻击前摇。
    private void ApplyMotion()
    {
        float prepare = 0, strike = 0;
        if (_striking)
        {
            float peak = _profile.Windup * A.Prepare;
            if (_swing < peak) prepare = Mathf.SmoothStep(0, peak, _swing);
            else if (_swing < _profile.Windup)
            {
                strike = Mathf.SmoothStep(peak, _profile.Windup, _swing);
                prepare = S.Full - strike;
            }
            else strike = S.Full - Mathf.SmoothStep(0, _profile.Recovery, _swing - _profile.Windup);
        }
        DisplayMotion(_walkWeight, prepare, strike);
    }

    // 交替迈腿和屈膝，攻击动作只影响上身，仅在通道权重发生实质变化时提交原生形态键更新。
    private void DisplayMotion(float weight, float prepare, float strike)
    {
        float stride = Mathf.Sin(_step) * weight;
        float lift = Mathf.Cos(_step) * weight;
        float left = Mathf.Max(0f, stride);
        float right = Mathf.Max(0f, -stride);
        float liftLeft = Mathf.Max(0f, lift);
        float liftRight = Mathf.Max(0f, -lift);
        if (!Mathf.IsEqualApprox(left, _lastLeft)) { _lastLeft = left; _model.SetBlendShapeValue(_left, left); }
        if (!Mathf.IsEqualApprox(right, _lastRight)) { _lastRight = right; _model.SetBlendShapeValue(_right, right); }
        if (!Mathf.IsEqualApprox(liftLeft, _lastLiftLeft)) { _lastLiftLeft = liftLeft; _model.SetBlendShapeValue(_liftLeft, liftLeft); }
        if (!Mathf.IsEqualApprox(liftRight, _lastLiftRight)) { _lastLiftRight = liftRight; _model.SetBlendShapeValue(_liftRight, liftRight); }
        if (!Mathf.IsEqualApprox(prepare, _lastPrepare)) { _lastPrepare = prepare; _model.SetBlendShapeValue(_prepare, prepare); }
        if (!Mathf.IsEqualApprox(strike, _lastStrike)) { _lastStrike = strike; _model.SetBlendShapeValue(_strike, strike); }
    }
}
