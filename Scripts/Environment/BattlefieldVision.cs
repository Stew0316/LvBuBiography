using Godot;
using System;
using System.Collections.Generic;
using E = LvBuBiography.EnvironmentSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 可复用的方案 A 局部战争阴影视野与棉花糖云雾组件：通过世界边界、遮挡层与 IVisionLightSource 列表适配任意场景。
public partial class BattlefieldVision : Node
{
    public bool IsShadowActive { get; private set; }
    public float EffectiveVisionRadius { get; private set; } = E.FullSightRadius;
    public float DispelRemaining { get; private set; }
    public float FogDensityScale { get; private set; } = E.WeatherIntensityDefault;
    public ElevationZone ObserverElevation { get; private set; } = ElevationZone.Flat;
    public Vector4 WorldBounds => _worldBounds;

    private static ImageTexture _sharedCloudLut;
    private Camera3D _camera;
    private MeshInstance3D _overlayQuad;
    private ShaderMaterial _overlayMat;
    private Image _visibilityImage;
    private ImageTexture _visibilityTex;
    private static readonly Vector2[] RayDirs = BuildRayDirs();
    private readonly byte[] _explored = new byte[E.VisionGridSize * E.VisionGridSize];
    private readonly byte[] _current = new byte[E.VisionGridSize * E.VisionGridSize];
    private readonly float[] _rayDistances = new float[E.VisionRayCount];
    private readonly List<(float X, float Z, float Radius)> _activeLights = new();
    private readonly PhysicsRayQueryParameters3D _visionRay = new() { CollideWithBodies = true, CollideWithAreas = false };
    private readonly Godot.Collections.Array<Rid> _visionExclude = new();
    private Vector4 _worldBounds = new(E.VisionWorldMinX, E.VisionWorldMaxX, E.VisionWorldMinZ, E.VisionWorldMaxZ);
    private uint _occluderLayer = E.TerrainCollisionLayer;
    private Func<Vector3, bool> _allowValleyMistAt;
    private float _updateTimer;
    private float _clock;
    private Vector2 _lastRebuildXZ = new(float.NaN, float.NaN);
    private float _lastRebuildRadius = -1f;
    private int _lastLightsHash;

