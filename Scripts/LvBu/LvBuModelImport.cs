#if TOOLS
using Godot;

namespace LvBuBiography;

/// <summary>Preserves painted vertex colours in both editor and game imports.</summary>
[Tool]
public partial class LvBuModelImport : EditorScenePostImport
{
    // 模型导入后遍历节点树，启用含顶点色网格的顶点色漫反射。
    public override GodotObject _PostImport(Node scene)
    {
        ApplyPaint(scene);
        return scene;
    }

    // 递归检查网格表面格式并为带顶点色的材质开启顶点色着色。
    private static void ApplyPaint(Node node)
    {
        if (node is MeshInstance3D instance && instance.Mesh is ArrayMesh mesh)
        {
            for (int surface = 0; surface < mesh.GetSurfaceCount(); surface++)
            {
                if ((mesh.SurfaceGetFormat(surface) & Mesh.ArrayFormat.FormatColor) == 0)
                    continue;
                if (mesh.SurfaceGetMaterial(surface) is BaseMaterial3D material)
                    material.VertexColorUseAsAlbedo = true;
            }
        }
        foreach (Node child in node.GetChildren())
            ApplyPaint(child);
    }
}
#endif
