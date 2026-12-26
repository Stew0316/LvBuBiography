using Godot;
using C = LvBuBiography.WeiYanTurnSlashFxSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// Circular smear, inner echo and closing flare follow effect/src/fx/melee/spin-slash.js.
public partial class WeiYanTurnSlashFx : Node3D
{
    private readonly ImmediateMesh _mesh = new();
    private StandardMaterial3D _material;
    private bool _hasGeometry;

    // 初始化魏延旋斩特效的即时网格与叠加发光材质。
    public override void _Ready()
    {
        TopLevel=true;GlobalTransform=Transform3D.Identity;
        _material=new StandardMaterial3D {
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,BlendMode=BaseMaterial3D.BlendModeEnum.Add,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,EmissionEnabled=true,
            Emission=C.EmissionTint,EmissionOperator=BaseMaterial3D.EmissionOperatorEnum.Multiply,EmissionEnergyMultiplier=C.Emission};
        AddChild(new MeshInstance3D {Mesh=_mesh,MaterialOverride=_material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    // 清空旋斩特效网格表面。
    public void Clear() { _mesh.ClearSurfaces(); _hasGeometry = false; }

    // 按旋斩动作阶段重绘环形刀光拖尾与命中收尾闪环（空闲时跳过无效清除）。
    public void Advance(CharacterActor actor)
    {
        var skill=actor.ActiveSkill;
        if(actor.IsDefeated || skill?.Id!=WeiYanSkillSettings.TurnSlashId)
        {
            if(_hasGeometry) Clear();
            return;
        }
        float phase=actor.ActionPhase;
        float sinceImpact=(phase-skill.ImpactPhase)*actor.GetSkillDuration(skill.Id);
        bool sweepActive=phase>skill.TrailStartPhase && phase<=skill.TrailEndPhase;
        bool flash=sinceImpact>=0 && sinceImpact<C.FlashLife;
        if(!sweepActive && !flash)
        {
            if(_hasGeometry) Clear();
            return;
        }
        _mesh.ClearSurfaces();
        _hasGeometry = true;
        float radius=actor.SkillRange(skill);
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,_material);
        if(sweepActive)
        {
            float progress=Mathf.SmoothStep(0,D.Unit,Mathf.Clamp((phase-skill.TrailStartPhase)/(skill.TrailEndPhase-skill.TrailStartPhase),0,D.Unit));
            float sweep=-Mathf.Tau*progress;
            float tail=Mathf.Min(-sweep,Mathf.DegToRad(C.TailDegrees));
            Vector3 center=actor.GlobalPosition+Vector3.Up*C.SlashHeight;
            float start=actor.Heading+C.StartAngle+sweep+tail;
            Arc(center,radius,C.Width,start,-tail,C.Body,true);
            Arc(center,radius,C.CoreWidth,start,-tail,C.Core,true);
            Arc(center,radius*C.EchoScale,C.CoreWidth,start,-tail,new Color(C.Body,C.EchoOpacity),true);
        }
        if(flash)
        {
            float fade=D.Unit-sinceImpact/C.FlashLife;
            Arc(actor.GlobalPosition+Vector3.Up*C.SlashHeight,radius,C.Width*fade,0,Mathf.Tau,new Color(C.Body,fade),false);
        }
        _mesh.SurfaceEnd();
    }

    // 绘制指定起止角度的水平弧形刀光条带并支持首尾渐细。
    private void Arc(Vector3 center,float radius,float width,float start,float angle,Color color,bool taper)
    {
        if(Mathf.IsZeroApprox(angle))return;
        for(int i=0;i<C.Segments;i++)
        {
            float u=(float)i/C.Segments,v=(float)(i+1)/C.Segments;
            Vector3 a=Vector3.Back.Rotated(Vector3.Up,start+angle*u),b=Vector3.Back.Rotated(Vector3.Up,start+angle*v);
            float wa=width*(taper?Mathf.Sin(Mathf.Pi*u):D.Unit),wb=width*(taper?Mathf.Sin(Mathf.Pi*v):D.Unit);
            Quad(center+a*radius,center+b*radius,center+b*(radius-wb),center+a*(radius-wa),color);
        }
    }

    // 向旋斩即时网格写入一个彩色四边形（委托共享特效网格工具）。
    private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)=>VfxMeshBuilder.Quad(_mesh,a,b,c,d,color);
}
