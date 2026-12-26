using Godot;

namespace LvBuBiography;

// 共享 VFX 基础材质与 ImmediateMesh 图元构建辅助，减少跨特效类的重复代码与同参材质实例。
internal static class VfxMeshBuilder
{
    private static StandardMaterial3D _sharedMixMaterial;
    private static StandardMaterial3D _sharedAddMaterial;

    // 获取共享的透明混合无光照顶点色材质（所有使用相同默认渲染状态的特效共用）。
    internal static StandardMaterial3D SharedMixMaterial
    {
        get
        {
            if (_sharedMixMaterial == null || !GodotObject.IsInstanceValid(_sharedMixMaterial))
            {
                _sharedMixMaterial = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    VertexColorUseAsAlbedo = true,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    BlendMode = BaseMaterial3D.BlendModeEnum.Mix,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled
                };
            }
            return _sharedMixMaterial;
        }
    }

    // 获取共享的叠加无光照顶点色材质（所有使用相同默认叠加状态的特效共用）。
    internal static StandardMaterial3D SharedAddMaterial
    {
        get
        {
            if (_sharedAddMaterial == null || !GodotObject.IsInstanceValid(_sharedAddMaterial))
            {
                _sharedAddMaterial = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    VertexColorUseAsAlbedo = true,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled
                };
            }
            return _sharedAddMaterial;
        }
    }

    // 向 ImmediateMesh 写入单个纯色四边形（双三角面，仅需一次 SurfaceSetColor）。
    internal static void Quad(ImmediateMesh mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        mesh.SurfaceSetColor(color);
        mesh.SurfaceAddVertex(a);
        mesh.SurfaceAddVertex(b);
        mesh.SurfaceAddVertex(c);
        mesh.SurfaceAddVertex(a);
        mesh.SurfaceAddVertex(c);
        mesh.SurfaceAddVertex(d);
    }

    // 向 ImmediateMesh 写入带独立顶点色的三角形。
    internal static void Tri(ImmediateMesh mesh, Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
    {
        mesh.SurfaceSetColor(ca); mesh.SurfaceAddVertex(a);
        mesh.SurfaceSetColor(cb); mesh.SurfaceAddVertex(b);
        mesh.SurfaceSetColor(cc); mesh.SurfaceAddVertex(c);
    }
}
