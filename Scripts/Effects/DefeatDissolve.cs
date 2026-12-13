using Godot;
using System.Collections.Generic;
using System.Linq;
using C=LvBuBiography.DefeatSettings;

namespace LvBuBiography;

// 参考 effect 中的溶解边缘和冰晶色阶。人物部件共享世界空间进度，不改原始材质。
internal sealed class DefeatDissolve
{
    private readonly List<(MeshInstance3D Mesh,int Index,Material Original)> _surfaces=new();
    private readonly Dictionary<Material,ShaderMaterial> _shaders=new();
    private readonly bool _burning;
    private ShaderMaterial _fire;
    private OmniLight3D _glow;
    private readonly ImmediateMesh _mesh=new();
    private readonly MeshInstance3D _particles;
    private readonly record struct Particle(float Born,Vector3 Origin,Vector3 Drift,float Size,bool Bright);
    private readonly Particle[] _seeds=new Particle[C.Flakes];

    // 克隆显示所需的颜色和纹理，记录每一层的原始覆盖材质。
    internal DefeatDissolve(CharacterActor actor)
    {
        _burning=actor.Definition.Defeat==DefeatStyle.Flame;
        Vector3 center=actor.IsMounted?actor.SeatedPelvis:actor.CombatOrigin;
        Vector3 forward=Vector3.Back.Rotated(Vector3.Up,actor.Heading);
        var shader=GD.Load<Shader>(C.ShaderPath);
        var parts=actor.BodyMeshes.Values.Concat(actor.OutfitMeshes).Concat(actor.HeadgearMeshes).Concat(actor.WeaponMeshes);
        foreach(var mesh in parts)
        {
            if(!mesh.IsVisibleInTree() || mesh.Mesh==null)continue;
            for(int i=0;i<mesh.Mesh.GetSurfaceCount();i++)
            {
                var original=mesh.GetActiveMaterial(i);
                if(original==null)continue;
                if(!_shaders.TryGetValue(original,out var dissolve))
                {
                    dissolve=new ShaderMaterial{Shader=shader};
                    if(original is BaseMaterial3D source)
                    {
                        if(source.AlbedoTexture!=null)dissolve.SetShaderParameter(C.Albedo,source.AlbedoTexture);
                        dissolve.SetShaderParameter(C.Tint,source.AlbedoColor);
                    }
                    dissolve.SetShaderParameter(C.Burning,_burning);
                    dissolve.SetShaderParameter(C.Center,center);
                    dissolve.SetShaderParameter(C.Forward,forward);
                    _shaders.Add(original,dissolve);
                }
                _surfaces.Add((mesh,i,mesh.GetSurfaceOverrideMaterial(i)));
                mesh.SetSurfaceOverrideMaterial(i,dissolve);
            }
        }
        _particles=new MeshInstance3D{Name=_burning?C.Embers:C.IceParticles,Mesh=_mesh,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo=true,Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode=BaseMaterial3D.BlendModeEnum.Add,CullMode=BaseMaterial3D.CullModeEnum.Disabled}};
        actor.AddChild(_particles);
        _particles.GlobalPosition=center;
        SeedParticles(forward);
        if(_burning)CreateFire(forward);
    }

    // 沿倒地身体铺设多簇火舌，同批绘制，随燃烧边界逐步熄灭。
    private void CreateFire(Vector3 forward)
    {
        _fire=new ShaderMaterial{Shader=GD.Load<Shader>(C.FlameShader)};
        var flames=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData=true,Mesh=new QuadMesh{Size=Vector2.One},InstanceCount=C.FlameCount};
        using var random=new RandomNumberGenerator{Seed=C.Seed};
        var right=forward.Cross(Vector3.Up);
        for(int i=0;i<C.FlameCount;i++)
        {
            float u=(i+random.Randf())/C.FlameCount;
            var root=forward*(Mathf.Lerp(C.Heel,C.Crown,u)+random.RandfRange(-C.FlameJitter,C.FlameJitter))
                +right*random.RandfRange(-C.FlameWidth,C.FlameWidth)+Vector3.Up*random.RandfRange(C.FlameBase,C.FlameLift);
            flames.SetInstanceTransform(i,new Transform3D(Basis.Identity,root));
            flames.SetInstanceCustomData(i,new Color(u,random.Randf(),random.Randf(),random.Randf()));
        }
        _particles.AddChild(new MultiMeshInstance3D{Name=C.Flames,Multimesh=flames,MaterialOverride=_fire,
            ExtraCullMargin=C.FireRange,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        _glow=new OmniLight3D{LightColor=C.Firelight,LightEnergy=0,OmniRange=C.FireRange,
            Position=Vector3.Up*C.FireLift,ShadowEnabled=false};
        _particles.AddChild(_glow);
    }

    // 根据消融方向分配粒子的出生时间和飘散轨迹，暂停与慢放使用同一时间轴。
    private void SeedParticles(Vector3 forward)
    {
        using var random=new RandomNumberGenerator{Seed=C.Seed};
        var right=forward.Cross(Vector3.Up);
        for(int i=0;i<_seeds.Length;i++)
        {
            float t=random.Randf();
            var origin=forward*(Mathf.Lerp(C.Heel,C.Crown,t)+random.RandfRange(-C.Spread,C.Spread))
                +right*random.RandfRange(-C.Width,C.Width)+Vector3.Up*random.RandfRange(0,C.Height);
            var drift=right*random.RandfRange(-C.Drift,C.Drift)+Vector3.Up*random.RandfRange(C.Height,C.Rise);
            _seeds[i]=new(Mathf.Lerp(C.FirstFlake,C.LastFlake,t)*C.Duration,origin,drift,
                random.RandfRange(C.MinSize,C.MaxSize),i%C.SparkInterval==0);
        }
    }

    // 同步角色材质、火光与余烬或冰晶，在身体消失后继续淡出。
    internal void Advance(float time)
    {
        float progress=Mathf.Clamp(time/C.Duration,0,1);
        foreach(var material in _shaders.Values)material.SetShaderParameter(C.Progress,progress);
        if(_burning)
        {
            _fire.SetShaderParameter(C.Clock,time);
            _fire.SetShaderParameter(C.Progress,progress);
            float intensity=Mathf.SmoothStep(0,C.LightIn,progress)*(1-Mathf.SmoothStep(C.LightOut,1,progress));
            _glow.LightEnergy=C.FireEnergy*intensity*(1+C.FirePulse*Mathf.Sin(time*C.PulseRate));
        }
        _mesh.ClearSurfaces();
        var camera=_particles.GetViewport().GetCamera3D();
        if(camera==null)return;
        var axes=camera.GlobalBasis;
        bool drawing=false;
        foreach(var seed in _seeds)
        {
            float t=(time-seed.Born)/C.ParticleLife;
            if(t<=0 || t>=1)continue;
            if(!drawing){_mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);drawing=true;}
            var position=seed.Origin+seed.Drift*t-Vector3.Up*(C.SinkDepth*t*t);
            float size=seed.Size*Mathf.Sin(Mathf.Pi*t);
            if(_burning)
            {
                position+=Vector3.Up*seed.Drift.Y*t*(C.SparkRise-1);
                _mesh.SurfaceSetColor(new Color(seed.Bright?C.Spark:C.Coal,1-t*t));
                Diamond(position,axes.X*size*C.SparkThickness,axes.Y*size*C.SparkLength);
                continue;
            }
            _mesh.SurfaceSetColor(new Color(seed.Bright?C.Snow:C.Ice,1-t*t));
            if(seed.Bright)
            {
                Diamond(position,axes.X*size*C.SparkWidth,axes.Y*size*C.SparkScale);
                Diamond(position,axes.X*size*C.SparkScale,axes.Y*size*C.SparkWidth);
            }
            else Diamond(position,axes.X*size,axes.Y*size);
        }
        if(drawing)_mesh.SurfaceEnd();
    }

    // 绘制始终面向镜头的冰晶和火星。
    private void Diamond(Vector3 p,Vector3 x,Vector3 y)
    {
        _mesh.SurfaceAddVertex(p+x);_mesh.SurfaceAddVertex(p+y);_mesh.SurfaceAddVertex(p-x);
        _mesh.SurfaceAddVertex(p-x);_mesh.SurfaceAddVertex(p-y);_mesh.SurfaceAddVertex(p+x);
    }

    // 还原受影响的网格，并移除粒子、火焰和光源。
    internal void Clear()
    {
        foreach(var (mesh,index,original) in _surfaces)
            if(GodotObject.IsInstanceValid(mesh))mesh.SetSurfaceOverrideMaterial(index,original);
        _particles.Free();
    }
}
