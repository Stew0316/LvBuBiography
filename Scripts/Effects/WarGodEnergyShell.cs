using Godot;
using C=LvBuBiography.WarGodAuraSettings;
namespace LvBuBiography;

// Two depth-separated views of one luminous flame arch with an open center.
// The rear carries the yellow rim and dark-gold flecks; the front lightly wraps the actor.
public partial class WarGodEnergyShell : Node3D
{
    private ShaderMaterial _material;
    public override void _Ready()
    {
        _material=new ShaderMaterial {Shader=GD.Load<Shader>(C.ShaderPath)};
        _material.SetShaderParameter(C.SizeParameter,new Vector2(C.AuraWidth,C.AuraHeight));
        _material.SetShaderParameter(C.DepthParameter,new Vector2(C.AuraBackDepth,C.AuraFrontDepth));
        var mesh=new ImmediateMesh();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,_material);
        for(int layer=0;layer<C.AuraLayers;layer++)
        {
            mesh.SurfaceSetColor(new Color(layer,1,1,1));
            Add(mesh,0,0);Add(mesh,1,0);Add(mesh,1,1);
            Add(mesh,0,0);Add(mesh,1,1);Add(mesh,0,1);
        }
        mesh.SurfaceEnd();
        AddChild(new MeshInstance3D {Mesh=mesh,MaterialOverride=_material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb=new Aabb(C.AuraBoundsOrigin,C.AuraBoundsSize)});
        Visible=false;
    }
    private static void Add(ImmediateMesh mesh,float x,float y)
    {
        mesh.SurfaceSetUV(new Vector2(x,y));
        mesh.SurfaceAddVertex(new Vector3(x,y,0));
    }
    public void Advance(float clock,float intensity,Vector3 origin,Vector3 lean)
    {
        Position=origin;Visible=intensity>0;
        _material.SetShaderParameter(C.ClockParameter,clock);
        _material.SetShaderParameter(C.IntensityParameter,intensity);
        _material.SetShaderParameter(C.LeanParameter,lean);
        UpdateView();
    }
    // Orbiting a paused scene must still face the camera without advancing the flame clock.
    public override void _Process(double delta)
    {
        if(Visible)UpdateView();
    }
    private void UpdateView()
    {
        Basis basis=GetViewport().GetCamera3D()?.GlobalBasis??Basis.Identity;
        _material.SetShaderParameter(C.CameraRightParameter,basis.X);
        _material.SetShaderParameter(C.CameraUpParameter,basis.Y);
        _material.SetShaderParameter(C.CameraDepthParameter,basis.Z);
    }
    public void Clear()=>Visible=false;
}
