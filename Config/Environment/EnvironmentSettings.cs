using Godot;

namespace LvBuBiography;

// 战场时段预设枚举：白天、黄昏、黑夜。
public enum TimeOfDayPreset
{
    Day = 0,
    Dusk = 1,
    Night = 2
}

// 地表地形生态枚举：演武石砖、草地、沙漠、雪地。
public enum TerrainBiome
{
    Stone = 0,
    Grassland = 1,
    Desert = 2,
    Snowfield = 3
}

// 战场天气类型枚举：晴朗、雨天、大雾、下雪天。
public enum WeatherType
{
    Clear = 0,
    Rain = 1,
    HeavyFog = 2,
    Snowfall = 3
}

// 角色当前所处的地形高度带：平地、北侧高地、南侧山谷。
public enum ElevationZone
{
    Flat = 0,
    Highland = 1,
    Valley = 2
}

// 单个时段的光照、天空与阴影基础配置。
public readonly record struct TimeOfDayLightingSpec(
    TimeOfDayPreset Preset,
    string NameKey,
    Color BackgroundColor,
    Color AmbientColor,
    float AmbientEnergy,
    Color SunColor,
    float SunEnergy,
    Vector3 SunRotation,
    Color FillColor,
    float FillEnergy,
    Color FogColor,
    float FogDensity,
    bool EnableVisionShadow,
    float BaseVisionRadius,
    float ShadowStrength,
    Color ShadowColor,
    float BrazierLightScale);

// 单个地表的配色、岩石覆层与双向战斗数值修正配置。
public readonly record struct TerrainBiomeSpec(
    TerrainBiome Biome,
    string NameKey,
    Color FlatColor,
    Color SlopeColor,
    Color ValleyColor,
    Color AccentColor,
    Color CourtyardTint,
    Color RockBaseColor,
    Color RockTopColor,
    float RockTopAmount,
    float FootMoveScale,
    bool MountImmuneToSlow,
    float KnockbackScale,
    float PostureRecoveryScale,
    float FireDurationScale,
    float FireRadiusScale,
    bool ShowTallGrass,
    bool ShowMeadowBushes,
    bool ShowDesertScrub,
    bool ShowSnowCrystals);

// 单种天气的雾效、粒子与战斗联动配置。
public readonly record struct WeatherSpec(
    WeatherType Weather,
    string NameKey,
    float ExtraFogDensity,
    Color FogTint,
    bool EnableVisionShadow,
    float VisionRadiusCap,
    float ShadowStrength,
    Color ShadowColor,
    float ThunderDamageMultiplier,
    float ThunderPostureMultiplier,
    float DodgeDistanceScale,
    float FireDurationScale,
    float PostureRecoveryScale,
    float ArcherRangeScale,
    float ArcherCooldownScale,
    float EnemySightScale,
    int ParticleCount,
    Color ParticleColor,
    bool HasIntensityParam,
    string IntensityLabelKey,
    float DefaultIntensity);

// 第八阶段：特殊地形（山坡/高台/山谷）、战争阴影视野、昼夜、地表、天气与互动机关的全部静态配置。
public static class EnvironmentSettings
{
    public const Key TogglePanelKey = Key.U;
    public const Key TeleportFieldKey = Key.F7;

    // 节点与着色器路径常量。
    public const string DirectorNodeName = "EnvironmentDirector";
    public const string FieldNodeName = "EastTerrainField";
    public const string WeatherNodeName = "WeatherFx";
    public const string VisionNodeName = "BattlefieldVision";
    public const string VisionQuadNodeName = "VisionOverlayQuad";
    public const string PanelNodeName = "EnvironmentPanel";
    public const string VisionShaderPath = "res://Config/Environment/VisionOverlay.gdshader";
    public const string TerrainShaderPath = "res://Config/Environment/TerrainField.gdshader";
    public const string GrassShaderPath = "res://Config/Environment/GrassTuft.gdshader";
    public const string RockShaderPath = "res://Config/Environment/TerrainRock.gdshader";

    // 着色器参数名。
    public const string ParamVisibilityTex = "visibility_tex";
    public const string ParamWorldBounds = "world_bounds";
    public const string ParamShadowColor = "shadow_color";
    public const string ParamShadowStrength = "shadow_strength";
    public const string ParamValleyMistStrength = "valley_mist_strength";
    public const string ParamValleyMistColor = "valley_mist_color";
    public const string ParamValleyMistHeight = "valley_mist_height";
    public const string ParamFogTime = "fog_time";
    public const string ParamFogNoiseStrength = "fog_noise_strength";
    public const string ParamFogEdgeWarp = "fog_edge_warp";
    public const string ParamFogHighlightColor = "fog_highlight_color";
    public const string ParamFogWispStrength = "fog_wisp_strength";
    public const string ParamFogBellyColor = "fog_belly_color";
    public const string ParamFogBodyColor = "fog_body_color";
    public const string ParamFogCrestColor = "fog_crest_color";
    public const string ParamFogDensityScale = "fog_density_scale";
    public const string ParamBiomeId = "biome_id";
    public const string ParamFlatColor = "flat_color";
    public const string ParamSlopeColor = "slope_color";
    public const string ParamValleyColor = "valley_color";
    public const string ParamAccentColor = "accent_color";
    public const string ParamSnowAmount = "snow_amount";
    public const string ParamPathParams = "path_params";
    public const string ParamPathCenterZ = "path_center_z";
    public const string ParamRockBaseColor = "rock_base_color";
    public const string ParamRockTopColor = "rock_top_color";
    public const string ParamRockTopAmount = "rock_top_amount";
    public const string ParamGrassBaseColor = "base_color";
    public const string ParamGrassTipColor = "tip_color";
    public const string ParamGrassWindStrength = "wind_strength";

