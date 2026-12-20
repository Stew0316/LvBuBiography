using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using E = LvBuBiography.EnvironmentSettings;
using C = LvBuBiography.CourtyardBuildSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 第八阶段战场环境总控：统一调度昼夜、地表、天气、东侧山坡山谷地形区、战争阴影视野与双向战斗加成。
public partial class EnvironmentDirector : Node3D
{
    public static EnvironmentDirector Active { get; private set; }

    public TimeOfDayPreset TimeOfDay { get; private set; } = TimeOfDayPreset.Day;
    public TerrainBiome Biome { get; private set; } = TerrainBiome.Stone;
    public WeatherType Weather { get; private set; } = WeatherType.Clear;
    public bool HasWeatherIntensity => E.GetWeather(Weather).HasIntensityParam;
    public float WeatherIntensity => HasWeatherIntensity ? _weatherIntensities[(int)Weather] : 0f;

    public TerrainFieldBuilder TerrainField => _field;
    public WeatherFx WeatherParticles => _weatherFx;
    public BattlefieldVision Vision => _vision;

    public event Action EnvironmentChanged;

    private readonly float[] _weatherIntensities = new float[E.WeatherPresets.Length];
    private WorldEnvironment _worldEnv;
    private DirectionalLight3D _sunLight, _fillLight;
    private ShaderMaterial _outerGroundMat;
    private TerrainFieldBuilder _field;
    private WeatherFx _weatherFx;
    private BattlefieldVision _vision;

    // 绑定演武院灯光与环境节点，搭建东侧野外地形区、天气粒子与战争阴影视野系统。
    public void Initialize(Node3D courtyardStage, Camera3D camera)
    {
        Name = E.DirectorNodeName;
        Active = this;
        for (int i = 0; i < E.WeatherPresets.Length; i++)
            _weatherIntensities[i] = E.WeatherPresets[i].DefaultIntensity;

        _worldEnv = FindDescendants(courtyardStage).OfType<WorldEnvironment>().FirstOrDefault();
        var lights = FindDescendants(courtyardStage).OfType<DirectionalLight3D>().ToArray();
        _sunLight = lights.FirstOrDefault(l => l.Name == C.SunName) ?? lights.FirstOrDefault();
        _fillLight = lights.FirstOrDefault(l => l != _sunLight);
        _outerGroundMat = FindDescendants(courtyardStage).OfType<MeshInstance3D>()
            .FirstOrDefault(m => m.Mesh is BoxMesh b && b.Size.X > 60f)?.MaterialOverride as ShaderMaterial;

        _field = new TerrainFieldBuilder();
        AddChild(_field);
        _field.Build(courtyardStage);

        _weatherFx = new WeatherFx();
        AddChild(_weatherFx);

        _vision = new BattlefieldVision();
        AddChild(_vision);
        _vision.Setup(camera);

        ApplyAllPresets(notify: false);
    }

    // 离开场景树时清理静态全局引用。
    public override void _ExitTree()
    {
        if (Active == this) Active = null;
    }

    // 切换当前时段预设（白天 / 黄昏 / 黑夜）并刷新光照与战争阴影。
    public void SetTimeOfDay(TimeOfDayPreset preset)
    {
        if (TimeOfDay == preset) return;
        TimeOfDay = preset;
        ApplyAllPresets(notify: true);
    }

    // 切换当前地表生态（石砖 / 草地 / 沙漠 / 雪地）并刷新材质、高草与战斗参数。
    public void SetBiome(TerrainBiome biome)
    {
        if (Biome == biome) return;
        Biome = biome;
        ApplyAllPresets(notify: true);
    }

    // 切换当前天气（晴朗 / 雨天 / 大雾 / 下雪天）并刷新雾效、粒子与战争阴影。
    public void SetWeather(WeatherType weather)
    {
        if (Weather == weather) return;
        Weather = weather;
        ApplyAllPresets(notify: true);
    }

    // 查询指定天气当前的强度参数（晴天返回 0；雨天/大雾/下雪天返回对应密度或浓度倍率）。
    public float GetWeatherIntensity(WeatherType weather)
        => E.GetWeather(weather).HasIntensityParam ? _weatherIntensities[(int)weather] : 0f;

    // 调节当前激活天气的密度/浓度参数（晴天无效果时自动忽略）。
    public void SetWeatherIntensity(float intensity) => SetWeatherIntensity(Weather, intensity);

