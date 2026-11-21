using Godot;
using System.Collections.Generic;
using C = LvBuBiography.LightningSlashSettings;

namespace LvBuBiography;

// 3D adaptation of effect/src/fx/melee/sword-slash.js and lightning/_lib.js:
// a tapering crescent plus a violet halo, blue channel and white branching core.
public partial class LightningSlash : Node3D
{
    public float PlaybackRate { get; set; } = 1;
    private record TrailPoint(Vector3 Inner,Vector3 Outer,float Born);
    private readonly List<TrailPoint> _trail=new();
    private readonly List<Vector3[]> _bolts=new();
    private readonly List<Vector3> _sparkVelocity=new();
    private readonly RandomNumberGenerator _random=new() {Seed=C.RandomSeed};
    private readonly ImmediateMesh _mesh=new();
    private StandardMaterial3D _material;
    private OmniLight3D _flash;
    private float _time,_born=-C.FxLife,_refresh;
    private Vector3 _impact;
    private bool _thunder;

    public override void _Ready()
    {
        _material=new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,BlendMode=BaseMaterial3D.BlendModeEnum.Add,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,NoDepthTest=false,AlbedoColor=Colors.White,
            EmissionEnabled=true,Emission=Colors.White,EmissionEnergyMultiplier=C.BoltEmission};
        AddChild(new MeshInstance3D {Mesh=_mesh,MaterialOverride=_material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        _flash=new OmniLight3D {LightColor=C.Electric,OmniRange=C.FlashRange,LightEnergy=0};AddChild(_flash);
    }
    public void AddTrail(Vector3 inner,Vector3 outer)
    {
        _trail.Add(new(inner,outer,_time));if(_trail.Count>C.TrailMax)_trail.RemoveAt(0);
    }
    public void Clear()
    {
        _trail.Clear();_bolts.Clear();_sparkVelocity.Clear();_born=_time-C.FxLife;
        _mesh.ClearSurfaces();_flash.LightEnergy=0;
    }
    public void Strike(Vector3 position,bool thunder)
    {
        _impact=position+Vector3.Up*C.ImpactHeight;_born=_time;_thunder=thunder;_refresh=0;_sparkVelocity.Clear();
        for(int i=0;i<C.SparkCount;i++)
        {
            float a=_random.Randf()*Mathf.Tau;
            _sparkVelocity.Add(new Vector3(Mathf.Cos(a),_random.Randf()+C.Half,Mathf.Sin(a))*_random.RandfRange(C.SparkSpeed*C.Half,C.SparkSpeed));
        }
        MakeBolts();
    }
    private void MakeBolts()
    {
        _bolts.Clear();
        if(!_thunder)return;
        var main=new Vector3[C.BoltSegments+1];
        for(int i=0;i<=C.BoltSegments;i++)
        {
            float t=(float)i/C.BoltSegments;
            var offset=i==0||i==C.BoltSegments?Vector3.Zero:new Vector3(_random.RandfRange(-C.BoltJitter,C.BoltJitter),0,_random.RandfRange(-C.BoltJitter,C.BoltJitter));
            main[i]=_impact+Vector3.Up*C.BoltHeight*t+offset;
        }
        _bolts.Add(main);
        for(int branch=0;branch<C.BranchCount;branch++)
        {
            var start=main[_random.RandiRange(1,C.BoltSegments-1)];var points=new Vector3[C.BranchCount+1];
            var direction=new Vector3(_random.RandfRange(-1,1),-1,_random.RandfRange(-1,1));
            for(int i=0;i<=C.BranchCount;i++)points[i]=start+direction*i*C.BoltJitter+new Vector3(_random.Randf()*C.BoltJitter,0,0);
            points[0]=start;_bolts.Add(points);
        }
    }
    public override void _Process(double delta)
    {
        float dt=(float)delta*PlaybackRate;_time+=dt;_refresh-=dt;
        float age=_time-_born,fade=Mathf.Clamp(1-age/C.FxLife,0,1);
        _trail.RemoveAll(p=>_time-p.Born>C.TrailLife);
        _flash.Position=_impact+Vector3.Up;_flash.LightEnergy=(_thunder?C.FlashEnergy:1)*fade*fade;
        if(_refresh<=0 && fade>0){MakeBolts();_refresh=C.BoltRefresh;}
        _mesh.ClearSurfaces();
        if(_trail.Count<2 && fade<=0)return;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,_material);
        for(int i=1;i<_trail.Count;i++)
        {
            var a=_trail[i-1];var b=_trail[i];float opacity=(1-(_time-a.Born)/C.TrailLife)*C.Half;
            Quad(a.Inner,a.Outer,b.Outer,b.Inner,new Color(C.Electric,opacity));
            Line(a.Outer,b.Outer,C.BoltWidth,new Color(C.Core,opacity*2));
        }
        if(fade>0)
        {
            foreach(var bolt in _bolts)
                for(int i=1;i<bolt.Length;i++)
                {
                    Line(bolt[i-1],bolt[i],C.HaloWidth,new Color(C.ElectricHalo,fade*C.Half));
                    Line(bolt[i-1],bolt[i],C.BoltWidth*2,new Color(C.Electric,fade));
                    Line(bolt[i-1],bolt[i],C.BoltWidth,new Color(C.Core,fade));
                }
            float radius=C.ImpactRingMax*(1-fade);
            for(int i=0;i<C.ImpactRingSegments;i++)
            {
                float a=i*Mathf.Tau/C.ImpactRingSegments,b=(i+1)*Mathf.Tau/C.ImpactRingSegments;
                Line(_impact+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*radius,_impact+new Vector3(Mathf.Sin(b),0,Mathf.Cos(b))*radius,C.BoltWidth,new Color(C.Electric,fade));
            }
            foreach(var velocity in _sparkVelocity)
            {
                var p=_impact+velocity*age-Vector3.Up*C.SparkGravity*age*age*C.Half;
                if(p.Y<0)continue;
                Line(p,p-velocity.Normalized()*C.SparkLength,C.BoltWidth*C.Half,new Color(C.Core,fade));
            }
        }
        _mesh.SurfaceEnd();
    }
    private void Line(Vector3 start,Vector3 end,float width,Color color)
    {
        Vector3 view=GetViewport().GetCamera3D().GlobalPosition-(start+end)*C.Half;
        Vector3 side=(end-start).Cross(view).Normalized()*width;
        Quad(start-side,start+side,end+side,end-side,color);
    }
    private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {
        _mesh.SurfaceSetColor(color);_mesh.SurfaceAddVertex(a);_mesh.SurfaceAddVertex(b);_mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(a);_mesh.SurfaceAddVertex(c);_mesh.SurfaceAddVertex(d);
    }
}