    // 通用地形物理碰撞层（与演武院解耦，任意新场景默认复用此地面碰撞层）。
    public const uint TerrainCollisionLayer = 1u;

    // 演武场东侧可玩地形区（X: 17~47, Z: -15~15）与无缝外延远景地形裙边（X: 17~77, Z: -45~45）。
    public const float FieldMinX = 17.0f;
    public const float FieldMaxX = 47.0f;
    public const float FieldMinZ = -15.0f;
    public const float FieldMaxZ = 15.0f;
    public const float TerrainVisualMaxX = 77.0f;
    public const float TerrainVisualMinZ = -45.0f;
    public const float TerrainVisualMaxZ = 45.0f;
    public const float TerrainCellSize = 0.5f;
    public const float OuterGroundTopY = -0.03f;
    public const float TerrainUndulationAmp = 0.12f;
    public const float FieldBoundaryWallHeight = 2.4f;
    public const float FieldBoundaryWallThickness = 0.6f;

    // 演武院东墙中段隘口范围（Z ∈ [-3.0, +3.0]），连接演武院与东侧地形区。
    public const float EastWallX = 16.8f;
    public const float EastWallTolerance = 0.5f;
    public const float EastGateHalfWidth = 3.0f;
    public const float EastWallHalfSpan = 13.0f;
    public const float EastGatePostHeight = 2.2f;
    public const float EastGatePostWidth = 0.48f;
    public const float EastGateBeamHeight = 2.15f;
    public const float EastGateBeamThickness = 0.24f;
    public static readonly Color GateWoodColor = new("56432e");
    public static readonly Color GateStoneColor = new("63675d");

    // 快捷传送落点（野外地形中央古道与演武院默认原点）。
    public static readonly Vector3 FieldSpawnPoint = new(21.5f, 0.08f, 0.0f);
    public const float FieldSpawnHeading = Mathf.Pi * 0.5f;
    public static readonly Vector3 FieldEnemySpawnA = new(29.5f, 0.08f, -1.2f);
    public static readonly Vector3 FieldEnemySpawnB = new(34.5f, 0.08f, 4.8f);

    // 北侧山坡与高台几何参数（海拔 +2.4m，缓坡约 18°~20° 步战与骑马皆可通行）。
    public static readonly Vector2 HighlandCenter = new(33.0f, -8.2f);
    public const float HighlandPlateauRadiusX = 4.2f;
    public const float HighlandPlateauRadiusZ = 2.5f;
    public const float HighlandSlopeWidth = 6.2f;
    public const float HighlandHeight = 2.4f;

    // 南侧山谷几何参数（下凹至 -1.6m，谷底宽阔且两侧有可上下缓坡）。
    public static readonly Vector2 ValleyCenter = new(33.0f, 8.2f);
    public const float ValleyFloorRadiusX = 4.5f;
    public const float ValleyFloorRadiusZ = 2.2f;
    public const float ValleySlopeWidth = 5.4f;
    public const float ValleyDepth = 1.6f;

    // 高度带判定阈值与高地/谷底战斗及视野加成。
    public const float HighlandThresholdY = 1.0f;
    public const float ValleyThresholdY = -0.6f;
    public const float HighGroundAdvantageMinDiff = 0.85f;
    public const float HighGroundDamageBonus = 1.12f;
    public const float HighGroundPostureBonus = 1.15f;
    public const float HighlandVisionBonus = 3.5f;
    public const float ValleyVisionPenalty = 2.2f;
    public const float ValleyShadowBoost = 0.22f;
    public const float ValleyMistHeight = -0.35f;
    public const float MinEffectiveVisionRadius = 4.5f;
    public const float FullSightRadius = 48.0f;

    // 霸气破雾（横扫千军 / 震天戟 / 武神降临 触发短时吹散浓雾）。
    public const float FogDispelRadiusBonus = 12.0f;
    public const float FogDispelDuration = 3.5f;

    // 战争阴影视野网格与采样参数（覆盖整个演武院 [-20, 17] + 东侧地形区 [17, 50]）。
    public const int VisionGridSize = 96;
    public const float VisionWorldMinX = -20.0f;
    public const float VisionWorldMaxX = 50.0f;
    public const float VisionWorldMinZ = -20.0f;
    public const float VisionWorldMaxZ = 20.0f;
    public const float VisionUpdateInterval = 0.08f;
    public const int VisionRayCount = 72;
    public const float VisionRayEyeHeight = 1.35f;
    public const float VisionEdgeSoftness = 2.4f;
    public const float VisionExploredFloor = 0.22f;
    public const float VisionEnemyHideThreshold = 0.26f;
    public const float VisionQuadCullMargin = 16384.0f;
    public const float VisionOverlayRenderPriority = 10f;
    public const float EnemyAlertRevealRange = 4.2f;
    public const float NightEnemySightScale = 0.65f;
    public const float ValleyEnemySightScale = 0.78f;