    // 调节指定天气的密度/浓度参数（晴天忽略；若为当前激活天气则立即刷新雾效与粒子）。
    public void SetWeatherIntensity(WeatherType weather, float intensity)
    {
        if (!E.GetWeather(weather).HasIntensityParam) return;
        float clamped = Mathf.Clamp(intensity, E.WeatherIntensityMin, E.WeatherIntensityMax);
        int idx = (int)weather;
        if (Mathf.IsEqualApprox(_weatherIntensities[idx], clamped)) return;
        _weatherIntensities[idx] = clamped;
        if (Weather == weather)
            ApplyAllPresets(notify: true, resetExploration: false);
    }

    // 一次性设定三层环境组合与可选天气强度参数（用于关卡预设或自动化验收）。
    public void SetEnvironment(TimeOfDayPreset time, TerrainBiome biome, WeatherType weather, float? weatherIntensity = null)
    {
        TimeOfDay = time;
        Biome = biome;
        Weather = weather;
        if (weatherIntensity.HasValue && E.GetWeather(weather).HasIntensityParam)
            _weatherIntensities[(int)weather] = Mathf.Clamp(weatherIntensity.Value, E.WeatherIntensityMin, E.WeatherIntensityMax);
        ApplyAllPresets(notify: true);
    }

    // 复位火油桶、拒马与战争阴影探索缓存（保留当前选择的环境组合，或按需复位环境）。
    public void ResetField(bool resetEnvironment = false)
    {
        _field?.ResetProps();
        _vision?.ResetExploration();
        if (resetEnvironment)
            SetEnvironment(TimeOfDayPreset.Day, TerrainBiome.Stone, WeatherType.Clear);
    }

    // 推进火盆、火域、拒马、天气粒子与战争阴影视野刷新。
    public void Advance(float elapsed, Node3D observer)
    {
        _field?.Advance(elapsed);
        Vector3 anchor = observer?.GlobalPosition ?? Vector3.Zero;
        _weatherFx?.Advance(elapsed, anchor);
        _vision?.Advance(elapsed, observer, E.GetTime(TimeOfDay), E.GetWeather(Weather), _field,
            IsInsideTree() ? GetWorld3D().DirectSpaceState : null, WeatherIntensity);
    }

    // 吕布发动强力气浪技（横扫千军 / 震天戟 / 武神降临）时触发 3.5 秒霸气破雾。
    public void NotifySkillDispel(string skillId)
    {
        if (skillId == LvBuSkillSettings.SweepId ||
            skillId == LvBuSkillSettings.EarthshakerId ||
            skillId == WarGodSettings.AwakenId)
        {
            _vision?.TriggerDispelWave();
        }
    }

    // 将三层预设参数与当前天气强度同步应用到世界光照、雾效、地面着色器、火盆与天气粒子。
    private void ApplyAllPresets(bool notify, bool resetExploration = true)
    {
        var time = E.GetTime(TimeOfDay);
        var biome = E.GetBiome(Biome);
        var weather = E.GetWeather(Weather);
        float intensity = WeatherIntensity;

        if (_worldEnv?.Environment != null)
        {
            var env = _worldEnv.Environment;
            float extraFog = weather.ExtraFogDensity;
            if (weather.HasIntensityParam && extraFog > 0f)
                extraFog *= Mathf.Clamp(intensity, E.WeatherFogDensityMinScale, E.WeatherFogDensityMaxScale);
            env.BackgroundColor = time.BackgroundColor.Lerp(weather.FogTint, extraFog > 0f ? 0.25f : 0f);
            env.AmbientLightColor = time.AmbientColor.Lerp(weather.FogTint, extraFog > 0f ? 0.22f : 0f);
            env.AmbientLightEnergy = time.AmbientEnergy;
            env.FogEnabled = true;
            env.FogLightColor = extraFog > 0f ? time.FogColor.Lerp(weather.FogTint, 0.65f) : time.FogColor;
            env.FogDensity = time.FogDensity + extraFog;
        }
        if (_sunLight != null)
        {
            _sunLight.LightColor = time.SunColor;
            _sunLight.LightEnergy = weather.Weather == WeatherType.HeavyFog ? time.SunEnergy * 0.72f : time.SunEnergy;
            _sunLight.RotationDegrees = time.SunRotation;
        }
        if (_fillLight != null)
        {
            _fillLight.LightColor = time.FillColor;
            _fillLight.LightEnergy = time.FillEnergy;
        }
        if (_outerGroundMat != null)
            _outerGroundMat.SetShaderParameter(C.TintParameter, biome.CourtyardTint);

        _field?.ApplyBiomeAndWeather(biome, Weather);
        _field?.ApplyTimeOfDay(time);
        _weatherFx?.ApplyEnvironment(time, weather, intensity);
        if (resetExploration) _vision?.ResetExploration();

        if (notify) EnvironmentChanged?.Invoke();
    }

