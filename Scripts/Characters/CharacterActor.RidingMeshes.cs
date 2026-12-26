using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using T=LvBuBiography.MountTransitionSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    private readonly Dictionary<MeshInstance3D,Mesh> _ridingOriginalMeshes=new();
    private static readonly ConditionalWeakTable<Mesh,ArrayMesh> RidingSeparatedMeshes=new();

    // 骑乘或倒地前拆分披风与腿部之间的跨接三角面，按骨骼绑定表预先建表避免内层字符串分配。
    private void PrepareRidingMeshSeams()
    {
        foreach(var instance in Visual.FindChildren(HorseRunSettings.DescendantPattern,nameof(MeshInstance3D),true,false).OfType<MeshInstance3D>())
        {
            if(!T.RidingSeamMeshes.Contains(instance.Name.ToString()) || instance.Skin==null || instance.Mesh is not ArrayMesh source)continue;
            if(!RidingSeparatedMeshes.TryGetValue(source,out var separated))
            {
                int bindCount=instance.Skin.GetBindCount();
                var isCapeBind=new bool[bindCount];
                var isLegBind=new bool[bindCount];
                for(int b=0;b<bindCount;b++)
                {
                    var name=instance.Skin.GetBindName(b).ToString();
                    if(name.Length==0)name=Skeleton.GetBoneName(instance.Skin.GetBindBone(b)).ToString();
                    isCapeBind[b]=name.StartsWith(T.CapeBonePrefix);
                    isLegBind[b]=name.StartsWith(T.ThighBonePrefix) || name.StartsWith(T.ShinBonePrefix) || name.StartsWith(T.FootBonePrefix);
                }
                separated=new ArrayMesh();
                for(int surface=0;surface<source.GetSurfaceCount();surface++)
                {
                    var arrays=source.SurfaceGetArrays(surface);
                    var bones=arrays[(int)Mesh.ArrayType.Bones].AsInt32Array();
                    var weights=arrays[(int)Mesh.ArrayType.Weights].AsFloat32Array();
                    int count=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
                    if(count==0)continue;
                    int influences=weights.Length/count;
                    var cape=new bool[count];var leg=new bool[count];
                    for(int vertex=0;vertex<count;vertex++)
                    {
                        float capeWeight=0,legWeight=0;
                        for(int influence=0;influence<influences;influence++)
                        {
                            int offset=vertex*influences+influence;
                            int bind=bones[offset];
                            if((uint)bind>=(uint)bindCount)continue;
                            if(isCapeBind[bind])capeWeight+=weights[offset];
                            if(isLegBind[bind])legWeight+=weights[offset];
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
                RidingSeparatedMeshes.AddOrUpdate(source,separated);
            }
            _ridingOriginalMeshes[instance]=source;instance.Mesh=separated;
        }
    }
    // 还原骑乘或倒地前替换的网格引用。
    private void RestoreRidingMeshSeams()
    {
        foreach(var pair in _ridingOriginalMeshes)
            if(GodotObject.IsInstanceValid(pair.Key))pair.Key.Mesh=pair.Value;
        _ridingOriginalMeshes.Clear();
    }
}