    // 照明火盆位置与光照参数。
    public static readonly Vector2[] BrazierCoords =
    {
        new(18.2f, -3.2f),
        new(18.2f, 3.2f),
        new(29.8f, -8.8f),
        new(27.5f, 1.8f),
        new(38.5f, 5.2f)
    };
    public const float BrazierVisionRadius = 7.0f;
    public const float BrazierLightBaseEnergy = 1.2f;
    public const float BrazierLightRange = 8.5f;
    public const float BrazierFlickerSpeed = 7.5f;
    public const float BrazierFlickerAmp = 0.14f;

    // 可引爆火油桶位置与火域灼烧/照明参数。
    public static readonly Vector2[] OilBarrelCoords =
    {
        new(25.2f, -1.6f),
        new(31.0f, 8.2f),
        new(36.2f, -2.5f)
    };
    public const float OilBarrelRadius = 0.42f;
    public const float OilBarrelHeight = 0.92f;
    public const float OilBarrelHitPoints = 15.0f;
    public const float OilBlastRadius = 3.4f;
    public const float OilBlastDamage = 42.0f;
    public const float OilBlastPostureDamage = 26.0f;
    public const float OilFireBaseDuration = 4.5f;
    public const float OilFireBaseRadius = 3.2f;
    public const float OilFireTickInterval = 0.45f;
    public const float OilFireTickDamage = 9.0f;
    public const float OilFireVisionRadius = 9.0f;
    public const float OilFireLightEnergy = 2.6f;
    public const float OilFireLightRange = 11.0f;
    public static readonly Color OilBarrelColor = new("6c281c");
    public static readonly Color OilBandColor = new("c28f3d");
    public static readonly Color OilFireCoreColor = new("ff7a1f");
    public static readonly Color OilFireRimColor = new("ff3b14");

    // 可破坏拒马位置与耐久参数（重击、技能、骑马冲撞高效破拆）。
    public static readonly (Vector2 Pos, float YawDegrees)[] BarricadeConfigs =
    {
        (new Vector2(26.5f, -5.0f), 28f),
        (new Vector2(26.8f, 6.4f), -24f)
    };
    public const float BarricadeWidth = 2.6f;
    public const float BarricadeHeight = 1.15f;
    public const float BarricadeDepth = 0.85f;
    public const float BarricadeHitPoints = 60.0f;
    public const float BarricadeLightDamage = 18.0f;
    public const float BarricadeHeavyDamage = 45.0f;
    public const float BarricadeHorseImpactDamage = 65.0f;
    public static readonly Color BarricadeWoodColor = new("6b4f34");
    public static readonly Color BarricadeSpikeColor = new("a8a39a");

    // 高草/野草丛、广域矮草草毡与野花点缀参数（草地生态时显示）。
    public static readonly Vector2[] TallGrassCoords =
    {
        new(22.8f, 3.6f),
        new(27.2f, 4.8f),
        new(31.4f, 3.4f),
        new(36.2f, 4.4f),
        new(40.6f, 2.0f),
        new(23.6f, -4.6f),
        new(28.5f, -3.5f),
        new(38.8f, -3.8f),
        new(42.2f, -6.5f),
        new(25.2f, 9.8f),
        new(33.4f, -10.8f),
        new(35.0f, 10.6f)
    };
    public const float TallGrassPatchRadius = 2.45f;
    public const int TallGrassTuftsPerPatch = 30;
    public const float TallGrassBladeHeight = 0.72f;
    public const float TallGrassBladeWidth = 0.088f;
    public const float TallGrassWindStrength = 0.095f;
    public static readonly Color TallGrassColor = new("355824");
    public static readonly Color TallGrassTipColor = new("8fb34e");

    // 广域铺开的短野草绒簇与野花参数（覆盖演武院草坪与东侧山坡/高台/山谷，自动避开古道土路）。
    public const int MeadowShortGrassCount = 1150;
    public const float MeadowGrassMinX = -15.5f;
    public const float MeadowGrassMaxX = 52.0f;
    public const float MeadowGrassMinZ = -18.5f;
    public const float MeadowGrassMaxZ = 18.5f;
    public const float MeadowShortGrassHeight = 0.29f;
    public const float MeadowShortGrassWidth = 0.068f;
    public const float MeadowShortGrassWind = 0.045f;
    public static readonly Color MeadowShortGrassBase = new("395c27");
    public static readonly Color MeadowShortGrassTip = new("85ab47");
    public const int WildflowerCount = 150;
    public const float WildflowerHeight = 0.34f;
    public const float WildflowerWidth = 0.075f;
    public const float WildflowerWind = 0.058f;
    public static readonly Color WildflowerBaseColor = new("466b2e");
    public static readonly Color WildflowerTipColor = new("f5ecad");
    public const uint MeadowGrassRngSeed = 202631u;
    public const uint WildflowerRngSeed = 202647u;

