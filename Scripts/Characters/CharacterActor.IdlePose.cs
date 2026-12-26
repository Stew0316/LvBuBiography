using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using P = LvBuBiography.CharacterIdlePose;

namespace LvBuBiography;

public partial class CharacterActor
{
    // 在待机及招式起收阶段向外微调持武肩臂角度以避免穿模。
    private void ConfigureIdleWeaponArm()
    {
        if(Mathf.IsZeroApprox(Definition.IdleWeaponArmOutwardDegrees))return;
        int arm=Skeleton.FindBone(Definition.IdleWeaponArmBone);
        if(arm<0)throw new InvalidOperationException(CharacterDefaults.BoneMissing+Definition.IdleWeaponArmBone);
        int parent=Skeleton.GetBoneParent(arm);
        Vector3 axis=parent<0?Vector3.Up:Skeleton.GetBoneGlobalRest(parent).Basis.Inverse()*Vector3.Up;
        axis=axis.Normalized();
        float angle=Mathf.DegToRad(Definition.IdleWeaponArmOutwardDegrees);
        var clips=new HashSet<string>(Definition.Skills.Select(skill=>skill.Animation.ToString())) {Definition.IdleAnimation.ToString()};
        foreach(string clip in clips)
        {
            var animation=Animator.GetAnimation(_clips[clip]);
            int track=-1;
            for(int index=0;index<animation.GetTrackCount();index++)
                if(animation.TrackGetType(index)==Animation.TrackType.Rotation3D &&
                   animation.TrackGetPath(index).GetConcatenatedSubNames()==Definition.IdleWeaponArmBone.ToString())
                {track=index;break;}
            if(track<0)throw new InvalidOperationException(P.MissingArmTrack+clip);
            if(clip==Definition.IdleAnimation)
            {
                // Rotate at the shoulder around the body's up axis. All children,
                // including the hand and weapon, retain their existing relative grip.
                var offset=new Quaternion(axis,angle);
                for(int key=0;key<animation.TrackGetKeyCount(track);key++)
                    animation.TrackSetKeyValue(track,key,(offset*animation.TrackGetKeyValue(track,key).AsQuaternion()).Normalized());
                continue;
            }
            // Sample the original track before editing it. Only the entry and final
            // recovery open outward; strikes and the two-hand contact remain authored.
            var times=new SortedSet<double> {0,animation.Length,
                animation.Length*P.EntryEndPhase,animation.Length*P.RecoveryStartPhase};
            for(int key=0;key<animation.TrackGetKeyCount(track);key++)times.Add(animation.TrackGetKeyTime(track,key));
            int samples=(int)Math.Ceiling(animation.Length*P.SamplesPerSecond);
            for(int sample=0;sample<=samples;sample++)times.Add(animation.Length*sample/samples);
            var poses=times.Select(time=>(Time:time,Rotation:animation.RotationTrackInterpolate(track,time))).ToArray();
            foreach(var pose in poses)
            {
                float phase=(float)(pose.Time/animation.Length);
                float weight=phase<P.EntryEndPhase?1-Mathf.SmoothStep(0,P.EntryEndPhase,phase):
                    Mathf.SmoothStep(P.RecoveryStartPhase,1,phase);
                animation.RotationTrackInsertKey(track,pose.Time,(new Quaternion(axis,angle*weight)*pose.Rotation).Normalized());
            }
        }
    }
}
