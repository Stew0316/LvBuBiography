using Godot;
using System;
using E = LvBuBiography.EnvironmentSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 可复用的纯世界空间三维降水组件（斜落雨丝、地面水花涟漪、多层次飘雪）：通过注入高度采样函数适配任意场景，不随角色平移。
public partial class WeatherFx : Node3D
{
    public int ActiveRainCount { get; private set; }
    public int ActiveSplashCount { get; private set; }
    public int ActiveSnowCount { get; private set; }

    private static readonly Basis FlatSplashBasis = Basis.FromEuler(new Vector3(-Mathf.Pi * D.Half, 0f, 0f));
    private const float GroundSampleCeilingY = 3.2f;
    private MultiMeshInstance3D _rainMesh, _splashMesh, _snowMesh;
    private Vector3[] _rainPos, _splashPos, _snowPos;
    private float[] _rainBuffer, _splashBuffer, _snowBuffer;
    private float[] _rainScales, _splashAges, _snowScales, _snowSpeeds, _snowPhases;
    private WeatherType _weather = WeatherType.Clear;
    private Func<float, float, float> _groundHeightSampler = (_, _) => 0f;
    private int _baseRainCount, _baseSnowCount;
    private float _intensity = E.WeatherIntensityDefault;
    private Vector3 _lastAnchor;
    private RandomNumberGenerator _rng;
    private float _clock;

    // 初始化世界空间雨丝、雨滴落地水花与柔边雪片三套最大容量 MultiMesh 粒子缓冲，默认晴朗隐藏。
    public override void _Ready()
    {
        Name = E.WeatherNodeName;
        _rng = new RandomNumberGenerator { Seed = E.WeatherRngSeed };

        // 1. 雨丝（按最大密度上限预分配，并预填充静态倾斜矩阵与随机透明色到连续缓冲区）。
        var rainSpec = E.GetWeather(WeatherType.Rain);
        _baseRainCount = rainSpec.ParticleCount;
        int maxRain = Mathf.Max(1, Mathf.RoundToInt(_baseRainCount * E.WeatherIntensityMax));
        _rainPos = CreateWorldPositions(maxRain, _rng);
        _rainScales = CreateRangeArray(maxRain, _rng, E.RainScaleMin, E.RainScaleMax);
        _rainBuffer = new float[maxRain * MultiMeshUtils.TransformColorStride];
        for (int i = 0; i < maxRain; i++)
        {
            float sc = _rainScales[i];
            Vector3 vel = new(E.RainWindX, -E.RainFallSpeed * sc, E.RainWindZ);
            Basis b = AlignYToDirection((-vel).Normalized()).ScaledLocal(new Vector3(D.Unit, sc, D.Unit));
            float a = rainSpec.ParticleColor.A * _rng.RandfRange(E.RainAlphaMin, E.RainAlphaMax);
            MultiMeshUtils.WriteTransformColor(_rainBuffer, i, b, _rainPos[i], new Color(rainSpec.ParticleColor.R, rainSpec.ParticleColor.G, rainSpec.ParticleColor.B, a));
        }
        var rainCyl = new CylinderMesh
        {
            TopRadius = E.RainStreakRadius * E.RainStreakTopScale,
            BottomRadius = E.RainStreakRadius,
            Height = E.RainStreakLength,
            RadialSegments = E.RainStreakRadialSegments
        };
        _rainMesh = BuildParticleLayer(rainCyl, Colors.White, maxRain, useInstanceColors: true);
        _rainMesh.Multimesh.Buffer = _rainBuffer;

        // 2. 雨滴落地水花涟漪（参考 effect/src/fx/weather/rain.js，贴合地表高度在世界坐标展开消散）。
        int maxSplash = Mathf.Max(1, Mathf.RoundToInt(E.RainSplashCount * E.WeatherIntensityMax));
        _splashPos = CreateGroundPositions(maxSplash, _rng, _groundHeightSampler);
        _splashAges = CreateRangeArray(maxSplash, _rng, 0f, E.RainSplashDuration);
        _splashBuffer = new float[maxSplash * MultiMeshUtils.TransformColorStride];
        for (int i = 0; i < maxSplash; i++)
            MultiMeshUtils.WriteTransformColor(_splashBuffer, i, FlatSplashBasis, _splashPos[i], E.RainSplashColor);
        var splashQuad = new QuadMesh { Size = Vector2.One };
        _splashMesh = BuildParticleLayer(splashQuad, Colors.White, maxSplash, useInstanceColors: true, texture: BuildSplashRingTexture());
        _splashMesh.Multimesh.Buffer = _splashBuffer;

        // 3. 柔边飘雪（参考 effect/src/fx/weather/snow.js，预填充静态缩放矩阵与随机透明色到连续缓冲区）。
        var snowSpec = E.GetWeather(WeatherType.Snowfall);
        _baseSnowCount = snowSpec.ParticleCount;
        int maxSnow = Mathf.Max(1, Mathf.RoundToInt(_baseSnowCount * E.WeatherIntensityMax));
        _snowPos = CreateWorldPositions(maxSnow, _rng);
        _snowScales = CreateRangeArray(maxSnow, _rng, E.SnowScaleMin, E.SnowScaleMax);
        _snowSpeeds = CreateRangeArray(maxSnow, _rng, E.SnowSpeedMin, E.SnowSpeedMax);
        _snowPhases = CreateRangeArray(maxSnow, _rng, 0f, Mathf.Tau);
        _snowBuffer = new float[maxSnow * MultiMeshUtils.TransformColorStride];
        for (int i = 0; i < maxSnow; i++)
        {
            Basis b = Basis.Identity.Scaled(Vector3.One * _snowScales[i]);
            float a = snowSpec.ParticleColor.A * _rng.RandfRange(E.SnowAlphaMin, E.SnowAlphaMax);
            MultiMeshUtils.WriteTransformColor(_snowBuffer, i, b, _snowPos[i], new Color(snowSpec.ParticleColor.R, snowSpec.ParticleColor.G, snowSpec.ParticleColor.B, a));
        }
        var snowQuad = new QuadMesh { Size = Vector2.One * E.SnowFlakeSize };
        _snowMesh = BuildParticleLayer(snowQuad, Colors.White, maxSnow, useInstanceColors: true, texture: BuildSnowflakeTexture(), billboard: true);
        _snowMesh.Multimesh.Buffer = _snowBuffer;

        ApplyDensityCounts(E.WeatherIntensityDefault);
        SetWeather(WeatherType.Clear);
    }