    // 雪地晶莹六棱冰凌晶簇参数（雪地生态下点缀山坡岩脚与冰斑边缘，与草地柔软草簇彻底区分）。
    public static readonly Vector2[] SnowCrystalCoords =
    {
        new(22.4f, -11.2f),
        new(31.8f, -12.4f),
        new(42.8f, -10.2f),
        new(43.6f, -3.4f),
        new(43.2f, 4.2f),
        new(38.8f, 11.4f),
        new(25.4f, 11.0f),
        new(21.6f, 6.2f),
        new(28.2f, 4.6f),
        new(38.2f, -4.4f),
        new(34.6f, 6.4f)
    };
    public const float SnowCrystalRadius = 0.25f;
    public const float SnowCrystalHeight = 1.15f;
    public static readonly Color SnowCrystalColor = new(0.48f, 0.78f, 0.96f, 0.92f);
    public static readonly Color SnowCrystalEmission = new("4689bd");
    public const float SnowCrystalEmissionEnergy = 0.34f;
    public const float SnowCrystalRoughness = 0.12f;
    public const uint SnowCrystalRngSeed = 202663u;

    // 草地低矮蓬松圆叶灌木丛参数（点缀在草坡与岩石旁，无碰撞，强化草地生机辨识度）。
    public static readonly Vector2[] MeadowBushCoords =
    {
        new(22.0f, -11.2f),
        new(30.8f, -12.2f),
        new(42.2f, -10.4f),
        new(43.5f, -3.2f),
        new(43.0f, 5.2f),
        new(37.4f, 11.8f),
        new(24.2f, 11.6f),
        new(20.6f, 6.4f),
        new(36.8f, -4.4f)
    };
    public const float MeadowBushRadius = 0.56f;
    public static readonly Color MeadowBushBaseColor = new("2c5323");
    public static readonly Color MeadowBushTopColor = new("6c9c38");
    public const float MeadowBushTopAmount = 0.72f;
    public const uint MeadowBushRngSeed = 202679u;

    // 沙漠耐旱枯灌木/沙棘位置与配色（沙漠生态时点缀边缘与坡侧，无碰撞）。
    public static readonly Vector2[] DesertScrubCoords =
    {
        new(22.4f, -11.4f),
        new(28.8f, -12.2f),
        new(41.5f, -10.8f),
        new(43.8f, -3.6f),
        new(43.2f, 4.5f),
        new(38.5f, 11.8f),
        new(24.6f, 11.4f),
        new(21.2f, 6.2f)
    };
    public const float DesertScrubPatchRadius = 1.6f;
    public const int DesertScrubTuftsPerPatch = 10;
    public const float DesertScrubHeight = 0.44f;
    public const float DesertScrubBladeWidth = 0.065f;
    public const float DesertScrubWindStrength = 0.032f;
    public static readonly Color DesertScrubBaseColor = new("6c5838");
    public static readonly Color DesertScrubTipColor = new("a68d58");

    // 东侧野外地形外围天然棱角山岩与界石装饰（材质随生态自动切换砂岩/苔岩/覆雪寒岩）。
    public static readonly Vector2[] RidgeBoulderCoords =
    {
        new(45.2f, -12.0f), new(45.8f, -5.5f), new(45.6f, 2.0f),
        new(45.2f, 10.5f), new(33.5f, -13.6f), new(22.5f, -13.2f),
        new(23.2f, 13.4f), new(38.2f, 13.2f), new(51.5f, -9.0f),
        new(52.0f, 7.5f), new(39.0f, -18.5f), new(31.0f, 18.8f)
    };
    public const float RidgeBoulderRadius = 1.32f;
    public const int RockMeshSegments = 10;
    public const int RockMeshRings = 6;
    public static readonly Color BoulderSnowCapColor = new("e5eff8");
    public const float SnowfallRockTopBoost = 0.72f;
    public const uint TerrainDecorRngSeed = 202608u;
    public const uint DesertScrubRngSeed = 202619u;

