using Godot;
using System.Collections.Generic;
using System.Linq;
using C=LvBuBiography.WarGodAuraSettings;
using D=LvBuBiography.CharacterDefaults;
namespace LvBuBiography;

// Black rising flames with sparse crimson lightning and embers.
// References effect/src/fx/fire/spirit-flame.js and lightning/electrified.js.
public partial class WarGodAura : Node3D
{
    private readonly ImmediateMesh _glow=new();
    private readonly ImmediateMesh _lightning=new();
    private readonly Vector3[] _lightningPoints=new Vector3[C.LightningSegments+1];
    private readonly Vector3[] _branchPoints=new Vector3[C.LightningBranchSegments+1];
    private WarGodEnergyShell _shell;
    private ShaderMaterial _bodyMaterial;
    private readonly Dictionary<MeshInstance3D,Material> _bodyOverlays=new();
    private StandardMaterial3D _glowMaterial;
    private ShaderMaterial _lightningMaterial;
    private OmniLight3D _light;
    private AudioStreamPlayer3D _sound;
    private AudioStream _awakenSound, _finishSound;
    private float _clock,_intensity,_burstAge=C.BurstLife,_finishAge=C.FinishLife;
    private Vector3 _burstOrigin,_finishOrigin,_finishForward;
    private float _finishRange;
    private record Trail(Vector3 Inner,Vector3 Outer,float Born);
    private readonly List<Trail> _trail=new();
    public float Intensity=>_intensity;
    public float Clock=>_clock;