    // 注入任意场景的地表高度查询函数（默认平地 y=0），用于雨滴触地重生与水花贴地。
    public void Configure(Func<float, float, float> groundHeightSampler)
    {
        _groundHeightSampler = groundHeightSampler ?? ((_, _) => 0f);
        if (_splashPos != null)
        {
            for (int i = 0; i < _splashPos.Length; i++)
            {
                Vector3 p = _splashPos[i];
                _splashPos[i] = new Vector3(p.X, SampleGroundHeight(p.X, p.Z) + E.RainSplashGroundOffset, p.Z);
            }
        }
    }

    // 切换当前激活的降水粒子层（大雾改由 VisionOverlay 世界空间棉花糖云层渲染）。
    public void SetWeather(WeatherType weather)
    {
        _weather = weather;
        bool rain = weather == WeatherType.Rain;
        if (_rainMesh != null) _rainMesh.Visible = rain;
        if (_splashMesh != null) _splashMesh.Visible = rain;
        if (_snowMesh != null) _snowMesh.Visible = weather == WeatherType.Snowfall;
    }

    // 同步当前环境天气状态与雨雪密集程度，并立即刷新活跃粒子数与世界坐标分布。
    public void ApplyEnvironment(TimeOfDayLightingSpec time, WeatherSpec weather, float intensity = E.WeatherIntensityDefault)
    {
        SetWeather(weather.Weather);
        if (weather.HasIntensityParam)
            ApplyDensityCounts(intensity);
        if (_weather == WeatherType.Rain)
        {
            AdvanceRain(0f, _lastAnchor);
            AdvanceSplashes(0f, _lastAnchor);
        }
        else if (_weather == WeatherType.Snowfall)
        {
            AdvanceSnow(0f, _lastAnchor);
        }
    }

