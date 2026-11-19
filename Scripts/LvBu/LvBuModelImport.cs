#if TOOLS
using Godot;

namespace LvBuBiography;

/// <summary>Preserves painted vertex colours in both editor and game imports.</summary>
[Tool]
public partial class LvBuModelImport : EditorScenePostImport
{
    public override GodotObject _PostImport(Node scene)
    {
        ApplyPaint(scene);
        return scene;
    }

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