    // 初始化武神光环的护罩、材质、网格、点光源与音效节点。
    public override void _Ready()
    {
        TopLevel=true;GlobalTransform=Transform3D.Identity;
        _shell=new WarGodEnergyShell();AddChild(_shell);
        _bodyMaterial=new ShaderMaterial {Shader=GD.Load<Shader>(C.BodyShaderPath)};
        _glowMaterial=new StandardMaterial3D {
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,BlendMode=BaseMaterial3D.BlendModeEnum.Mix,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,EmissionEnabled=true,Emission=C.EmissionTint,
            EmissionOperator=BaseMaterial3D.EmissionOperatorEnum.Multiply};
        AddChild(new MeshInstance3D {Mesh=_glow,MaterialOverride=_glowMaterial,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        _lightningMaterial=new ShaderMaterial {Shader=GD.Load<Shader>(C.LightningShaderPath)};
        AddChild(new MeshInstance3D {Mesh=_lightning,MaterialOverride=_lightningMaterial,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        _light=new OmniLight3D {LightColor=C.Accent,OmniRange=C.LightRange,LightEnergy=0,ShadowEnabled=false};AddChild(_light);
        _sound=new AudioStreamPlayer3D {UnitSize=HitFeedbackSettings.SoundUnitSize,VolumeDb=WarGodSettings.SoundVolumeDb,MaxDistance=HitFeedbackSettings.SoundMaxDistance};
        AddChild(_sound);
        _awakenSound=GD.Load<AudioStream>(WarGodSettings.AwakenSound);
        _finishSound=GD.Load<AudioStream>(WarGodSettings.FinishSound);
    }
    // 同步暂停或恢复武神爆发与终结音效。
    public void SetAudioPaused(bool paused){if(_sound!=null)_sound.StreamPaused=paused;}
    // 清空武神形态所有网格、护罩、贴图叠层与音效状态。
    public void Clear()
    {
        _intensity=0;_burstAge=C.BurstLife;_finishAge=C.FinishLife;_trail.Clear();
        _glow.ClearSurfaces();_lightning.ClearSurfaces();_shell?.Clear();if(_light!=null)_light.LightEnergy=0;
        _sound?.Stop();
        RestoreBodyOverlays();
    }
    // 触发武神威压震场或二段焚天裂地爆发特效与音效。
    public void Burst(CharacterActor actor,bool finish)
    {
        _burstAge=0;_burstOrigin=actor.CombatOrigin;
        if(_sound!=null){_sound.Position=_burstOrigin;_sound.Stream=finish?_finishSound:_awakenSound;_sound.Play();}
        if(!finish)return;
        _finishAge=0;_finishOrigin=actor.CombatOrigin;
        _finishForward=Vector3.Back.Rotated(Vector3.Up,actor.Heading);
        _finishRange=actor.GetSkill(WarGodSettings.FinishId).HitRange;
    }
    // 推进武神光环强度、刀光拖尾、点光源脉冲与身体能量覆盖层。
    public void Advance(float delta,CharacterActor actor)
    {
        _clock+=delta;_burstAge+=delta;_finishAge+=delta;
        var skill=actor.ActiveSkill;
        float desired=actor.IsUltimateActive?D.Unit:skill?.Id==WarGodSettings.AwakenId?C.AwakenIntensity:
            skill?.Id==WarGodSettings.FinishId && actor.ActionPhase<skill.ImpactPhase?D.Unit:0;
        _intensity=Mathf.MoveToward(_intensity,desired,delta*C.FadeSpeed);
        if(actor.IsUltimateSequence && skill!=null && actor.ActionPhase>=skill.TrailStartPhase && actor.ActionPhase<=skill.TrailEndPhase)
        {
            Vector3 tip=actor.BladeTip;
            _trail.Add(new(actor.BladeInner,tip+(tip-actor.BladeInner)*(C.TrailReach-D.Unit),_clock));
            if(_trail.Count>C.TrailLimit)_trail.RemoveAt(0);
        }
        _trail.RemoveAll(p=>_clock-p.Born>C.TrailLife);
        _light.Position=actor.GlobalPosition+Vector3.Up*C.LightHeight;
        _light.LightEnergy=_intensity*C.LightEnergy*(D.Unit+C.LightPulse*Mathf.Sin(_clock*C.LightRate));
        UpdateBodyOverlay(actor);
        Draw(actor);
    }
    // 退出场景树时恢复角色材质覆盖，避免武神光环覆盖层残留。
    public override void _ExitTree() => RestoreBodyOverlays();

    // 按当前武神强度更新躯干/武器材质覆盖层。
    private void UpdateBodyOverlay(CharacterActor actor)
    {
        if (_intensity <= 0f)
        {
            if (_bodyOverlays.Count > 0) RestoreBodyOverlays();
            return;
        }
        _bodyMaterial.SetShaderParameter(C.ClockParameter,_clock);
        _bodyMaterial.SetShaderParameter(C.IntensityParameter,_intensity);
        ApplyOverlayToList(actor.OutfitMeshes);
        foreach (var mesh in actor.BodyMeshes.Values) ApplyOverlayToMesh(mesh);
        ApplyOverlayToList(actor.WeaponMeshes);
    }

    // 批量为可见网格应用武神能量覆盖材质。
    private void ApplyOverlayToList(System.Collections.Generic.IReadOnlyList<MeshInstance3D> meshes)
    {
        for (int i = 0; i < meshes.Count; i++) ApplyOverlayToMesh(meshes[i]);
    }

    // 为单个网格记录并应用武神覆盖材质。
    private void ApplyOverlayToMesh(MeshInstance3D mesh)
    {
        if (!GodotObject.IsInstanceValid(mesh) || !mesh.Visible || _bodyOverlays.ContainsKey(mesh)) return;
        _bodyOverlays.Add(mesh, mesh.MaterialOverlay);
        mesh.MaterialOverlay = _bodyMaterial;
    }

    // 还原已应用武神覆盖层的网格原始材质。
    private void RestoreBodyOverlays()
    {
        foreach(var pair in _bodyOverlays)
            if(GodotObject.IsInstanceValid(pair.Key) && pair.Key.MaterialOverlay==_bodyMaterial)pair.Key.MaterialOverlay=pair.Value;
        _bodyOverlays.Clear();
    }
    // 绘制武神脚下光环、火星、拖尾、觉醒爆发与终结裂地特效。
    private void Draw(CharacterActor actor)
    {
        _glow.ClearSurfaces();_lightning.ClearSurfaces();
        if(_intensity<=0 && _burstAge>=C.BurstLife && _finishAge>=C.FinishLife && _trail.Count<2){_shell.Clear();return;}
        var camera=GetViewport().GetCamera3D();
        Vector3 right=camera?.GlobalBasis.X??Vector3.Right;right.Y=0;right=right.Normalized();
        Vector3 lean=-new Vector3(actor.Velocity.X,0,actor.Velocity.Z)*C.MovementLean;lean=lean.LimitLength(C.MaxLean);
        _shell.Advance(_clock,_intensity,actor.GlobalPosition,lean);
        if(_intensity>0)DrawLightning(actor.GlobalPosition);
        _glow.SurfaceBegin(Mesh.PrimitiveType.Triangles,_glowMaterial);
        if(_intensity>0)Ring(actor.CombatOrigin+Vector3.Up*C.GroundHeight,C.FootRingRadius,C.FootRingWidth,new Color(C.Accent,C.FootRingOpacity*_intensity));
        for(int i=0;i<C.Embers && _intensity>0;i++)
        {
            float t=Mathf.PosMod(_clock/C.EmberCycle+i*C.EmberSeed,D.Unit),angle=i*C.FlamePhase*Mathf.Tau;
            Vector3 radial=Vector3.Back.Rotated(Vector3.Up,angle);
            Vector3 p=actor.GlobalPosition+radial*(C.EmberRadius+C.EmberDrift*Mathf.Sin(_clock+i))+Vector3.Up*t*C.EmberHeight;
            float alpha=Mathf.Sin(Mathf.Pi*t)*_intensity;
            Vector3 w=right*C.EmberSize,h=Vector3.Up*C.EmberSize*C.EmberAspect;
            Quad(_glow,p-w,p+h,p+w,p-h,new Color(C.Accent,alpha));
        }
        for(int i=1;i<_trail.Count;i++)
        {
            var a=_trail[i-1];var b=_trail[i];
            float fade=D.Unit-(_clock-a.Born)/C.TrailLife;
            Vector3 midA=a.Inner.Lerp(a.Outer,D.Half), midB=b.Inner.Lerp(b.Outer,D.Half);
            Quad(_glow,a.Inner,a.Outer,b.Outer,b.Inner,new Color(C.DeepRed,fade*C.TrailOpacity));
            Quad(_glow,midA,a.Outer,b.Outer,midB,new Color(C.BlazeOrange,fade*C.TrailOpacity));
            Vector3 outerBand=Vector3.Up*C.TrailOuterWidth;
            Quad(_glow,a.Outer-outerBand,a.Outer+outerBand,b.Outer+outerBand,b.Outer-outerBand,new Color(C.Accent,fade*C.TrailOpacity));
            Vector3 width=Vector3.Up*C.CoreWidth;
            Quad(_glow,a.Outer-width,a.Outer+width,b.Outer+width,b.Outer-width,new Color(C.GoldCore,fade));
        }
        if(_burstAge<C.BurstLife)
        {
            float t=_burstAge/C.BurstLife, easeOut=D.Unit-Mathf.Pow(D.Unit-t,3f), r=Mathf.Lerp(C.BurstStartRadius,C.BurstRadius,easeOut), fade=D.Unit-t;
            Ring(_burstOrigin+Vector3.Up*C.GroundHeight,r,C.BurstWidth*fade,new Color(C.Accent,fade));
            Ring(_burstOrigin+Vector3.Up*C.GroundHeight,r*C.AwakenInnerRingScale,C.AwakenInnerWidth*fade,new Color(C.GoldCore,fade));
            for(int i=0;i<C.AwakenFlameTongues;i++)
            {
                float seed=Mathf.PosMod((i+1)*C.EmberSeed,D.Unit);
                float angle=Mathf.Tau*i/C.AwakenFlameTongues+(seed-D.Half)*C.AwakenFlameSway;
                Vector3 dir=Vector3.Back.Rotated(Vector3.Up,angle);
                Vector3 basePos=_burstOrigin+dir*r+Vector3.Up*C.GroundHeight;
                float hScale=C.AwakenFlameHeightMin+C.AwakenFlameHeightSpan*seed;
                float env=Mathf.Sin(Mathf.Pi*Mathf.Min(D.Unit,t+C.AwakenFlamePhaseBoost))*fade;
                float hLen=C.AwakenFlameHeight*hScale*env;
                float sway=Mathf.Sin(_clock*C.LightRate+i*C.AnchorPhase)*C.AwakenFlameSway*hScale;
                Vector3 w=right*(C.AwakenFlameWidth*(D.Half+D.Half*seed)*(D.Half+D.Half*fade));
                Vector3 mid=basePos+Vector3.Up*(hLen*C.AwakenFlameMidRatio)+dir*(C.AwakenFlameSway*D.Half)+right*(sway*D.Half);
                Vector3 tip=basePos+Vector3.Up*hLen+dir*C.AwakenFlameSway+right*sway;
                Quad(_glow,basePos-w,mid-w*C.AwakenInnerRingScale,mid+w*C.AwakenInnerRingScale,basePos+w,new Color(C.Accent,fade));
                Quad(_glow,mid-w*C.AwakenInnerRingScale,tip,tip,mid+w*C.AwakenInnerRingScale,new Color(C.BlazeOrange,fade));
                Quad(_glow,basePos-w*D.Half,mid+Vector3.Up*(hLen*C.AwakenFlamePhaseBoost),mid+Vector3.Up*(hLen*C.AwakenFlamePhaseBoost),basePos+w*D.Half,new Color(C.GoldCore,fade));
            }
            for(int i=0;i<C.DustCount;i++)
            {
                Vector3 p=_burstOrigin+Vector3.Back.Rotated(Vector3.Up,Mathf.Tau*i/C.DustCount)*r+Vector3.Up*(C.GroundHeight+C.DustLift*Mathf.Sin(t*Mathf.Pi));
                Vector3 w=right*C.DustSize,h=Vector3.Up*C.DustSize*fade;
                Quad(_glow,p-w,p+h,p+w,p-h,new Color(C.Dust,fade*D.Half));
            }
        }
        if(_finishAge<C.FinishLife)
        {
            float t=_finishAge/C.FinishLife, easeOut=D.Unit-Mathf.Pow(D.Unit-t,3f), fade=D.Unit-t;
            Vector3 side=Vector3.Up.Cross(_finishForward);
            Vector3 start=_finishOrigin+Vector3.Up*C.GroundHeight+_finishForward*C.FinishForward;
            Vector3 end=start+_finishForward*(_finishRange*easeOut);
            Quad(_glow,start-side*C.FinishWidth*fade,end-side*C.CoreWidth,end+side*C.CoreWidth,start+side*C.FinishWidth*fade,new Color(C.Shadow,fade));
            Quad(_glow,start,start+Vector3.Up*C.FinishHeight*fade,end+Vector3.Up*C.FinishHeight*fade,end,new Color(C.BlazeOrange,fade));
            Quad(_glow,start,start+Vector3.Up*(C.FinishHeight*D.Half)*fade,end+Vector3.Up*(C.FinishHeight*D.Half)*fade,end,new Color(C.GoldCore,fade));
            float fanRad=Mathf.DegToRad(C.FinishFanDegrees);
            for(int i=0;i<C.FinishCrackCount;i++)
            {
                float frac=C.FinishCrackCount>1?(float)i/(C.FinishCrackCount-1)-D.Half:0f;
                Vector3 ray=_finishForward.Rotated(Vector3.Up,frac*fanRad);
                Vector3 rSide=Vector3.Up.Cross(ray);
                float len=_finishRange*easeOut;
                Vector3 mid=start+ray*(len*C.FinishCrackMidRatio)+rSide*(i%2==0?C.FinishCrackZigzag:-C.FinishCrackZigzag);
                Vector3 tip=start+ray*len;
                Vector3 hw=rSide*(C.FinishCrackWidth*fade);
                Quad(_glow,start-hw,start+hw,mid+hw,mid-hw,new Color(C.DeepRed,fade));
                Quad(_glow,start-hw*D.Half,start+hw*D.Half,mid+hw*D.Half,mid-hw*D.Half,new Color(C.GoldCore,fade));
                Quad(_glow,mid-hw*D.Half,mid+hw*D.Half,tip+hw*D.Half,tip-hw*D.Half,new Color(C.BlazeOrange,fade));
            }
            Ring(end,C.BurstRadius*C.AwakenInnerRingScale*easeOut,C.BurstWidth*fade,new Color(C.Accent,fade));
            Ring(end,C.BurstRadius*D.Half*easeOut,C.AwakenInnerWidth*fade,new Color(C.GoldCore,fade));
        }
        _glow.SurfaceEnd();
    }
    // 绘制环绕角色身周的绯红闪电主干与分支。
    private void DrawLightning(Vector3 origin)
    {
        bool started=false;
        for(int arc=0;arc<C.LightningCount;arc++)
        {
            float pulse=LightningPulse(arc,out float strike);
            if(pulse<C.LightningVisibilityThreshold)continue;
            if(!started){_lightning.SurfaceBegin(Mesh.PrimitiveType.Triangles,_lightningMaterial);started=true;}
            for(int point=0;point<_lightningPoints.Length;point++)
                _lightningPoints[point]=LightningPoint(origin,arc,(float)point/C.LightningSegments,strike);
            float seed=arc*C.LightningPathSeed;
            LightningStroke(_lightningPoints,_intensity*pulse,D.Unit,false,seed,strike);
            DrawLightningBranches(origin,seed,strike,_intensity*pulse);
        }
        if(started)_lightning.SurfaceEnd();
    }
    // 计算单道闪电当前周期的闪烁脉冲强度与形态序号。
    private float LightningPulse(int arc,out float strike)
    {
        float seed=arc*C.LightningPathSeed;
        float interval=Mathf.Lerp(C.LightningMinInterval,C.LightningMaxInterval,LightningHash(seed,C.LightningIntervalSeed));
        float time=_clock+LightningHash(seed,C.LightningPhaseSeed)*interval;
        float cycle=Mathf.Floor(time/interval),age=Mathf.PosMod(time,interval);
        float peak=Mathf.Lerp(C.LightningMinPeakTime,C.LightningMaxPeakTime,LightningHash(seed,cycle+C.LightningLifeSeed));
        float pulse=LightningEnvelope(age,peak);
        strike=cycle*C.LightningShapeVariants;
        if(LightningHash(seed,cycle+C.LightningRestrikeSeed)<C.LightningRestrikeChance)
        {
            float restrike=LightningEnvelope(age-C.LightningRestrikeDelay,peak)*C.LightningRestrikeStrength;
            if(restrike>pulse){pulse=restrike;strike+=D.Unit;}
        }
        return pulse;
    }
    // 按启亮与衰减曲线计算单次放电的包络值。
    private static float LightningEnvelope(float age,float peak)
    {
        if(age<0 || age>=peak+C.LightningFadeTime)return 0;
        if(age<peak)return Mathf.Clamp(age/C.LightningAttackTime,0,D.Unit);
        return Mathf.Pow(D.Unit-(age-peak)/C.LightningFadeTime,C.LightningDecayPower);
    }
    // 计算闪电弧线上指定归一化位置处的世界空间顶点。
    private Vector3 LightningPoint(Vector3 origin,int arc,float along,float strike)
    {
        float phase=arc*C.AnchorPhase;
        float pathSeed=arc*C.LightningPathSeed,wander=_clock*C.LightningWanderRate+phase;
        float direction=LightningHash(pathSeed,C.LightningDirectionSeed)<D.Half?-D.Unit:D.Unit;
        float speed=Mathf.Lerp(C.LightningMinSpeed,C.LightningMaxSpeed,LightningHash(pathSeed,C.LightningSpeedSeed));
        float angle=_clock*Mathf.Tau/C.LightningOrbitSeconds*speed*direction+phase;
        angle+=LightningNoise(pathSeed+C.LightningAngleSeed,wander)*C.LightningAngleWander;
        float radius=C.LightningRadius+LightningNoise(pathSeed+C.LightningRadiusSeed,wander)*C.LightningRadiusVariation;
        float height=Mathf.Lerp(C.LightningMinHeight,C.LightningMaxHeight,
            (LightningNoise(pathSeed+C.LightningHeightSeed,wander*C.LightningHeightRate)+D.Unit)*D.Half);
        // Keep a pronounced diagonal in either direction; no arc flattens into a horizontal ring.
        float tilt=Mathf.DegToRad(Mathf.Lerp(C.LightningMinTiltDegrees,C.LightningMaxTiltDegrees,
            (LightningNoise(pathSeed+C.LightningTiltSeed,wander)+D.Unit)*D.Half));
        float slope=LightningHash(pathSeed,C.LightningSlopeSeed)<D.Half?-D.Unit:D.Unit;
        float point=Mathf.Round(along*C.LightningSegments),seed=pathSeed+point*C.LightningVertexSeed;
        float taper=Mathf.Sin(along*Mathf.Pi);
        float stagger=(LightningHash(seed+C.LightningAngleSeed,strike)-D.Half)*C.LightningAlongJitter/C.LightningSegments*taper;
        float offset=(along+stagger-D.Half)*C.LightningLength;
        angle+=offset*Mathf.Cos(tilt)/radius;
        height+=offset*Mathf.Sin(tilt)*slope;
        // Alternate sharp bends, held for this discharge; only the surrounding path moves smoothly.
        float bendSign=Mathf.PosMod(point,C.LightningShapeVariants)<D.Unit?-D.Unit:D.Unit;
        bendSign*=LightningHash(pathSeed,strike)<D.Half?-D.Unit:D.Unit;
        if(LightningHash(seed+C.LightningBendSeed,strike)<C.LightningIrregularBendChance)bendSign=-bendSign;
        float bend=Mathf.Lerp(C.LightningMinJitter,C.LightningMaxJitter,LightningHash(seed,strike))*bendSign*taper;
        angle+=bend*Mathf.Sin(tilt)*slope/radius;
        height-=bend*Mathf.Cos(tilt);
        radius+=(LightningHash(seed+C.LightningRadiusSeed,strike)-D.Half)/D.Half*C.LightningDepthJitter*taper;
        return origin+Vector3.Back.Rotated(Vector3.Up,angle)*radius+Vector3.Up*height;
    }
    // 从主闪电弧节点随机分叉并绘制闪电支线。
    private void DrawLightningBranches(Vector3 origin,float seed,float strike,float alpha)
    {
        for(int branch=0;branch<C.LightningBranches;branch++)
        {
            float branchSeed=seed+(branch+D.Unit)*C.LightningBranchSeed;
            float chance=branch==0?C.LightningFirstBranchChance:C.LightningSecondBranchChance;
            if(LightningHash(branchSeed,strike)>chance)continue;
            int root=1+(int)(LightningHash(branchSeed+C.LightningPhaseSeed,strike)*(C.LightningSegments-C.LightningBranchRootMargin));
            Vector3 start=_lightningPoints[root];
            Vector3 forward=(_lightningPoints[root+1]-_lightningPoints[root-1]).Normalized();
            Vector3 radial=start-origin;radial.Y=0;radial=radial.Normalized();
            float side=LightningHash(branchSeed+C.LightningDirectionSeed,strike)<D.Half?-D.Unit:D.Unit;
            Vector3 lateral=forward.Cross(radial).Normalized()*side;
            Vector3 direction=(forward*C.LightningBranchForward+lateral*C.LightningBranchSpread+radial*C.LightningBranchOutward).Normalized();
            float length=Mathf.Lerp(C.LightningMinBranchLength,C.LightningMaxBranchLength,LightningHash(branchSeed+C.LightningLifeSeed,strike));
            for(int point=0;point<_branchPoints.Length;point++)
            {
                float along=(float)point/C.LightningBranchSegments;
                float zigzag=(LightningHash(branchSeed+point*C.LightningVertexSeed,strike)-D.Half)/D.Half;
                _branchPoints[point]=start+direction*(length*along)+lateral*(zigzag*C.LightningBranchJitter*Mathf.Sin(along*Mathf.Pi));
            }
            LightningStroke(_branchPoints,alpha*C.LightningBranchOpacity,C.LightningBranchWidth,true,branchSeed,strike);
        }
    }
    // 按辉光、主体与核心三层叠加绘制一条闪电折线。
    private void LightningStroke(Vector3[] points,float alpha,float scale,bool branch,float seed,float strike)
    {
        LightningLayer(points,alpha*C.LightningGlowOpacity,scale*C.LightningGlowWidth,C.LightningGlowLayer,branch,seed,strike);
        LightningLayer(points,alpha*C.LightningBodyOpacity,scale*C.LightningBodyWidth,C.LightningBodyLayer,branch,seed,strike);
        LightningLayer(points,alpha*C.LightningCoreOpacity,scale*C.LightningCoreWidth,C.LightningCoreLayer,branch,seed,strike);
    }
    // 逐段计算变宽并绘制单层闪电条带。
    private void LightningLayer(Vector3[] points,float alpha,float width,Color layer,bool branch,float seed,float strike)
    {
        int segments=points.Length-1;
        for(int segment=0;segment<segments;segment++)
        {
            float start=LightningWidth((float)segment/segments,branch,seed+segment*C.LightningWidthSeed,strike);
            float end=LightningWidth((segment+D.Unit)/segments,branch,seed+(segment+D.Unit)*C.LightningWidthSeed,strike);
            LightningSegment(points[segment],points[segment+1],width*start,width*end,new Color(layer,alpha));
        }
    }
    // 计算闪电弧线上某位置的渐细随机宽度系数。
    private static float LightningWidth(float along,bool branch,float seed,float strike)
    {
        float taper=branch?D.Unit-along:Mathf.Max(0,Mathf.Sin(along*Mathf.Pi));
        return Mathf.Pow(taper,C.LightningWidthPower)*Mathf.Lerp(C.LightningMinWidthVariation,D.Unit,LightningHash(seed,strike));
    }
    // 生成闪电形态与时序使用的确定性伪随机哈希值。
    private static float LightningHash(float seed,float sample)
    {
        return Mathf.PosMod(Mathf.Sin(seed*C.LightningNoiseSeed+sample*C.LightningTimeSeed)*C.LightningHashScale,D.Unit);
    }
    // 计算平滑插值的一维噪声用于驱动闪电轨迹摆动。
    private static float LightningNoise(float seed,float time)
    {
        float sample=Mathf.Floor(time);
        float a=LightningHash(seed,sample),b=LightningHash(seed,sample+D.Unit);
        return (Mathf.Lerp(a,b,Mathf.SmoothStep(0,D.Unit,time-sample))-D.Half)/D.Half;
    }
    // 绘制一对正交十字丝带构成单段立体闪电。
    private void LightningSegment(Vector3 a,Vector3 b,float startWidth,float endWidth,Color color)
    {
        // Crossed ribbons remain visible when orbiting the camera while gameplay is paused.
        Vector3 direction=(b-a).Normalized();
        Vector3 radial=direction.Cross(Vector3.Up).Normalized();
        Vector3 vertical=direction.Cross(radial).Normalized();
        LightningQuad(a-radial*startWidth,a+radial*startWidth,b+radial*endWidth,b-radial*endWidth,color);
        LightningQuad(a-vertical*startWidth,a+vertical*startWidth,b+vertical*endWidth,b-vertical*endWidth,color);
    }
    // 向闪电即时网格追加一个带 UV 的彩色四边形。
    private void LightningQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {
        _lightning.SurfaceSetColor(color);
        LightningVertex(a,0,0);LightningVertex(b,D.Unit,0);LightningVertex(c,D.Unit,D.Unit);
        LightningVertex(a,0,0);LightningVertex(c,D.Unit,D.Unit);LightningVertex(d,0,D.Unit);
    }
    // 写入单个闪电顶点的 UV 坐标与三维位置。
    private void LightningVertex(Vector3 point,float across,float along)
    {
        _lightning.SurfaceSetUV(new Vector2(across,along));_lightning.SurfaceAddVertex(point);
    }
    // 在指定中心位置绘制水平环形光带。
    private void Ring(Vector3 p,float radius,float width,Color color)
    {
        for(int i=0;i<C.BurstSegments;i++)
        {
            Vector3 a=Vector3.Back.Rotated(Vector3.Up,Mathf.Tau*i/C.BurstSegments),b=Vector3.Back.Rotated(Vector3.Up,Mathf.Tau*(i+1)/C.BurstSegments);
            Quad(_glow,p+a*radius,p+b*radius,p+b*Mathf.Max(0,radius-width),p+a*Mathf.Max(0,radius-width),color);
        }
    }
    // 向指定即时网格写入由两个三角形组成的彩色四边形。
    private static void Quad(ImmediateMesh mesh,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {
        mesh.SurfaceSetColor(color);mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(b);mesh.SurfaceAddVertex(c);
        mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(c);mesh.SurfaceAddVertex(d);
    }
}
