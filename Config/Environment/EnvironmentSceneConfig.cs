using Godot;
using System;
using System.Collections.Generic;

namespace LvBuBiography;

// 可照明战争阴影与破雾的通用光源接口（火盆、火油火域、烽火台、火把兵等任意场景物件均可实现）。
public interface IVisionLightSource
{
    Vector3 LightWorldPosition { get; }
    float VisionLightRadius { get; }
    bool IsVisionLightActive { get; }
}

// 可选地表古道土径参数（Enabled=false 时在任意新场景中完全隐藏土路）。
public readonly record struct TerrainPathSpec(
    bool Enabled,
    float StartX,
    float EndX,
    float CurveFreq,
    float CurveAmp,
    float CenterZ = 0f);

// 可复用的场景环境与地形配置：任意新关卡只需构造或传入此配置，即可直接复用 EnvironmentDirector、TerrainFieldBuilder、WeatherFx 与 BattlefieldVision。
public sealed class EnvironmentSceneConfig
{
    // 视野遮罩与战争阴影覆盖的世界范围（minX, maxX, minZ, maxZ）。
    public Vector4 VisionWorldBounds { get; init; } = new(-30f, 30f, -30f, 30f);

    // 视线射线遮挡检测使用的物理碰撞层。
    public uint VisionOccluderLayer { get; init; } = EnvironmentSettings.TerrainCollisionLayer;

    // 谷底薄雾生效判定（默认全场只要低于谷底高度即生效；演武院可限定仅野外生效）。
    public Func<Vector3, bool> AllowValleyMistAt { get; init; }

    // 全局地表高度采样函数（供 WeatherFx 雨雪触地与水花贴地使用，任意场景可替换）。
    public Func<float, float, float> GroundHeightSampler { get; init; } = (_, _) => 0f;

    // 是否启用程序化三维地形网格（纯手工搭建的新场景可设为 false，仅复用昼夜/天气/战争阴影）。
    public bool BuildProceduralTerrain { get; init; } = true;

    // 可玩区域边界与视觉裙边边界（仅 BuildProceduralTerrain=true 时生效）。
    public float PlayableMinX { get; init; }
    public float PlayableMaxX { get; init; }
    public float PlayableMinZ { get; init; }
    public float PlayableMaxZ { get; init; }
    public float VisualMinX { get; init; }
    public float VisualMaxX { get; init; }
    public float VisualMinZ { get; init; }
    public float VisualMaxZ { get; init; }
    public float TerrainCellSize { get; init; } = EnvironmentSettings.TerrainCellSize;

    // 可玩区高度采样与远景视觉裙边高度采样函数。
    public Func<float, float, float> PlayableHeightSampler { get; init; } = (_, _) => 0f;
    public Func<float, float, float> VisualHeightSampler { get; init; } = (_, _) => 0f;

    // 是否在可玩区四周生成隐形边界空气墙（按北/南/东/西四面分别开关）。
    public bool AddEastBoundary { get; init; }
    public bool AddWestBoundary { get; init; }
    public bool AddNorthBoundary { get; init; }
    public bool AddSouthBoundary { get; init; }

    // 广域植被散点范围、高度查询与自定义避让过滤（用于避开建筑、城墙或道路）。
    public Vector4 ScatterBounds { get; init; } = new(-20f, 20f, -20f, 20f);
    public Func<float, float, bool, bool> ScatterPointValidator { get; init; } = (_, _, _) => true;

    // 各地貌装饰与互动机关的世界 XZ 坐标列表（新场景按关卡布局自由配置，留空则不生成）。
    public Vector2[] BoulderCoords { get; init; } = Array.Empty<Vector2>();
    public Vector2[] TallGrassCoords { get; init; } = Array.Empty<Vector2>();
    public Vector2[] MeadowBushCoords { get; init; } = Array.Empty<Vector2>();
    public Vector2[] DesertScrubCoords { get; init; } = Array.Empty<Vector2>();
    public Vector2[] SnowCrystalCoords { get; init; } = Array.Empty<Vector2>();
    public Vector2[] BrazierCoords { get; init; } = Array.Empty<Vector2>();
    public Vector2[] OilBarrelCoords { get; init; } = Array.Empty<Vector2>();
    public (Vector2 Pos, float YawDegrees)[] BarricadeConfigs { get; init; } = Array.Empty<(Vector2, float)>();
    public TerrainPathSpec DirtPath { get; init; } = new(false, 0f, 0f, 0f, 0f);

    // 可选：场景内需要随生态无缝换肤的地面网格，以及仅在石砖生态下显示的原始铺装节点。
    public IReadOnlyList<MeshInstance3D> BiomeSwapGroundMeshes { get; init; } = Array.Empty<MeshInstance3D>();
    public IReadOnlyList<Node3D> StoneOnlyOverlayNodes { get; init; } = Array.Empty<Node3D>();

    // 可选：场景启动时由外部适配器执行的额外地形对接回调（如演武院东墙开隘口）。
    public Action<Node3D> CustomStageSetup { get; init; }

    // 可选：切回石砖生态时执行的额外材质还原回调。
    public Action<TerrainBiomeSpec> OnRestoreStoneBiome { get; init; }

    // 初始三层环境组合（新场景可直接预设“黑夜+沙漠+大雾”或“黄昏+雪地+下雪天”等开场氛围）。
    public TimeOfDayPreset InitialTimeOfDay { get; init; } = TimeOfDayPreset.Day;
    public TerrainBiome InitialBiome { get; init; } = TerrainBiome.Stone;
    public WeatherType InitialWeather { get; init; } = WeatherType.Clear;
}
