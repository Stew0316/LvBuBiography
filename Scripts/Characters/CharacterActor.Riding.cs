using Godot;
using System.Linq;
using C = LvBuBiography.RidingSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    public HorseMount Mount { get; private set; }
    public bool IsMounted => Mount!=null;
    private Transform3D[] _rideBase, _rideRest;
    private int[][] _rideLegs;
    private int[] _rideLeftArm;
    private int _ridePelvis, _rideSpine, _rideCape;
    private float _rideClock;
    private uint _rideLayer, _rideMask;

    internal void BeginRiding(HorseMount mount)
    {
        InterruptAction();
        _gourdPresentation?.RestorePose();_hitFeedback?.RestorePose();
        Play(Definition.IdleAnimation,true);
        _rideBase=Enumerable.Range(0,Skeleton.GetBoneCount()).Select(Skeleton.GetBonePose).ToArray();
        _rideRest=Enumerable.Range(0,Skeleton.GetBoneCount()).Select(Skeleton.GetBoneGlobalRest).ToArray();
        _rideLegs=C.Legs.Select(chain=>chain.Select(Skeleton.FindBone).ToArray()).ToArray();
        _rideLeftArm=C.LeftArm.Select(Skeleton.FindBone).ToArray();
        _ridePelvis=Skeleton.FindBone(C.Pelvis);_rideSpine=Skeleton.FindBone(C.Spine);_rideCape=Skeleton.FindBone(C.Cape);
        _rideLayer=CollisionLayer;_rideMask=CollisionMask;CollisionLayer=0;CollisionMask=0;
        Mount=mount;_rideClock=0;Velocity=Vector3.Zero;ActualSpeed=0;IsSprinting=false;_sprintWind?.Clear();
    }
    internal void EndRiding(Vector3 position)
    {
        if(Mount==null)return;
        float heading=Mount.Heading;Mount=null;
        CollisionLayer=_rideLayer;CollisionMask=_rideMask;GlobalPosition=position;Velocity=Vector3.Zero;ActualSpeed=0;
        for(int i=0;i<_rideBase.Length;i++)Skeleton.SetBonePose(i,_rideBase[i]);
        _rideBase=null;SetHeading(heading);Play(Definition.IdleAnimation,true);
    }
    internal void UpdateRidingPose(float elapsed)
    {
        if(Mount==null)return;
        _rideClock+=elapsed;TickCooldowns(elapsed);
        for(int i=0;i<_rideBase.Length;i++)Skeleton.SetBonePose(i,_rideBase[i]);
        Vector3 forward=Definition.SourceForward.Normalized(),side=Vector3.Up.Cross(forward).Normalized();
        var frame=new Basis(side,Vector3.Up,forward);
        float speed=Mathf.Clamp(Mount.ActualSpeed/C.GallopSpeed,0,1);
        float cycle=Mathf.Sin(Mount.GaitPhase*Mathf.Tau);
        float lean=Mathf.Lerp(C.WalkLeanDegrees,C.GallopLeanDegrees,speed)+cycle*C.RiderSwayDegrees*speed+Mathf.Sin(_rideClock*C.RiderBreathFrequency)*C.RiderBreathDegrees;
        RotateRideBone(_rideSpine,side,Mathf.DegToRad(lean));
        RotateRideBone(_rideCape,side,Mathf.DegToRad(C.CapeLiftDegrees+C.CapeRunLiftDegrees*speed));
        var pose=Enumerable.Range(0,Skeleton.GetBoneCount()).Select(Skeleton.GetBoneGlobalPose).ToArray();
        Vector3 pelvis=pose[_ridePelvis].Origin;
        foreach(var leg in _rideLegs)
        {
            float sign=Mathf.Sign((_rideRest[leg[0]].Origin-_rideRest[_ridePelvis].Origin).Dot(side));
            Vector3 foot=C.FootTarget;foot.X*=sign;
            Vector3 pole=C.KneePole;pole.X*=sign;
            SolveHandChain(leg,pelvis+frame*foot,frame*pole,_rideRest[leg[2]].Basis,_rideRest,pose);
            ApplyRideChain(leg,pose);
        }
        // The right hand retains its existing weapon grip; the free hand rests ahead of the saddle.
        SolveHandChain(_rideLeftArm,pelvis+frame*C.LeftWristTarget,frame*C.LeftElbowPole,pose[_rideLeftArm[2]].Basis,_rideRest,pose);
        ApplyRideChain(_rideLeftArm,pose);
        SetHeading(Mount.Heading);
        var saddle=Mount.SaddleTransform;
        float sourceYaw=Mathf.Atan2(Definition.SourceForward.X,Definition.SourceForward.Z);
        float horseYaw=Mathf.Atan2(C.SourceForward.X,C.SourceForward.Z);
        Visual.GlobalBasis=saddle.Basis.Orthonormalized()*new Basis(Vector3.Up,horseYaw-sourceYaw);
        GlobalPosition+=saddle.Origin+Vector3.Up*C.SeatPelvisClearance-Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_ridePelvis).Origin;
        Velocity=Vector3.Zero;ActualSpeed=Mount.ActualSpeed;
    }
    private void RotateRideBone(int bone,Vector3 axis,float radians)
    {
        if(bone<0)return;
        var global=Skeleton.GetBoneGlobalPose(bone);global.Basis=new Basis(axis,radians)*global.Basis;
        int parent=Skeleton.GetBoneParent(bone);
        Skeleton.SetBonePose(bone,parent<0?global:Skeleton.GetBoneGlobalPose(parent).AffineInverse()*global);
    }
    private void ApplyRideChain(int[] chain,Transform3D[] pose)
    {
        foreach(int bone in chain)
        {
            int parent=Skeleton.GetBoneParent(bone);
            Skeleton.SetBonePose(bone,parent<0?pose[bone]:pose[parent].AffineInverse()*pose[bone]);
        }
    }
}