    // 返回当前地表对步战移动速度的倍率（沙漠 -8%，其余 1.0）。
    public float FootMoveSpeedScale() => E.GetBiome(Biome).FootMoveScale;

    // 返回当前地表对坐骑移动速度的倍率（名驹免疫沙漠减速）。
    public float MountMoveSpeedScale() => E.GetBiome(Biome).MountImmuneToSlow ? D.Unit : E.GetBiome(Biome).FootMoveScale;

    // 返回当前地表对重击与破防击退距离的倍率（雪地 +18%，沙漠 -8%）。
    public float KnockbackScale() => E.GetBiome(Biome).KnockbackScale;

    // 返回当前地表与天气叠加后的架势自然恢复倍率（雪地 -12%、下雪天 -10%）。
    public float PostureRecoveryScale() => E.GetBiome(Biome).PostureRecoveryScale * E.GetWeather(Weather).PostureRecoveryScale;

    // 返回当前天气对步战闪避滑步距离的倍率（雨天 +8%）。
    public float DodgeDistanceScale() => E.GetWeather(Weather).DodgeDistanceScale;

    // 返回雨天对雷电招式（雷霆斩）的伤害与破势导电加成倍率。
    public (float DamageScale, float PostureScale) ThunderSkillMultipliers(bool isLightningSkill)
    {
        if (!isLightningSkill) return (D.Unit, D.Unit);
        var w = E.GetWeather(Weather);
        return (w.ThunderDamageMultiplier, w.ThunderPostureMultiplier);
    }

    // 判定攻击方是否占据山坡高地优势（高出目标 ≥ 0.85m 时伤害 +12%、破势 +15%）。
    public (float DamageScale, float PostureScale) HighGroundMultipliers(Vector3 attackerPos, Vector3 defenderPos)
    {
        if (attackerPos.Y - defenderPos.Y >= E.HighGroundAdvantageMinDiff)
            return (E.HighGroundDamageBonus, E.HighGroundPostureBonus);
        return (D.Unit, D.Unit);
    }

    // 返回当前地表与天气共同决定的火油火域持续时间倍率（草地延长、雨天减半）。
    public float FireDurationScale() => E.GetBiome(Biome).FireDurationScale * E.GetWeather(Weather).FireDurationScale;

    // 返回当前地表决定的火油火域覆盖半径倍率（草地扩大）。
    public float FireRadiusScale() => E.GetBiome(Biome).FireRadiusScale;

    // 返回当前天气对弓箭手射程的缩放倍率（雨天/大雾/下雪缩减）。
    public float ArcherRangeScale() => E.GetWeather(Weather).ArcherRangeScale;

    // 返回当前天气对弓箭手装填冷却的倍率（雨天/大雾/下雪变慢）。
    public float ArcherCooldownScale() => E.GetWeather(Weather).ArcherCooldownScale;

    // 返回方案 A「敌我同盲」下敌方单位的索敌距离缩放倍率（受黑夜、天气与山谷共同影响）。
    public float EnemySightMultiplier(Vector3 observerPos)
    {
        float scale = E.GetWeather(Weather).EnemySightScale;
        if (TimeOfDay == TimeOfDayPreset.Night) scale = Mathf.Min(scale, E.NightEnemySightScale);
        if (E.ClassifyElevation(observerPos.Y) == ElevationZone.Valley) scale *= E.ValleyEnemySightScale;
        return scale;
    }

    // 递归遍历节点子树以定位场景灯光与地面材质。
    private static IEnumerable<Node> FindDescendants(Node root)
    {
        if (root == null) yield break;
        yield return root;
        foreach (Node child in root.GetChildren())
            foreach (Node found in FindDescendants(child))
                yield return found;
    }
}
