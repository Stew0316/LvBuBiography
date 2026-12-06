using Godot;
using System.Collections.Generic;
using System.Linq;
using T=LvBuBiography.MountTransitionSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    private readonly Dictionary<MeshInstance3D,Mesh> _ridingOriginalMeshes=new();
    private readonly Dictionary<Mesh,ArrayMesh> _ridingSeparatedMeshes=new();

    // The source outfit joins a few cape-border faces to the legs. They are almost
    // invisible standing, but stretch into long spikes during the leg swing.
    // Split those bridges for riding, leaving the source outfit untouched.
    private void PrepareRidingMeshSeams()
    {
        foreach(var instance in Visual.FindChildren(HorseRunSettings.DescendantPattern,nameof(MeshInstance3D),true,false).OfType<MeshInstance3D>())
        {
            if(!T.RidingSeamMeshes.Contains(instance.Name.ToString()) || instance.Skin==null || instance.Mesh is not ArrayMesh source)continue;
            if(!_ridingSeparatedMeshes.TryGetValue(source,out var separated))
            {
                separated=new ArrayMesh();
                for(int surface=0;surface<source.GetSurfaceCount();surface++)
                {
                    var arrays=source.SurfaceGetArrays(surface);
                    var bones=arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
                    var weights=arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
                    int count=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
                    int influences=weights.Length/count;
                    var cape=new bool[count];var leg=new bool[count];
                    for(int vertex=0;vertex<count;vertex++)
                    {
                        float capeWeight=0,legWeight=0;
                        for(int influence=0;influence<influences;influence++)
                        {
                            int offset=vertex*influences+influence;
                            var name=instance.Skin.GetBindName(bones[offset]).ToString();
                            if(name.Length==0)name=Skeleton.GetBoneName(instance.Skin.GetBindBone(bones[offset])).ToString();
                            if(name.StartsWith(T.CapeBonePrefix))capeWeight+=weights[offset];
                            if(name.StartsWith(T.ThighBonePrefix) || name.StartsWith(T.ShinBonePrefix) || name.StartsWith(T.FootBonePrefix))legWeight+=weights[offset];
                        }
                        cape[vertex]=capeWeight>=T.SeamOwnershipWeight;
                        leg[vertex]=legWeight>=T.SeamOwnershipWeight;
                    }
                    var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
                    var kept=new List<int>(indices.Length);
                    for(int index=0;index<indices.Length;index+=3)
                    {
                        int a=indices[index],b=indices[index+1],c=indices[index+2];
                        if((cape[a] || cape[b] || cape[c]) && (leg[a] || leg[b] || leg[c]))continue;
                        kept.Add(a);kept.Add(b);kept.Add(c);
                    }
                    arrays[(int)Mesh.ArrayType.Index]=kept.ToArray();
                    separated.AddSurfaceFromArrays(source.SurfaceGetPrimitiveType(surface),arrays,source.SurfaceGetBlendShapeArrays(surface),flags:source.SurfaceGetFormat(surface)&Mesh.ArrayFormat.FlagUse8BoneWeights);
                    separated.SurfaceSetMaterial(surface,source.SurfaceGetMaterial(surface));
                }
                _ridingSeparatedMeshes[source]=separated;
            }
            _ridingOriginalMeshes[instance]=source;instance.Mesh=separated;
        }
    }
    private void RestoreRidingMeshSeams()
    {
        foreach(var pair in _ridingOriginalMeshes)
            if(GodotObject.IsInstanceValid(pair.Key))pair.Key.Mesh=pair.Value;
        _ridingOriginalMeshes.Clear();
    }
}
