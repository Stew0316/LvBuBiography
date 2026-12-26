using Godot;
using System;
using System.Linq;
using H=LvBuBiography.CharacterHandedPose;

namespace LvBuBiography;

public partial class CharacterActor
{
    // 将左持动作镜像重采样为右手持武并重绑武器父骨骼。
    private void ConfigureRightHand()
    {
        if(!Definition.UseRightHand)return;
        int count=Skeleton.GetBoneCount();
        var rest=Enumerable.Range(0,count).Select(Skeleton.GetBoneGlobalRest).ToArray();
        var parents=Enumerable.Range(0,count).Select(Skeleton.GetBoneParent).ToArray();
        var sourceParents=(int[])parents.Clone();
        var sourceLocal=Enumerable.Range(0,count).Select(Skeleton.GetBoneRest).ToArray();
        var left=H.AuthoredArm.Select(name=>Skeleton.FindBone(name)).ToArray();
        var right=H.RightArm.Select(name=>Skeleton.FindBone(name)).ToArray();
        if(left.Concat(right).Any(i=>i<0))throw new InvalidOperationException(CharacterDefaults.RigMissing);
        // Keep bind transforms unchanged while making the right palm the actual
        // weapon parent. This also preserves the grip between sampled keys.
        parents[_weaponBone]=right[2];Skeleton.SetBoneParent(_weaponBone,right[2]);
        Skeleton.SetBoneRest(_weaponBone,rest[right[2]].AffineInverse()*rest[_weaponBone]);
        Vector3 forward=Definition.SourceForward.Normalized(),side=Vector3.Up.Cross(forward).Normalized();
        Vector3 Reflect(Vector3 v)=>v-side*(2*v.Dot(side));
        var mirrorBasis=new Basis(Reflect(Vector3.Right),Reflect(Vector3.Up),Reflect(Vector3.Back));
        Vector3 center=Definition.SourceFoot;center.Y=0;
        var mirror=new Transform3D(mirrorBasis,center-mirrorBasis*center);
        var shaftMirror=new Basis(new Quaternion(H.SourceShaft,Reflect(H.SourceShaft)));
        var rightHold=new Basis(new Quaternion(H.RightPalmShaft,H.SourceShaft))*rest[right[2]].Basis;
        var leftFree=new Basis(new Quaternion((H.SourceGrip-rest[left[2]].Origin).Normalized(),Reflect(H.RightPalm-rest[right[2]].Origin).Normalized()))*rest[left[2]].Basis;
        Vector3 sourceGripLocal=rest[_weaponBone].AffineInverse()*H.SourceGrip;
        Vector3 rightPalmLocal=rest[right[2]].AffineInverse()*H.RightPalm;
        Vector3 leftPalmLocal=rest[left[2]].AffineInverse()*H.SourceGrip;
        float Length(int[] chain)=>rest[chain[0]].Origin.DistanceTo(rest[chain[1]].Origin)+rest[chain[1]].Origin.DistanceTo(rest[chain[2]].Origin);
        float ratio=Length(right)/Length(left);
        Vector3 Pole(Vector3 v)=>side*v.X+Vector3.Up*v.Y+forward*v.Z;
        var legs=new[]{H.NearSuffix,H.FarSuffix}.Select(suffix=>H.LimbPairs.Select(prefix=>Skeleton.FindBone(prefix+suffix)).ToArray()).ToArray();
        int pelvis=Skeleton.FindBone(CharacterDefaults.Pelvis);
        float spinThreshold=Mathf.DegToRad(H.SpinPelvisThresholdDegrees);
        foreach(string clip in _clips.Values.Distinct())
        {
            var animation=Animator.GetAnimation(clip);
            int[] positions=Enumerable.Repeat(-1,count).ToArray(),rotations=Enumerable.Repeat(-1,count).ToArray();
            for(int track=0;track<animation.GetTrackCount();track++)
            {
                int bone=Skeleton.FindBone(animation.TrackGetPath(track).GetConcatenatedSubNames());
                if(bone<0)continue;
                if(animation.TrackGetType(track)==Animation.TrackType.Position3D)positions[bone]=track;
                if(animation.TrackGetType(track)==Animation.TrackType.Rotation3D)rotations[bone]=track;
            }
            int samples=Math.Max(1,(int)Math.Ceiling(animation.Length*H.SamplesPerSecond));
            var frames=new Transform3D[samples+1][];
            for(int sample=0;sample<=samples;sample++)
            {
                double time=animation.Length*sample/samples;float phase=(float)sample/samples;
                var original=new Transform3D[count];var pose=new Transform3D[count];
                for(int bone=0;bone<count;bone++)
                {
                    var local=sourceLocal[bone];
                    if(positions[bone]>=0)local.Origin=animation.PositionTrackInterpolate(positions[bone],time);
                    if(rotations[bone]>=0)local.Basis=new Basis(animation.RotationTrackInterpolate(rotations[bone],time));
                    original[bone]=sourceParents[bone]<0?local:original[sourceParents[bone]]*local;
                    pose[bone]=rest[bone];
                }
                for(int bone=0;bone<count;bone++)
                {
                    pose[bone]=mirror*original[bone]*rest[bone].AffineInverse()*mirror*rest[bone];
                }
                // Keep authored footfalls and sole orientation on this asymmetric
                // rig; during a full-body spin keep the mirrored pelvis/leg rotation.
                bool spinning=pelvis>=0 && (original[pelvis].Basis*rest[pelvis].Basis.Inverse()).GetRotationQuaternion().GetAngle()>spinThreshold;
                if(!spinning)
                    foreach(int[] leg in legs)
                    {
                        pose[leg[0]]=pose[parents[leg[0]]]*sourceLocal[leg[0]];
                        SolveHandChain(leg,original[leg[2]].Origin,forward,original[leg[2]].Basis,rest,pose);
                    }
                foreach(int[] chain in new[]{left,right})
                    pose[chain[0]]=pose[parents[chain[0]]]*Skeleton.GetBoneRest(chain[0]);
                Vector3 spunForward=spinning?pose[pelvis].Basis*rest[pelvis].Basis.Inverse()*forward:forward;
                spunForward.Y=0;spunForward=spunForward.LengthSquared()>H.Epsilon?spunForward.Normalized():forward;
                Vector3 spunSide=Vector3.Up.Cross(spunForward).Normalized();
                Vector3 ActivePole(Vector3 v)=>spinning?spunSide*v.X+Vector3.Up*v.Y+spunForward*v.Z:Pole(v);
                Basis weaponRotation=(mirrorBasis*(original[_weaponBone].Basis*rest[_weaponBone].Basis.Inverse())*mirrorBasis*shaftMirror).Orthonormalized();
                Vector3 shaft=weaponRotation*H.SourceShaft;
                Vector3 originalGrip=original[_weaponBone]*sourceGripLocal;
                Vector3 grip=pose[right[0]].Origin+Reflect(originalGrip-original[left[0]].Origin)*ratio;
                Basis handBasis=weaponRotation*rightHold;
                SolveHandChain(right,grip-handBasis*rightPalmLocal,ActivePole(H.RightElbow),handBasis,rest,pose);
                grip=pose[right[2]]*rightPalmLocal;
                Vector3 freePalm=pose[left[0]].Origin+Reflect(original[right[2]]*(rest[right[2]].AffineInverse()*H.RightPalm)-original[right[0]].Origin)/ratio;
                Basis freeBasis=(mirrorBasis*(original[right[2]].Basis*rest[right[2]].Basis.Inverse())*mirrorBasis*leftFree).Orthonormalized();
                // Turn the empty palm toward the body while preserving its grip
                // center. The supporting pose below still follows the shaft.
                freeBasis*=new Basis(new Quaternion(leftPalmLocal.Normalized(),Mathf.DegToRad(H.FreeHandRollDegrees)));
                bool isHoldTwoHanded=H.HoldTwoHandedClips.Any(name=>animation.ResourceName==name || clip.EndsWith(name,StringComparison.Ordinal));
                bool isTwoHanded=H.TwoHandedClips.Any(name=>animation.ResourceName==name || clip.EndsWith(name,StringComparison.Ordinal));
                float support=isHoldTwoHanded?1f:isTwoHanded
                    ?Mathf.SmoothStep(0,H.SupportReady,phase)*(1-Mathf.SmoothStep(H.SupportRelease,H.SupportFree,phase)):0;
                var supportBasis=weaponRotation*rest[left[2]].Basis;
                var leftBasis=new Basis(freeBasis.GetRotationQuaternion().Slerp(supportBasis.GetRotationQuaternion(),support));
                Vector3 palm=freePalm.Lerp(grip-shaft*H.GripSpacing,support);
                SolveHandChain(left,palm-leftBasis*leftPalmLocal,ActivePole(H.LeftElbow),leftBasis,rest,pose);
                // Share the palm's twist with the forearm so the sleeve does not
                // absorb the entire rotation in the narrow wrist transition.
                Vector3 wristAxis=(pose[left[2]].Origin-pose[left[1]].Origin).Normalized();
                Vector3 wristReference=rest[left[2]].Basis.X;
                Vector3 lowerReference=pose[left[1]].Basis*rest[left[1]].Basis.Inverse()*wristReference;
                Vector3 palmReference=leftBasis*rest[left[2]].Basis.Inverse()*wristReference;
                lowerReference=(lowerReference-wristAxis*lowerReference.Dot(wristAxis)).Normalized();
                palmReference=(palmReference-wristAxis*palmReference.Dot(wristAxis)).Normalized();
                float wristTwist=lowerReference.SignedAngleTo(palmReference,wristAxis)*H.FreeForearmTwistShare*(1-support);
                pose[left[1]].Basis=new Basis(new Quaternion(wristAxis,wristTwist))*pose[left[1]].Basis;
                pose[_weaponBone]=new Transform3D(weaponRotation*rest[_weaponBone].Basis,grip+weaponRotation*(rest[_weaponBone].Origin-H.SourceGrip));
                frames[sample]=pose;
            }
            // Replace all sampled bone tracks together, retaining the existing rig,
            // mesh appearance, durations and clip names. The weapon has a fixed
            // transform relative to its new right-hand parent.
            for(int bone=0;bone<count;bone++)
            {
                if(positions[bone]<0 || rotations[bone]<0)throw new InvalidOperationException(CharacterDefaults.RigMissing);
                for(int key=animation.TrackGetKeyCount(positions[bone])-1;key>=0;key--)animation.TrackRemoveKey(positions[bone],key);
                for(int key=animation.TrackGetKeyCount(rotations[bone])-1;key>=0;key--)animation.TrackRemoveKey(rotations[bone],key);
                Quaternion previous=Quaternion.Identity;
                for(int sample=0;sample<=samples;sample++)
                {
                    var local=parents[bone]<0?frames[sample][bone]:frames[sample][parents[bone]].AffineInverse()*frames[sample][bone];
                    Quaternion rotation=local.Basis.GetRotationQuaternion().Normalized();
                    if(sample>0 && previous.Dot(rotation)<0)rotation=-rotation;
                    previous=rotation;double time=animation.Length*sample/samples;
                    animation.PositionTrackInsertKey(positions[bone],time,local.Origin);
                    animation.RotationTrackInsertKey(rotations[bone],time,rotation);
                }
            }
        }
    }
    // 通过解析两骨 IK 求解上肢或下肢骨骼链的全局姿态。
    internal static void SolveHandChain(int[] chain,Vector3 target,Vector3 pole,Basis handBasis,Transform3D[] rest,Transform3D[] pose)
    {
        int upper=chain[0],lower=chain[1],hand=chain[2];Vector3 start=pose[upper].Origin;
        float a=rest[upper].Origin.DistanceTo(rest[lower].Origin),b=rest[lower].Origin.DistanceTo(rest[hand].Origin);
        Vector3 ray=target-start;float distance=Mathf.Clamp(ray.Length(),Mathf.Abs(a-b)+H.Epsilon,(a+b)*H.Reach);ray=ray.Normalized();
        float along=(a*a-b*b+distance*distance)/(2*distance);
        Vector3 bend=(pole-ray*pole.Dot(ray)).Normalized();
        Vector3 elbow=start+ray*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along)),wrist=start+ray*distance;
        pose[upper]=new Transform3D(new Basis(new Quaternion((rest[lower].Origin-rest[upper].Origin).Normalized(),(elbow-start).Normalized()))*rest[upper].Basis,start);
        pose[lower]=new Transform3D(new Basis(new Quaternion((rest[hand].Origin-rest[lower].Origin).Normalized(),(wrist-elbow).Normalized()))*rest[lower].Basis,elbow);
        pose[hand]=new Transform3D(handBasis,wrist);
    }
}
