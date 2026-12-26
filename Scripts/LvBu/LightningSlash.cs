using Godot;
using System.Collections.Generic;
using C = LvBuBiography.LightningSlashSettings;

namespace LvBuBiography;

// 3D adaptation of effect/src/fx/melee/sword-slash.js and lightning/_lib.js:
// a tapering crescent plus a violet halo, blue channel and white branching core.
public partial class LightningSlash : Node3D
{
    public float PlaybackRate { get; set; } = CharacterDefaults.Unit;
    private readonly record struct TrailPoint(Vector3 Inner,Vector3 Outer,float Born);
    private bool _hasGeometry;
    private readonly List<TrailPoint> _trail=new();
    private readonly List<Vector3[]> _bolts=new();
    private readonly List<Vector3> _sparkVelocity=new();
    private readonly RandomNumberGenerator _random=new() {Seed=C.RandomSeed};
    private readonly ImmediateMesh _mesh=new();
    private StandardMaterial3D _material;
    private OmniLight3D _flash;
    private float _time,_born=-C.FxLife,_refresh;
    private Vector3 _impact;
    private bool _thunder, _showImpactRing;

    // 初始化斩击与闪电特效的无光照发光材质、动态网格和闪光灯。
    public override void _Ready()
    {
        _material=new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,VertexColorUseAsAlbedo=true,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,BlendMode=BaseMaterial3D.BlendModeEnum.Add,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,NoDepthTest=false,AlbedoColor=C.VertexTint,
            EmissionEnabled=true,Emission=C.VertexTint,EmissionEnergyMultiplier=C.BoltEmission};
        AddChild(new MeshInstance3D {Mesh=_mesh,MaterialOverride=_material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        _flash=new OmniLight3D {LightColor=C.Electric,OmniRange=C.FlashRange,LightEnergy=0};AddChild(_flash);
    }
    // 追加一对武器内外缘采样点以绘制斩击拖尾。
    public void AddTrail(Vector3 inner,Vector3 outer)
    {
        _trail.Add(new(inner,outer,_time));if(_trail.Count>C.TrailMax)_trail.RemoveAt(0);
    }
    // 清空当前所有拖尾、闪电、火花网格并熄灭闪光灯。
    public void Clear()
    {
        _trail.Clear();_bolts.Clear();_sparkVelocity.Clear();_born=_time-C.FxLife;
        _mesh.ClearSurfaces();_flash.LightEnergy=0;
    }
    // 在命中位置触发斩击或雷电落点特效、火花与冲击环。
    public void Strike(Vector3 position,bool thunder,bool showImpactRing=C.DefaultShowImpactRing)
    {
        _impact=position+Vector3.Up*C.ImpactHeight;_born=_time;_thunder=thunder;_refresh=0;_sparkVelocity.Clear();
        _showImpactRing=showImpactRing;
        for(int i=0;i<C.SparkCount;i++)
        {
            float a=_random.Randf()*Mathf.Tau;
            _sparkVelocity.Add(new Vector3(Mathf.Cos(a),_random.Randf()+C.SparkVerticalBias,Mathf.Sin(a))*_random.RandfRange(C.SparkSpeed*C.SparkMinimumSpeedMultiplier,C.SparkSpeed));
        }
        MakeBolts();
    }
    // 重新随机生成主闪电通道及其分支折线顶点。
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
            var direction=new Vector3(_random.RandfRange(-C.BranchSpread,C.BranchSpread),C.BranchFall,_random.RandfRange(-C.BranchSpread,C.BranchSpread));
            for(int i=0;i<=C.BranchCount;i++)points[i]=start+direction*i*C.BoltJitter+new Vector3(_random.Randf()*C.BoltJitter,0,0);
            points[0]=start;_bolts.Add(points);
        }
    }
    // 每帧更新武器拖尾网格、闪电分支与落点火花，跨招式采样自动断带不连线。
    public override void _Process(double delta)
    {
        float dt=(float)delta*PlaybackRate;_time+=dt;_refresh-=dt;
        float age=_time-_born,fade=Mathf.Clamp(1-age/C.FxLife,0,1);
        for(int i=_trail.Count-1;i>=0;i--)if(_time-_trail[i].Born>C.TrailLife)_trail.RemoveAt(i);
        _flash.Position=_impact+Vector3.Up*C.FlashHeight;_flash.LightEnergy=(_thunder?C.FlashEnergy:C.BasicFlashEnergy)*fade*fade;
        if(_refresh<=0 && fade>0){MakeBolts();_refresh=C.BoltRefresh;}
        if(_trail.Count<2 && fade<=0)
        {
            if(_hasGeometry){_mesh.ClearSurfaces();_hasGeometry=false;}
            return;
        }
        _mesh.ClearSurfaces();
        _hasGeometry=true;
        var camera=GetViewport()?.GetCamera3D();
        Vector3 camPos=camera!=null?camera.GlobalPosition:_impact+Vector3.Up*C.BoltHeight+Vector3.Back;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        for(int i=1;i<_trail.Count;i++)
        {
            var a=_trail[i-1];var b=_trail[i];
            if(b.Born-a.Born>C.TrailBreakGap)continue;
            float opacity=(1-(_time-a.Born)/C.TrailLife)*C.TrailOpacityMultiplier;
            Quad(a.Inner,a.Outer,b.Outer,b.Inner,new Color(C.Electric,opacity));
            Line(a.Outer,b.Outer,C.BoltWidth,new Color(C.Core,opacity*C.TrailCoreOpacityMultiplier),camPos);
        }
        if(fade>0)
        {
            foreach(var bolt in _bolts)
                for(int i=1;i<bolt.Length;i++)
                {
                    Line(bolt[i-1],bolt[i],C.HaloWidth,new Color(C.ElectricHalo,fade*C.HaloOpacityMultiplier),camPos);
                    Line(bolt[i-1],bolt[i],C.BoltWidth*C.ChannelWidthMultiplier,new Color(C.Electric,fade),camPos);
                    Line(bolt[i-1],bolt[i],C.BoltWidth,new Color(C.Core,fade),camPos);
                }
            if(_showImpactRing)
            {
                float radius=C.ImpactRingMax*(1-fade);
                Vector3 prev=_impact+new Vector3(0,0,radius);
                for(int i=1;i<=C.ImpactRingSegments;i++)
                {
                    float b=i*Mathf.Tau/C.ImpactRingSegments;
                    Vector3 curr=_impact+new Vector3(Mathf.Sin(b),0,Mathf.Cos(b))*radius;
                    Line(prev,curr,C.BoltWidth,new Color(C.Electric,fade),camPos);
                    prev=curr;
                }
            }
            foreach(var velocity in _sparkVelocity)
            {
                var p=_impact+velocity*age-Vector3.Up*C.SparkGravity*age*age*C.Half;
                if(p.Y<0)continue;
                Line(p,p-velocity.Normalized()*C.SparkLength,C.BoltWidth*C.SparkWidthMultiplier,new Color(C.Core,fade),camPos);
            }
        }
        _mesh.SurfaceEnd();
    }
    // 沿面向相机的方向绘制带状线段。
    private void Line(Vector3 start,Vector3 end,float width,Color color,Vector3 camPos)
    {
        Vector3 view=camPos-(start+end)*C.Half;
        Vector3 cross=(end-start).Cross(view);
        if(cross.LengthSquared()<=1e-6f)return;
        Vector3 side=cross.Normalized()*width;
        Quad(start-side,start+side,end+side,end-side,color);
    }
    // 向动态网格写入一个带顶点颜色的四边形面片。
    private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {
        _mesh.SurfaceSetColor(color);_mesh.SurfaceAddVertex(a);_mesh.SurfaceAddVertex(b);_mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(a);_mesh.SurfaceAddVertex(c);_mesh.SurfaceAddVertex(d);
    }
}