    // 预计算水平 360° 视线射线的单位方向向量表。
    private static Vector2[] BuildRayDirs()
    {
        var dirs = new Vector2[E.VisionRayCount];
        for (int i = 0; i < E.VisionRayCount; i++)
        {
            float angle = (float)i / E.VisionRayCount * Mathf.Tau;
            dirs[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
        return dirs;
    }

    // 节点离树时清理挂载在相机下的全屏视野遮罩面片，避免遗留孤儿节点。
    public override void _ExitTree()
    {
        if (GodotObject.IsInstanceValid(_overlayQuad)) _overlayQuad.QueueFree();
        _overlayQuad = null;
    }

    // 构建或复用 256×256 无缝平铺棉花糖云层查找表（R=云体SDF，G=光照偏移SDF，B=中频积云噪波，A=高频棉絮噪波）。
    private static ImageTexture GetOrBuildCloudLut()
    {
        if (GodotObject.IsInstanceValid(_sharedCloudLut)) return _sharedCloudLut;
        int n = E.CloudLutSize;
        var rng = new RandomNumberGenerator { Seed = E.CloudLutRngSeed };
        int clusterCount = E.CloudLutClusterCount;
        int maxPuffsPerCluster = E.CloudLutMaxPuffsPerCluster;
        var clusterCenters = new Vector2[clusterCount];
        var clusterBoundSq = new float[clusterCount];
        var puffOffsets = new Vector2[clusterCount, maxPuffsPerCluster];
        var puffRadii = new float[clusterCount, maxPuffsPerCluster];
        var puffCounts = new int[clusterCount];
        var clusterFuse = new float[clusterCount];

        // 在 [0, 1)^2 环面内分层抖动布置 11 朵错落积云，保证任意平铺无缝衔接。
        for (int c = 0; c < clusterCount; c++)
        {
            int gx = c % 4;
            int gy = c / 4;
            float cx = (gx + 0.18f + rng.Randf() * 0.64f) / 4.0f;
            float cy = (gy + 0.18f + rng.Randf() * 0.64f) / 3.0f;
            clusterCenters[c] = new Vector2(cx, cy);
            float sc = 0.022f + rng.Randf() * 0.015f;
            float ang = rng.Randf() * Mathf.Tau;
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            clusterFuse[c] = sc * 0.55f;

            int pc = 0;
            void AddPuff(float lx, float ly, float r)
            {
                puffOffsets[c, pc] = new Vector2(lx * ca - ly * sa, lx * sa + ly * ca) * sc;
                puffRadii[c, pc] = r * sc;
                pc++;
            }
            AddPuff(0f, -0.12f, 2.55f);
            AddPuff(-2.35f + rng.RandfRange(-0.45f, 0.45f), 0.30f + rng.RandfRange(-0.35f, 0.35f), 1.85f + rng.Randf() * 0.65f);
            AddPuff(2.40f + rng.RandfRange(-0.45f, 0.45f), 0.25f + rng.RandfRange(-0.35f, 0.35f), 1.85f + rng.Randf() * 0.65f);
            AddPuff(-1.15f + rng.RandfRange(-0.40f, 0.40f), -1.65f + rng.RandfRange(-0.35f, 0.35f), 1.60f + rng.Randf() * 0.60f);
            AddPuff(1.30f + rng.RandfRange(-0.40f, 0.40f), -1.50f + rng.RandfRange(-0.35f, 0.35f), 1.55f + rng.Randf() * 0.60f);
            AddPuff(0.15f + rng.RandfRange(-0.55f, 0.55f), 1.70f + rng.RandfRange(-0.35f, 0.35f), 1.50f + rng.Randf() * 0.55f);
            if (rng.Randf() > 0.25f)
                AddPuff((rng.Randf() > 0.5f ? 3.85f : -3.85f) + rng.RandfRange(-0.45f, 0.45f), 0.70f + rng.RandfRange(-0.35f, 0.35f), 1.35f + rng.Randf() * 0.55f);
            puffCounts[c] = pc;
            float bound = sc * 9.5f;
            clusterBoundSq[c] = bound * bound;
        }

        // 计算环面无缝棉花糖云群距离场。
        float EvalCloudSdf(float u, float v)
        {
            float minD = 0.35f;
            const float interFuse = 0.024f;
            for (int c = 0; c < clusterCount; c++)
            {
                float dx = u - clusterCenters[c].X;
                dx -= Mathf.Round(dx);
                float dy = v - clusterCenters[c].Y;
                dy -= Mathf.Round(dy);
                if (dx * dx + dy * dy > clusterBoundSq[c]) continue;

                float cd = 0.35f;
                float kf = clusterFuse[c];
                int pc = puffCounts[c];
                for (int p = 0; p < pc; p++)
                {
                    float px = dx - puffOffsets[c, p].X;
                    float py = dy - puffOffsets[c, p].Y;
                    float d = Mathf.Sqrt(px * px + py * py) - puffRadii[c, p];
                    cd = SmoothMin(cd, d, kf);
                }
                minD = SmoothMin(minD, cd, interFuse);
            }
            return minD;
        }

        var bytes = new byte[n * n * 4];
        const float sdfScale = 0.24f;
        const float sunShiftU = -0.024f;
        const float sunShiftV = -0.020f;
        for (int py = 0; py < n; py++)
        {
            float v = (py + 0.5f) / n;
            int row = py * n;
            for (int px = 0; px < n; px++)
            {
                float u = (px + 0.5f) / n;
                float warpX = (PeriodicValueNoise(u, v, 4, 17u) - 0.5f) * 0.032f;
                float warpY = (PeriodicValueNoise(u, v, 4, 53u) - 0.5f) * 0.032f;
                float dBase = EvalCloudSdf(u + warpX, v + warpY);
                float dSun = EvalCloudSdf(u + warpX + sunShiftU, v + warpY + sunShiftV);

                float tuft = PeriodicValueNoise(u, v, 8, 101u) * 0.5714f
                    + PeriodicValueNoise(u, v, 16, 211u) * 0.2857f
                    + PeriodicValueNoise(u, v, 32, 307u) * 0.1429f;
                float cotton = PeriodicValueNoise(u, v, 20, 409u) * 0.6667f
                    + PeriodicValueNoise(u, v, 40, 521u) * 0.3333f;

                int o = (row + px) * 4;
                bytes[o] = (byte)Mathf.Clamp(Mathf.RoundToInt((dBase / sdfScale * 0.5f + 0.5f) * 255f), 0, 255);
                bytes[o + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt((dSun / sdfScale * 0.5f + 0.5f) * 255f), 0, 255);
                bytes[o + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(tuft * 255f), 0, 255);
                bytes[o + 3] = (byte)Mathf.Clamp(Mathf.RoundToInt(cotton * 255f), 0, 255);
            }
        }
        var img = Image.CreateFromData(n, n, false, Image.Format.Rgba8, bytes);
        _sharedCloudLut = ImageTexture.CreateFromImage(img);
        return _sharedCloudLut;
    }

    // 多项式平滑最小值，用于自然融合重叠云泡形成饱满积云轮廓。
    private static float SmoothMin(float a, float b, float k)
    {
        float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
        return Mathf.Min(a, b) - h * h * k * 0.25f;
    }

    // 环面周期哈希值，用于生成严格无缝平铺的云团噪波纹理。
    private static float PeriodicHash(int ix, int iy, int period, uint seed)
    {
        int wx = ((ix % period) + period) % period;
        int wy = ((iy % period) + period) % period;
        uint h = (uint)(wx * 374761393 + wy * 668265263) ^ (seed * 1274126177u);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0x00FFFFFFu) / 16777215f;
    }

    // 环面无缝平滑值噪波（C2 五次缓动插值）。
    private static float PeriodicValueNoise(float u, float v, int period, uint seed)
    {
        float x = u * period;
        float y = v * period;
        int ix = Mathf.FloorToInt(x);
        int iy = Mathf.FloorToInt(y);
        float fx = x - ix;
        float fy = y - iy;
        float ux = fx * fx * fx * (fx * (fx * 6f - 15f) + 10f);
        float uy = fy * fy * fy * (fy * (fy * 6f - 15f) + 10f);
        float v00 = PeriodicHash(ix, iy, period, seed);
        float v10 = PeriodicHash(ix + 1, iy, period, seed);
        float v01 = PeriodicHash(ix, iy + 1, period, seed);
        float v11 = PeriodicHash(ix + 1, iy + 1, period, seed);
        return Mathf.Lerp(Mathf.Lerp(v00, v10, ux), Mathf.Lerp(v01, v11, ux), uy);
    }

    // 将全屏深度重建阴影遮罩挂接到当前镜头，并按给定世界边界初始化动态视野纹理与棉花糖云雾查找表。
    public void Setup(
        Camera3D camera,
        Vector4? worldBounds = null,
        uint occluderLayer = E.TerrainCollisionLayer,
        Func<Vector3, bool> allowValleyMistAt = null)
    {
        if (GodotObject.IsInstanceValid(_overlayQuad)) _overlayQuad.QueueFree();
        _overlayQuad = null;
        if (!GodotObject.IsInstanceValid(camera)) return;
        Name = E.VisionNodeName;
        _camera = camera;
        _worldBounds = worldBounds ?? new Vector4(E.VisionWorldMinX, E.VisionWorldMaxX, E.VisionWorldMinZ, E.VisionWorldMaxZ);
        _occluderLayer = occluderLayer;
        _allowValleyMistAt = allowValleyMistAt;

        _visibilityImage = Image.CreateEmpty(E.VisionGridSize, E.VisionGridSize, false, Image.Format.R8);
        _visibilityImage.Fill(Colors.White);
        _visibilityTex = ImageTexture.CreateFromImage(_visibilityImage);

        _overlayMat = new ShaderMaterial { Shader = GD.Load<Shader>(E.VisionShaderPath) };
        _overlayMat.SetShaderParameter(E.ParamVisibilityTex, _visibilityTex);
        _overlayMat.SetShaderParameter(E.ParamCloudLut, GetOrBuildCloudLut());
        _overlayMat.SetShaderParameter(E.ParamWorldBounds, _worldBounds);
        _overlayMat.SetShaderParameter(E.ParamShadowStrength, 0f);
        _overlayMat.SetShaderParameter(E.ParamValleyMistHeight, E.ValleyMistHeight);

        _overlayQuad = new MeshInstance3D
        {
            Name = E.VisionQuadNodeName,
            Mesh = new QuadMesh { Size = new Vector2(2f, 2f) },
            MaterialOverride = _overlayMat,
            ExtraCullMargin = E.VisionQuadCullMargin,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false
        };
        _camera.AddChild(_overlayQuad);
    }

    // 施放强力破雾技时触发 3.5 秒大气浪破雾，临时大幅拓宽视野。
    public void TriggerDispelWave()
    {
        DispelRemaining = E.FogDispelDuration;
        _updateTimer = 0f;
    }

    // 清空已探索缓存并复位破雾计时（切场景、切模式或复位时调用）。
    public void ResetExploration()
    {
        Array.Clear(_explored, 0, _explored.Length);
        DispelRemaining = 0f;
        _updateTimer = 0f;
        _lastRebuildXZ = new(float.NaN, float.NaN);
        _lastRebuildRadius = -1f;
    }

    // 推进破雾计时、重算有效视野半径，并周期刷新战争阴影贴图与棉花糖云雾遮罩参数。
    public void Advance(
        float elapsed,
        Node3D observer,
        TimeOfDayLightingSpec time,
        WeatherSpec weather,
        IReadOnlyList<IVisionLightSource> lightSources,
        PhysicsDirectSpaceState3D spaceState,
        float weatherIntensity = E.WeatherIntensityDefault)
    {
        if (DispelRemaining > 0f) DispelRemaining = Mathf.Max(0f, DispelRemaining - elapsed);
        _clock += elapsed;

        Vector3 origin = GodotObject.IsInstanceValid(observer) ? observer.GlobalPosition : Vector3.Zero;
        ObserverElevation = E.ClassifyElevation(origin.Y);

        bool inValley = ObserverElevation == ElevationZone.Valley;
        bool active = time.EnableVisionShadow || weather.EnableVisionShadow || inValley;
        IsShadowActive = active;

        float intensity = weather.HasIntensityParam
            ? Mathf.Clamp(weatherIntensity, E.WeatherIntensityMin, E.WeatherIntensityMax)
            : E.WeatherIntensityDefault;
        float intensityShadowScale = intensity <= E.WeatherIntensityDefault
            ? Mathf.Lerp(0.45f, D.Unit, (intensity - E.WeatherIntensityMin) / (E.WeatherIntensityDefault - E.WeatherIntensityMin))
            : Mathf.Lerp(D.Unit, 1.24f, (intensity - E.WeatherIntensityDefault) / (E.WeatherIntensityMax - E.WeatherIntensityDefault));
        float weatherShadow = Mathf.Min(E.WeatherShadowStrengthCap, weather.ShadowStrength * intensityShadowScale);

        float baseRadius = Mathf.Min(time.BaseVisionRadius, weather.VisionRadiusCap);
        if (inValley && !time.EnableVisionShadow && !weather.EnableVisionShadow)
            baseRadius = E.FullSightRadius;

        float elevationMod = ObserverElevation switch
        {
            ElevationZone.Highland => E.HighlandVisionBonus,
            ElevationZone.Valley => -E.ValleyVisionPenalty,
            _ => 0f
        };
        float dispelBonus = DispelRemaining > 0f
            ? E.FogDispelRadiusBonus * Mathf.Clamp(DispelRemaining / 0.8f, 0f, D.Unit)
            : 0f;

        EffectiveVisionRadius = active
            ? Mathf.Max(E.MinEffectiveVisionRadius, baseRadius + elevationMod + dispelBonus)
            : E.FullSightRadius;

        float strength = Mathf.Max(time.ShadowStrength, weatherShadow);
        if (inValley) strength = Mathf.Max(strength, E.ValleyShadowBoost);
        if (DispelRemaining > 0f) strength *= 0.55f;

        Color shadowColor = weather.EnableVisionShadow && (!time.EnableVisionShadow || weatherShadow >= time.ShadowStrength)
            ? weather.ShadowColor
            : time.ShadowColor;

        float valleyMist = weather.Weather == WeatherType.HeavyFog ? Mathf.Min(0.85f, 0.55f * Mathf.Clamp(intensity, 0.40f, 1.45f))
            : weather.Weather == WeatherType.Snowfall ? Mathf.Min(0.65f, 0.32f * Mathf.Clamp(intensity, 0.45f, 1.40f))
            : time.Preset == TimeOfDayPreset.Night ? 0.28f : 0.16f;

        float noiseStrength = weather.Weather == WeatherType.HeavyFog ? E.HeavyFogNoiseStrength
            : weather.Weather == WeatherType.Snowfall ? E.SnowfallFogNoiseStrength
            : inValley ? E.ValleyFogNoiseStrength
            : time.EnableVisionShadow ? E.NightFogNoiseStrength : 0f;
        float edgeWarp = weather.Weather == WeatherType.HeavyFog ? E.HeavyFogEdgeWarp
            : weather.Weather == WeatherType.Snowfall ? E.SnowfallFogEdgeWarp
            : inValley ? E.ValleyFogEdgeWarp
            : time.EnableVisionShadow ? E.NightFogEdgeWarp : 0f;
        Color fogHighlight = (weather.Weather == WeatherType.HeavyFog ? weather.ParticleColor : time.FogColor)
            .Lerp(time.SunColor, E.FogCrestHighlightBoost * 0.35f)
            .Lerp(Colors.White, E.FogCrestHighlightBoost * 0.55f);
        float fogWispStrength = weather.Weather == WeatherType.HeavyFog ? E.HeavyFogWispStrength : 0f;
        FogDensityScale = weather.Weather == WeatherType.HeavyFog ? intensity : E.WeatherIntensityDefault;
        (Color fogBelly, Color fogBody, Color fogCrest) = time.Preset switch
        {
            TimeOfDayPreset.Night => (E.NightCloudBelly, E.NightCloudBody, E.NightCloudCrest),
            TimeOfDayPreset.Dusk => (E.DuskCloudBelly, E.DuskCloudBody, E.DuskCloudCrest),
            _ => (E.DayCloudBelly, E.DayCloudBody, E.DayCloudCrest)
        };

        if (GodotObject.IsInstanceValid(_overlayQuad))
        {
            bool allowValley = _allowValleyMistAt == null || _allowValleyMistAt(origin);
            bool showOverlay = (active && strength > 0.01f) || (valleyMist > 0.01f && allowValley && (active || inValley || weather.Weather != WeatherType.Clear));
            _overlayQuad.Visible = showOverlay;
            if (showOverlay)
            {
                _overlayMat.SetShaderParameter(E.ParamShadowStrength, active ? strength : 0f);
                _overlayMat.SetShaderParameter(E.ParamShadowColor, shadowColor);
                _overlayMat.SetShaderParameter(E.ParamValleyMistStrength, valleyMist);
                _overlayMat.SetShaderParameter(E.ParamValleyMistColor, weather.Weather == WeatherType.HeavyFog ? weather.ShadowColor : time.FogColor);
                _overlayMat.SetShaderParameter(E.ParamFogTime, _clock);
                _overlayMat.SetShaderParameter(E.ParamFogNoiseStrength, noiseStrength);
                _overlayMat.SetShaderParameter(E.ParamFogEdgeWarp, edgeWarp);
                _overlayMat.SetShaderParameter(E.ParamFogHighlightColor, new Color(fogHighlight.R, fogHighlight.G, fogHighlight.B, D.Unit));
                _overlayMat.SetShaderParameter(E.ParamFogWispStrength, fogWispStrength);
                _overlayMat.SetShaderParameter(E.ParamFogBellyColor, fogBelly);
                _overlayMat.SetShaderParameter(E.ParamFogBodyColor, fogBody);
                _overlayMat.SetShaderParameter(E.ParamFogCrestColor, fogCrest);
                _overlayMat.SetShaderParameter(E.ParamFogDensityScale, FogDensityScale);
            }
        }

        if (!active) return;
        _updateTimer -= elapsed;
        if (_updateTimer > 0f) return;
        _updateTimer = E.VisionUpdateInterval;

        RebuildVisibilityTexture(origin, lightSources, spaceState, observer is PhysicsBody3D body ? body.GetRid() : default);
    }

    // 围绕观察者发射 72 条水平视线射线并叠加场景注册的所有激活光源，生成柔边战争阴影纹理（支持脏检查与光源网格 AABB 剔除）。
    private void RebuildVisibilityTexture(
        Vector3 origin,
        IReadOnlyList<IVisionLightSource> lightSources,
        PhysicsDirectSpaceState3D spaceState,
        Rid excludeRid)
    {
        float radius = EffectiveVisionRadius;
        _activeLights.Clear();
        int lightsHash = 17;
        if (lightSources != null)
        {
            for (int i = 0; i < lightSources.Count; i++)
            {
                var src = lightSources[i];
                if (src == null || (src is GodotObject gobj && !GodotObject.IsInstanceValid(gobj))) continue;
                if (src.IsVisionLightActive && src.VisionLightRadius > 0.01f)
                {
                    Vector3 lp = src.LightWorldPosition;
                    _activeLights.Add((lp.X, lp.Z, src.VisionLightRadius));
                    lightsHash = HashCode.Combine(lightsHash, Mathf.RoundToInt(lp.X * 10f), Mathf.RoundToInt(lp.Z * 10f), Mathf.RoundToInt(src.VisionLightRadius * 10f));
                }
            }
        }

        Vector2 curXZ = new(origin.X, origin.Z);
        if (!float.IsNaN(_lastRebuildXZ.X) &&
            curXZ.DistanceSquaredTo(_lastRebuildXZ) < 0.0004f &&
            Mathf.Abs(radius - _lastRebuildRadius) < 0.02f &&
            lightsHash == _lastLightsHash)
            return;
        _lastRebuildXZ = curXZ;
        _lastRebuildRadius = radius;
        _lastLightsHash = lightsHash;

        float eyeY = origin.Y + E.VisionRayEyeHeight;
        _visionExclude.Clear();
        if (excludeRid.IsValid) _visionExclude.Add(excludeRid);
        _visionRay.CollisionMask = _occluderLayer;
        _visionRay.Exclude = _visionExclude;
        Vector3 rayFrom = new(origin.X, eyeY, origin.Z);
        _visionRay.From = rayFrom;

        for (int i = 0; i < E.VisionRayCount; i++)
        {
            Vector2 dir = RayDirs[i];
            float hitDist = radius;
            if (spaceState != null)
            {
                _visionRay.To = new Vector3(origin.X + dir.X * radius, eyeY, origin.Z + dir.Y * radius);
                using var hit = spaceState.IntersectRay(_visionRay);
                if (hit.Count > 0)
                {
                    Vector3 pos = hit["position"].AsVector3();
                    float hdx = pos.X - origin.X, hdz = pos.Z - origin.Z;
                    hitDist = Mathf.Min(radius, Mathf.Sqrt(hdx * hdx + hdz * hdz) + 0.65f);
                }
            }
            _rayDistances[i] = hitDist;
        }

        int size = E.VisionGridSize;
        float minX = _worldBounds.X;
        float spanX = Mathf.Max(0.001f, _worldBounds.Y - _worldBounds.X);
        float minZ = _worldBounds.Z;
        float spanZ = Mathf.Max(0.001f, _worldBounds.W - _worldBounds.Z);
        float invSpanX = size / spanX;
        float invSpanZ = size / spanZ;
        float stepX = spanX / size;
        float stepZ = spanZ / size;
        float maxObsDist = radius + E.VisionEdgeSoftness;
        float maxObsDistSq = maxObsDist * maxObsDist;
        byte exploredFloorByte = (byte)Mathf.RoundToInt(E.VisionExploredFloor * 255f);

        for (int iz = 0; iz < size; iz++)
        {
            float wz = minZ + (iz + 0.5f) * stepZ;
            float dz = wz - origin.Z;
            float dzSq = dz * dz;
            int rowBase = iz * size;
            for (int ix = 0; ix < size; ix++)
            {
                float wx = minX + (ix + 0.5f) * stepX;
                int idx = rowBase + ix;
                float dx = wx - origin.X;
                float distSq = dx * dx + dzSq;
                byte val = 0;
                if (distSq <= maxObsDistSq)
                {
                    float dist = Mathf.Sqrt(distSq);
                    float ang = Mathf.Atan2(dz, dx);
                    if (ang < 0f) ang += Mathf.Tau;
                    float fIdx = ang / Mathf.Tau * E.VisionRayCount;
                    int r0 = ((int)fIdx) % E.VisionRayCount;
                    int r1 = (r0 + 1) % E.VisionRayCount;
                    float frac = fIdx - Mathf.Floor(fIdx);
                    float maxDist = Mathf.Lerp(_rayDistances[r0], _rayDistances[r1], frac);
                    float vis = D.Unit - Mathf.SmoothStep(Mathf.Max(0f, maxDist - E.VisionEdgeSoftness), maxDist + 0.35f, dist);
                    val = (byte)Mathf.Clamp(Mathf.RoundToInt(vis * 255f), 0, 255);
                }
                if (val > _explored[idx]) _explored[idx] = val;
                byte floor = _explored[idx] > 40 ? exploredFloorByte : (byte)0;
                _current[idx] = val > floor ? val : floor;
            }
        }

        // 仅在每个激活光源的局部网格包围盒内叠加照明，大幅减少无效 Sqrt。
        for (int l = 0; l < _activeLights.Count; l++)
        {
            var light = _activeLights[l];
            float r = light.Radius;
            float rSq = r * r;
            float innerR = r * 0.55f;
            int ixMin = Mathf.Clamp(Mathf.FloorToInt((light.X - r - minX) * invSpanX), 0, size - 1);
            int ixMax = Mathf.Clamp(Mathf.CeilToInt((light.X + r - minX) * invSpanX), 0, size - 1);
            int izMin = Mathf.Clamp(Mathf.FloorToInt((light.Z - r - minZ) * invSpanZ), 0, size - 1);
            int izMax = Mathf.Clamp(Mathf.CeilToInt((light.Z + r - minZ) * invSpanZ), 0, size - 1);
            for (int iz = izMin; iz <= izMax; iz++)
            {
                float wz = minZ + (iz + 0.5f) * stepZ;
                float ldz = wz - light.Z;
                float ldzSq = ldz * ldz;
                int rowBase = iz * size;
                for (int ix = ixMin; ix <= ixMax; ix++)
                {
                    float wx = minX + (ix + 0.5f) * stepX;
                    float ldx = wx - light.X;
                    float lDistSq = ldx * ldx + ldzSq;
                    if (lDistSq > rSq) continue;
                    float lDist = Mathf.Sqrt(lDistSq);
                    float lVis = D.Unit - Mathf.SmoothStep(innerR, r, lDist);
                    byte lByte = (byte)Mathf.Clamp(Mathf.RoundToInt(lVis * 255f), 0, 255);
                    int idx = rowBase + ix;
                    if (lByte > _explored[idx]) _explored[idx] = lByte;
                    if (lByte > _current[idx]) _current[idx] = lByte;
                }
            }
        }

        _visibilityImage.SetData(size, size, false, Image.Format.R8, _current);
        _visibilityTex.Update(_visibilityImage);
    }

    // 查询世界坐标当前是否位于观察者或任意激活照明源的可见区域内（供隐藏未惊动伏兵使用）。
    public bool IsWorldPointVisible(Vector3 worldPos) => SampleVisibility(worldPos.X, worldPos.Z) >= E.VisionEnemyHideThreshold;

    // 按世界坐标采样当前战争阴影可见度（0 为黑幕未探明，1 为完全清晰，供小地图实时绘制战争阴影）。
    public float SampleVisibility(float worldX, float worldZ)
    {
        if (!IsShadowActive) return 1f;
        int size = E.VisionGridSize;
        float spanX = Mathf.Max(0.001f, _worldBounds.Y - _worldBounds.X);
        float spanZ = Mathf.Max(0.001f, _worldBounds.W - _worldBounds.Z);
        int ix = Mathf.Clamp(Mathf.FloorToInt((worldX - _worldBounds.X) / spanX * size), 0, size - 1);
        int iz = Mathf.Clamp(Mathf.FloorToInt((worldZ - _worldBounds.Z) / spanZ * size), 0, size - 1);
        return _current[iz * size + ix] / 255f;
    }
}