    // 按当前天气密度倍率更新雨丝、水花与雪花的可见实例数（零内存分配）。
    private void ApplyDensityCounts(float intensity)
    {
        _intensity = Mathf.Clamp(intensity, E.WeatherIntensityMin, E.WeatherIntensityMax);
        if (_rainMesh != null)
        {
            ActiveRainCount = Mathf.Clamp(Mathf.RoundToInt(_baseRainCount * _intensity), 1, _rainPos.Length);
            _rainMesh.Multimesh.VisibleInstanceCount = ActiveRainCount;
        }
        if (_splashMesh != null)
        {
            ActiveSplashCount = Mathf.Clamp(Mathf.RoundToInt(E.RainSplashCount * _intensity), 1, _splashPos.Length);
            _splashMesh.Multimesh.VisibleInstanceCount = ActiveSplashCount;
        }
        if (_snowMesh != null)
        {
            ActiveSnowCount = Mathf.Clamp(Mathf.RoundToInt(_baseSnowCount * _intensity), 1, _snowPos.Length);
            _snowMesh.Multimesh.VisibleInstanceCount = ActiveSnowCount;
        }
    }

    // 在纯世界空间推进雨丝、水花涟漪与飘雪运动；仅将越出屏外大盒子的粒子回绕至对侧边缘，绝不随吕布平移。
    public void Advance(float elapsed, Vector3 anchor)
    {
        _lastAnchor = anchor;
        if (_weather != WeatherType.Rain && _weather != WeatherType.Snowfall) return;
        _clock += elapsed;

        if (_weather == WeatherType.Rain)
        {
            AdvanceRain(elapsed, anchor);
            AdvanceSplashes(elapsed, anchor);
        }
        else if (_weather == WeatherType.Snowfall)
        {
            AdvanceSnow(elapsed, anchor);
        }
    }

    // 推进纯世界坐标雨丝下落、风偏、地形触地重生与屏外水平回绕（原地更新位移槽并单次上传 Buffer）。
    private void AdvanceRain(float elapsed, Vector3 anchor)
    {
        if (_rainMesh == null) return;
        float heightSpan = E.WeatherSpawnHeight - E.WeatherFloorY;

        for (int i = 0; i < ActiveRainCount; i++)
        {
            float sc = _rainScales[i];
            Vector3 p = _rainPos[i];
            p.X = WrapAroundCenter(p.X + E.RainWindX * elapsed, anchor.X, E.WeatherAreaWidth);
            p.Y -= E.RainFallSpeed * sc * elapsed;
            p.Z = WrapAroundCenter(p.Z + E.RainWindZ * elapsed, anchor.Z, E.WeatherAreaDepth);

            if (p.Y <= GroundSampleCeilingY)
            {
                float groundY = SampleGroundHeight(p.X, p.Z);
                if (p.Y < groundY)
                    p.Y = E.WeatherSpawnHeight - Mathf.PosMod(groundY - p.Y, heightSpan);
            }

            _rainPos[i] = p;
            MultiMeshUtils.UpdateOrigin(_rainBuffer, i, p);
        }
        _rainMesh.Multimesh.Buffer = _rainBuffer;
    }

