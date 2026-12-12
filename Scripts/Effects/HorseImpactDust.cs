using Godot;
using System.Collections.Generic;
using C=LvBuBiography.HorseImpactDustSettings;

namespace LvBuBiography;

// The expanding low dust puffs follow effect/src/fx/impacts/blunt-hit.js.
// Keep each burst at its world contact while the horse runs on.
public partial class HorseImpactDust : MeshInstance3D
{
    private sealed class Burst { public Vector3 Center,Forward; public float Age,Scale; }
    private readonly List<Burst> _bursts=new();
    private readonly ImmediateMesh _dust=new();
    public override void _Ready()
    {
        TopLevel=true;
        GlobalTransform=Transform3D.Identity;
        Mesh=_dust;
        CastShadow=ShadowCastingSetting.Off;
        MaterialOverride=new StandardMaterial3D {
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled };
    }
    internal void Clear()
    {
        _bursts.Clear();_dust.ClearSurfaces();
    }
    internal void Emit(Vector3 center,Vector3 forward,bool heavy)
    {
        if(_bursts.Count>=C.MaxBursts)_bursts.RemoveAt(0);
        _bursts.Add(new Burst {Center=center,Forward=forward,Scale=heavy?CharacterDefaults.Unit:C.TrotScale});
        DrawDust();
    }
    internal void Advance(float elapsed)
    {
        if(_bursts.Count==0)return;
        foreach(var burst in _bursts)burst.Age+=elapsed;
        _bursts.RemoveAll(b=>b.Age>=C.Lifetime);
        DrawDust();
    }
    private void DrawDust()
    {
        _dust.ClearSurfaces();
        if(_bursts.Count==0)return;
        var view=GetViewport().GetCamera3D()?.GlobalBasis??Basis.Identity;
        _dust.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        foreach(var burst in _bursts)
        {
            float t=burst.Age/C.Lifetime,fade=1-t;
            Vector3 side=Vector3.Up.Cross(burst.Forward);
            for(int i=0;i<C.Puffs;i++)
            {
                float angle=Mathf.Tau*i/C.Puffs,variation=1+C.Variation*Mathf.Sin(i*C.Phase);
                float spread=C.Spread*(1-fade*fade)*variation;
                Vector3 local=side*Mathf.Cos(angle)*spread+
                    burst.Forward*(Mathf.Sin(angle)*spread*C.Flatten+C.Drift*t)+
                    Vector3.Up*(C.GroundOffset+C.Lift*t*variation);
                var center=burst.Center+local*burst.Scale;
                float radius=(C.Radius+C.Growth*t)*burst.Scale*variation;
                var tint=C.Shadow.Lerp(C.Sand,Mathf.Abs(Mathf.Sin(i*C.Phase)));
                var edge=center+view.X*radius;
                for(int j=1;j<=C.Segments;j++)
                {
                    float a=Mathf.Tau*j/C.Segments;
                    var next=center+(view.X*Mathf.Cos(a)+view.Y*(Mathf.Sin(a)*C.Flatten))*radius;
                    _dust.SurfaceSetColor(new Color(tint,C.Opacity*fade*fade));
                    _dust.SurfaceAddVertex(center);
                    _dust.SurfaceSetColor(new Color(tint,0));
                    _dust.SurfaceAddVertex(edge);_dust.SurfaceAddVertex(next);
                    edge=next;
                }
            }
        }
        _dust.SurfaceEnd();
    }
}
