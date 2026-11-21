using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 共用角色底层：模型/动作来自配置；输入和 AI 都通过 Simulate 与 TryUseSkill 驱动。
public partial class CharacterActor : CharacterBody3D
{
    [Export] public CharacterDefinition Definition { get; set; }
    public Skeleton3D Skeleton { get; private set; }
    public AnimationPlayer Animator { get; private set; }
    public Node3D Visual { get; private set; }
    public CharacterSkinDefinition EquippedSkin { get; private set; }
    public IReadOnlyList<MeshInstance3D> OutfitMeshes => _outfitMeshes;
    public IReadOnlyList<MeshInstance3D> WeaponMeshes => _weaponMeshes;
    public IReadOnlyList<MeshInstance3D> HeadgearMeshes => _headgearMeshes;
    public IReadOnlyDictionary<StringName,MeshInstance3D> BodyMeshes => _bodyMeshes;
    public CharacterSkillDefinition ActiveSkill { get; private set; }
    public bool IsActing => ActiveSkill != null;
    public bool IsWalking => !IsActing && ActualSpeed > D.MovingThreshold;
    public float ActualSpeed { get; private set; }
    public float Heading { get; private set; }
    public float ActionPhase { get; private set; }
    public string CurrentClip { get; private set; }
    public IReadOnlyDictionary<string,string> Clips => _clips;
    public event Action<Vector3,Vector3> TrailSampled;
    public event Action<CharacterSkillDefinition,Vector3> SkillImpacted;

    private readonly Dictionary<string,string> _clips = new();
    private readonly Dictionary<string,CharacterSkillDefinition> _skills = new();
    private readonly Dictionary<StringName,MeshInstance3D> _bodyMeshes = new();
    private readonly List<MeshInstance3D> _outfitMeshes = new();
    private readonly List<MeshInstance3D> _weaponMeshes = new();
    private readonly List<MeshInstance3D> _headgearMeshes = new();
    private Node3D _model;
    private int _weaponBone;
    private Vector3 _bladeTipLocal, _bladeInnerLocal;
    private float _actionTime, _actionLength;
    private bool _impacted;