    // 世界空间三维降水粒子参数（纯世界坐标下落与飘风，仅在屏外边界无缝回绕，不随角色移动）。
    public const float WeatherAreaWidth = 36.0f;
    public const float WeatherAreaDepth = 32.0f;
    public const float WeatherFloorY = -2.2f;
    public const float WeatherSpawnHeight = 14.8f;
    public const int WeatherSpriteTexSize = 32;
    public const float RainFallSpeed = 24.0f;
    public const float RainWindX = -4.2f;
    public const float RainWindZ = 1.1f;
    public const float RainStreakLength = 0.88f;
    public const float RainStreakRadius = 0.012f;
    public const float RainStreakTopScale = 0.45f;
    public const int RainStreakRadialSegments = 4;
    public const float WeatherParallelAxisLimit = 0.95f;
    public const float RainScaleMin = 0.72f;
    public const float RainScaleMax = 1.35f;
    public const float RainAlphaMin = 0.42f;
    public const float RainAlphaMax = 0.82f;
    public const int RainSplashCount = 56;
    public const float RainSplashDuration = 0.40f;
    public const float RainSplashMinScale = 0.10f;
    public const float RainSplashMaxScale = 0.44f;
    public const float RainSplashGroundOffset = 0.045f;
    public static readonly Color RainSplashColor = new(0.84f, 0.92f, 1.0f, 0.42f);
    public static readonly float[] SnowSpriteGradOffsets = { 0f, 0.38f, 0.74f, 1f };
    public static readonly Color[] SnowSpriteGradColors =
    {
        new(1f, 1f, 1f, 1f),
        new(0.95f, 0.98f, 1f, 0.86f),
        new(0.84f, 0.92f, 1f, 0.24f),
        new(0.84f, 0.92f, 1f, 0f)
    };
    public static readonly float[] SplashRingGradOffsets = { 0f, 0.64f, 0.78f, 0.90f, 1f };
    public static readonly Color[] SplashRingGradColors =
    {
        new(1f, 1f, 1f, 0f),
        new(0.88f, 0.95f, 1f, 0f),
        new(0.95f, 0.99f, 1f, 0.82f),
        new(0.82f, 0.92f, 1f, 0.28f),
        new(0.82f, 0.92f, 1f, 0f)
    };
    public const float SnowFallSpeed = 2.45f;
    public const float SnowWindX = -0.85f;
    public const float SnowWindZ = 0.25f;
    public const float SnowGustAmp = 1.15f;
    public const float SnowGustFreqA = 0.55f;
    public const float SnowGustFreqB = 1.27f;
    public const float SnowGustSecondaryScale = 0.40f;
    public const float SnowDriftAmp = 0.95f;
    public const float SnowDriftFreqX = 1.35f;
    public const float SnowDriftFreqZ = 1.05f;
    public const float SnowDriftZRatio = 0.68f;
    public const float SnowFlakeSize = 0.15f;
    public const float SnowScaleMin = 0.55f;
    public const float SnowScaleMax = 1.48f;
    public const float SnowSpeedMin = 0.72f;
    public const float SnowSpeedMax = 1.32f;
    public const float SnowAlphaMin = 0.52f;
    public const float SnowAlphaMax = 0.95f;
    public const uint WeatherRngSeed = 8848u;

    // 天气强度配置参数（晴天无效果不使用；雨天=雨滴密度、大雾=雾气浓度、下雪天=雪花密度，1.0 对应 100% 标准基准）。
    public const float WeatherIntensityMin = 0.25f;
    public const float WeatherIntensityMax = 2.00f;
    public const float WeatherIntensityDefault = 1.00f;
    public const float WeatherIntensityStep = 0.05f;
    public const float WeatherFogDensityMinScale = 0.30f;
    public const float WeatherFogDensityMaxScale = 1.75f;
    public const float WeatherShadowStrengthCap = 0.88f;
    public const float EnvIntensityValueWidth = 44f;

    // 全屏世界空间不规则分层体积雾与视野边缘噪波扰动参数（射线分层无缝贴合山坡与山谷，无面片穿插硬边）。
    public const float HeavyFogWispStrength = 1.0f;
    public const float HeavyFogNoiseStrength = 0.88f;
    public const float HeavyFogEdgeWarp = 1.65f;
    public const float SnowfallFogNoiseStrength = 0.36f;
    public const float SnowfallFogEdgeWarp = 0.60f;
    public const float NightFogNoiseStrength = 0.22f;
    public const float NightFogEdgeWarp = 0.40f;
    public const float ValleyFogNoiseStrength = 0.52f;
    public const float ValleyFogEdgeWarp = 0.85f;
    public const float FogCrestHighlightBoost = 0.34f;
    public const float FogBodyTimeBlend = 0.46f;

    // 棉花糖云团三层配色（背阴云腹 / 云体 / 迎光柔白顶面），按昼/暮/夜自适应切换。
    public static readonly Color DayCloudBelly = new("788ea6");
    public static readonly Color DayCloudBody = new("e1eaf2");
    public static readonly Color DayCloudCrest = new("f5f9fc");
    public static readonly Color DuskCloudBelly = new("6c5869");
    public static readonly Color DuskCloudBody = new("d9b2a2");
    public static readonly Color DuskCloudCrest = new("ffebd4");
    public static readonly Color NightCloudBelly = new("27384c");
    public static readonly Color NightCloudBody = new("6c86a3");
    public static readonly Color NightCloudCrest = new("c4daf0");

    // 顶部环境调控面板布局与样式常量。
    public const float EnvPanelTop = 18f;
    public const float EnvPanelWidth = 420f;
    public const int EnvPanelPadX = 12;
    public const int EnvPanelPadY = 8;
    public const int EnvPanelGap = 6;
    public const int EnvTitleFont = 13;
    public const int EnvBodyFont = 12;
    public static readonly Color EnvPanelBg = new(0.06f, 0.08f, 0.09f, 0.88f);
    public static readonly Color EnvPanelBorder = new("7c6b49");
    public static readonly Color EnvAccent = new("e8c474");
    public static readonly Color EnvHighlandColor = new("7be495");
    public static readonly Color EnvValleyColor = new("74b9ff");
    public static readonly Color EnvFlatColor = new("c9d1cb");

