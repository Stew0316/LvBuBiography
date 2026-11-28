using Godot;
using System.Collections.Generic;
using System.Linq;
using C=LvBuBiography.WarGodAuraSettings;
using D=LvBuBiography.CharacterDefaults;
namespace LvBuBiography;

// A continuous golden energy envelope with a noise-driven fiery outer boundary.
// Rising embers and breathing heat reference effect/src/fx/fire/spirit-flame.js and status/rage.js.
public partial class WarGodAura : Node3D
{
    private readonly ImmediateMesh _glow=new();
    private WarGodEnergyShell _shell;
    private ShaderMaterial _bodyMaterial;
    private readonly Dictionary<MeshInstance3D,Material> _bodyOverlays=new();
    private StandardMaterial3D _glowMaterial;
    private OmniLight3D _light;
    private float _clock,_intensity,_burstAge=C.BurstLife,_finishAge=C.FinishLife;
    private Vector3 _burstOrigin,_finishOrigin,_finishForward;
    private float _finishRange;
    private record Trail(Vector3 Inner,Vector3 Outer,float Born);
    private readonly List<Trail> _trail=new();
    public float Intensity=>_intensity;
    public float Clock=>_clock;

    public override void _Ready()
    {
        TopLevel=true;GlobalTransform=Transform3D.Identity;
        _shell=new WarGodEnergyShell();AddChild(_shell);
        _bodyMaterial=new ShaderMaterial {Shader=GD.Load<Shader>(C.BodyShaderPath)};
        _glowMaterial=new StandardMaterial3D {
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,BlendMode=BaseMaterial3D.BlendModeEnum.Add,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,EmissionEnabled=true,Emission=C.EmissionTint,
            EmissionOperator=BaseMaterial3D.EmissionOperatorEnum.Multiply};
        AddChild(new MeshInstance3D {Mesh=_glow,MaterialOverride=_glowMaterial,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        _light=new OmniLight3D {LightColor=C.Gold,OmniRange=C.LightRange,LightEnergy=0,ShadowEnabled=false};AddChild(_light);
    }
    public void Clear()
    {
        _intensity=0;_burstAge=C.BurstLife;_finishAge=C.FinishLife;_trail.Clear();
        _glow.ClearSurfaces();_shell?.Clear();if(_light!=null)_light.LightEnergy=0;
        RestoreBodyOverlays();
    }
    public void Burst(CharacterActor actor,bool finish)
    {
        _burstAge=0;_burstOrigin=actor.GlobalPosition;
        if(!finish)return;
        _finishAge=0;_finishOrigin=actor.GlobalPosition;
        _finishForward=Vector3.Back.Rotated(Vector3.Up,actor.Heading);
        _finishRange=actor.GetSkill(WarGodSettings.FinishId).HitRange;
    }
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
    private void UpdateBodyOverlay(CharacterActor actor)
    {
        _bodyMaterial.SetShaderParameter(C.ClockParameter,_clock);
        _bodyMaterial.SetShaderParameter(C.IntensityParameter,_intensity);
        if(_intensity<=0){RestoreBodyOverlays();return;}
        foreach(var mesh in actor.OutfitMeshes.Concat(actor.BodyMeshes.Values).Concat(actor.WeaponMeshes))
        {
            if(!mesh.Visible || _bodyOverlays.ContainsKey(mesh))continue;
            _bodyOverlays.Add(mesh,mesh.MaterialOverlay);mesh.MaterialOverlay=_bodyMaterial;
        }
    }
    private void RestoreBodyOverlays()
    {
        foreach(var pair in _bodyOverlays)
            if(GodotObject.IsInstanceValid(pair.Key) && pair.Key.MaterialOverlay==_bodyMaterial)pair.Key.MaterialOverlay=pair.Value;
        _bodyOverlays.Clear();
    }
    private void Draw(CharacterActor actor)
    {
        _glow.ClearSurfaces();
        if(_intensity<=0 && _burstAge>=C.BurstLife && _finishAge>=C.FinishLife && _trail.Count<2){_shell.Clear();return;}
        var camera=GetViewport().GetCamera3D();
        Vector3 right=camera?.GlobalBasis.X??Vector3.Right;right.Y=0;right=right.Normalized();
        Vector3 lean=-new Vector3(actor.Velocity.X,0,actor.Velocity.Z)*C.MovementLean;lean=lean.LimitLength(C.MaxLean);
        _shell.Advance(_clock,_intensity,actor.GlobalPosition,lean);
        _glow.SurfaceBegin(Mesh.PrimitiveType.Triangles,_glowMaterial);
        if(_intensity>0)Ring(actor.GlobalPosition+Vector3.Up*C.GroundHeight,C.FootRingRadius,C.FootRingWidth,new Color(C.Gold,C.FootRingOpacity*_intensity));
        for(int i=0;i<C.Embers && _intensity>0;i++)
        {
            float t=Mathf.PosMod(_clock/C.EmberCycle+i*C.EmberSeed,D.Unit),angle=i*C.FlamePhase*Mathf.Tau;
            Vector3 radial=Vector3.Back.Rotated(Vector3.Up,angle);
            Vector3 p=actor.GlobalPosition+radial*(C.EmberRadius+C.EmberDrift*Mathf.Sin(_clock+i))+Vector3.Up*t*C.EmberHeight;
            float alpha=Mathf.Sin(Mathf.Pi*t)*_intensity;
            Vector3 w=right*C.EmberSize,h=Vector3.Up*C.EmberSize*C.EmberAspect;
            Quad(_glow,p-w,p+h,p+w,p-h,new Color(C.Gold,alpha));
        }
        for(int i=1;i<_trail.Count;i++)
        {
            var a=_trail[i-1];var b=_trail[i];
            float fade=D.Unit-(_clock-a.Born)/C.TrailLife;
            Quad(_glow,a.Inner,a.Outer,b.Outer,b.Inner,new Color(C.Gold,fade*C.TrailOpacity));
            Vector3 width=Vector3.Up*C.CoreWidth;
            Quad(_glow,a.Outer-width,a.Outer+width,b.Outer+width,b.Outer-width,new Color(C.Core,fade));
        }
        if(_burstAge<C.BurstLife)
        {
            float t=_burstAge/C.BurstLife,r=C.BurstRadius*t,fade=D.Unit-t;
            Ring(_burstOrigin+Vector3.Up*C.GroundHeight,r,C.BurstWidth*fade,new Color(C.Gold,fade));
            for(int i=0;i<C.DustCount;i++)
            {
                Vector3 p=_burstOrigin+Vector3.Back.Rotated(Vector3.Up,Mathf.Tau*i/C.DustCount)*r+Vector3.Up*(C.GroundHeight+C.DustLift*Mathf.Sin(t*Mathf.Pi));
                Vector3 w=right*C.DustSize,h=Vector3.Up*C.DustSize*fade;
                Quad(_glow,p-w,p+h,p+w,p-h,new Color(C.Dust,fade*D.Half));
            }
        }
        if(_finishAge<C.FinishLife)
        {
            float t=_finishAge/C.FinishLife,fade=D.Unit-t;
            Vector3 side=Vector3.Up.Cross(_finishForward);
            Vector3 start=_finishOrigin+Vector3.Up*C.GroundHeight+_finishForward*C.FinishForward;
            Vector3 end=start+_finishForward*_finishRange;
            Quad(_glow,start-side*C.FinishWidth*fade,end-side*C.CoreWidth,end+side*C.CoreWidth,start+side*C.FinishWidth*fade,new Color(C.Red,fade));
            Quad(_glow,start,start+Vector3.Up*C.FinishHeight*fade,end+Vector3.Up*C.FinishHeight*fade,end,new Color(C.Gold,fade));
            Ring(end,_burstAge*C.BurstRadius,C.BurstWidth*fade,new Color(C.Gold,fade));
        }
        _glow.SurfaceEnd();
    }
    private void Ring(Vector3 p,float radius,float width,Color color)
    {
        for(int i=0;i<C.BurstSegments;i++)
        {
            Vector3 a=Vector3.Back.Rotated(Vector3.Up,Mathf.Tau*i/C.BurstSegments),b=Vector3.Back.Rotated(Vector3.Up,Mathf.Tau*(i+1)/C.BurstSegments);
            Quad(_glow,p+a*radius,p+b*radius,p+b*Mathf.Max(0,radius-width),p+a*Mathf.Max(0,radius-width),color);
        }
    }
    private static void Quad(ImmediateMesh mesh,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {
        mesh.SurfaceSetColor(color);mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(b);mesh.SurfaceAddVertex(c);
        mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(c);mesh.SurfaceAddVertex(d);
    }
}