    // 推进固定在落点世界坐标展开消散的地面水花涟漪，写入连续缓冲区后单次上传 GPU。
    private void AdvanceSplashes(float elapsed, Vector3 anchor)
    {
        if (_splashMesh == null) return;
        Color baseCol = E.RainSplashColor;
        Vector3 bx = FlatSplashBasis.X, by = FlatSplashBasis.Y, bz = FlatSplashBasis.Z;

        for (int i = 0; i < ActiveSplashCount; i++)
        {
            float age = _splashAges[i] + elapsed;
            Vector3 p = _splashPos[i];
            if (age >= E.RainSplashDuration)
            {
                age = Mathf.PosMod(age, E.RainSplashDuration);
                float wx = anchor.X + _rng.RandfRange(-E.WeatherAreaWidth * D.Half, E.WeatherAreaWidth * D.Half);
                float wz = anchor.Z + _rng.RandfRange(-E.WeatherAreaDepth * D.Half, E.WeatherAreaDepth * D.Half);
                p = new Vector3(wx, SampleGroundHeight(wx, wz) + E.RainSplashGroundOffset, wz);
            }
            else
            {
                float wrappedX = WrapAroundCenter(p.X, anchor.X, E.WeatherAreaWidth);
                float wrappedZ = WrapAroundCenter(p.Z, anchor.Z, E.WeatherAreaDepth);
                if (!Mathf.IsEqualApprox(wrappedX, p.X) || !Mathf.IsEqualApprox(wrappedZ, p.Z))
                    p = new Vector3(wrappedX, SampleGroundHeight(wrappedX, wrappedZ) + E.RainSplashGroundOffset, wrappedZ);
            }

            _splashAges[i] = age;
            _splashPos[i] = p;

            float t = Mathf.Clamp(age / E.RainSplashDuration, 0f, D.Unit);
            float scale = Mathf.Lerp(E.RainSplashMinScale, E.RainSplashMaxScale, Mathf.Sqrt(t));
            float fade = (D.Unit - t) * (D.Unit - t * D.Half);
            MultiMeshUtils.WriteTransformColor(_splashBuffer, i, bx * scale, by * scale, bz, p, new Color(baseCol.R, baseCol.G, baseCol.B, baseCol.A * fade));
        }
        _splashMesh.Multimesh.Buffer = _splashBuffer;
    }

    // 推进纯世界坐标飘雪（阵风 + 独立相位轻晃 + 地形触地重生 + 原地更新位移并单次上传 Buffer）。
    private void AdvanceSnow(float elapsed, Vector3 anchor)
    {
        if (_snowMesh == null) return;
        float heightSpan = E.WeatherSpawnHeight - E.WeatherFloorY;
        float gust = (Mathf.Sin(_clock * E.SnowGustFreqA) + Mathf.Sin(_clock * E.SnowGustFreqB) * E.SnowGustSecondaryScale) * E.SnowGustAmp;

        for (int i = 0; i < ActiveSnowCount; i++)
        {
            Vector3 p = _snowPos[i];
            float phase = _snowPhases[i];
            float speedScale = _snowSpeeds[i];

            p.X += (E.SnowWindX + gust * speedScale + Mathf.Sin(_clock * E.SnowDriftFreqX + phase) * E.SnowDriftAmp) * elapsed;
            p.Z += (E.SnowWindZ + Mathf.Cos(_clock * E.SnowDriftFreqZ + phase) * (E.SnowDriftAmp * E.SnowDriftZRatio)) * elapsed;
            p.Y -= E.SnowFallSpeed * speedScale * elapsed;

            p.X = WrapAroundCenter(p.X, anchor.X, E.WeatherAreaWidth);
            p.Z = WrapAroundCenter(p.Z, anchor.Z, E.WeatherAreaDepth);

            if (p.Y <= GroundSampleCeilingY)
            {
                float groundY = SampleGroundHeight(p.X, p.Z);
                if (p.Y < groundY)
                    p.Y = E.WeatherSpawnHeight - Mathf.PosMod(groundY - p.Y, heightSpan);
            }

            _snowPos[i] = p;
            MultiMeshUtils.UpdateOrigin(_snowBuffer, i, p);
        }
        _snowMesh.Multimesh.Buffer = _snowBuffer;
    }

    // 创建单层无光照半透明 MultiMesh 粒子节点，并关闭窄包围盒剔除以支持全场世界坐标粒子。
    private MultiMeshInstance3D BuildParticleLayer(
        Mesh mesh,
        Color color,
        int count,
        bool useInstanceColors = false,
        Texture2D texture = null,
        bool billboard = false)
    {
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = useInstanceColors,
            Mesh = mesh,
            InstanceCount = count
        };
        var mat = new StandardMaterial3D
        {
            AlbedoColor = color,
            AlbedoTexture = texture,
            VertexColorUseAsAlbedo = useInstanceColors,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BillboardMode = billboard ? BaseMaterial3D.BillboardModeEnum.Enabled : BaseMaterial3D.BillboardModeEnum.Disabled,
            BillboardKeepScale = billboard,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            NoDepthTest = false
        };
        var inst = new MultiMeshInstance3D
        {
            Multimesh = mm,
            MaterialOverride = mat,
            ExtraCullMargin = E.VisionQuadCullMargin,
            Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(inst);
        return inst;
    }

