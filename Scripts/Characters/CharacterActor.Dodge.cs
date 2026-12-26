using Godot;
using System.Linq;
using C = LvBuBiography.DodgeSettings;
using H = LvBuBiography.CharacterHandedPose;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterActor
{
    private enum DodgeFollowUp { None, Basic, Heavy, Guard }

    public bool IsDodging { get; private set; }
    public bool IsDodgeInvulnerable => IsDodging && _dodgeTime < C.InvulnerableDuration;
    public float DodgeCooldownRemaining { get; private set; }
    public float DodgeTime => _dodgeTime;
    public Vector3 DodgeDirection { get; private set; }
    // 步战普攻、重击或派生进入后摇收招阶段时允许提前以闪避取消后摇。
    public bool CanCancelRecoveryWithDodge => !IsMounted && !IsDefeated && !IsCombatLocked && DodgeCooldownRemaining <= 0 &&
        IsActing && ActiveSkill != null && !IsWolfUltimate && !IsUltimateSequence &&
        ActionPhase >= C.RecoveryCancelPhase &&
        (Definition.BasicCombo.Contains(ActiveSkill.Id) ||
         ActiveSkill.Id == Definition.HeavySkill || ActiveSkill.Id == Definition.ChargedHeavySkill ||
         ActiveSkill.Id == Definition.DeriveSweepSkill || ActiveSkill.Id == Definition.DeriveSlamSkill);
    public bool CanDodge => !IsDefeated && !IsCombatLocked && DodgeCooldownRemaining <= 0 && (!IsActing || CanCancelRecoveryWithDodge);
    public bool HasDodgeFollowUpQueued => _dodgeFollowUp != DodgeFollowUp.None;
    private float _dodgeTime;
    private bool _dodgeBlocked;
    private DodgeFollowUp _dodgeFollowUp;
    private DodgeFx _dodgeFx;
    private Transform3D[] _dodgeLocal, _dodgeRest, _dodgePoseScratch, _dodgeBaselineScratch;
    private bool _dodgeRigCached;
    private int[] _dodgeParents;
    private int[][] _dodgeLegs;
    private int _dodgePelvis, _dodgeChest, _dodgeLead;
    private Vector3 _dodgeLocalDirection;

    // 发起短闪避，支持从防御架势或普攻/重击后摇衔接转出。
    public bool TryDodge(Vector3 direction)
    {
        if (!CanDodge) return false;
        CancelHeavyCharge(stopAudio: true);
        if (IsGuarding) CancelGuard(clearHeld: false);
        if (IsActing) InterruptAction();
        direction.Y = 0;
        if (direction.LengthSquared() <= C.DirectionEpsilon)
            direction = -(GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading));
        direction.Y = 0;
        DodgeDirection = direction.Normalized();
        _dodgeTime = 0; _dodgeBlocked = false; _dodgeFollowUp = DodgeFollowUp.None; IsDodging = true;
        DodgeCooldownRemaining = C.Cooldown * EffectiveDodgeCooldownScale;
        _basicAttackQueued = false; _nextComboIndex = 0; IsSprinting = false;
        _hitFeedback?.RestorePose();
        Play(Definition.IdleAnimation, true);
        CaptureDodgePose();
        _dodgeFx?.Begin(this);
        return true;
    }

    // 取消当前闪避并清除收招衔接缓存。
    private void CancelDodge()
    {
        if (!IsDodging) return;
        IsDodging = false; _dodgeFollowUp = DodgeFollowUp.None; ActualSpeed = 0; Velocity = new(0, Velocity.Y, 0);
        _dodgeFx?.Cancel();
        if (Animator != null) Play(Definition.IdleAnimation, true);
    }

    // 复位闪避冷却与状态。
    private void ResetDodge()
    {
        CancelDodge(); _dodgeTime = 0; DodgeCooldownRemaining = 0; _dodgeBlocked = false; _dodgeFollowUp = DodgeFollowUp.None;
        _dodgeFx?.Clear();
    }

    // 推进闪避位移与姿态，在主滑步结束后立即衔接收招缓存的普攻、重击或防御。
    private bool SimulateDodge(float delta, float rate, float movementDelta)
    {
        if (!IsDodging) return false;
        float next = Mathf.Min(C.Duration, _dodgeTime + delta * rate);
        float Progress(float time) => Mathf.Sin(Mathf.Clamp(time / C.TravelDuration, 0, D.Unit) * Mathf.Pi * D.Half);
        float distance = _dodgeBlocked ? 0 : C.Distance * (EnvironmentDirector.Active?.DodgeDistanceScale() ?? D.Unit) * (Progress(next) - Progress(_dodgeTime));
        Vector3 movement = DodgeDirection * distance / movementDelta;
        Velocity = new(movement.X, IsOnFloor() ? D.FloorVelocity : Velocity.Y - Definition.Gravity * delta, movement.Z);
        Vector3 from = GlobalPosition;
        MoveAndSlide();
        for (int i = 0; i < GetSlideCollisionCount(); i++)
            if (Mathf.Abs(GetSlideCollision(i).GetNormal().Y) < LvBuSkillSettings.WallNormalThreshold) _dodgeBlocked = true;
        ActualSpeed = new Vector2(GlobalPosition.X - from.X, GlobalPosition.Z - from.Z).Length() / movementDelta;
        _dodgeTime = next;
        ApplyDodgePose();
        _dodgeFx?.Sample(this, from);
        _sprintWind?.Advance(delta * rate, false, GlobalPosition, Vector3.Zero);
        _warGodAura?.Advance(delta * rate, this);
        bool readyForFollowUp = _dodgeFollowUp != DodgeFollowUp.None && _dodgeTime >= C.TravelDuration;
        if (readyForFollowUp || _dodgeTime >= C.Duration)
        {
            var followUp = _dodgeFollowUp;
            CancelDodge();
            ExecuteDodgeFollowUp(followUp);
        }
        return true;
    }

    // 闪避位移完成后立即衔接缓存的普攻、重击或防御输入。
    private void ExecuteDodgeFollowUp(DodgeFollowUp followUp)
    {
        switch (followUp)
        {
            case DodgeFollowUp.Basic:
                TryUseBasicAttack();
                break;
            case DodgeFollowUp.Heavy:
                if (!TryBeginGrievous() && SupportsHeavyAttack) TryUseSkill(Definition.HeavySkill);
                break;
            case DodgeFollowUp.Guard:
                if (_guardHeld) EnterGuardState(armParry: true);
                break;
        }
    }

    // 捕获闪避起手姿势，首次运行时缓存不可变的骨骼拓扑与工作数组。
    private void CaptureDodgePose()
    {
        int count = Skeleton.GetBoneCount();
        if (!_dodgeRigCached || _dodgeLocal == null || _dodgeLocal.Length != count)
        {
            _dodgeParents = Enumerable.Range(0, count).Select(Skeleton.GetBoneParent).ToArray();
            _dodgeRest = Enumerable.Range(0, count).Select(Skeleton.GetBoneGlobalRest).ToArray();
            _dodgeLocal = new Transform3D[count];
            _dodgePoseScratch = new Transform3D[count];
            _dodgeBaselineScratch = new Transform3D[count];
            _dodgePelvis = Skeleton.FindBone(D.Pelvis);
            _dodgeChest = HitFeedbackSettings.RecoilBones.Select(Skeleton.FindBone).FirstOrDefault(i => i >= 0, -1);
            _dodgeLegs = new[] { H.NearSuffix, H.FarSuffix }
                .Select(suffix => H.LimbPairs.Select(prefix => Skeleton.FindBone(prefix + suffix)).ToArray())
                .Where(chain => chain.All(i => i >= 0)).ToArray();
            _dodgeRigCached = true;
        }
        for (int i = 0; i < count; i++) _dodgeLocal[i] = Skeleton.GetBonePose(i);
        _dodgeLocalDirection = (Skeleton.GlobalBasis.Inverse() * DodgeDirection).Normalized();
        _dodgeLead = _dodgeLegs.Length > 1 &&
            (Skeleton.GetBoneGlobalPose(_dodgeLegs[1][^1]).Origin - Skeleton.GetBoneGlobalPose(_dodgeLegs[0][^1]).Origin).Dot(_dodgeLocalDirection) > 0 ? 1 : 0;
    }

    // 按闪避进度叠加压低骨盆、躯干前倾与双腿两骨 IK 步态（复用预分配缓冲区）。
    private void ApplyDodgePose()
    {
        float weight = Mathf.SmoothStep(0, C.PoseIn, _dodgeTime) * (D.Unit - Mathf.SmoothStep(C.PoseOut, C.Duration, _dodgeTime));
        var pose = _dodgePoseScratch;
        var baseline = _dodgeBaselineScratch;
        for (int bone = 0; bone < pose.Length; bone++)
        {
            int parent = _dodgeParents[bone];
            baseline[bone] = parent < 0 ? _dodgeLocal[bone] : baseline[parent] * _dodgeLocal[bone];
            var local = _dodgeLocal[bone];
            if (bone == _dodgePelvis)
                local.Origin -= (parent < 0 ? Vector3.Up : pose[parent].Basis.Inverse() * Vector3.Up) * C.Crouch * weight / Definition.ModelScale;
            if (bone == _dodgeChest)
            {
                Vector3 axis = Vector3.Up.Cross(_dodgeLocalDirection);
                if (parent >= 0) axis = pose[parent].Basis.Inverse() * axis;
                local.Basis = new Basis(new Quaternion(axis.Normalized(), Mathf.DegToRad(C.LeanDegrees) * weight)) * local.Basis;
            }
            pose[bone] = parent < 0 ? local : pose[parent] * local;
            Skeleton.SetBonePose(bone, local);
        }
        for (int leg = 0; leg < _dodgeLegs.Length; leg++)
        {
            int[] chain = _dodgeLegs[leg]; int foot = chain[^1];
            float stride = (leg == _dodgeLead ? D.Unit : -D.Half) * C.FootReach * weight / Definition.ModelScale;
            float lift = leg == _dodgeLead ? C.FootLift * Mathf.Sin(Mathf.Clamp(_dodgeTime / C.TravelDuration, 0, D.Unit) * Mathf.Pi) / Definition.ModelScale : 0;
            Vector3 target = baseline[foot].Origin + _dodgeLocalDirection * stride + Vector3.Up * lift;
            SolveHandChain(chain, target, Definition.SourceForward.Normalized(), baseline[foot].Basis, _dodgeRest, pose);
            foreach (int bone in chain)
                Skeleton.SetBonePose(bone, _dodgeParents[bone] < 0 ? pose[bone] : pose[_dodgeParents[bone]].AffineInverse() * pose[bone]);
        }
    }
}
