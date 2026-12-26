using Godot;
using System.Collections.Generic;
using System.Linq;
using C = LvBuBiography.DefeatSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 参考 effect 中的火焰、冰霜与水体色阶（water/_lib.js, ripples.js, splash.js, bubbles.js）。人物部件共享世界空间进度，不改原始材质。
internal sealed class DefeatDissolve
{
    private static Shader _dissolveShader, _flameShader, _waterPoolShader;
    private static ArrayMesh _sharedDiamondMesh;
    private readonly List<(MeshInstance3D Mesh, int Index, Material Original)> _surfaces = new();
    private readonly Dictionary<Material, ShaderMaterial> _shaders = new();
    private readonly DefeatStyle _style;
    private ShaderMaterial _fire, _waterPool;
    private OmniLight3D _glow;
    private readonly MeshInstance3D _particles;
    private readonly MultiMesh _flakeMultiMesh;
    private readonly float[] _flakeBuffer = new float[C.Flakes * 2 * MultiMeshUtils.TransformColorStride];
    private readonly record struct Particle(float Born, Vector3 Origin, Vector3 Drift, float Size, bool Bright, float Phase);
    private readonly Particle[] _seeds = new Particle[C.Flakes];

    // 预加载战败消融着色器与共享菱形粒子网格，消除首次击倒武将时的磁盘与编译卡顿。
    internal static void PreloadAssets()
    {
        _dissolveShader ??= GD.Load<Shader>(C.ShaderPath);
        _flameShader ??= GD.Load<Shader>(C.FlameShader);
        _waterPoolShader ??= GD.Load<Shader>(C.WaterPoolShader);
        _sharedDiamondMesh ??= BuildDiamondMesh();
    }

