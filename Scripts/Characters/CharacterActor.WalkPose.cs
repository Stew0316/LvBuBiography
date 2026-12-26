using Godot;
using System;
using System.Linq;
using W = LvBuBiography.CharacterWalkPose;
using H = LvBuBiography.CharacterHandedPose;

namespace LvBuBiography;

public partial class CharacterActor
{
    // 对行走动画的摆动脚施加抬脚 IK 并重采样腿部骨骼轨道。
    private void ConfigureWalkKneeLift()
    {
        if (Definition.WalkFootLiftHeight <= 0) return;
        var animation = Animator.GetAnimation(_clips[Definition.WalkAnimation]);
        int count = Skeleton.GetBoneCount();
        var parents = Enumerable.Range(0, count).Select(Skeleton.GetBoneParent).ToArray();
        var localRest = Enumerable.Range(0, count).Select(Skeleton.GetBoneRest).ToArray();
        var rest = Enumerable.Range(0, count).Select(Skeleton.GetBoneGlobalRest).ToArray();
        var positions = Enumerable.Repeat(-1, count).ToArray();
        var rotations = Enumerable.Repeat(-1, count).ToArray();
        for (int track = 0; track < animation.GetTrackCount(); track++)
        {
            int bone = Skeleton.FindBone(animation.TrackGetPath(track).GetConcatenatedSubNames());
            if (bone < 0) continue;
            if (animation.TrackGetType(track) == Animation.TrackType.Position3D) positions[bone] = track;
            if (animation.TrackGetType(track) == Animation.TrackType.Rotation3D) rotations[bone] = track;
        }
        var legs = new[] { H.NearSuffix, H.FarSuffix }
            .Select(suffix => H.LimbPairs.Select(prefix => Skeleton.FindBone(prefix + suffix)).ToArray()).ToArray();
        if (legs.SelectMany(chain => chain).Any(bone => bone < 0 || rotations[bone] < 0))
            throw new InvalidOperationException(W.MissingLeg);
        int samples = Math.Max(1, (int)Math.Ceiling(animation.Length * W.SamplesPerSecond));
        var frames = new Transform3D[samples + 1][];
        for (int sample = 0; sample <= samples; sample++)
        {
            double time = animation.Length * sample / samples;
            var pose = new Transform3D[count];
            for (int bone = 0; bone < count; bone++)
            {
                var local = localRest[bone];
                if (positions[bone] >= 0) local.Origin = animation.PositionTrackInterpolate(positions[bone], time);
                if (rotations[bone] >= 0) local.Basis = new Basis(animation.RotationTrackInterpolate(rotations[bone], time));
                pose[bone] = parents[bone] < 0 ? local : pose[parents[bone]] * local;
            }
            frames[sample] = pose;
        }
        foreach (var chain in legs)
        {
            int foot = chain[^1];
            float low = frames.Min(pose => pose[foot].Origin.Y);
            float high = frames.Max(pose => pose[foot].Origin.Y);
            if (high - low <= W.HeightEpsilon) continue;
            foreach (var pose in frames)
            {
                // Follow the authored footfall: lift the swinging foot, keeping its
                // horizontal placement and sole orientation. The supporting foot stays down.
                Vector3 ankle = pose[foot].Origin;
                float lift = Mathf.SmoothStep(low, high, ankle.Y) * Definition.WalkFootLiftHeight / Definition.ModelScale;
                if (lift <= W.HeightEpsilon) continue;
                SolveHandChain(chain, ankle + Vector3.Up * lift, Definition.SourceForward.Normalized(), pose[foot].Basis, rest, pose);
            }
        }
        foreach (int bone in legs.SelectMany(chain => chain))
        {
            if (positions[bone] < 0)
            {
                positions[bone] = animation.AddTrack(Animation.TrackType.Position3D);
                animation.TrackSetPath(positions[bone], animation.TrackGetPath(rotations[bone]));
            }
            foreach (int track in new[] { positions[bone], rotations[bone] })
                for (int key = animation.TrackGetKeyCount(track) - 1; key >= 0; key--) animation.TrackRemoveKey(track, key);
            Quaternion previous = Quaternion.Identity;
            for (int sample = 0; sample <= samples; sample++)
            {
                var local = parents[bone] < 0 ? frames[sample][bone] : frames[sample][parents[bone]].AffineInverse() * frames[sample][bone];
                Quaternion rotation = local.Basis.GetRotationQuaternion().Normalized();
                if (sample > 0 && previous.Dot(rotation) < 0) rotation = -rotation;
                previous = rotation;
                double time = animation.Length * sample / samples;
                animation.PositionTrackInsertKey(positions[bone], time, local.Origin);
                animation.RotationTrackInsertKey(rotations[bone], time, rotation);
            }
        }
    }
}