    // 三套时段光照与基础视野配置表（白天基线 100% 还原 CourtyardBuildSettings 原始灯光）。
    public static readonly TimeOfDayLightingSpec[] TimePresets =
    {
        new(TimeOfDayPreset.Day, LocalizationKeys.EnvTimeDay,
            BackgroundColor: new Color(CourtyardBuildSettings.Background),
            AmbientColor: new Color(CourtyardBuildSettings.AmbientColor),
            AmbientEnergy: CourtyardBuildSettings.AmbientEnergy,
            SunColor: new Color(CourtyardBuildSettings.SunColor),
            SunEnergy: CourtyardBuildSettings.SunEnergy,
            SunRotation: CourtyardBuildSettings.SunRotation,
            FillColor: new Color(CourtyardBuildSettings.FillColor),
            FillEnergy: CourtyardBuildSettings.FillEnergy,
            FogColor: new Color(CourtyardBuildSettings.FogColor),
            FogDensity: CourtyardBuildSettings.FogDensity,
            EnableVisionShadow: false,
            BaseVisionRadius: FullSightRadius,
            ShadowStrength: 0f,
            ShadowColor: new Color(0.04f, 0.06f, 0.10f, 1f),
            BrazierLightScale: 0.7f),

        new(TimeOfDayPreset.Dusk, LocalizationKeys.EnvTimeDusk,
            BackgroundColor: new Color("3d2922"),
            AmbientColor: new Color("d69d78"),
            AmbientEnergy: 0.44f,
            SunColor: new Color("ff9e59"),
            SunEnergy: 1.35f,
            SunRotation: new Vector3(-22f, -55f, 0f),
            FillColor: new Color("745b7d"),
            FillEnergy: 0.28f,
            FogColor: new Color("8c5e4b"),
            FogDensity: 0.012f,
            EnableVisionShadow: false,
            BaseVisionRadius: FullSightRadius,
            ShadowStrength: 0f,
            ShadowColor: new Color(0.10f, 0.06f, 0.06f, 1f),
            BrazierLightScale: 1.35f),

        new(TimeOfDayPreset.Night, LocalizationKeys.EnvTimeNight,
            BackgroundColor: new Color("0b121c"),
            AmbientColor: new Color("4d6487"),
            AmbientEnergy: 0.26f,
            SunColor: new Color("8db4e8"),
            SunEnergy: 0.55f,
            SunRotation: new Vector3(-56f, 34f, 0f),
            FillColor: new Color("2e3f5c"),
            FillEnergy: 0.16f,
            FogColor: new Color("141f2e"),
            FogDensity: 0.015f,
            EnableVisionShadow: true,
            BaseVisionRadius: 11.0f,
            ShadowStrength: 0.66f,
            ShadowColor: new Color(0.02f, 0.04f, 0.08f, 1f),
            BrazierLightScale: 2.35f)
    };

    // 四种地表生态配色、岩石覆层与战斗影响配置表（石砖 1.0× 为原版基线）。
    public static readonly TerrainBiomeSpec[] BiomePresets =
    {
        new(TerrainBiome.Stone, LocalizationKeys.EnvBiomeStone,
            FlatColor: new Color("666457"),
            SlopeColor: new Color("53564f"),
            ValleyColor: new Color("434a46"),
            AccentColor: new Color("7c7969"),
            CourtyardTint: new Color(CourtyardBuildSettings.OuterGroundColor),
            RockBaseColor: new Color("585d56"),
            RockTopColor: new Color("6f7666"),
            RockTopAmount: 0.25f,
            FootMoveScale: 1.0f,
            MountImmuneToSlow: true,
            KnockbackScale: 1.0f,
            PostureRecoveryScale: 1.0f,
            FireDurationScale: 1.0f,
            FireRadiusScale: 1.0f,
            ShowTallGrass: false,
            ShowMeadowBushes: false,
            ShowDesertScrub: false,
            ShowSnowCrystals: false),

        new(TerrainBiome.Grassland, LocalizationKeys.EnvBiomeGrassland,
            FlatColor: new Color("476c2e"),
            SlopeColor: new Color("735e40"),
            ValleyColor: new Color("294722"),
            AccentColor: new Color("7da143"),
            CourtyardTint: new Color("425e36"),
            RockBaseColor: new Color("555c50"),
            RockTopColor: new Color("587a38"),
            RockTopAmount: 0.62f,
            FootMoveScale: 1.0f,
            MountImmuneToSlow: true,
            KnockbackScale: 1.0f,
            PostureRecoveryScale: 1.0f,
            FireDurationScale: 1.35f,
            FireRadiusScale: 1.20f,
            ShowTallGrass: true,
            ShowMeadowBushes: true,
            ShowDesertScrub: false,
            ShowSnowCrystals: false),

        new(TerrainBiome.Desert, LocalizationKeys.EnvBiomeDesert,
            FlatColor: new Color("c49654"),
            SlopeColor: new Color("96673c"),
            ValleyColor: new Color("a37642"),
            AccentColor: new Color("e0bd82"),
            CourtyardTint: new Color("b88c50"),
            RockBaseColor: new Color("99683f"),
            RockTopColor: new Color("d4aa6e"),
            RockTopAmount: 0.62f,
            FootMoveScale: 0.92f,
            MountImmuneToSlow: true,
            KnockbackScale: 0.92f,
            PostureRecoveryScale: 1.0f,
            FireDurationScale: 1.0f,
            FireRadiusScale: 1.0f,
            ShowTallGrass: false,
            ShowMeadowBushes: false,
            ShowDesertScrub: true,
            ShowSnowCrystals: false),

        new(TerrainBiome.Snowfield, LocalizationKeys.EnvBiomeSnowfield,
            FlatColor: new Color("dce8f5"),
            SlopeColor: new Color("435365"),
            ValleyColor: new Color("90adc9"),
            AccentColor: new Color("f7fbff"),
            CourtyardTint: new Color("c5d6e4"),
            RockBaseColor: new Color("435263"),
            RockTopColor: new Color("f2f8ff"),
            RockTopAmount: 0.90f,
            FootMoveScale: 1.0f,
            MountImmuneToSlow: true,
            KnockbackScale: 1.18f,
            PostureRecoveryScale: 0.88f,
            FireDurationScale: 0.85f,
            FireRadiusScale: 1.0f,
            ShowTallGrass: false,
            ShowMeadowBushes: false,
            ShowDesertScrub: false,
            ShowSnowCrystals: true)
    };