    // 构建单位尺寸 XY 平面菱形粒子网格，供 MultiMesh 实例批量复用。
    private static ArrayMesh BuildDiamondMesh()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        st.AddVertex(new Vector3(D.Unit, 0f, 0f));
        st.AddVertex(new Vector3(0f, D.Unit, 0f));
        st.AddVertex(new Vector3(-D.Unit, 0f, 0f));
        st.AddVertex(new Vector3(-D.Unit, 0f, 0f));
        st.AddVertex(new Vector3(0f, -D.Unit, 0f));
        st.AddVertex(new Vector3(D.Unit, 0f, 0f));
        return st.Commit();
    }

    // 克隆显示所需的颜色和纹理，按武将战败风格（冰霜/火焰/化水）初始化着色器与批量 GPU 粒子特效。
    internal DefeatDissolve(CharacterActor actor)
    {
        PreloadAssets();
        _style = actor.Definition.Defeat;
        Vector3 center = actor.IsMounted ? actor.SeatedPelvis : actor.CombatOrigin;
        Vector3 forward = Vector3.Back.Rotated(Vector3.Up, actor.Heading);
        var shader = _dissolveShader;
        var parts = actor.BodyMeshes.Values.Concat(actor.OutfitMeshes).Concat(actor.HeadgearMeshes).Concat(actor.WeaponMeshes);
        foreach (var mesh in parts)
        {
            if (!mesh.IsVisibleInTree() || mesh.Mesh == null) continue;
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                var original = mesh.GetActiveMaterial(i);
                if (original == null) continue;
                if (!_shaders.TryGetValue(original, out var dissolve))
                {
                    dissolve = new ShaderMaterial { Shader = shader };
                    if (original is BaseMaterial3D source)
                    {
                        if (source.AlbedoTexture != null) dissolve.SetShaderParameter(C.Albedo, source.AlbedoTexture);
                        dissolve.SetShaderParameter(C.Tint, source.AlbedoColor);
                    }
                    else if (original is ShaderMaterial shaderSource)
                    {
                        var tex = shaderSource.GetShaderParameter(C.Albedo).AsGodotObject() as Texture2D;
                        if (tex != null) dissolve.SetShaderParameter(C.Albedo, tex);
                        dissolve.SetShaderParameter(C.Tint, Colors.White);
                    }
                    dissolve.SetShaderParameter(C.StyleParam, (int)_style);
                    dissolve.SetShaderParameter(C.Center, center);
                    dissolve.SetShaderParameter(C.Forward, forward);
                    _shaders.Add(original, dissolve);
                }
                _surfaces.Add((mesh, i, mesh.GetSurfaceOverrideMaterial(i)));
                mesh.SetSurfaceOverrideMaterial(i, dissolve);
            }
        }
        string particleNodeName = _style switch
        {
            DefeatStyle.Flame => C.Embers,
            DefeatStyle.Water => C.WaterParticles,
            _ => C.IceParticles
        };
        _particles = new MeshInstance3D
        {
            Name = particleNodeName,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        _flakeMultiMesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = _sharedDiamondMesh,
            InstanceCount = C.Flakes * 2,
            VisibleInstanceCount = 0
        };
        _particles.AddChild(new MultiMeshInstance3D
        {
            Multimesh = _flakeMultiMesh,
            MaterialOverride = VfxMeshBuilder.SharedAddMaterial,
            ExtraCullMargin = C.FireRange,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        actor.AddChild(_particles);
        _particles.GlobalPosition = center;
        SeedParticles(forward);
        if (_style == DefeatStyle.Flame) CreateFire(forward);
        else if (_style == DefeatStyle.Water) CreateWaterPool(forward);
    }

    // 沿倒地身体铺设多簇火舌，同批绘制，随燃烧边界逐步熄灭。
    private void CreateFire(Vector3 forward)
    {
        _fire = new ShaderMaterial { Shader = _flameShader };
        var flames = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = new QuadMesh { Size = Vector2.One },
            InstanceCount = C.FlameCount
        };
        using var random = new RandomNumberGenerator { Seed = C.Seed };
        var right = forward.Cross(Vector3.Up);
        for (int i = 0; i < C.FlameCount; i++)
        {
            float u = (i + random.Randf()) / C.FlameCount;
            var root = forward * (Mathf.Lerp(C.Heel, C.Crown, u) + random.RandfRange(-C.FlameJitter, C.FlameJitter))
                + right * random.RandfRange(-C.FlameWidth, C.FlameWidth) + Vector3.Up * random.RandfRange(C.FlameBase, C.FlameLift);
            flames.SetInstanceTransform(i, new Transform3D(Basis.Identity, root));
            flames.SetInstanceCustomData(i, new Color(u, random.Randf(), random.Randf(), random.Randf()));
        }
        _particles.AddChild(new MultiMeshInstance3D
        {
            Name = C.Flames,
            Multimesh = flames,
            MaterialOverride = _fire,
            ExtraCullMargin = C.FireRange,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        _glow = new OmniLight3D
        {
            LightColor = C.Firelight,
            LightEnergy = 0,
            OmniRange = C.FireRange,
            Position = Vector3.Up * C.FireLift,
            ShadowEnabled = false
        };
        _particles.AddChild(_glow);
    }

    // 在化水倒地身体下方铺设地面涟漪水洼与清冷焦散水光（参考 effect/src/fx/water/ripples.js）。
    private void CreateWaterPool(Vector3 forward)
    {
        _waterPool = new ShaderMaterial { Shader = _waterPoolShader };
        var quad = new QuadMesh
        {
            Size = new Vector2(C.WaterPoolWidth, C.WaterPoolLength),
            Orientation = PlaneMesh.OrientationEnum.Y
        };
        float yaw = Mathf.Atan2(forward.X, forward.Z);
        var poolMesh = new MeshInstance3D
        {
            Name = C.WaterPool,
            Mesh = quad,
            MaterialOverride = _waterPool,
            Position = forward * C.WaterPoolCenterShift + Vector3.Up * C.WaterPoolHeight,
            Rotation = new Vector3(0f, yaw, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        _particles.AddChild(poolMesh);
        _glow = new OmniLight3D
        {
            LightColor = C.WaterLight,
            LightEnergy = 0f,
            OmniRange = C.WaterLightRange,
            Position = forward * C.WaterPoolCenterShift + Vector3.Up * C.WaterLightLift,
            ShadowEnabled = false
        };
        _particles.AddChild(_glow);
    }

    // 根据消融方向分配粒子的出生时间和飘散轨迹，暂停与慢放使用同一时间轴。
    private void SeedParticles(Vector3 forward)
    {
        using var random = new RandomNumberGenerator { Seed = C.Seed };
        var right = forward.Cross(Vector3.Up);
        int brightStep = _style == DefeatStyle.Water ? C.BubbleInterval : C.SparkInterval;
        for (int i = 0; i < _seeds.Length; i++)
        {
            float t = random.Randf();
            var origin = forward * (Mathf.Lerp(C.Heel, C.Crown, t) + random.RandfRange(-C.Spread, C.Spread))
                + right * random.RandfRange(-C.Width, C.Width) + Vector3.Up * random.RandfRange(0, C.Height);
            var drift = right * random.RandfRange(-C.Drift, C.Drift) + Vector3.Up * random.RandfRange(C.Height, C.Rise);
            _seeds[i] = new(Mathf.Lerp(C.FirstFlake, C.LastFlake, t) * C.Duration, origin, drift,
                random.RandfRange(C.MinSize, C.MaxSize), i % brightStep == 0, random.Randf() * Mathf.Tau);
        }
    }

    // 同步角色材质、火光或涟漪水洼及余烬/冰晶/水珠水泡，在身体消失后继续淡出。
    internal void Advance(float time)
    {
        float progress = Mathf.Clamp(time / C.Duration, 0f, D.Unit);
        foreach (var material in _shaders.Values)
        {
            material.SetShaderParameter(C.Progress, progress);
            material.SetShaderParameter(C.Clock, time);
        }
        if (_style == DefeatStyle.Flame)
        {
            _fire.SetShaderParameter(C.Clock, time);
            _fire.SetShaderParameter(C.Progress, progress);
            float intensity = Mathf.SmoothStep(0, C.LightIn, progress) * (D.Unit - Mathf.SmoothStep(C.LightOut, D.Unit, progress));
            _glow.LightEnergy = C.FireEnergy * intensity * (D.Unit + C.FirePulse * Mathf.Sin(time * C.PulseRate));
        }
        else if (_style == DefeatStyle.Water)
        {
            float fadeOut = D.Unit - Mathf.SmoothStep(C.Duration, C.Duration + C.ParticleLife, time);
            _waterPool.SetShaderParameter(C.Clock, time);
            _waterPool.SetShaderParameter(C.Progress, progress);
            _waterPool.SetShaderParameter(C.FadeParam, fadeOut);
            float intensity = Mathf.SmoothStep(0, C.LightIn, progress) * fadeOut;
            _glow.LightEnergy = C.WaterLightEnergy * intensity * (D.Unit + C.WaterLightPulse * Mathf.Sin(time * C.WaterLightRate));
        }
        var camera = _particles.GetViewport().GetCamera3D();
        if (camera == null) return;
        var axes = camera.GlobalBasis;
        Vector3 zAxis = axes.Z;
        int count = 0;
        for (int i = 0; i < _seeds.Length; i++)
        {
            var seed = _seeds[i];
            float t = (time - seed.Born) / C.ParticleLife;
            if (t <= 0 || t >= D.Unit) continue;
            float size = seed.Size * Mathf.Sin(Mathf.Pi * t);
            if (_style == DefeatStyle.Flame)
            {
                var position = seed.Origin + seed.Drift * t - Vector3.Up * (C.SinkDepth * t * t) + Vector3.Up * seed.Drift.Y * t * (C.SparkRise - D.Unit);
                WriteDiamond(ref count, position, axes.X * (size * C.SparkThickness), axes.Y * (size * C.SparkLength), zAxis,
                    new Color(seed.Bright ? C.Spark : C.Coal, D.Unit - t * t));
                continue;
            }
            if (_style == DefeatStyle.Water)
            {
                WriteWaterParticle(ref count, seed, t, time, size, axes, zAxis);
                continue;
            }
            var frostPos = seed.Origin + seed.Drift * t - Vector3.Up * (C.SinkDepth * t * t);
            Color frostColor = new(seed.Bright ? C.Snow : C.Ice, D.Unit - t * t);
            if (seed.Bright)
            {
                WriteDiamond(ref count, frostPos, axes.X * (size * C.SparkWidth), axes.Y * (size * C.SparkScale), zAxis, frostColor);
                WriteDiamond(ref count, frostPos, axes.X * (size * C.SparkScale), axes.Y * (size * C.SparkWidth), zAxis, frostColor);
            }
            else WriteDiamond(ref count, frostPos, axes.X * size, axes.Y * size, zAxis, frostColor);
        }
        _flakeMultiMesh.VisibleInstanceCount = count;
        if (count > 0) _flakeMultiMesh.Buffer = _flakeBuffer;
    }

    // 写入化水风格的摇曳升腾水泡与抛物线落水水珠到 MultiMesh 缓冲区。
    private void WriteWaterParticle(ref int count, Particle seed, float t, float time, float size, Basis axes, Vector3 zAxis)
    {
        float alpha = D.Unit - t * t;
        if (seed.Bright)
        {
            float sway = Mathf.Sin(time * C.BubbleSwayFreq + seed.Phase) * C.BubbleSwayAmp * t;
            Vector3 pos = seed.Origin + axes.X * sway + Vector3.Up * (seed.Drift.Y * C.BubbleRiseScale * t);
            float r = size * C.BubbleSizeScale;
            WriteDiamond(ref count, pos, axes.X * r, axes.Y * r, zAxis, new Color(C.WaterBright, alpha * D.Half));
            Vector3 glint = pos + (-axes.X + axes.Y) * (r * C.BubbleHighlightScale);
            float hr = r * C.BubbleHighlightScale;
            WriteDiamond(ref count, glint, axes.X * hr, axes.Y * hr, zAxis, new Color(C.WaterFoam, alpha));
            return;
        }
        Vector3 dropPos = seed.Origin + new Vector3(seed.Drift.X * t, C.DropletArcLift * t - C.DropletGravity * t * t, seed.Drift.Z * t);
        if (dropPos.Y < C.WaterPoolHeight) dropPos.Y = C.WaterPoolHeight;
        WriteDiamond(ref count, dropPos, axes.X * (size * C.DropletWidthScale), axes.Y * (size * C.DropletTailStretch), zAxis,
            new Color(C.WaterDeep.Lerp(C.WaterBright, D.Unit - t), alpha));
        WriteDiamond(ref count, dropPos + axes.Y * (size * C.DropletWidthScale), axes.X * (size * C.BubbleHighlightScale),
            axes.Y * (size * C.BubbleHighlightScale), zAxis, new Color(C.WaterFoam, alpha * D.Half));
    }

    // 将单个朝向镜头的菱形实例矩阵与颜色写入连续 MultiMesh 浮点缓冲区（委托共享缓冲工具）。
    private void WriteDiamond(ref int count, Vector3 p, Vector3 x, Vector3 y, Vector3 z, Color color)
    {
        if (count >= C.Flakes * 2) return;
        MultiMeshUtils.WriteTransformColor(_flakeBuffer, count++, x, y, z, p, color);
    }

    // 还原受影响的网格，并移除粒子、火焰、水洼和光源。
    internal void Clear()
    {
        foreach (var (mesh, index, original) in _surfaces)
            if (GodotObject.IsInstanceValid(mesh) && mesh.Mesh != null && index < mesh.Mesh.GetSurfaceCount())
                mesh.SetSurfaceOverrideMaterial(index, original);
        _surfaces.Clear();
        if (GodotObject.IsInstanceValid(_particles)) _particles.QueueFree();
    }
}
