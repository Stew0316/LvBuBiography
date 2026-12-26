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
    public bool IsMoving => !IsActing && !IsDodging && ActualSpeed > D.MovingThreshold;
    public bool IsRunning => IsMoving && _currentClipName == Definition.RunAnimation;
    public bool IsWalking => IsMoving && !IsRunning;
    public bool IsSprinting { get; private set; }
    private SprintWind _sprintWind;
    // 返回角色当前步战移速，综合成长移速、地表修正、残血狂暴、武神形态提速与近身士兵围堵减速。
    public float GetMovementSpeed(bool sprinting) => Definition.WalkSpeed * Definition.RunMultiplier *
        (sprinting ? Definition.SprintMultiplier : D.Unit) * EffectiveMoveSpeedMultiplier *
        (EnvironmentDirector.Active?.FootMoveSpeedScale() ?? D.Unit) *
        BerserkMoveSpeedMultiplier * WarGodMoveSpeedMultiplier * CrowdMoveScale;
    public float ActualSpeed { get; private set; }
    public float Heading { get; private set; }
    public float ActionPhase { get; private set; }
    public string CurrentClip { get; private set; }
    public IReadOnlyDictionary<string,string> Clips => _clips;
    public event Action<Vector3,Vector3> TrailSampled;
    public event Action<CharacterSkillDefinition,Vector3> SkillImpacted;
    public event Action<CharacterSkillDefinition> SkillStarted;
    public int NextComboStep => _nextComboIndex;
    public bool BasicAttackQueued => _basicAttackQueued;

    private readonly Dictionary<string,string> _clips = new();
    private readonly Dictionary<StringName,StringName> _clipNameMap = new();
    private readonly Dictionary<StringName,string> _clipStringByName = new();
    private readonly Dictionary<string,StringName> _clipKeyByString = new();
    private StringName _currentClipName = new();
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
    private bool _advanceBlocked;
    private readonly HashSet<ulong> _advanceHitTargets = new();
    private MartialSkillFx _martialFx;
    private WeiYanTurnSlashFx _turnSlashFx;
    private WeiYanGroundCleaveFx _groundCleaveFx;
    private const uint DefaultCollisionLayer = D.ActorLayer | AttackSettings.TargetLayer;
    private const uint DefaultCollisionMask = D.GroundLayer | D.ActorLayer;
    private int _nextComboIndex;
    private bool _basicAttackQueued;

    // 退出场景树时退订成长档案事件并清理消融与残留覆盖。
    public override void _ExitTree()
    {
        PostureBrokenActors.Remove(this);
        BindProgression(null);
        _dissolve?.Clear();
        _dissolve = null;
    }

    // 校验角色和招式属性，初始化战斗数值、模型及动画。
    public override void _Ready()
    {
        if(Definition?.Model==null)throw new InvalidOperationException(D.ConfigurationMissing);
        if(Definition.ModelScale<=0 || Definition.WalkSpeed<=0 || Definition.SourceWalkSpeed<=0 || Definition.SourceRunSpeed<=0 || Definition.RunMultiplier<=0 || Definition.IdlePlaybackSpeed<=0 || Definition.AttackSpeed<=0 || Definition.ColliderRadius<=0 || Definition.ColliderHeight<=0)
            throw new InvalidOperationException(D.InvalidSpeed);
        if(Definition.WalkArmAmplitude<=0 || Definition.WalkLegAmplitude<=0 || Definition.WalkBobAmplitude<=0 ||
           Definition.RunArmAmplitude<=0 || Definition.RunLegAmplitude<=0 || Definition.RunBobAmplitude<=0 ||
           Definition.WalkAnimationMaxSpeed<=0 || Definition.RunAnimationMaxSpeed<=0)
            throw new InvalidOperationException(D.InvalidWalkAmplitude);
        if(Definition.MaxHealth<=0)throw new InvalidOperationException(BattleSettings.InvalidHealth);
        ResetBattle();
        if(Definition.SprintMultiplier<D.Unit)throw new InvalidOperationException(D.InvalidSpeed);
        _sprintWind=new SprintWind {Name=SprintWindSettings.NodeName};AddChild(_sprintWind);
        _martialFx=new MartialSkillFx();AddChild(_martialFx);
        if(Definition.HasWarGodUltimate){_warGodAura=new WarGodAura();AddChild(_warGodAura);}
        CollisionLayer=DefaultCollisionLayer;CollisionMask=DefaultCollisionMask;FloorSnapLength=Definition.FloorSnap;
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
        else
        {
            foreach(var key in Animator.GetAnimationLibraryList())
            {
                var library=(AnimationLibrary)Animator.GetAnimationLibrary(key).Duplicate(true);
                Animator.RemoveAnimationLibrary(key);Animator.AddAnimationLibrary(key,library);
            }
        }
        ResolveClip(Definition.IdleAnimation,true);ResolveClip(Definition.WalkAnimation,true);
        ConfigureLocomotionAmplitude(Definition.WalkAnimation,Definition.WalkArmAmplitude,Definition.WalkLegAmplitude,Definition.WalkBobAmplitude);
        if(Definition.RunActions!=null)
        {
            Animator.AddAnimationLibrary(D.RunLibraryKey,(AnimationLibrary)Definition.RunActions.Duplicate(true));
            ResolveClip(Definition.RunAnimation,true);
            ConfigureLocomotionAmplitude(Definition.RunAnimation,Definition.RunArmAmplitude,Definition.RunLegAmplitude,Definition.RunBobAmplitude);
        }
        else if(Animator.GetAnimationList().Any(name=>name.ToString()==Definition.RunAnimation.ToString() || name.ToString().EndsWith(D.PathSeparator+Definition.RunAnimation,StringComparison.Ordinal)))
        {
            ResolveClip(Definition.RunAnimation,true);
            ConfigureLocomotionAmplitude(Definition.RunAnimation,Definition.RunArmAmplitude,Definition.RunLegAmplitude,Definition.RunBobAmplitude);
        }
        if(Definition.CombatActions!=null)
            Animator.AddAnimationLibrary(CharacterCombat.LibraryKey,(AnimationLibrary)Definition.CombatActions.Duplicate(true));
        foreach(var skill in Definition.Skills)
        {
            if(skill!=null && (skill.CooldownSeconds<0 || skill.PostureDamage<0))throw new InvalidOperationException(BattleSettings.InvalidHealth);
            if(skill==null || string.IsNullOrWhiteSpace(skill.Id) || skill.PlaybackSpeed<=0 || skill.AdvanceDistance<0 || skill.AdvanceStartPhase<0 || skill.AdvanceEndPhase>1 || skill.AdvanceEndPhase<=skill.AdvanceStartPhase || skill.TrailStartPhase<0 || skill.TrailEndPhase<skill.TrailStartPhase || skill.TrailEndPhase>1 || skill.ImpactPhase<0 || skill.ImpactPhase>1 || !_skills.TryAdd(skill.Id,skill))
                throw new InvalidOperationException(D.InvalidSkill+skill?.Id);
            if(skill.HitRange<=0 || skill.HitHeight<=0 || skill.HitArcDegrees<=0 || skill.HitArcDegrees>Mathf.RadToDeg(Mathf.Tau))
                throw new InvalidOperationException(AttackSettings.InvalidHitShape+skill.Id);
            if(skill.ArmorStartPhase<0 || skill.ArmorEndPhase<skill.ArmorStartPhase || skill.ArmorEndPhase>D.Unit)
                throw new InvalidOperationException(D.InvalidSkill+skill.Id);
            ResolveClip(skill.Animation,false);
        }
        foreach(string id in Definition.BasicCombo)
            if(!_skills.TryGetValue(id,out var comboSkill) || comboSkill.Lightning)
                throw new InvalidOperationException(CharacterCombat.InvalidCombo+id);
        if(!string.IsNullOrEmpty(Definition.ChargeAnimation))
            ResolveClip(Definition.ChargeAnimation,true);
        if(!string.IsNullOrEmpty(Definition.GuardAnimation))
            ResolveClip(Definition.GuardAnimation,true);
        CompleteAnimationTracks();
        _weaponBone=Skeleton.FindBone(Definition.WeaponBone);
        ConfigureIdleWeaponArm();
        ConfigureRightHand();
        ConfigureWalkKneeLift();
        if(_weaponBone<0)throw new InvalidOperationException(D.BoneMissing+Definition.WeaponBone);
        _bladeTipLocal=Skeleton.GetBoneGlobalRest(_weaponBone).AffineInverse()*Definition.SourceBladeTip;
        _bladeInnerLocal=_bladeTipLocal*Definition.BladeInnerRatio;
        if(GetSkill(LvBuSkillSettings.EarthshakerId)!=null){_earthshakerFx=new LvBuEarthshakerFx {Name=HalberdEarthshakerSettings.NodeName};AddChild(_earthshakerFx);}
        if(GetSkill(WeiYanSkillSettings.TurnSlashId)!=null){_turnSlashFx=new WeiYanTurnSlashFx();AddChild(_turnSlashFx);}
        if(GetSkill(WeiYanSkillSettings.GroundCleaveId)!=null){_groundCleaveFx=new WeiYanGroundCleaveFx();AddChild(_groundCleaveFx);}
        if(GetSkill(WeiYanUltimateSettings.SkillId)!=null){_wolfFx=new WeiYanUltimateFx();AddChild(_wolfFx);}
        if(GetSkill(ZhaoYunUltimateSettings.SkySlamId)!=null || GetSkill(ZhaoYunUltimateSettings.DragonChargeId)!=null){_zhaoYunUltimateFx=new ZhaoYunUltimateFx();AddChild(_zhaoYunUltimateFx);}
        _hitFeedback=new CharacterHitFeedback {Name=HitFeedbackSettings.NodeName,Actor=this};AddChild(_hitFeedback);
        _dodgeFx=new DodgeFx();AddChild(_dodgeFx);
        if(SupportsHeavyCharge){_heavyChargeFx=new HeavyChargeFx {Name=HeavyAttackSettings.FxNodeName};AddChild(_heavyChargeFx);}
        _guardClashFx=new GuardClashFx {Name=GuardSettings.FxNodeName};AddChild(_guardClashFx);
        SetHeading(Heading);Play(Definition.IdleAnimation,true);
        if(Definition.GourdPose!=null){_gourdPresentation=new GourdDrinkPresentation {Name=GourdPoseSettings.NodeName,Actor=this};AddChild(_gourdPresentation); }
    }
    // 更换外观，消融期间保留已绑定着色器的网格到复位为止。
    // 更换外观后重建受击闪白，跪地时仍保持披风和腿甲分离。
    public void EquipSkin(CharacterSkinDefinition skin)
    {
        if(_dissolve!=null)return;
        // Validate and build the replacement before removing the currently equipped outfit.
        if(skin!=null)
            foreach(var part in skin.HiddenBodyParts)
                if(!_bodyMeshes.ContainsKey(part))throw new InvalidOperationException(CharacterAppearance.MissingBodyPart+part);
        var replacement=skin?.Outfit==null?new List<MeshInstance3D>():AttachAppearance(skin.Outfit);
        if(_kneeling)RestoreRidingMeshSeams();
        foreach(var mesh in _outfitMeshes)mesh.Free();
        _outfitMeshes.Clear();_outfitMeshes.AddRange(replacement);
        foreach(var pair in _bodyMeshes)
            pair.Value.Visible=(skin==null || !skin.HiddenBodyParts.Contains(pair.Key)) &&
                (Definition.HeadgearModel==null || !Definition.HeadgearHiddenBodyParts.Contains(pair.Key));
        EquippedSkin=skin;
        if(_kneeling)PrepareRidingMeshSeams();
        _hitFeedback?.RebuildShells();
    }
    // 实例化外观场景并将带蒙皮的网格重新绑定到当前角色骨架。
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
    // 深度优先遍历返回节点及其全部子节点（委托共享节点工具）。
    private static IEnumerable<Node> Descendants(Node node) => NodeUtils.Descendants(node);
    // 在动画播放器中解析动作名称并缓存 StringName 映射与循环模式。
    private void ResolveClip(string requested,bool loop)
    {
        if(_clips.ContainsKey(requested))return;
        string key=Animator.GetAnimationList().FirstOrDefault(n=>n.ToString()==requested || n.ToString().EndsWith(D.PathSeparator+requested,StringComparison.Ordinal));
        if(key==null)throw new InvalidOperationException(D.ClipMissing+requested);
        var requestedName=new StringName(requested);
        var keyName=new StringName(key);
        _clips[requested]=key;
        _clipNameMap[requestedName]=keyName;
        _clipStringByName[requestedName]=requested;
        _clipKeyByString[requested]=keyName;
        Animator.GetAnimation(keyName).LoopMode=loop?Animation.LoopModeEnum.Linear:Animation.LoopModeEnum.None;
    }
    // 使用预缓存的 StringName 切换或重播动画片段，避免帧循环内的字符串转换开销。
    private void Play(StringName clip,bool restart=false)
    {
        if(_currentClipName==clip && !restart)return;
        _currentClipName=clip;
        CurrentClip=_clipStringByName[clip];
        if(restart)Animator.Stop();
        Animator.Play(_clipNameMap[clip],restart?0:Definition.AnimationBlend);Animator.Advance(0);
    }
    // 切换或重播指定字符串名称的动画片段并立即推进到首帧。
    private void Play(string clip,bool restart=false)
    {
        if(CurrentClip==clip && !restart)return;
        CurrentClip=clip;
        _currentClipName=new StringName(clip);
        if(restart)Animator.Stop();
        Animator.Play(_clipKeyByString[clip],restart?0:Definition.AnimationBlend);Animator.Advance(0);
    }
    // 原地按配置缩放角色独立移动动画的手臂、腿部与骨盆动作幅度（动作库已在 _Ready 中深拷贝，无需二次复制）。
    private void ConfigureLocomotionAmplitude(string clip,float armAmplitude,float legAmplitude,float bobAmplitude)
    {
        var walk=Animator.GetAnimation(_clipKeyByString[clip]);
        for(int track=0;track<walk.GetTrackCount();track++)
        {
            string bone=walk.TrackGetPath(track).GetConcatenatedSubNames();
            float amplitude=D.WalkArmBones.Contains(bone)?armAmplitude:
                D.WalkLegBones.Contains(bone)?legAmplitude:
                bone==D.Pelvis?bobAmplitude:D.Unit;
            if(Mathf.IsEqualApprox(amplitude,D.Unit) || walk.TrackGetKeyCount(track)==0)continue;
            // 放大相对行走起始姿势的变化，保留握持角度和骨骼长度。
            if(walk.TrackGetType(track)==Animation.TrackType.Rotation3D)
            {
                Quaternion origin=walk.TrackGetKeyValue(track,0).AsQuaternion().Normalized();
                // Scale around the cycle's average pose, not an extreme first-frame stride.
                for(int frame=1;frame<walk.TrackGetKeyCount(track);frame++)
                    origin=origin.Slerp(walk.TrackGetKeyValue(track,frame).AsQuaternion().Normalized(),D.Unit/(frame+D.Unit)).Normalized();
                for(int frame=0;frame<walk.TrackGetKeyCount(track);frame++)
                {
                    Quaternion pose=walk.TrackGetKeyValue(track,frame).AsQuaternion().Normalized();
                    walk.TrackSetKeyValue(track,frame,origin.Slerp(pose,amplitude).Normalized());
                }
            }
            else if(walk.TrackGetType(track)==Animation.TrackType.Position3D)
            {
                Vector3 origin=Vector3.Zero;
                for(int frame=0;frame<walk.TrackGetKeyCount(track);frame++)
                    origin+=walk.TrackGetKeyValue(track,frame).AsVector3();
                origin/=walk.TrackGetKeyCount(track);
                for(int frame=0;frame<walk.TrackGetKeyCount(track);frame++)
                    walk.TrackSetKeyValue(track,frame,origin+(walk.TrackGetKeyValue(track,frame).AsVector3()-origin)*amplitude);
            }
        }
    }
    // 为所有动作片段补齐缺失骨骼的静态初始轨道，防止切招残留姿势。
    private void CompleteAnimationTracks()
    {
        // Include skill-only bones as well as locomotion: an interrupted spin
        // must restore the pelvis when idle or another action takes over.
        var tracks=new HashSet<(NodePath Path,Animation.TrackType Type)>();
        foreach(string key in _clips.Values)
        {
            var clip=Animator.GetAnimation(key);
            for(int track=0;track<clip.GetTrackCount();track++)tracks.Add((clip.TrackGetPath(track),clip.TrackGetType(track)));
        }
        foreach(string key in _clips.Values)
        {
            var animation=Animator.GetAnimation(key);
            foreach(var (path,type) in tracks)
            {
                if(animation.FindTrack(path,type)>=0)continue;
                int bone=Skeleton.FindBone(path.GetConcatenatedSubNames());
                if(bone<0)continue;
                var rest=Skeleton.GetBoneRest(bone);
                if(type!=Animation.TrackType.Position3D && type!=Animation.TrackType.Rotation3D)continue;
                int added=animation.AddTrack(type);animation.TrackSetPath(added,path);
                if(type==Animation.TrackType.Position3D)animation.PositionTrackInsertKey(added,0,rest.Origin);
                else animation.RotationTrackInsertKey(added,0,rest.Basis.GetRotationQuaternion());
            }
        }
    }
    // 设置角色朝向并同步旋转视觉模型。
    public void SetHeading(float radians)
    {
        Heading=radians;
        if(Visual!=null)Visual.Rotation=new(0,radians-Mathf.Atan2(Definition.SourceForward.X,Definition.SourceForward.Z),0);
    }
    // 按招式 ID 获取对应的招式配置。
    public CharacterSkillDefinition GetSkill(string id)=>_skills.GetValueOrDefault(id);
    // 结合招式自身倍速、成长后攻速倍率、武神降临攻速与残血狂暴攻速加成，返回本次攻击的实际播放倍速。
    private float EffectivePlaybackSpeed(CharacterSkillDefinition skill)=>skill.PlaybackSpeed*EffectiveAttackSpeed*BerserkAttackSpeedMultiplier*WarGodAttackSpeedMultiplier;
    // 返回招式在当前形态下的完整持续时长（秒）。
    public float GetSkillDuration(string id)
    {
        var skill=_skills[id];
        if(IsMounted && MountedSkillSettings.ForSkill(skill) is { } motion)return motion.Seconds;
        return (float)Animator.GetAnimation(_clips[skill.Animation]).Length/EffectivePlaybackSpeed(skill);
    }
    // 按条件发起招式，完美格挡后的反击窗内允许直接从防御架势衔接出招。
    public bool TryUseSkill(string id)
    {
        if((id==WarGodSettings.AwakenId || id==WarGodSettings.FinishId || id==Definition.UltimateSkill) && !_castingUltimate)return false;
        if(IsMounted)return TryMountedSkill(id);
        if(IsGuarding)
        {
            if(!IsParryCounterWindow)return false;
            CancelGuard(clearHeld:false);
        }
        if(IsDefeated || IsCombatLocked || IsActing || GetCooldownRemaining(id)>0 || !_skills.TryGetValue(id,out var skill))return false;
        // 专属重创只能由 TryBeginGrievous 锁定破防敌将后发动。
        if(id==Definition.GrievousSkill && _grievousTarget==null)return false;
        CancelHeavyCharge(stopAudio:true);
        if(skill.CooldownSeconds>0)_cooldowns[id]=skill.CooldownSeconds*EffectiveCooldownScale;
        bool parryEmpower = IsParryCounterWindow && SupportsPeerlessMomentum;
        _basicAttackQueued=false;
        _queuedHeavySkill=null;
        _deriveWindow=0f;
        _parryCounterWindow=0f;
        _parryCounterEmpowered = parryEmpower;
        _clashedOpponents.Clear();
        int comboIndex=Definition.BasicCombo.IndexOf(id);
        _lastComboStep=comboIndex<0?0:comboIndex+1;
        _nextComboIndex=comboIndex<0?0:(comboIndex+1)%Definition.BasicCombo.Count;
        ActiveSkill=skill;_actionTime=0;ActionPhase=0;_impacted=false;
        _advanceBlocked=false;_advanceHitTargets.Clear();
        _rageFromAttack=0;
        _actionLength=(float)Animator.GetAnimation(_clips[skill.Animation]).Length;
        _hitFeedback?.RestorePose();
        Play(skill.Animation,true);SetDashPierceCollision(id==LvBuSkillSettings.DashId);if(IsWolfUltimate)BeginWolfUltimate();if(HasZhaoYunFxSkill)BeginZhaoYunUltimate();_groundCleaveFx?.Start(this,skill);_earthshakerFx?.Start(this,skill);EnvironmentDirector.Active?.NotifySkillDispel(id);SkillStarted?.Invoke(skill);return true;
    }
    // 发起普攻连击；闪避收招窗内可缓存普攻衔接，普攻中只缓存下一段输入。
    public bool TryUseBasicAttack()
    {
        if(IsMounted)return TryMountedBasicAttack();
        if(IsDefeated)return false;
        if(Definition.BasicCombo.Count==0)return false;
        if(IsDodging)
        {
            if(_dodgeTime>=DodgeSettings.FollowUpBufferStart)_dodgeFollowUp=DodgeFollowUp.Basic;
            return _dodgeFollowUp==DodgeFollowUp.Basic;
        }
        if(IsActing)
        {
            // One buffered press only: repeated input cannot skip stages or build an endless queue.
            if(!Definition.BasicCombo.Contains(ActiveSkill.Id) || _basicAttackQueued || HeavyAttackQueued)return false;
            _basicAttackQueued=true;return true;
        }
        return TryUseSkill(Definition.BasicCombo[_nextComboIndex]);
    }
    // 复位角色位置、状态、碰撞与全部动作特效。
    public void ResetActor(Vector3 position,float heading)
    {
        if(GodotObject.IsInstanceValid(Mount))Mount.ResetMount();
        ResetDefeat();
        EndMountedFall();
        ResetBattle();
        CollisionLayer=DefaultCollisionLayer;
        CollisionMask=DefaultCollisionMask;
        IsSprinting=false;_sprintWind?.Clear();
        _martialFx?.Clear();_advanceHitTargets.Clear();_advanceBlocked=false;
        _turnSlashFx?.Clear();
        _earthshakerFx?.Cancel();
        Position=position;Velocity=Vector3.Zero;ActualSpeed=0;ActiveSkill=null;_actionTime=0;ActionPhase=0;
        _nextComboIndex=0;_basicAttackQueued=false;
        SetHeading(heading);Play(Definition.IdleAnimation,true);
    }
    public Vector3 BladeTip => (Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_weaponBone))*_bladeTipLocal;
    public Vector3 BladeInner => (Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_weaponBone))*_bladeInnerLocal;

    // 按游戏时间推进步战、受击、破防、倒地与消融，骑乘时由坐骑驱动。
    public void Simulate(float delta,Vector3 direction,bool running,float playbackRate)
    {
        if(delta<=0 || playbackRate<=0)return;
        if(IsMounted)return; // The mount owns movement and the rider's animation clock.
        try
        {
        _gourdPresentation?.RestorePose();
        _wolfFx?.Advance(delta*playbackRate,this);
        _zhaoYunUltimateFx?.Advance(delta*playbackRate);
        _dodgeFx?.Advance(delta*playbackRate);
        AdvanceBerserk(delta*playbackRate);
        AdvancePeerlessMomentum(delta*playbackRate);
        float movementDelta=delta;
        delta=AdvanceHitFeedback(delta,playbackRate);
        IsSprinting=false;
        if(delta<=0){ActualSpeed=0;if(!IsRecoveringFromFall)_hitFeedback?.ApplyPose();return;}
        TickCooldowns(delta*playbackRate);
        TickUltimate(delta*playbackRate);
        if(IsDefeated && Definition.HasDefeatEffect){AdvanceDefeat(delta*playbackRate);return;}
        if(IsRecoveringFromFall){AdvanceMountedFall(delta*playbackRate);return;}
        if(IsDefeated){Velocity=Vector3.Zero;ActualSpeed=0;_sprintWind.Advance(delta*playbackRate,false,GlobalPosition,Vector3.Zero);_martialFx.Advance(delta*playbackRate,this);_turnSlashFx?.Clear();return;}
        if(IsPostureBroken){SimulatePostureBreak(delta*playbackRate);return;}
        if(SimulateComboCapture(delta,playbackRate)){_hitFeedback?.ApplyPose();return;}
        if(SimulateStagger(delta,playbackRate,movementDelta)){_hitFeedback?.ApplyPose();return;}
        var nudge=AdvanceNudge(delta*playbackRate);
        if(SimulateDodge(delta,playbackRate,movementDelta)){_hitFeedback?.ApplyPose();return;}
        if(SimulateGourd(delta,playbackRate)){_hitFeedback?.ApplyPose();return;}
        if(SimulateGuard(delta,playbackRate,direction,movementDelta)){_hitFeedback?.ApplyPose();return;}
        if(SimulateHeavyCharge(delta,playbackRate,direction)){_hitFeedback?.ApplyPose();return;}
        direction.Y=0;direction=direction.LimitLength();
        float speed=GetMovementSpeed(running)*playbackRate*delta/movementDelta;
        Vector3 movement=IsActing?Vector3.Zero:direction*speed;
        if(IsActing && CurrentAdvanceDistance>0 && !_advanceBlocked)
        {
            var skill=ActiveSkill;
            float next=Mathf.Min(D.Unit,(_actionTime+delta*playbackRate*EffectivePlaybackSpeed(skill))/_actionLength);
            float Advance(float phase)=>Mathf.SmoothStep(0,D.Unit,Mathf.Clamp((phase-skill.AdvanceStartPhase)/(skill.AdvanceEndPhase-skill.AdvanceStartPhase),0,D.Unit));
            float advance=(Advance(next)-Advance(ActionPhase))*CurrentAdvanceDistance;
            movement=Vector3.Back.Rotated(Vector3.Up,Heading)*advance/movementDelta;
        }
        if(IsWolfUltimate)movement=WolfMovement(delta*playbackRate*EffectivePlaybackSpeed(ActiveSkill),movementDelta);
        if(HasZhaoYunMultiHit)movement=ZhaoYunUltimateMovement(delta*playbackRate*EffectivePlaybackSpeed(ActiveSkill),movementDelta);
        movement+=nudge/movementDelta;
        Velocity=new(movement.X,IsOnFloor()?D.FloorVelocity:Velocity.Y-Definition.Gravity*delta,movement.Z);
        Vector3 before=Position, worldBefore=GlobalPosition;MoveAndSlide();Vector3 travel=Position-before;travel.Y=0;ActualSpeed=travel.Length()/delta;
        if(IsActing && ActiveSkill.StopAdvanceOnCollision)
            for(int i=0;i<GetSlideCollisionCount();i++)
                if(Mathf.Abs(GetSlideCollision(i).GetNormal().Y)<LvBuSkillSettings.WallNormalThreshold)_advanceBlocked=true;
        if(!IsActing && direction.LengthSquared()>0)
            SetHeading(Mathf.LerpAngle(Heading,Mathf.Atan2(direction.X,direction.Z),1-Mathf.Exp(-Definition.TurnSpeed*delta)));
        if(IsActing)
        {
            var skill=ActiveSkill;float previousPhase=ActionPhase;
            float step=delta*playbackRate*EffectivePlaybackSpeed(skill);Animator.Advance(step);_actionTime+=step;
            ActionPhase=Mathf.Min(1,_actionTime/_actionLength);
            if(IsWolfUltimate)AdvanceWolfUltimate(previousPhase*_actionLength,worldBefore);
            if(HasZhaoYunFxSkill)AdvanceZhaoYunUltimate();
            if(skill.HitDuringAdvance && ActionPhase>=skill.AdvanceStartPhase && previousPhase<skill.AdvanceEndPhase)
                AttackResolver.ResolveTravel(this,skill,worldBefore,_advanceHitTargets);
            Transform3D weapon=Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(_weaponBone);
            Vector3 tip=weapon*_bladeTipLocal;
            if(ActionPhase>=skill.TrailStartPhase && previousPhase<skill.TrailEndPhase)
                TrailSampled?.Invoke(weapon*_bladeInnerLocal,tip);
            if(!_impacted && ActionPhase>=skill.ImpactPhase)
            {_impacted=true;UltimateImpact(skill);if(skill.Id==WeiYanSkillSettings.GroundCleaveId)_groundCleaveFx?.Strike();if(IsGrievousStriking)ResolveGrievous(skill);else if(skill.Id==LvBuSkillSettings.EarthshakerId)ResolveEarthshakerImpact(skill);else if(skill.Id==LvBuSkillSettings.SweepId)ResolveHalberdSweepImpact(skill);else if(skill.Id!=WarGodSettings.FinishId && !IsWolfUltimate && !HasZhaoYunMultiHit && !skill.BladeWave && !skill.HitDuringAdvance)AttackResolver.Resolve(this,skill);SkillImpacted?.Invoke(skill,new(tip.X,GlobalPosition.Y,tip.Z));}
            _martialFx.Advance(delta*playbackRate,this);
            _turnSlashFx?.Advance(this);
            if(_actionTime>=_actionLength)
            {
                if(IsWolfUltimate)ReleaseWolfTarget();
                ActiveSkill=null;_parryCounterEmpowered=false;SetDashPierceCollision(false);ClearGrievous();
                if(!TryConsumeQueuedHeavy())
                {
                    if(_basicAttackQueued)TryUseBasicAttack();
                    else
                    {
                        if(_lastComboStep>0)_deriveWindow=HeavyAttackSettings.DeriveWindowSeconds;
                        Play(Definition.IdleAnimation);
                    }
                }
            }
        }
        else
        {
            _turnSlashFx?.Clear();
            _martialFx.Advance(delta*playbackRate,this);
            bool moving=ActualSpeed>D.MovingThreshold;
            bool run=moving && _clips.ContainsKey(Definition.RunAnimation);
            Play(moving?(run?Definition.RunAnimation:Definition.WalkAnimation):Definition.IdleAnimation);
            float sourceSpeed=run?Definition.SourceRunSpeed:Definition.SourceWalkSpeed*Definition.WalkLegAmplitude;
            // 步行和跑步各自按制作时的步幅匹配实际位移，堵墙后停止踏步。
            float maxAnimationSpeed=run?Definition.RunAnimationMaxSpeed:Definition.WalkAnimationMaxSpeed;
            if(run && running)maxAnimationSpeed*=D.SprintAnimationMultiplier;
            float animationSpeed=Mathf.Min(ActualSpeed/(sourceSpeed*Definition.ModelScale),maxAnimationSpeed*playbackRate);
            Animator.Advance(moving?delta*animationSpeed:delta*playbackRate*Definition.IdlePlaybackSpeed);
        }
        IsSprinting=running && IsRunning && ActualSpeed>=GetMovementSpeed(false)*playbackRate*SprintWindSettings.MinimumSpeedRatio;
        _sprintWind.Advance(delta*playbackRate,IsSprinting,GlobalPosition,travel);
        _warGodAura?.Advance(delta*playbackRate,this);
        _groundCleaveFx?.Advance(delta*playbackRate,this);
        _earthshakerFx?.Advance(delta*playbackRate,this);
        _hitFeedback?.ApplyPose();
        }
        finally
        {
            _wolfFx?.Draw(this);
            _zhaoYunUltimateFx?.Draw();
        }
    }
}
