using Godot;
using System.Collections.Generic;
using E = LvBuBiography.EnvironmentSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 方案 A 轻量战争阴影视野系统：支持动态视野圈、墙体与山脊射线遮挡、火盆/火油照明圈、高地增益与霸气破雾。
public partial class BattlefieldVision : Node
{
    public bool IsShadowActive { get; private set; }
    public float EffectiveVisionRadius { get; private set; } = E.FullSightRadius;
    public float DispelRemaining { get; private set; }
    public float FogDensityScale { get; private set; } = E.WeatherIntensityDefault;
    public ElevationZone ObserverElevation { get; private set; } = ElevationZone.Flat;

    private Camera3D _camera;
    private MeshInstance3D _overlayQuad;
    private ShaderMaterial _overlayMat;
    private Image _visibilityImage;
    private ImageTexture _visibilityTex;
    private readonly byte[] _explored = new byte[E.VisionGridSize * E.VisionGridSize];
    private readonly byte[] _current = new byte[E.VisionGridSize * E.VisionGridSize];
    private readonly float[] _rayDistances = new float[E.VisionRayCount];
    private float _updateTimer;
    private float _clock;

    // 将全屏深度重建阴影遮罩挂接到当前镜头，并初始化动态视野遮罩纹理。
    public void Setup(Camera3D camera)
    {
        Name = E.VisionNodeName;
        _camera = camera;
        _visibilityImage = Image.CreateEmpty(E.VisionGridSize, E.VisionGridSize, false, Image.Format.R8);
        _visibilityImage.Fill(Colors.White);
        _visibilityTex = ImageTexture.CreateFromImage(_visibilityImage);

        _overlayMat = new ShaderMaterial { Shader = GD.Load<Shader>(E.VisionShaderPath) };
        _overlayMat.SetShaderParameter(E.ParamVisibilityTex, _visibilityTex);
        _overlayMat.SetShaderParameter(E.ParamWorldBounds, new Vector4(E.VisionWorldMinX, E.VisionWorldMaxX, E.VisionWorldMinZ, E.VisionWorldMaxZ));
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

    // 吕布施放横扫、震天戟或武神降临时触发 3.5 秒大气浪破雾，临时大幅拓宽视野。
    public void TriggerDispelWave()
    {
        DispelRemaining = E.FogDispelDuration;
        _updateTimer = 0f;
    }

    // 清空已探索缓存并复位破雾计时（切模式或复位时调用）。
    public void ResetExploration()
    {
        System.Array.Clear(_explored, 0, _explored.Length);
        DispelRemaining = 0f;
        _updateTimer = 0f;
    }

    // 推进破雾计时、重算有效视野半径，并周期刷新战争阴影贴图与遮罩参数（含雾气浓度调节）。
    public void Advance(
        float elapsed,
        Node3D observer,
        TimeOfDayLightingSpec time,
        WeatherSpec weather,
        TerrainFieldBuilder field,
        PhysicsDirectSpaceState3D spaceState,
        float weatherIntensity = E.WeatherIntensityDefault)
    {
        if (DispelRemaining > 0f) DispelRemaining = Mathf.Max(0f, DispelRemaining - elapsed);
        _clock += elapsed;

        Vector3 origin = observer?.GlobalPosition ?? Vector3.Zero;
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

        if (_overlayQuad != null)
        {
            bool showOverlay = active || valleyMist > 0.01f && origin.X > E.FieldMinX - 2f;
            _overlayQuad.Visible = showOverlay && strength > 0.01f;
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

        if (!active) return;
        _updateTimer -= elapsed;
        if (_updateTimer > 0f) return;
        _updateTimer = E.VisionUpdateInterval;

        RebuildVisibilityTexture(origin, field, spaceState, observer is PhysicsBody3D body ? body.GetRid() : default);
    }

    // 围绕玩家发射 72 条水平视线射线并叠加火盆/火油照明圈，生成柔边战争阴影纹理。
    private void RebuildVisibilityTexture(Vector3 origin, TerrainFieldBuilder field, PhysicsDirectSpaceState3D spaceState, Rid excludeRid)
    {
        float radius = EffectiveVisionRadius;
        float eyeY = origin.Y + E.VisionRayEyeHeight;
        var exclude = excludeRid.IsValid ? new Godot.Collections.Array<Rid> { excludeRid } : new Godot.Collections.Array<Rid>();

        for (int i = 0; i < E.VisionRayCount; i++)
        {
            float angle = (float)i / E.VisionRayCount * Mathf.Tau;
            Vector3 dir = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float hitDist = radius;
            if (spaceState != null)
            {
                using var ray = PhysicsRayQueryParameters3D.Create(
                    new Vector3(origin.X, eyeY, origin.Z),
                    new Vector3(origin.X + dir.X * radius, eyeY, origin.Z + dir.Z * radius),
                    CourtyardBuildSettings.GroundLayer,
                    exclude);
                var hit = spaceState.IntersectRay(ray);
                if (hit.Count > 0)
                {
                    Vector3 pos = hit["position"].AsVector3();
                    hitDist = Mathf.Min(radius, new Vector2(pos.X - origin.X, pos.Z - origin.Z).Length() + 0.65f);
                }
            }
            _rayDistances[i] = hitDist;
        }

        var lights = new List<(float X, float Z, float Radius)>();
        if (field != null)
        {
            foreach (var brazier in field.Braziers)
                lights.Add((brazier.GlobalPosition.X, brazier.GlobalPosition.Z, E.BrazierVisionRadius));
            foreach (var barrel in field.OilBarrels)
                if (barrel.IsBurning)
                    lights.Add((barrel.GlobalPosition.X, barrel.GlobalPosition.Z, E.OilFireVisionRadius));
        }

        int size = E.VisionGridSize;
        float spanX = E.VisionWorldMaxX - E.VisionWorldMinX;
        float spanZ = E.VisionWorldMaxZ - E.VisionWorldMinZ;

        for (int iz = 0; iz < size; iz++)
        {
            float wz = E.VisionWorldMinZ + ((iz + 0.5f) / size) * spanZ;
            for (int ix = 0; ix < size; ix++)
            {
                float wx = E.VisionWorldMinX + ((ix + 0.5f) / size) * spanX;
                int idx = iz * size + ix;

                float dx = wx - origin.X;
                float dz = wz - origin.Z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                float vis = 0f;
                if (dist <= radius + E.VisionEdgeSoftness)
                {
                    float ang = Mathf.Atan2(dz, dx);
                    if (ang < 0f) ang += Mathf.Tau;
                    float fIdx = ang / Mathf.Tau * E.VisionRayCount;
                    int r0 = ((int)fIdx) % E.VisionRayCount;
                    int r1 = (r0 + 1) % E.VisionRayCount;
                    float frac = fIdx - Mathf.Floor(fIdx);
                    float maxDist = Mathf.Lerp(_rayDistances[r0], _rayDistances[r1], frac);
                    vis = D.Unit - Mathf.SmoothStep(Mathf.Max(0f, maxDist - E.VisionEdgeSoftness), maxDist + 0.35f, dist);
                }

                for (int l = 0; l < lights.Count; l++)
                {
                    var light = lights[l];
                    float ldx = wx - light.X;
                    float ldz = wz - light.Z;
                    float lDist = Mathf.Sqrt(ldx * ldx + ldz * ldz);
                    if (lDist <= light.Radius)
                    {
                        float lVis = D.Unit - Mathf.SmoothStep(light.Radius * 0.55f, light.Radius, lDist);
                        if (lVis > vis) vis = lVis;
                    }
                }

                byte val = (byte)Mathf.Clamp(Mathf.RoundToInt(vis * 255f), 0, 255);
                if (val > _explored[idx]) _explored[idx] = val;
                byte floor = (byte)(_explored[idx] > 40 ? Mathf.RoundToInt(E.VisionExploredFloor * 255f) : 0);
                _current[idx] = val > floor ? val : floor;
            }
        }

        _visibilityImage.SetData(size, size, false, Image.Format.R8, _current);
        _visibilityTex.Update(_visibilityImage);
    }

    // 查询世界坐标当前是否位于玩家或火盆/火油的可见区域内（供隐藏未惊动伏兵使用）。
    public bool IsWorldPointVisible(Vector3 worldPos)
    {
        if (!IsShadowActive) return true;
        int size = E.VisionGridSize;
        int ix = Mathf.Clamp(Mathf.FloorToInt((worldPos.X - E.VisionWorldMinX) / (E.VisionWorldMaxX - E.VisionWorldMinX) * size), 0, size - 1);
        int iz = Mathf.Clamp(Mathf.FloorToInt((worldPos.Z - E.VisionWorldMinZ) / (E.VisionWorldMaxZ - E.VisionWorldMinZ) * size), 0, size - 1);
        return _current[iz * size + ix] / 255f >= E.VisionEnemyHideThreshold;
    }
}
