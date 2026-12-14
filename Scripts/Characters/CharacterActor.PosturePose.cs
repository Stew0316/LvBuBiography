using Godot;
using System.Linq;
using K = LvBuBiography.PosturePoseSettings;
using R = LvBuBiography.RidingSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    private int _kneelHip, _kneelSpine, _kneelNeck, _kneelCape, _kneelArm, _kneelHand;
    private int[][] _kneelLegs;
    private Transform3D[] _kneelRest, _kneelPose, _kneelBase;
    private bool _kneeling;
    internal float KneelAmount => Mathf.SmoothStep(0, K.DropSeconds, PostureSettings.BreakSeconds - BreakRemaining)
        * Mathf.SmoothStep(0, K.RiseSeconds, BreakRemaining);

    // 两套角色骨架共用跪地求解，只在第一次失衡时解析骨骼。
    private void PrepareKneel()
    {
        _kneelHip = Skeleton.FindBone(R.Pelvis);
        _kneelSpine = Skeleton.FindBone(R.Spine);
        _kneelNeck = Skeleton.FindBone(MountedFallSettings.NeckBone);
        bool mirrored = Skeleton.FindBone(CavalrySettings.Legs[0][0]) >= 0;
        var arm = mirrored ? CavalrySettings.AttackArm : CharacterHandedPose.RightArm;
        _kneelArm = Skeleton.FindBone(arm[0]);
        _kneelHand = Skeleton.FindBone(arm[2]);
        _kneelCape = Skeleton.FindBone(mirrored ? CavalrySettings.Cape : R.Cape);
        _kneelLegs = (mirrored ? CavalrySettings.Legs : R.Legs)
            .Select(names => names.Select(name => Skeleton.FindBone(name)).ToArray()).ToArray();
        _kneelRest = Enumerable.Range(0, Skeleton.GetBoneCount()).Select(Skeleton.GetBoneGlobalRest).ToArray();
        _kneelPose = new Transform3D[_kneelRest.Length];
        _kneelBase = new Transform3D[_kneelRest.Length];
    }

    // 还原上一帧的局部变换，未被待机动画驱动的关节也不会逐帧累积旋转。
    private void RestoreKneelBase()
    {
        if (!_kneeling) return;
        for (int i = 0; i < _kneelBase.Length; i++) Skeleton.SetBonePose(i, _kneelBase[i]);
    }

    // 结束跪地后归还骨架和披风网格，再由待机、骑乘或战败流程接管。
    private void EndKneel()
    {
        if (!_kneeling) return;
        RestoreKneelBase();
        RestoreRidingMeshSeams();
        _kneeling = false;
    }

    // 保留待机呼吸，以前倾、沉髋和单膝触地表现失衡，不移动碰撞体。
    private void SimulatePostureBreak(float elapsed)
    {
        RestoreKneelBase();
        Animator.Advance(elapsed * Definition.IdlePlaybackSpeed);
        _warGodAura?.Advance(elapsed, this);
        _groundCleaveFx?.Advance(elapsed, this);
        if (_kneelPose == null) PrepareKneel();
        if (!_kneeling)
        {
            PrepareRidingMeshSeams();
            _kneeling = true;
        }
        for (int i = 0; i < _kneelBase.Length; i++) _kneelBase[i] = Skeleton.GetBonePose(i);
        float weight = KneelAmount;
        Vector3 forward = Definition.SourceForward.Normalized(), side = Vector3.Up.Cross(forward).Normalized();
        RotateRideBone(_kneelSpine, side, Mathf.DegToRad(K.SpineLean) * weight);
        RotateRideBone(_kneelNeck, side, Mathf.DegToRad(K.NeckLean) * weight);
        RotateRideBone(_kneelCape, side, Mathf.DegToRad(K.CapeLift) * weight);
        RotateRideBone(_kneelArm, side, Mathf.DegToRad(K.ArmReach) * weight);
        RotateRideBone(_kneelHand, side, Mathf.DegToRad(K.GripPitch) * weight);
        if (_kneelHip < 0) return;
        var hips = Skeleton.GetBoneGlobalPose(_kneelHip);
        float height = Skeleton.ToGlobal(hips.Origin).Y - GlobalPosition.Y;
        var shift = (Vector3.Down * (height - K.HipHeight) - forward * K.SitBack) * weight / Definition.ModelScale;
        hips.Origin += shift;
        _kneelPose[_kneelHip] = hips;
        int parent = Skeleton.GetBoneParent(_kneelHip);
        Skeleton.SetBonePose(_kneelHip, parent < 0 ? hips : Skeleton.GetBoneGlobalPose(parent).AffineInverse() * hips);
        for (int i = 0; i < _kneelLegs.Length; i++)
            SolveKneelLeg(_kneelLegs[i], i == 0, forward, side, shift, weight);
    }

    // 后腿折回并绷脚，前腿向前支撑，起身过程中双脚回到各自的待机位置。
    private void SolveKneelLeg(int[] leg, bool down, Vector3 forward, Vector3 side, Vector3 shift, float weight)
    {
        int thigh = leg[0], shin = leg[1], foot = leg[2];
        if (thigh < 0 || shin < 0 || foot < 0) return;
        _kneelPose[thigh] = Skeleton.GetBoneGlobalPose(thigh);
        var ankle = Skeleton.GetBoneGlobalPose(foot);
        var standing = ankle.Origin - shift;
        float upper = _kneelRest[thigh].Origin.DistanceTo(_kneelRest[shin].Origin);
        float lower = _kneelRest[shin].Origin.DistanceTo(_kneelRest[foot].Origin);
        Vector3 start = _kneelPose[thigh].Origin;
        Vector3 goal = down
            ? start - forward * (lower * K.FootBack) + Vector3.Down * (upper * K.FootDown)
            : start + forward * (upper * K.StepForward) + Vector3.Up * (standing.Y - start.Y);
        Basis basis = down ? new Basis(side, Mathf.DegToRad(K.AnklePitch) * weight) * ankle.Basis : ankle.Basis;
        SolveHandChain(leg, standing.Lerp(goal, weight), forward, basis, _kneelRest, _kneelPose);
        ApplyRideChain(leg, _kneelPose);
    }
}