    public override void _Ready()
    {
        if(Definition?.Model==null)throw new InvalidOperationException(D.ConfigurationMissing);
        if(Definition.ModelScale<=0 || Definition.WalkSpeed<=0 || Definition.SourceWalkSpeed<=0 || Definition.RunMultiplier<=0 || Definition.IdlePlaybackSpeed<=0 || Definition.ColliderRadius<=0 || Definition.ColliderHeight<=0)
            throw new InvalidOperationException(D.InvalidSpeed);
        CollisionLayer=D.ActorLayer;CollisionMask=D.GroundLayer;FloorSnapLength=Definition.FloorSnap;
        AddChild(new CollisionShape3D {Name=D.ColliderNode,Position=Vector3.Up*Definition.ColliderHeight*D.Half,Shape=new CapsuleShape3D {Radius=Definition.ColliderRadius,Height=Definition.ColliderHeight}});
        Visual=new Node3D {Name=D.VisualNode};AddChild(Visual);
        var model=Definition.Model.Instantiate<Node3D>();
        _model=model;
        model.Scale=Vector3.One*Definition.ModelScale;model.Position=-Definition.SourceFoot*Definition.ModelScale;Visual.AddChild(model);
        Skeleton=Descendants(model).OfType<Skeleton3D>().FirstOrDefault();
        Animator=Descendants(model).OfType<AnimationPlayer>().FirstOrDefault();
        if(Skeleton==null || Animator==null)throw new InvalidOperationException(D.RigMissing);
        foreach(var mesh in Descendants(model).OfType<MeshInstance3D>())_bodyMeshes.Add(mesh.Name,mesh);
        EquipSkin(Definition.DefaultSkin);
        if(Definition.WeaponModel!=null)_weaponMeshes.AddRange(AttachAppearance(Definition.WeaponModel));
        if(Definition.HeadgearModel!=null)_headgearMeshes.AddRange(AttachAppearance(Definition.HeadgearModel));
        Animator.CallbackModeProcess=AnimationMixer.AnimationCallbackModeProcess.Manual;
        // 独立动作库沿用底模骨骼路径。复制资源，避免一个角色修改播放属性影响另一个角色。
        if(Definition.Actions!=null)
        {
            foreach(var key in Animator.GetAnimationLibraryList())Animator.RemoveAnimationLibrary(key);
            Animator.AddAnimationLibrary(D.LibraryKey,(AnimationLibrary)Definition.Actions.Duplicate(true));
        }
        ResolveClip(Definition.IdleAnimation,true);ResolveClip(Definition.WalkAnimation,true);
        foreach(var skill in Definition.Skills)
        {
            if(skill==null || string.IsNullOrWhiteSpace(skill.Id) || skill.PlaybackSpeed<=0 || skill.TrailStartPhase<0 || skill.TrailEndPhase<skill.TrailStartPhase || skill.TrailEndPhase>1 || skill.ImpactPhase<0 || skill.ImpactPhase>1 || !_skills.TryAdd(skill.Id,skill))
                throw new InvalidOperationException(D.InvalidSkill+skill?.Id);
            ResolveClip(skill.Animation,false);
        }
        _weaponBone=Skeleton.FindBone(Definition.WeaponBone);
        if(_weaponBone<0)throw new InvalidOperationException(D.BoneMissing+Definition.WeaponBone);
        _bladeTipLocal=Skeleton.GetBoneGlobalRest(_weaponBone).AffineInverse()*Definition.SourceBladeTip;
        _bladeInnerLocal=_bladeTipLocal*Definition.BladeInnerRatio;
        SetHeading(Heading);Play(Definition.IdleAnimation,true);
    }
    public void EquipSkin(CharacterSkinDefinition skin)
    {
        // Validate and build the replacement before removing the currently equipped outfit.
        if(skin!=null)
            foreach(var part in skin.HiddenBodyParts)
                if(!_bodyMeshes.ContainsKey(part))throw new InvalidOperationException(CharacterAppearance.MissingBodyPart+part);
        var replacement=skin?.Outfit==null?new List<MeshInstance3D>():AttachAppearance(skin.Outfit);
        foreach(var mesh in _outfitMeshes)mesh.Free();
        _outfitMeshes.Clear();_outfitMeshes.AddRange(replacement);
        foreach(var pair in _bodyMeshes)
            pair.Value.Visible=(skin==null || !skin.HiddenBodyParts.Contains(pair.Key)) &&
                (Definition.HeadgearModel==null || !Definition.HeadgearHiddenBodyParts.Contains(pair.Key));
        EquippedSkin=skin;
    }
    private List<MeshInstance3D> AttachAppearance(PackedScene asset)
    {
        var source=asset.Instantiate<Node3D>();_model.AddChild(source);
        var attached=new List<MeshInstance3D>();
        try
        {
            var meshes=Descendants(source).OfType<MeshInstance3D>().ToArray();
            foreach(var mesh in meshes)
            {
                if(mesh.Skin==null)throw new InvalidOperationException(CharacterAppearance.MissingSkin+mesh.Name);
                var sourceSkeleton=mesh.GetNodeOrNull<Skeleton3D>(mesh.Skeleton);
                if(sourceSkeleton==null)throw new InvalidOperationException(CharacterAppearance.MissingSkeleton+asset.ResourcePath);
                var binding=(Skin)mesh.Skin.Duplicate();
                for(int i=0;i<binding.GetBindCount();i++)
                {
                    StringName name=binding.GetBindName(i);
                    if(string.IsNullOrEmpty(name.ToString()))name=sourceSkeleton.GetBoneName(binding.GetBindBone(i));
                    int target=Skeleton.FindBone(name);
                    if(target<0)throw new InvalidOperationException(CharacterAppearance.MissingBone+name);
                    int original=sourceSkeleton.FindBone(name);
                    Transform3D sourceRest=sourceSkeleton.GetBoneGlobalRest(original),targetRest=Skeleton.GetBoneGlobalRest(target);
                    if(sourceRest.Origin.DistanceTo(targetRest.Origin)>CharacterAppearance.RestTolerance ||
                       sourceRest.Basis.X.DistanceTo(targetRest.Basis.X)>CharacterAppearance.RestTolerance ||
                       sourceRest.Basis.Y.DistanceTo(targetRest.Basis.Y)>CharacterAppearance.RestTolerance ||
                       sourceRest.Basis.Z.DistanceTo(targetRest.Basis.Z)>CharacterAppearance.RestTolerance)
                        throw new InvalidOperationException(CharacterAppearance.RestMismatch+name);
                    binding.SetBindBone(i,target);binding.SetBindName(i,name);
                }
                Transform3D local=sourceSkeleton.GlobalTransform.AffineInverse()*mesh.GlobalTransform;
                mesh.Reparent(Skeleton,false);mesh.Transform=local;mesh.Skeleton=CharacterAppearance.SkeletonParent;mesh.Skin=binding;
                attached.Add(mesh);
            }
            return attached;
        }
        catch
        {
            foreach(var mesh in attached)mesh.Free();
            throw;
        }
        finally {source.Free();}
    }
    private static IEnumerable<Node> Descendants(Node node)
    {
        yield return node;
        foreach(Node child in node.GetChildren())foreach(Node found in Descendants(child))yield return found;
    }
    private void ResolveClip(string requested,bool loop)
    {
        if(_clips.ContainsKey(requested))return;
        string key=Animator.GetAnimationList().FirstOrDefault(n=>n.ToString()==requested || n.ToString().EndsWith(D.PathSeparator+requested,StringComparison.Ordinal));
        if(key==null)throw new InvalidOperationException(D.ClipMissing+requested);
        _clips[requested]=key;
        Animator.GetAnimation(key).LoopMode=loop?Animation.LoopModeEnum.Linear:Animation.LoopModeEnum.None;
    }
    private void Play(string clip,bool restart=false)
    {
        if(CurrentClip==clip && !restart)return;
        CurrentClip=clip;if(restart)Animator.Stop();
        Animator.Play(_clips[clip],restart?0:Definition.AnimationBlend);Animator.Advance(0);
    }
    public void SetHeading(float radians)
    {
        Heading=radians;
        if(Visual!=null)Visual.Rotation=new(0,radians-Mathf.Atan2(Definition.SourceForward.X,Definition.SourceForward.Z),0);
    }
    public CharacterSkillDefinition GetSkill(string id)=>_skills.GetValueOrDefault(id);
    public float GetSkillDuration(string id)
    {
        var skill=_skills[id];return (float)Animator.GetAnimation(_clips[skill.Animation]).Length/skill.PlaybackSpeed;
    }
    public bool TryUseSkill(string id)
    {
        if(IsActing || !_skills.TryGetValue(id,out var skill))return false;
        ActiveSkill=skill;_actionTime=0;ActionPhase=0;_impacted=false;
        _actionLength=(float)Animator.GetAnimation(_clips[skill.Animation]).Length;
        Play(skill.Animation,true);return true;
    }
    public void ResetActor(Vector3 position,float heading)
    {
        Position=position;Velocity=Vector3.Zero;ActualSpeed=0;ActiveSkill=null;_actionTime=0;ActionPhase=0;
        SetHeading(heading);Play(Definition.IdleAnimation,true);
    }
    public Vector3 BladeTip => (Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_weaponBone))*_bladeTipLocal;

    public void Simulate(float delta,Vector3 direction,bool running,float playbackRate)
    {
        if(delta<=0 || playbackRate<=0)return;
        direction.Y=0;direction=direction.LimitLength();
        float speed=Definition.WalkSpeed*(running?Definition.RunMultiplier:1)*playbackRate;
        Vector3 movement=IsActing?Vector3.Zero:direction*speed;
        Velocity=new(movement.X,IsOnFloor()?D.FloorVelocity:Velocity.Y-Definition.Gravity*delta,movement.Z);
        Vector3 before=Position;MoveAndSlide();Vector3 travel=Position-before;travel.Y=0;ActualSpeed=travel.Length()/delta;
        if(!IsActing && direction.LengthSquared()>0)
            SetHeading(Mathf.LerpAngle(Heading,Mathf.Atan2(direction.X,direction.Z),1-Mathf.Exp(-Definition.TurnSpeed*delta)));
        if(IsActing)
        {
            var skill=ActiveSkill;float previousPhase=ActionPhase;
            float step=delta*playbackRate*skill.PlaybackSpeed;Animator.Advance(step);_actionTime+=step;
            ActionPhase=Mathf.Min(1,_actionTime/_actionLength);
            Transform3D weapon=Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_weaponBone);
            Vector3 tip=weapon*_bladeTipLocal;
            if(ActionPhase>=skill.TrailStartPhase && previousPhase<skill.TrailEndPhase)
                TrailSampled?.Invoke(weapon*_bladeInnerLocal,tip);
            if(!_impacted && ActionPhase>=skill.ImpactPhase)
            {_impacted=true;SkillImpacted?.Invoke(skill,new(tip.X,GlobalPosition.Y,tip.Z));}
            if(_actionTime>=_actionLength){ActiveSkill=null;Play(Definition.IdleAnimation);}
        }
        else
        {
            bool moving=ActualSpeed>D.MovingThreshold;
            Play(moving?Definition.WalkAnimation:Definition.IdleAnimation);
            // 步频依据碰撞后的实际位移计算，加速不靠脚底滑动实现。
            Animator.Advance(moving?delta*ActualSpeed/(Definition.SourceWalkSpeed*Definition.ModelScale):delta*playbackRate*Definition.IdlePlaybackSpeed);
        }
    }
}