    // 四种天气粒子、视野与战斗联动配置表（晴朗 1.0× 为原版基线）。
    public static readonly WeatherSpec[] WeatherPresets =
    {
        new(WeatherType.Clear, LocalizationKeys.EnvWeatherClear,
            ExtraFogDensity: 0f,
            FogTint: Colors.White,
            EnableVisionShadow: false,
            VisionRadiusCap: FullSightRadius,
            ShadowStrength: 0f,
            ShadowColor: Colors.Black,
            ThunderDamageMultiplier: 1.0f,
            ThunderPostureMultiplier: 1.0f,
            DodgeDistanceScale: 1.0f,
            FireDurationScale: 1.0f,
            PostureRecoveryScale: 1.0f,
            ArcherRangeScale: 1.0f,
            ArcherCooldownScale: 1.0f,
            EnemySightScale: 1.0f,
            ParticleCount: 0,
            ParticleColor: Colors.White,
            HasIntensityParam: false,
            IntensityLabelKey: "",
            DefaultIntensity: 0f),

        new(WeatherType.Rain, LocalizationKeys.EnvWeatherRain,
            ExtraFogDensity: 0.011f,
            FogTint: new Color("6e889e"),
            EnableVisionShadow: false,
            VisionRadiusCap: 15.0f,
            ShadowStrength: 0.18f,
            ShadowColor: new Color(0.08f, 0.13f, 0.20f, 1f),
            ThunderDamageMultiplier: 1.22f,
            ThunderPostureMultiplier: 1.25f,
            DodgeDistanceScale: 1.08f,
            FireDurationScale: 0.50f,
            PostureRecoveryScale: 1.0f,
            ArcherRangeScale: 0.82f,
            ArcherCooldownScale: 1.22f,
            EnemySightScale: 0.90f,
            ParticleCount: 280,
            ParticleColor: new Color(0.78f, 0.89f, 0.99f, 0.68f),
            HasIntensityParam: true,
            IntensityLabelKey: LocalizationKeys.EnvParamRainDensity,
            DefaultIntensity: WeatherIntensityDefault),

        new(WeatherType.HeavyFog, LocalizationKeys.EnvWeatherFog,
            ExtraFogDensity: 0.012f,
            FogTint: new Color("9aa9ad"),
            EnableVisionShadow: true,
            VisionRadiusCap: 8.0f,
            ShadowStrength: 0.72f,
            ShadowColor: new Color(0.32f, 0.37f, 0.40f, 1f),
            ThunderDamageMultiplier: 1.0f,
            ThunderPostureMultiplier: 1.0f,
            DodgeDistanceScale: 1.0f,
            FireDurationScale: 1.0f,
            PostureRecoveryScale: 1.0f,
            ArcherRangeScale: 0.72f,
            ArcherCooldownScale: 1.15f,
            EnemySightScale: 0.52f,
            ParticleCount: 0,
            ParticleColor: new Color(0.84f, 0.89f, 0.91f, 0.34f),
            HasIntensityParam: true,
            IntensityLabelKey: LocalizationKeys.EnvParamFogDensity,
            DefaultIntensity: WeatherIntensityDefault),

        new(WeatherType.Snowfall, LocalizationKeys.EnvWeatherSnow,
            ExtraFogDensity: 0.016f,
            FogTint: new Color("b9cbd9"),
            EnableVisionShadow: true,
            VisionRadiusCap: 10.5f,
            ShadowStrength: 0.44f,
            ShadowColor: new Color(0.24f, 0.31f, 0.40f, 1f),
            ThunderDamageMultiplier: 1.0f,
            ThunderPostureMultiplier: 1.0f,
            DodgeDistanceScale: 1.0f,
            FireDurationScale: 0.75f,
            PostureRecoveryScale: 0.90f,
            ArcherRangeScale: 0.88f,
            ArcherCooldownScale: 1.12f,
            EnemySightScale: 0.74f,
            ParticleCount: 260,
            ParticleColor: new Color(0.95f, 0.98f, 1.0f, 0.90f),
            HasIntensityParam: true,
            IntensityLabelKey: LocalizationKeys.EnvParamSnowDensity,
            DefaultIntensity: WeatherIntensityDefault)
    };

