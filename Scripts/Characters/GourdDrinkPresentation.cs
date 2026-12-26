using Godot;
using System.Linq;
using P = LvBuBiography.GourdPoseSettings;
namespace LvBuBiography;

// Presentation adapter only: never changes health, charges or action timing.
public partial class GourdDrinkPresentation : Node3D
{
    public CharacterActor Actor { get; set; }
    private Skeleton3D Rig => Actor.Skeleton;
    private GourdPoseProfile Profile => Actor.Definition.GourdPose;
    private int[] _arm, _parents;
    private int _head;
    private Transform3D[] _rest, _saved, _poseScratch, _blendedScratch;
    private bool _hasSavedPose;
    private Node3D _prop;
    public bool PropVisible => _prop?.Visible == true;
    public float LipError { get; private set; }
    // 初始化葫芦饮药骨骼索引、静态缓存与模型节点。
    public override void _Ready()
    {
        _arm = new[] { Profile.UpperArm, Profile.Forearm, Profile.Hand }.Select(Rig.FindBone).ToArray();
        _head = Rig.FindBone(Profile.Head);
        if (_head < 0 || _arm.Any(i => i < 0)) { GD.PushError(CharacterDefaults.RigMissing); return; }
        int count = Rig.GetBoneCount();
        _parents = Enumerable.Range(0, count).Select(Rig.GetBoneParent).ToArray();
        _rest = Enumerable.Range(0, count).Select(Rig.GetBoneGlobalRest).ToArray();
        _saved = new Transform3D[count];
        _poseScratch = new Transform3D[count];
        _blendedScratch = new Transform3D[count];
        _prop = new Node3D { Name = P.PropName, Visible = false }; Rig.AddChild(_prop);
        var body = new StandardMaterial3D { AlbedoColor=P.BodyColor, Roughness=P.Roughness };
        void Sphere(float radius, float height, float y) => _prop.AddChild(new MeshInstance3D {
            Mesh=new SphereMesh {Radius=radius,Height=height,RadialSegments=P.Segments,Rings=P.Rings},
            Position=Vector3.Up*y,MaterialOverride=body });
        Sphere(P.LowerRadius,P.LowerHeight,0); Sphere(P.UpperRadius,P.UpperHeight,P.UpperCenter);
        _prop.AddChild(new MeshInstance3D { Mesh=new CylinderMesh {TopRadius=P.NeckRadius,BottomRadius=P.NeckRadius,Height=P.NeckHeight,RadialSegments=P.Segments},
            Position=Vector3.Up*P.NeckCenter,MaterialOverride=new StandardMaterial3D {AlbedoColor=P.NeckColor,Metallic=P.Metalness,Roughness=P.Roughness} });
        _prop.AddChild(new MeshInstance3D {Mesh=new TorusMesh {InnerRadius=P.CordRadius-P.CordWidth,OuterRadius=P.CordRadius,Rings=P.Segments,RingSegments=P.Rings},
            Position=Vector3.Up*P.GripHeight,MaterialOverride=new StandardMaterial3D {AlbedoColor=P.CordColor} });
        Actor.GourdUseChanged += OnUse;
    }
    // 响应饮药状态变化，显隐葫芦并还原骨骼。
    private void OnUse(bool active)
    {
        if (!active) RestorePose();
        _prop.Visible=active;
    }
    // 还原饮药前备份的骨骼姿态。
    public void RestorePose()
    {
        if (!_hasSavedPose || _saved==null) return;
        for(int i=0;i<_saved.Length;i++) Rig.SetBonePose(i,_saved[i]);
        _hasSavedPose=false;
    }
    // 按饮药进度求解抬手举瓶与仰头姿势（复用骨骼缓冲零堆分配）。
    public void Apply(float phase)
    {
        if (_prop==null || !Actor.IsDrinking) return;
        RestorePose();
        int count = _saved.Length;
        for(int i=0;i<count;i++) _saved[i] = Rig.GetBonePose(i);
        _hasSavedPose = true;
        var pose = _poseScratch;
        for(int i=0;i<count;i++) pose[i]=_parents[i]<0?_saved[i]:pose[_parents[i]]*_saved[i];
        Vector3 forward=Actor.Definition.SourceForward.Normalized(),side=Vector3.Up.Cross(forward).Normalized();
        var frame=new Basis(side,Vector3.Up,forward);
        float weight=Mathf.SmoothStep(0,P.RaiseEnd,phase)*(1-Mathf.SmoothStep(P.LowerStart,1,phase));
        float tilt=Mathf.SmoothStep(P.TiltStart,P.TiltEnd,phase)*(1-Mathf.SmoothStep(P.LowerStart,1,phase));
        var headTurn=new Basis(side,Mathf.DegToRad(-Profile.HeadTiltDegrees)*tilt);
        Vector3 mouth=pose[_head].Origin+headTurn*frame*Profile.MouthOffset;
        var bottleBasis=new Basis(side,-Mathf.DegToRad(Profile.TiltDegrees)*tilt)*frame;
        var handBasis=bottleBasis*Basis.FromEuler(new Vector3(Mathf.DegToRad(Profile.HandRotationDegrees.X),Mathf.DegToRad(Profile.HandRotationDegrees.Y),Mathf.DegToRad(Profile.HandRotationDegrees.Z)));
        Vector3 palm=mouth-bottleBasis*Vector3.Up*(P.LipHeight-P.GripHeight);
        Vector3 wrist=pose[_arm[2]].Origin.Lerp(palm-handBasis*Profile.PalmOffset,weight);
        handBasis=new Basis(pose[_arm[2]].Basis.Orthonormalized().GetRotationQuaternion().Slerp(handBasis.GetRotationQuaternion(),weight));
        if(Profile.UseHingeArm)
        {
            Vector3 initialWrist=pose[_arm[2]].Origin;
            Vector3 initialUpper=pose[_arm[1]].Origin-pose[_arm[0]].Origin;
            Vector3 pole=initialUpper.Normalized().Lerp((frame*Profile.ElbowPole).Normalized(),weight).Normalized();
            Basis desired=handBasis;
            for(int iteration=0;iteration<P.GripIterations;iteration++)
            {
                wrist=initialWrist.Lerp(palm-handBasis*Profile.PalmOffset,weight);
                handBasis=SolveHinge(wrist,pole,desired,pose);
            }
        }
        else CharacterActor.SolveHandChain(_arm,wrist,frame*Profile.ElbowPole,handBasis,_rest,pose);
        if(Profile.UseHingeArm)
        {
            // Fade into the solved rotations too: the IK bend plane is undefined near a straight arm.
            // Blending only its wrist target can otherwise snap the shoulder on the first/last frame.
            System.Array.Copy(_saved, _blendedScratch, count);
            foreach(int bone in _arm)
            {
                var solved=_parents[bone]<0?pose[bone]:pose[_parents[bone]].AffineInverse()*pose[bone];
                _blendedScratch[bone].Basis=new Basis(_saved[bone].Basis.Orthonormalized().GetRotationQuaternion().Slerp(solved.Basis.Orthonormalized().GetRotationQuaternion(),weight));
                Rig.SetBonePose(bone,_blendedScratch[bone]);
            }
            for(int bone=0;bone<count;bone++) pose[bone]=_parents[bone]<0?_blendedScratch[bone]:pose[_parents[bone]]*_blendedScratch[bone];
        }
        else foreach(int bone in _arm) Rig.SetBonePose(bone,_parents[bone]<0?pose[bone]:pose[_parents[bone]].AffineInverse()*pose[bone]);
        pose[_head].Basis=headTurn*pose[_head].Basis;
        Rig.SetBonePose(_head,pose[_parents[_head]].AffineInverse()*pose[_head]);
        Vector3 grip=pose[_arm[2]]*Profile.PalmOffset;
        _prop.Transform=new Transform3D(bottleBasis,grip-bottleBasis*Vector3.Up*P.GripHeight);
        LipError=(_prop.Transform*(Vector3.Up*P.LipHeight)).DistanceTo(mouth);
    }
    // 使用铰链式两骨 IK 求解饮药手臂姿态并限制手腕转角。
    private Basis SolveHinge(Vector3 target,Vector3 pole,Basis desired,Transform3D[] pose)
    {
        int upper=_arm[0],lower=_arm[1],hand=_arm[2];
        Vector3 origin=pose[upper].Origin,u0=_rest[lower].Origin-_rest[upper].Origin,l0=_rest[hand].Origin-_rest[lower].Origin;
        float a=u0.Length(),b=l0.Length();
        Vector3 ray=(target-origin).Normalized();
        float distance=Mathf.Clamp(target.DistanceTo(origin),Mathf.Abs(a-b)+CharacterHandedPose.Epsilon,(a+b)*CharacterHandedPose.Reach);
        target=origin+ray*distance;
        float along=(a*a-b*b+distance*distance)/(2*distance);
        Vector3 bend=(pole-ray*pole.Dot(ray)).Normalized();
        Vector3 elbow=origin+ray*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        Vector3 normal0=u0.Cross(l0).Normalized(),normal=(elbow-origin).Cross(target-elbow).Normalized();
        Basis Frame(Vector3 direction,Vector3 n) { Vector3 x=direction.Normalized();return new Basis(x,n.Cross(x).Normalized(),n); }
        Basis upperDelta=Frame(elbow-origin,normal)*Frame(u0,normal0).Transposed();
        Basis lowerDelta=Frame(target-elbow,normal)*Frame(l0,normal0).Transposed();
        pose[upper]=new Transform3D(upperDelta*_rest[upper].Basis,origin);
        pose[lower]=new Transform3D(lowerDelta*_rest[lower].Basis,elbow);
        Quaternion neutral=(lowerDelta*_rest[hand].Basis).Orthonormalized().GetRotationQuaternion();
        Quaternion wanted=desired.Orthonormalized().GetRotationQuaternion();
        float angle=neutral.AngleTo(wanted);
        float ratio=angle>CharacterHandedPose.Epsilon?Mathf.Min(CharacterDefaults.Unit,Mathf.DegToRad(Profile.WristLimitDegrees)/angle):CharacterDefaults.Unit;
        var basis=new Basis(neutral.Slerp(wanted,ratio));
        pose[hand]=new Transform3D(basis,target);
        return basis;
    }
    // 退出场景树时退订成长事件并释放葫芦道具节点。
    public override void _ExitTree()
    {
        RestorePose();
        if (GodotObject.IsInstanceValid(Actor)) Actor.GourdUseChanged-=OnUse;
        if (GodotObject.IsInstanceValid(_prop)) _prop.QueueFree();
    }
}
