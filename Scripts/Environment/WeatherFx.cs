using Godot;
using E = LvBuBiography.EnvironmentSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 镜头随动轻量三维天气粒子（雨丝、飘雪、低空流雾），支持暂停、慢放且不铺满全图浪费性能。
public partial class WeatherFx : Node3D
{
    private MultiMeshInstance3D _rainMesh, _snowMesh, _fogMesh;
    private Vector3[] _rainOffsets, _snowOffsets, _fogOffsets;
    private float[] _snowPhases, _fogPhases;
    private WeatherType _weather = WeatherType.Clear;
    private float _clock;

    // 初始化雨丝、雪片与低空流雾三套 MultiMesh 粒子缓冲，默认晴朗隐藏。
    public override void _Ready()
    {
        Name = E.WeatherNodeName;
        var rng = new RandomNumberGenerator { Seed = 8848 };

        // 1. 雨丝。
        var rainSpec = E.GetWeather(WeatherType.Rain);
        _rainOffsets = CreateOffsets(rainSpec.ParticleCount, rng);
        _rainMesh = BuildParticleLayer(
            new CylinderMesh { TopRadius = E.RainStreakRadius, BottomRadius = E.RainStreakRadius, Height = E.RainStreakLength, RadialSegments = 4 },
            rainSpec.ParticleColor, rainSpec.ParticleCount);

        // 2. 飘雪。
        var snowSpec = E.GetWeather(WeatherType.Snowfall);
        _snowOffsets = CreateOffsets(snowSpec.ParticleCount, rng);
        _snowPhases = CreatePhases(snowSpec.ParticleCount, rng);
        _snowMesh = BuildParticleLayer(
            new BoxMesh { Size = Vector3.One * E.SnowFlakeSize },
            snowSpec.ParticleColor, snowSpec.ParticleCount);

        // 3. 低空流雾。
        var fogSpec = E.GetWeather(WeatherType.HeavyFog);
        _fogOffsets = CreateOffsets(fogSpec.ParticleCount, rng, maxHeight: 3.2f);
        _fogPhases = CreatePhases(fogSpec.ParticleCount, rng);
        _fogMesh = BuildParticleLayer(
            new SphereMesh { Radius = E.FogWispRadius, Height = E.FogWispHeight, RadialSegments = 16, Rings = 8 },
            new Color(fogSpec.ParticleColor.R, fogSpec.ParticleColor.G, fogSpec.ParticleColor.B, E.FogWispAlpha),
            fogSpec.ParticleCount);

        SetWeather(WeatherType.Clear);
    }

    // 切换当前激活的天气粒子层。
    public void SetWeather(WeatherType weather)
    {
        _weather = weather;
        if (_rainMesh != null) _rainMesh.Visible = weather == WeatherType.Rain;
        if (_snowMesh != null) _snowMesh.Visible = weather == WeatherType.Snowfall;
        if (_fogMesh != null) _fogMesh.Visible = weather == WeatherType.HeavyFog;
    }

    // 围绕当前关注点（玩家位置）推进雨丝、飞雪或流雾运动，自动循环复用粒子。
    public void Advance(float elapsed, Vector3 anchor)
    {
        if (_weather == WeatherType.Clear) return;
        _clock += elapsed;
        float halfW = E.WeatherAreaWidth * D.Half;
        float halfD = E.WeatherAreaDepth * D.Half;

        if (_weather == WeatherType.Rain && _rainMesh != null)
        {
            var mm = _rainMesh.Multimesh;
            var tilt = Basis.FromEuler(new Vector3(0f, 0f, -0.16f));
            for (int i = 0; i < _rainOffsets.Length; i++)
            {
                var p = _rainOffsets[i];
                p.X += E.RainWindX * elapsed;
                p.Y -= E.RainFallSpeed * elapsed;
                if (p.Y < -2.0f) p.Y += E.WeatherSpawnHeight + 2.0f;
                p.X = WrapCoord(p.X, halfW);
                p.Z = WrapCoord(p.Z, halfD);
                _rainOffsets[i] = p;
                mm.SetInstanceTransform(i, new Transform3D(tilt, anchor + p));
            }
        }
        else if (_weather == WeatherType.Snowfall && _snowMesh != null)
        {
            var mm = _snowMesh.Multimesh;
            for (int i = 0; i < _snowOffsets.Length; i++)
            {
                var p = _snowOffsets[i];
                float phase = _snowPhases[i];
                p.X += Mathf.Sin(_clock * 1.4f + phase) * E.SnowDriftAmp * elapsed;
                p.Z += Mathf.Cos(_clock * 1.1f + phase) * (E.SnowDriftAmp * 0.65f) * elapsed;
                p.Y -= E.SnowFallSpeed * elapsed;
                if (p.Y < -1.8f) p.Y += E.WeatherSpawnHeight + 1.8f;
                p.X = WrapCoord(p.X, halfW);
                p.Z = WrapCoord(p.Z, halfD);
                _snowOffsets[i] = p;
                var rot = Basis.FromEuler(new Vector3(_clock + phase, _clock * 0.7f, phase));
                mm.SetInstanceTransform(i, new Transform3D(rot, anchor + p));
            }
        }
        else if (_weather == WeatherType.HeavyFog && _fogMesh != null)
        {
            var mm = _fogMesh.Multimesh;
            for (int i = 0; i < _fogOffsets.Length; i++)
            {
                var p = _fogOffsets[i];
                p.X += E.FogWispSpeed * elapsed;
                p.X = WrapCoord(p.X, halfW);
                _fogOffsets[i] = p;
                float scale = 0.85f + 0.35f * Mathf.Sin(_clock * 0.6f + _fogPhases[i]);
                var basis = Basis.Identity.Scaled(new Vector3(scale, 0.45f, scale));
                mm.SetInstanceTransform(i, new Transform3D(basis, new Vector3(anchor.X + p.X, anchor.Y + p.Y, anchor.Z + p.Z)));
            }
        }
    }

    // 创建单层无光照半透明 MultiMesh 粒子节点。
    private MultiMeshInstance3D BuildParticleLayer(Mesh mesh, Color color, int count)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = count };
        var mat = new StandardMaterial3D
        {
            AlbedoColor = color,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            NoDepthTest = false
        };
        var inst = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(inst);
        return inst;
    }

    // 在局部包围盒内生成均匀分布的初始相对坐标。
    private static Vector3[] CreateOffsets(int count, RandomNumberGenerator rng, float maxHeight = E.WeatherSpawnHeight)
    {
        var arr = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            arr[i] = new Vector3(
                rng.RandfRange(-E.WeatherAreaWidth * D.Half, E.WeatherAreaWidth * D.Half),
                rng.RandfRange(0.2f, maxHeight),
                rng.RandfRange(-E.WeatherAreaDepth * D.Half, E.WeatherAreaDepth * D.Half));
        }
        return arr;
    }

    // 为每颗粒子生成独立的相位偏移，避免同步飘动。
    private static float[] CreatePhases(int count, RandomNumberGenerator rng)
    {
        var arr = new float[count];
        for (int i = 0; i < count; i++) arr[i] = rng.RandfRange(0f, Mathf.Tau);
        return arr;
    }

    // 将越出局部视野盒的坐标回绕至对侧边缘。
    private static float WrapCoord(float v, float half)
    {
        if (v < -half) return v + half * 2f;
        if (v > half) return v - half * 2f;
        return v;
    }
}