    // 按枚举获取对应时段光照配置。
    public static TimeOfDayLightingSpec GetTime(TimeOfDayPreset preset) => TimePresets[(int)preset];

    // 按枚举获取对应地表生态配置。
    public static TerrainBiomeSpec GetBiome(TerrainBiome biome) => BiomePresets[(int)biome];

    // 按枚举获取对应天气配置。
    public static WeatherSpec GetWeather(WeatherType weather) => WeatherPresets[(int)weather];

    // 计算东侧可玩野外地形区任意世界 XZ 坐标处的平滑地表高度（北侧高坡 +2.4m，南侧山谷 -1.6m，带自然微起伏并顺接演武院平地）。
    public static float SampleFieldHeight(float x, float z)
    {
        if (x <= FieldMinX + 0.5f || x >= FieldMaxX - 0.5f || z <= FieldMinZ + 0.5f || z >= FieldMaxZ - 0.5f)
            return 0f;

        // 边界柔顺衰减，确保东隘口与场地边缘与演武院 0 高度完全齐平。
        float edgeX = Mathf.SmoothStep(0f, 1f, Mathf.Min((x - FieldMinX) / 2.4f, (FieldMaxX - x) / 2.4f));
        float edgeZ = Mathf.SmoothStep(0f, 1f, Mathf.Min((z - FieldMinZ) / 2.2f, (FieldMaxZ - z) / 2.2f));
        float edgeMask = edgeX * edgeZ;

        // 北侧山坡与瞭望高台（椭圆平顶 + 平滑缓坡）。
        float hx = Mathf.Max(0f, Mathf.Abs(x - HighlandCenter.X) - HighlandPlateauRadiusX);
        float hz = Mathf.Max(0f, Mathf.Abs(z - HighlandCenter.Y) - HighlandPlateauRadiusZ);
        float hDist = Mathf.Sqrt(hx * hx + hz * hz);
        float hill = (1f - Mathf.SmoothStep(0f, HighlandSlopeWidth, hDist)) * HighlandHeight;

        // 南侧幽深山谷（平缓谷底 + 可上下斜坡）。
        float vx = Mathf.Max(0f, Mathf.Abs(x - ValleyCenter.X) - ValleyFloorRadiusX);
        float vz = Mathf.Max(0f, Mathf.Abs(z - ValleyCenter.Y) - ValleyFloorRadiusZ);
        float vDist = Mathf.Sqrt(vx * vx + vz * vz);
        float valley = (1f - Mathf.SmoothStep(0f, ValleySlopeWidth, vDist)) * ValleyDepth;

        // 柔和的天然地质微起伏（避开高台平顶、谷底平地与中央隘口），消除几何椭圆的机械感。
        float corridorCalm = Mathf.SmoothStep(1.2f, 4.2f, Mathf.Abs(z));
        float plateauCalm = Mathf.SmoothStep(0.0f, 2.2f, hDist) * Mathf.SmoothStep(0.0f, 2.2f, vDist);
        float undulation = (Mathf.Sin(x * 0.27f + z * 0.19f) * 0.58f + Mathf.Cos(x * 0.16f - z * 0.31f) * 0.42f)
            * TerrainUndulationAmp * corridorCalm * plateauCalm;

        return (hill - valley + undulation) * edgeMask;
    }

    // 计算含外围远景地形裙边的连续视觉高度（可玩区内严格等于 SampleFieldHeight，外围自然延展起伏地平线以消除边缘悬空切块感）。
    public static float SampleVisualTerrainHeight(float x, float z)
    {
        float playable = SampleFieldHeight(x, z);
        float outEast = Mathf.Max(0f, x - FieldMaxX);
        float outNorth = Mathf.Max(0f, FieldMinZ - z);
        float outSouth = Mathf.Max(0f, z - FieldMaxZ);
        float outDist = Mathf.Max(outEast, Mathf.Max(outNorth, outSouth));

        // 演武院东墙外南北两侧在 X=17 处平滑顺接外围地面顶面（-0.03m），消除 3cm 细缝。
        float westSeam = OuterGroundTopY
            * Mathf.SmoothStep(EastWallHalfSpan, EastWallHalfSpan + 1.8f, Mathf.Abs(z))
            * (1f - Mathf.SmoothStep(0f, 3.2f, x - FieldMinX));

        if (outDist <= 0.001f)
            return playable + westSeam;

        float outerFade = Mathf.SmoothStep(0f, 6.5f, outDist) * Mathf.SmoothStep(0f, 4.5f, x - FieldMinX);
        float ridge = (Mathf.Sin(x * 0.11f + z * 0.08f) * 0.55f
            + Mathf.Cos(x * 0.07f - z * 0.13f + 0.9f) * 0.45f) * 1.45f;
        float distantRise = Mathf.SmoothStep(4.0f, 24.0f, outDist) * 1.65f;
        return playable + westSeam + (ridge + distantRise) * outerFade;
    }

    // 按世界高度判定角色当前位于平地、高地还是山谷。
    public static ElevationZone ClassifyElevation(float worldY)
        => worldY >= HighlandThresholdY ? ElevationZone.Highland
            : worldY <= ValleyThresholdY ? ElevationZone.Valley
            : ElevationZone.Flat;
}
