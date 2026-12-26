using Godot;
using C=LvBuBiography.WarGodAuraSettings;
namespace LvBuBiography;

// Two depth-separated views of a black flame arch with an open center.
// WarGodAura draws the orbiting crimson arcs separately in world space.
public partial class WarGodEnergyShell : Node3D
{
    private static ArrayMesh _sharedMesh;
    private ShaderMaterial _material;
    private Basis _lastCameraBasis;
    private bool _hasCameraBasis;

    // 初始化武神火焰能量壳静态共享网格与着色器材质。
    public override void _Ready()
    {
        _material=new ShaderMaterial {Shader=GD.Load<Shader>(C.ShaderPath)};
        _material.SetShaderParameter(C.SizeParameter,new Vector2(C.AuraWidth,C.AuraHeight));
        _material.SetShaderParameter(C.DepthParameter,new Vector2(C.AuraBackDepth,C.AuraFrontDepth));
        if(_sharedMesh==null || !GodotObject.IsInstanceValid(_sharedMesh))
        {
            var st=new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            for(int layer=0;layer<C.AuraLayers;layer++)
            {
                st.SetColor(new Color(layer,1,1,1));
                Add(st,0,0);Add(st,1,0);Add(st,1,1);
                Add(st,0,0);Add(st,1,1);Add(st,0,1);
            }
            _sharedMesh=st.Commit();
        }
        AddChild(new MeshInstance3D {Mesh=_sharedMesh,MaterialOverride=_material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb=new Aabb(C.AuraBoundsOrigin,C.AuraBoundsSize)});
        Visible=false;
    }
    // 添加带 UV 的静态面片顶点。
    private static void Add(SurfaceTool st,float x,float y)
    {
        st.SetUV(new Vector2(x,y));
        st.AddVertex(new Vector3(x,y,0));
    }
    // 推进火焰时钟、强度与倾斜参数并按需同步相机基向量。
    public void Advance(float clock,float intensity,Vector3 origin,Vector3 lean)
    {
        Position=origin;Visible=intensity>0;
        if(!Visible)return;
        _material.SetShaderParameter(C.ClockParameter,clock);
        _material.SetShaderParameter(C.IntensityParameter,intensity);
        _material.SetShaderParameter(C.LeanParameter,lean);
        UpdateView();
    }
    // 暂停时旋转镜头仍需更新面片朝向，且仅在相机朝向变化时上传 Uniform。
    public override void _Process(double delta)
    {
        if(Visible)UpdateView();
    }
    // 按相机全局基向量更新能量壳朝向参数（未变化时跳过上传）。
    private void UpdateView()
    {
        Basis basis=GetViewport().GetCamera3D()?.GlobalBasis??Basis.Identity;
        if(_hasCameraBasis && basis.IsEqualApprox(_lastCameraBasis))return;
        _lastCameraBasis=basis;_hasCameraBasis=true;
        _material.SetShaderParameter(C.CameraRightParameter,basis.X);
        _material.SetShaderParameter(C.CameraUpParameter,basis.Y);
        _material.SetShaderParameter(C.CameraDepthParameter,basis.Z);
    }
    // 隐藏能量壳并重置朝向缓存。
    public void Clear(){Visible=false;_hasCameraBasis=false;}
}
