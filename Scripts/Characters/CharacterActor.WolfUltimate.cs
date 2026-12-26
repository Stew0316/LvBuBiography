using Godot;
using System.Collections.Generic;
using U = LvBuBiography.WeiYanUltimateSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterActor
{
    public bool IsWolfUltimate => ActiveSkill?.Id == U.SkillId;
    public bool IsCapturedByCombo => GodotObject.IsInstanceValid(_comboCaptor) && !_comboCaptor.IsDefeated &&
        _comboCaptor.IsWolfUltimate && _comboCaptor._wolfTarget == this;
    public Node3D WolfTarget => GodotObject.IsInstanceValid(_wolfTarget) ? _wolfTarget : null;
    public float WolfTime => IsWolfUltimate ? _actionTime : U.Duration;
    public Vector3 WolfForward { get; private set; }
    private CharacterActor _comboCaptor;
    private Node3D _wolfTarget;
    private bool _wolfConnected, _wolfFirstSwing, _wolfSecondDone, _wolfFinalDone;
    private WeiYanUltimateFx _wolfFx;

    // 初始化魏延绝招的朝向、连击状态并启动视觉特效。
    private void BeginWolfUltimate()
    {
        ReleaseWolfTarget();
        _wolfConnected = _wolfFirstSwing = _wolfSecondDone = _wolfFinalDone = false;
        WolfForward = GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading);
        WolfForward = new Vector3(WolfForward.X, 0, WolfForward.Z).Normalized();
        _wolfFx?.Begin(this);
    }

    // 计算魏延绝招突进与追击阶段本帧的水平移动速度。
    private Vector3 WolfMovement(float step, float movementDelta)
    {
        if (_advanceBlocked) return Vector3.Zero;
        float next = _actionTime + step;
        float Progress(float t, float start, float end) => Mathf.SmoothStep(0, D.Unit, Mathf.Clamp((t - start) / (end - start), 0, D.Unit));
        float distance = !_wolfConnected ? U.DashDistance * (Progress(next, U.Windup, U.DashEnd) - Progress(_actionTime, U.Windup, U.DashEnd)) : 0;
        if (ValidWolfTarget()) distance += U.FollowDistance * (Progress(next, U.FollowStart, U.SecondHit) - Progress(_actionTime, U.FollowStart, U.SecondHit));
        return WolfForward * distance / movementDelta;
    }

    // 目标退场或战局结束时立即释放连击捕获。
    private bool ValidWolfTarget()
    {
        if (!GodotObject.IsInstanceValid(_wolfTarget) || !_wolfTarget.IsInsideTree()) return false;
        if (!ArmyBattle.CanHit(this,_wolfTarget)) return false;
        if (_wolfTarget is CharacterActor actor && (actor.IsDefeated || actor._comboCaptor != this)) return false;
        return AttackResolver.TargetOrigin(_wolfTarget).DistanceTo(CombatOrigin) <= U.MaxCaptureDistance &&
            AttackResolver.HasClearPath(this, GlobalPosition, _wolfTarget, HitFeedbackSettings.DefaultContactHeight);
    }

    // 按绝招时间轴分阶段判定捕获、追击、终结打击与交叉斩波。
    private void AdvanceWolfUltimate(float previousTime, Vector3 from)
    {
        if (!IsWolfUltimate) return;
        var skill = ActiveSkill;
        float baseDamage = SkillDamage(skill);
        if (!_wolfFirstSwing && _actionTime >= U.Windup) { _wolfFirstSwing = true; _wolfFx?.Cut(this, false); }
        if (!_wolfConnected && _actionTime >= U.Windup && previousTime <= U.DashEnd)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(from.DistanceTo(GlobalPosition) / U.TravelSample));
            for (int i = 0; i <= steps && !_wolfConnected; i++)
            {
                var origin = from.Lerp(GlobalPosition, (float)i / steps);
                foreach (var target in AttackResolver.TargetsInSector(this, origin, U.FirstRange, U.FirstArc, skill.HitHeight))
                {
                    _wolfTarget = target;
                    if (AttackResolver.ApplyHit(this, target, (IAttackTarget)target, AttackKind.Skill,
                        baseDamage * U.FirstDamageRatio, WolfForward, ImpactWeight.Light, true, HitReaction.ComboHold,
                        postureDamage: skill.PostureDamage * U.FirstDamageRatio))
                    { _wolfConnected = true; break; }
                    _wolfTarget = null;
                }
            }
        }
        if (_wolfConnected && !_wolfFinalDone && !ValidWolfTarget()) ReleaseWolfTarget();
        if (!_wolfSecondDone && _actionTime >= U.SecondHit)
        {
            _wolfSecondDone = true; _wolfFx?.Cut(this, false);
            if (ValidWolfTarget())
                AttackResolver.ApplyHit(this, _wolfTarget, (IAttackTarget)_wolfTarget, AttackKind.Skill,
                    baseDamage * U.SecondDamageRatio, WolfForward, ImpactWeight.Light, true, HitReaction.ComboHold,
                    postureDamage: skill.PostureDamage * U.SecondDamageRatio);
            else if (!_wolfConnected)
                foreach (var target in AttackResolver.TargetsInSector(this, GlobalPosition, U.FollowRange, U.FollowArc, skill.HitHeight))
                    AttackResolver.ApplyHit(this, target, (IAttackTarget)target, AttackKind.Skill, baseDamage * U.SecondDamageRatio, WolfForward, ImpactWeight.Light,
                        postureDamage: skill.PostureDamage * U.SecondDamageRatio);
        }
        if (!_wolfFinalDone && _actionTime >= U.FinalHit)
        {
            _wolfFinalDone = true;
            var hitTargets = new HashSet<ulong>();
            if (ValidWolfTarget())
            {
                hitTargets.Add(_wolfTarget.GetInstanceId());
                AttackResolver.ApplyHit(this, _wolfTarget, (IAttackTarget)_wolfTarget, AttackKind.Skill,
                    baseDamage * U.FinalDamageRatio, WolfForward, ImpactWeight.Heavy, true, HitReaction.ComboFinish,
                    postureDamage: skill.PostureDamage * U.FinalDamageRatio);
            }
            foreach (var target in AttackResolver.TargetsInSector(this, GlobalPosition, U.FollowRange, U.FollowArc, skill.HitHeight))
                if (hitTargets.Add(target.GetInstanceId()))
                    AttackResolver.ApplyHit(this, target, (IAttackTarget)target, AttackKind.Skill, baseDamage * U.FinalDamageRatio, WolfForward, ImpactWeight.Heavy,
                        postureDamage: skill.PostureDamage * U.FinalDamageRatio);
            ReleaseWolfTarget();
            _wolfFx?.LaunchCross(this, baseDamage * U.FinalDamageRatio, hitTargets);
        }
    }

    // 解除当前被魏延绝招捕获的目标绑定。
    private void ReleaseWolfTarget()
    {
        if (GodotObject.IsInstanceValid(_wolfTarget) && _wolfTarget is CharacterActor actor && actor._comboCaptor == this)
            actor._comboCaptor = null;
        _wolfTarget = null;
    }

    // 中断魏延绝招并清理捕获关系与动作特效。
    private void CancelWolfUltimate()
    {
        ReleaseWolfTarget(); _comboCaptor = null;
        _wolfFx?.CancelAction();
    }

    // 推进角色被魏延绝招捕获期间的定身与受击表现。
    private bool SimulateComboCapture(float delta, float rate)
    {
        if (!IsCapturedByCombo) { _comboCaptor = null; return false; }
        Velocity = new(0, IsOnFloor() ? D.FloorVelocity : Velocity.Y - Definition.Gravity * delta, 0);
        MoveAndSlide(); ActualSpeed = 0;
        Animator.Advance(delta * rate);
        _sprintWind?.Advance(delta * rate, false, GlobalPosition, Vector3.Zero);
        return true;
    }
}