    // 生成柔边雪粒径向渐变纹理（雪白柔核向边缘羽化透明）。
    private static GradientTexture2D BuildSnowflakeTexture()
    {
        var grad = new Gradient { Offsets = E.SnowSpriteGradOffsets, Colors = E.SnowSpriteGradColors };
        return new GradientTexture2D
        {
            Gradient = grad,
            Width = E.WeatherSpriteTexSize,
            Height = E.WeatherSpriteTexSize,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(D.Half, D.Half),
            FillTo = new Vector2(D.Half, 0f)
        };
    }

    // 生成地面水花涟漪环形径向渐变纹理（中空水圈向内外柔化透明）。
    private static GradientTexture2D BuildSplashRingTexture()
    {
        var grad = new Gradient { Offsets = E.SplashRingGradOffsets, Colors = E.SplashRingGradColors };
        return new GradientTexture2D
        {
            Gradient = grad,
            Width = E.WeatherSpriteTexSize,
            Height = E.WeatherSpriteTexSize,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(D.Half, D.Half),
            FillTo = new Vector2(D.Half, 0f)
        };
    }

    // 在初始世界包围盒内生成均匀分布的世界坐标。
    private static Vector3[] CreateWorldPositions(int count, RandomNumberGenerator rng)
    {
        var arr = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            arr[i] = new Vector3(
                rng.RandfRange(-E.WeatherAreaWidth * D.Half, E.WeatherAreaWidth * D.Half),
                rng.RandfRange(E.WeatherFloorY, E.WeatherSpawnHeight),
                rng.RandfRange(-E.WeatherAreaDepth * D.Half, E.WeatherAreaDepth * D.Half));
        }
        return arr;
    }

    // 在初始世界包围盒内生成贴合地表高度的地面水花坐标。
    private static Vector3[] CreateGroundPositions(int count, RandomNumberGenerator rng, Func<float, float, float> heightSampler)
    {
        var arr = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float wx = rng.RandfRange(-E.WeatherAreaWidth * D.Half, E.WeatherAreaWidth * D.Half);
            float wz = rng.RandfRange(-E.WeatherAreaDepth * D.Half, E.WeatherAreaDepth * D.Half);
            float gy = heightSampler != null ? heightSampler(wx, wz) : 0f;
            arr[i] = new Vector3(wx, gy + E.RainSplashGroundOffset, wz);
        }
        return arr;
    }

    // 生成指定区间内的随机浮点属性数组（尺寸、速度或相位）。
    private static float[] CreateRangeArray(int count, RandomNumberGenerator rng, float minVal, float maxVal)
    {
        var arr = new float[count];
        for (int i = 0; i < count; i++) arr[i] = rng.RandfRange(minVal, maxVal);
        return arr;
    }

    // 仅当世界坐标越出以中心为基准的大范围屏外边界时回绕到对侧边缘，屏内粒子坐标保持绝对静止不随中心平移。
    private static float WrapAroundCenter(float worldCoord, float center, float span)
    {
        float half = span * D.Half;
        float delta = worldCoord - center;
        if (delta < -half || delta > half)
            return center + Mathf.PosMod(delta + half, span) - half;
        return worldCoord;
    }

    // 构造局部 +Y 轴严格对齐指定三维方向的正交基，确保斜落雨丝方向与实际风速完全一致。
    private static Basis AlignYToDirection(Vector3 upDir)
    {
        Vector3 y = upDir.Normalized();
        Vector3 refAxis = Mathf.Abs(y.Z) < E.WeatherParallelAxisLimit ? Vector3.Back : Vector3.Right;
        Vector3 x = y.Cross(refAxis).Normalized();
        Vector3 z = x.Cross(y).Normalized();
        return new Basis(x, y, z);
    }

    // 通过注入的场景高度函数查询任意世界 XZ 坐标处的地表高度。
    private float SampleGroundHeight(float x, float z) => _groundHeightSampler(x, z);
}
