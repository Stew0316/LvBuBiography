using Godot;

namespace LvBuBiography;

// 九原边塞聚落（方案 B 修订版 · 1:1 概念图 L 形吕布大院、貂蝉正门庭院与樟树/桃树精修版）全部静态配置。
public static class JiuyuanSettings
{
    // 场景、角色与复用资产路径
    public const string ScenePath = "res://Scene/JiuyuanVillage.tscn";
    public const string ArenaScenePath = "res://Scene/LvBu3DPreview.tscn";
    public const string FarmerCharacterPath = "res://Config/Characters/LvBuHanFarmer.tres";
    public const string ChestnutHorseModelPath = "res://Resource/Mounts/ChestnutHorse/ChestnutHorse.glb";
    public const string HalberdModelPath = "res://Resource/Characters/LvBu/HanFarmer/FarmerHalberd.glb";
    public const string PudaoModelPath = "res://Resource/Characters/LvBu/HanFarmer/FarmerPudao.glb";

    // 九原混元 3D 高模建筑、精雕物件与 8 套树形变体资产路径
    public const string ModelLvBuTwoStoryHouse = "res://Resource/Environment/Jiuyuan/LvBuTwoStoryHouse.glb";
    public const string ModelHanSingleTileHouse = "res://Resource/Environment/Jiuyuan/HanSingleTileHouse.glb";
    public const string ModelThatchedCottage = "res://Resource/Environment/Jiuyuan/ThatchedCottage.glb";
    public const string ModelCourtyardGatehouse = "res://Resource/Environment/Jiuyuan/CourtyardGatehouse.glb";
    public const string ModelHorseShelter = "res://Resource/Environment/Jiuyuan/HorseShelter.glb";
    public const string ModelStoneWell = "res://Resource/Environment/Jiuyuan/StoneWell.glb";
    public const string ModelWatchScaffold = "res://Resource/Environment/Jiuyuan/WatchScaffold.glb";
    public const string ModelOutpostTimberGate = "res://Resource/Environment/Jiuyuan/OutpostTimberGate.glb";
    public const string ModelFrontierBoulder = "res://Resource/Environment/Jiuyuan/FrontierBoulder.glb";
    public const string ModelPalisadeSection = "res://Resource/Environment/Jiuyuan/PalisadeSection.glb";
    public const string ModelChevauxDeFrise = "res://Resource/Environment/Jiuyuan/ChevauxDeFrise.glb";
    public const string ModelHaystack = "res://Resource/Environment/Jiuyuan/Haystack.glb";
    public const string ModelWeaponRack = "res://Resource/Environment/Jiuyuan/WeaponRack.glb";
    public const string ModelPondStone = "res://Resource/Environment/Jiuyuan/PondStone.glb";

    // 8 套不同树形变体（3 套古樟树 + 3 套古桃树 + 2 套北坡古松，彻底消除树木重复感）
    public static readonly string[] ModelCamphorTrees =
    {
        "res://Resource/Environment/Jiuyuan/CamphorTree_01.glb",
        "res://Resource/Environment/Jiuyuan/CamphorTree_02.glb",
        "res://Resource/Environment/Jiuyuan/CamphorTree_03.glb"
    };
    public static readonly string[] ModelPeachTrees =
    {
        "res://Resource/Environment/Jiuyuan/PeachBlossomTree_01.glb",
        "res://Resource/Environment/Jiuyuan/PeachBlossomTree_02.glb",
        "res://Resource/Environment/Jiuyuan/PeachBlossomTree_03.glb"
    };
    public static readonly string[] ModelPineTrees =
    {
        "res://Resource/Environment/Jiuyuan/FrontierPineTree_01.glb",
        "res://Resource/Environment/Jiuyuan/FrontierPineTree_02.glb"
    };

    // 单株树木自然微差异参数（确定性种子、非均匀宽/高缩放、自然微倾与叶色冷暖微调）
    public const int TreeVariationSeed = 4093;
    public const float TreeWidthScaleJitter = 0.08f;
    public const float TreeEccentricityJitter = 0.04f;
    public const float TreeHeightScaleJitter = 0.08f;
    public const float TreeMaxNaturalTiltRad = 0.052f;
    public static readonly Color[] CamphorFoliageTints =
    {
        new(0.97f, 1.01f, 0.94f),
        new(1.04f, 1.00f, 0.89f),
        new(0.91f, 0.98f, 0.93f),
        new(1.02f, 0.96f, 0.88f)
    };
    public static readonly Color[] PeachFoliageTints =
    {
        new(1.00f, 0.97f, 0.98f),
        new(1.04f, 1.01f, 1.02f),
        new(1.00f, 0.92f, 0.94f)
    };
    public static readonly Color[] PineFoliageTints =
    {
        new(0.96f, 1.00f, 0.95f),
        new(0.90f, 0.97f, 0.94f),
        new(1.02f, 1.01f, 0.92f)
    };

    public const float PalisadeSectionLength = 4.5f;
    public const float GatehouseWallOpeningHalf = 3.35f;
    public const float LvBuHouseScale = 1.15f;
    public const float DiaochanGateScale = 0.88f;
    public const float DiaochanGateOpeningHalf = 2.95f;
    public const float SouthHutModelScale = 0.78f;
    public const float PondStoneScale = 0.76f;
    public const float FoliageAlphaScissor = 0.42f;

    public const string GroundShaderPath = "res://Config/Scenes/Jiuyuan/JiuyuanGround.gdshader";
    public const string WaterShaderPath = "res://Config/Scenes/Jiuyuan/JiuyuanWater.gdshader";
    public const string GrainShaderPath = "res://Config/Scenes/Courtyard/CourtyardGrain.gdshader";
    public const string FlagShaderPath = "res://Config/Scenes/Courtyard/CourtyardFlag.gdshader";

    // 验证截图与节点名称
    public const string CaptureArg = "--capture-jiuyuan";
    public const string CaptureOutputDir = "res://Build/Jiuyuan/";
    public const string CaptureOverviewFile = "jiuyuan_overview.png";
    public const string CaptureLvBuHomeFile = "jiuyuan_lvbu_home.png";
    public const string CaptureBackyardFile = "jiuyuan_backyard.png";
    public const string CaptureDiaochanGateFile = "jiuyuan_diaochan_gate.png";
    public const string CaptureLogPrefix = "JIUYUAN_CAPTURE ";
    public const int CaptureWarmupFrames = 20;
    public const string StageRootName = "JiuyuanStage";
    public const string TerrainNodeName = "JiuyuanTerrain";
    public const string BuildingsNodeName = "Buildings";
    public const string PropsNodeName = "Props";
    public const string PalisadeNodeName = "Palisade";
    public const string FoliageNodeName = "Foliage";
    public const string MountainsNodeName = "DistantMountains";
    public const string DummyPrefix = "BackyardDummy_";

    // 物理碰撞层（与 CharacterDefaults 保持一致）
    public const uint GroundLayer = 1;
    public const uint ActorMask = 2;

    // 镜头、LOD 锁定与材质稳定参数
    public static readonly Vector2I WindowSize = new(1440, 900);
    public const float CameraYaw = 26f;
    public const float CameraPitch = 36f;
    public const float CameraDistance = 54f;
    public const float DefaultZoom = 25.0f;
    public const float OverviewZoom = 72.0f;
    public const float MinZoom = 12.0f;
    public const float MaxZoom = 86.0f;
    public const float ZoomStep = 2.6f;
    public const float CameraNear = 0.2f;
    public const float CameraFar = 420f;
    public const float ViewportMeshLodThreshold = 0.0f;
    public const float HighPolyLodBias = 128.0f;
    public const float HighPolyRoughness = 0.94f;
    public const float HighPolySpecular = 0.08f;
    public const float CameraQuarterTurn = 90f;
    public const float CameraFollowSharpness = 7.5f;
    public static readonly Vector3 PlayerFocusOffset = new(0f, 1.35f, 0f);
    public static readonly Vector3 OverviewFocus = new(4.0f, 0.8f, 1.5f);
    public const float OverviewYaw = 26f;
    public const float OverviewPitch = 36f;

    // 主角吕布出生点（吕布家宽敞大门前）
    public static readonly Vector3 PlayerSpawn = new(-15.5f, 0.04f, 10.6f);
    public const float PlayerSpawnHeading = 0.35f;

    // 天空、雾效与正交高清阴影灯光
    public static readonly Color SkyBgColor = new("d4ccb8");
    public static readonly Color AmbientColor = new("c7be9f");
    public static readonly Color FogColor = new("dbd4c2");
    public static readonly Color SunColor = new("ffecd0");
    public static readonly Color FillColor = new("95ad9b");
    public const float AmbientEnergy = 0.44f;
    public const float FogDensity = 0.0020f;
    public const float SunEnergy = 1.18f;
    public const float FillEnergy = 0.26f;
    public const float ShadowDistance = 155f;
    public const float ShadowBias = 0.065f;
    public const float ShadowNormalBias = 1.65f;
    public const float ShadowPancakeSize = 28f;
    public const float GlowIntensity = 0.14f;
    public static readonly Vector3 SunRotation = new(-44f, -34f, 0f);
    public static readonly Vector3 FillRotation = new(-28f, 148f, 0f);

    // 地形范围、高度场与地板布局贴图
    public const float TerrainHalfExtent = 100f;
    public const float VillageFlatRadius = 58.0f;
    public const float TerrainStep = 1.6f;
    public const int LayoutMapResolution = 640;
    public static readonly Vector2 LayoutMapOrigin = new(-100f, -100f);
    public static readonly Vector2 LayoutMapSize = new(200f, 200f);
    public static readonly Vector2 SeRoadCarveStart = new(31.5f, 25.5f);
    public static readonly Vector2 SeRoadCarveEnd = new(86.0f, 68.0f);
    public static readonly Vector2 NeRoadCarveStart = new(28.5f, -14.0f);
    public static readonly Vector2 NeRoadCarveEnd = new(54.0f, -68.0f);
    public const string ParamLayoutMap = "layout_map";
    public const string ParamMapOrigin = "map_origin";
    public const string ParamMapSize = "map_size";
    public const string ParamTint = "tint";
    public const string ParamWindTime = "wind_time";
    public const string ParamCampColor = "camp_color";

    // 村内细叶野草丛参数
    public const int GrassTuftCount = 600;
    public const float GrassScatterHalfX = 72f;
    public const float GrassScatterHalfZ = 60f;
    public static readonly Color GrassTuftDark = new("45542d");
    public static readonly Color GrassTuftDry = new("776d41");

    // 玩家可通行村落边界
    public const float WalkableMinX = -56.0f;
    public const float WalkableMaxX = 62.0f;
    public const float WalkableMinZ = -40.0f;
    public const float WalkableMaxZ = 44.0f;

    // 村内与外延乡间黄土主干道折线
    public readonly struct DirtRoadSegment
    {
        public readonly Vector2 Start;
        public readonly Vector2 End;
        public readonly float HalfWidth;
        public DirtRoadSegment(float x1, float z1, float x2, float z2, float halfWidth)
        {
            Start = new Vector2(x1, z1);
            End = new Vector2(x2, z2);
            HalfWidth = halfWidth;
        }
    }

    public static readonly DirtRoadSegment[] DirtRoads =
    {
        // 西侧高顺家门前 -> 吕布家大门前 -> 村心古井
        new(-37.0f, 18.5f, -25.5f, 14.8f, 2.55f),
        new(-25.5f, 14.8f, -15.5f, 13.6f, 2.85f),
        new(-15.5f, 13.6f, -2.5f, 14.2f, 3.15f),
        // 吕布家大门支路
        new(-15.5f, 7.5f, -15.5f, 13.6f, 2.50f),
        // 村心古井 -> 吕布后院南路 -> 貂蝉家正南大门前 -> 东北北山宽敞官道
        new(-2.5f, 14.2f, 14.0f, 12.2f, 2.95f),
        new(14.0f, 12.2f, 27.8f, 11.8f, 2.95f),
        new(27.8f, 11.8f, 36.2f, 13.2f, 2.80f),
        new(36.2f, 10.5f, 36.2f, 13.2f, 2.40f), // 貂蝉家正门入口支路
        new(27.8f, 11.8f, 27.8f, -4.5f, 2.65f),  // 吕布后院东墙与貂蝉家之间的宽敞乡道
        new(27.8f, -4.5f, 33.0f, -17.0f, 2.55f),
        new(33.0f, -17.0f, 44.5f, -38.0f, 2.60f),
        // 村心古井 -> 东南哨口 -> 往晋阳官道
        new(-2.5f, 14.2f, 15.0f, 19.6f, 3.15f),
        new(15.0f, 19.6f, 32.5f, 27.5f, 3.35f),
        new(32.5f, 27.5f, 52.0f, 42.0f, 3.65f),
        new(52.0f, 42.0f, 76.0f, 60.0f, 3.85f),
        // 南侧民居小径
        new(-2.5f, 14.2f, -4.8f, 22.8f, 2.25f),
        new(-4.8f, 22.8f, -18.5f, 25.0f, 2.05f),
        new(-4.8f, 22.8f, 8.5f, 24.5f, 2.05f),
        // 东侧小路绕向东隅茅草屋
        new(36.2f, 13.2f, 49.5f, 10.5f, 2.15f),
        new(49.5f, 10.5f, 53.5f, 3.5f, 2.00f),
        // 西南坡下野径
        new(-37.0f, 18.5f, -50.0f, 30.5f, 1.95f)
    };

    // 夯土院落区域（吕布家整体放大，后院扩至 32×26.5m = 848㎡，较原先 412㎡ 翻倍，舒展不拥挤）
    public static readonly Rect2 LvBuFrontYardRect = new(-30.5f, -25.0f, 23.0f, 32.5f);  // X:-30.5..-7.5, Z:-25.0..+7.5
    public static readonly Rect2 LvBuBackyardRect = new(-8.0f, -25.0f, 32.0f, 26.5f);    // X:-8.0..+24.0, Z:-25.0..+1.5
    public static readonly Rect2 GaoShunYardRect = new(-43.5f, -1.5f, 13.0f, 16.0f);     // X:-43.5..-30.5, Z:-1.5..+14.5
    public static readonly Rect2 SouthWestCottageYardRect = new(-18.8f, 21.0f, 10.0f, 9.0f);
    public static readonly Rect2 DiaochanYardRect = new(31.5f, -5.5f, 16.0f, 16.0f);     // X:31.5..47.5, Z:-5.5..+10.5
    public static readonly Rect2 CenterPlazaCircle = new(-1.5f, 14.2f, 6.2f, 6.2f);

    // 青石板 / 门前石阶（吕布大门石阶、廊前石与貂蝉家正门汀步）
    public static readonly Rect2[] StonePavingRects =
    {
        new(-17.4f, 5.0f, 3.8f, 3.6f),    // 吕布家大门前石阶
        new(-22.0f, -4.4f, 9.0f, 2.4f),   // 吕布家正屋前廊石
        new(34.5f, 8.8f, 3.4f, 2.8f),     // 貂蝉家正南大门石阶
        new(35.6f, 6.4f, 1.8f, 1.4f),     // 貂蝉家汀步 1
        new(36.8f, 4.9f, 1.8f, 1.4f),     // 貂蝉家汀步 2
        new(38.1f, 3.4f, 2.0f, 1.4f)      // 貂蝉家汀步 3
    };

    // 1. 吕布家（放大版两层主屋 + 1:1 概念图宽阔 L 形连体大院，前院开阔、后院翻倍舒展）
    public static readonly Vector3 LvBuHouseCenter = new(-17.5f, 0f, -9.2f);
    public const float CompoundWallHeight = 2.55f;
    public const float CompoundWallThickness = 0.50f;
    public const float LvBuFrontGateCenterX = -15.5f;

    // 2. 吕布家翻倍宽敞后院设施（间距全面拉开：马棚贴北墙、枣红马踏实站干土、大池塘居东角、3 尊木桩居中开阔演武）
    public static readonly Vector3 HorseShelterCenter = new(4.2f, 0f, -20.4f);
    public static readonly Vector3 ChestnutHorsePos = new(5.8f, 0.02f, -16.8f);
    public const float ChestnutHorseYaw = 0.35f;
    public const float ChestnutHorseScale = 1.05f;
    public static readonly Vector3 HayStackPos = new(-2.5f, 0f, -20.2f);
    public static readonly Vector3 BackyardPondCenter = new(17.2f, 0.04f, -15.2f);
    public static readonly Vector2 BackyardPondRadii = new(3.80f, 2.65f);
    public static readonly Vector3 WeaponRackPos = new(-4.8f, 0f, -5.2f);
    public const float WeaponRackYaw = 0.18f;
    public static readonly Vector3[] BackyardDummyPositions =
    {
        new(-0.2f, 0f, -8.8f),
        new(3.0f, 0f, -7.8f),
        new(6.2f, 0f, -6.8f)
    };

    // 3. 高顺家（紧邻吕布家西侧隔壁）
    public static readonly Vector3 GaoShunHouseCenter = new(-37.2f, 0f, 3.0f);

    // 4. 貂蝉家（与吕布后院隔宽阔乡道相望，正南墙开宽敞大门楼直通乡道）
    public static readonly Vector3 DiaochanHouseCenter = new(39.8f, 0f, -0.2f);
    public const float DiaochanHouseYaw = 0f;
    public const float DiaochanGateCenterX = 36.2f;

    // 5. 村心古井与大古樟树（与吕布后院南墙留足间距，树冠不越墙）
    public static readonly Vector3 CentralWellPos = new(-2.5f, 0f, 14.5f);
    public static readonly Vector3 CentralTreePos = new(3.2f, 0f, 11.6f);

    // 6. 村边三间朴素民居与北隅柴草区
    public static readonly Vector3 SwCottagePos = new(-13.5f, 0f, 24.5f);
    public const float SwCottageYaw = 0.22f;
    public static readonly Vector3 SouthHutPos = new(8.5f, 0f, 24.5f);
    public const float SouthHutYaw = -0.26f;
    public static readonly Vector3 EastCottagePos = new(53.5f, 0f, 1.5f);
    public const float EastCottageYaw = -0.35f;
    public static readonly Vector3 NorthHayPos = new(28.2f, 0f, -21.5f);
    public static readonly Vector3 NorthTimberLogA = new(31.2f, 0.28f, -20.8f);
    public static readonly Vector3 NorthTimberLogB = new(31.6f, 0.28f, -21.7f);

    // 7. 东南哨口（往晋阳，瞭望架东移错开貂蝉家正门视线）
    public static readonly Vector3 OutpostGateCenter = new(32.5f, 0f, 27.5f);
    public const float OutpostGateYaw = 0.62f;
    public static readonly Vector3 WatchTowerPos = new(49.5f, 0f, 20.5f);
    public static readonly Vector3 BannerPolePos = new(53.5f, 0f, 21.5f);
    public static readonly Vector3[] ChevauxPositions =
    {
        new(40.2f, 0f, 25.2f),
        new(27.0f, 0f, 31.5f)
    };

    // 8. 外围低矮原木栅栏折线段落（贴合扩建后的村落轮廓）
    public static readonly Vector2[][] PalisadeChains =
    {
        new[]
        {
            new Vector2(-32.5f, -26.5f),
            new Vector2(-44.0f, -18.5f),
            new Vector2(-49.5f, -7.0f),
            new Vector2(-49.0f, 8.5f),
            new Vector2(-42.5f, 19.5f),
            new Vector2(-27.0f, 29.5f),
            new Vector2(-12.5f, 33.5f),
            new Vector2(6.0f, 33.0f),
            new Vector2(23.5f, 30.8f),
            new Vector2(28.8f, 29.5f)
        },
        new[]
        {
            new Vector2(36.2f, 25.0f),
            new Vector2(50.0f, 18.5f),
            new Vector2(59.5f, 8.5f),
            new Vector2(59.5f, -5.5f),
            new Vector2(50.5f, -13.0f),
            new Vector2(41.0f, -14.5f)
        },
        new[]
        {
            new Vector2(25.0f, -25.8f),
            new Vector2(33.5f, -25.2f),
            new Vector2(36.5f, -22.5f)
        }
    };

    // 9. 树木点位与变体分配（相邻树木不重样：貂蝉院 3 棵各用 1 套古桃树，村内外 10 棵古樟与 5 棵北坡古松错开排布）
    public static readonly Vector3[] PeachTreePositions =
    {
        new(33.4f, 0f, 5.2f),    // 貂蝉院大门左侧（横枝探墙桃）
        new(34.8f, 0f, -3.6f),   // 貂蝉正屋后左侧（双干修枝桃）
        new(44.6f, 0f, 6.8f)     // 貂蝉院右侧（舒展杯冠桃）
    };
    public static readonly int[] PeachTreeVariantIndices = { 1, 2, 0 };
    public static readonly float[] PeachTreeBaseScales = { 0.92f, 0.98f, 0.96f };
    public static readonly float[] PeachTreeYaws = { 0.78f, 2.35f, 4.10f };

    // 古樟树（广展伞冠、微斜遒劲与高冠匀称 3 套变体错开排布）
    public static readonly Vector4[] CamphorTreeSpecs =
    {
        new(-26.8f, -8.2f, 0.90f, 0.5f),   // 吕布家西侧宽敞院内樟树（呼应概念图）
        new(-10.2f, -21.8f, 0.96f, 1.4f),  // 吕布后院西北角樟树（呼应概念图）
        new(3.2f, 11.6f, 1.08f, 0.2f),     // 村心古井旁大古樟树
        new(-38.0f, -8.5f, 0.92f, 2.1f),   // 高顺家北侧樟树
        new(-51.5f, 22.0f, 1.15f, 1.1f),   // 西南村外大樟树
        new(-38.0f, 36.0f, 1.08f, 2.6f),   // 南坡樟树
        new(57.5f, 19.5f, 1.12f, 1.8f),    // 东南哨口东侧樟树
        new(44.5f, 34.5f, 1.05f, 0.7f),    // 往晋阳路边樟树
        new(-53.5f, -15.0f, 1.08f, 2.3f),  // 西北坡樟树
        new(60.5f, -4.5f, 1.06f, 0.4f)     // 东坡樟树
    };
    public static readonly int[] CamphorTreeVariantIndices = { 1, 2, 0, 2, 0, 1, 2, 1, 0, 1 };

    // 北侧山坡古松（2 套不同倾斜与层叠枝干交替排布）
    public static readonly Vector4[] PineTreeSpecs =
    {
        new(-52.0f, -31.5f, 1.18f, 0.4f),
        new(-26.0f, -34.5f, 1.12f, 1.2f),
        new(-2.0f, -35.5f, 1.10f, 3.1f),
        new(25.0f, -36.0f, 1.14f, 2.0f),
        new(54.0f, -26.0f, 1.16f, 2.8f)
    };
    public static readonly int[] PineTreeVariantIndices = { 0, 1, 0, 1, 0 };

    // 村外边塞岩石点位
    public static readonly Vector4[] FrontierBoulderSpecs =
    {
        new(-52.5f, -15.5f, 1.10f, 0.6f),
        new(-48.0f, 25.0f, 0.96f, 1.9f),
        new(61.5f, 6.5f, 1.18f, 0.4f),
        new(51.5f, -19.5f, 1.04f, 2.2f),
        new(-35.0f, -32.0f, 1.30f, 1.1f),
        new(14.0f, -33.5f, 1.10f, 2.7f),
        new(39.5f, 32.5f, 0.94f, 0.8f)
    };

    // 10. 远山轮廓（北侧阴山边塞意象，退至北缘外围不遮挡大院与全景边缘）
    public static readonly Vector4[] DistantMountainSpecs =
    {
        new(-76f, -92f, 28f, 32f),
        new(-36f, -94f, 32f, 38f),
        new(6f, -96f, 28f, 28f),
        new(46f, -94f, 30f, 34f),
        new(88f, -92f, 26f, 28f),
        new(-88f, -58f, 24f, 24f),
        new(96f, -58f, 22f, 24f)
    };

    // 建筑、木材与自然色彩板
    public static readonly Color PlasterWallColor = new("c8bc9f");
    public static readonly Color WallFoundationColor = new("777264");
    public static readonly Color GreyRoofTileColor = new("3b4242");
    public static readonly Color GreyRoofRidgeColor = new("4e5654");
    public static readonly Color DarkTimberColor = new("4b3726");
    public static readonly Color WarmTimberColor = new("6c4e34");
    public static readonly Color StoneGrayColor = new("828075");
    public static readonly Vector3 FrontierBannerColor = new(0.66f, 0.23f, 0.18f);

    // 场景内置轻量 HUD 布局与配色
    public static readonly Vector2 TitlePanelPos = new(24f, 20f);
    public static readonly Vector2 ButtonMinSize = new(112f, 34f);
    public const float BottomMargin = 20f;
    public const float SideMargin = 24f;
    public const int TitleFontSize = 28;
    public const int BodyFontSize = 15;
    public const int HelpFontSize = 13;
    public const int PanelPadX = 18;
    public const int PanelPadY = 10;
    public const int RowGap = 6;
    public const int ButtonGap = 10;
    public const int CornerRadius = 6;
    public static readonly Color HudPanelBg = new(0.08f, 0.085f, 0.075f, 0.86f);
    public static readonly Color HudBorderColor = new("8a7652");
    public static readonly Color HudTitleColor = new("eedeb8");
    public static readonly Color HudSubColor = new("cbbda0");
    public static readonly Color HudZoneColor = new("e8c47a");
    public static readonly Color HudHelpColor = new("b7bfae");

    // 区域提示判定范围
    public static readonly Rect2 ZoneLvBuBackyard = new(-8.0f, -25.0f, 32.0f, 26.5f);
    public static readonly Rect2 ZoneLvBuFront = new(-30.5f, -25.0f, 23.0f, 32.5f);
    public static readonly Rect2 ZoneGaoShun = new(-44.5f, -2.5f, 14.5f, 18.0f);
    public static readonly Rect2 ZoneDiaochan = new(30.5f, -6.5f, 18.0f, 18.0f);
    public static readonly Rect2 ZoneOutpost = new(24.0f, 19.5f, 26.0f, 18.0f);
    public static readonly Rect2 ZoneCentralWell = new(-8.5f, 9.0f, 14.0f, 11.0f);

    // 貂蝉院青石汀步位置
    public static readonly Vector3[] DiaochanSteppingStones =
    {
        new(36.4f, 0.02f, 8.2f),
        new(37.1f, 0.02f, 6.8f),
        new(37.9f, 0.02f, 5.4f),
        new(38.8f, 0.02f, 4.1f)
    };

    // 视觉验证自动截图机位配置（全景、吕布家、翻倍宽敞后院、貂蝉家大门与哨口）
    public static readonly Vector3 CaptureOverviewFocus = new(4.0f, 0.8f, 1.5f);
    public const float CaptureOverviewZoom = 72.0f;
    public static readonly Vector3 CaptureLvBuHomeFocus = new(-14.0f, 1.3f, 1.5f);
    public const float CaptureLvBuHomeZoom = 27.0f;
    public static readonly Vector3 CaptureBackyardFocus = new(6.0f, 0.9f, -12.0f);
    public const float CaptureBackyardZoom = 34.0f;
    public static readonly Vector3 CaptureDiaochanFocus = new(38.0f, 0.8f, 11.5f);
    public const float CaptureDiaochanZoom = 34.0f;

    // 快捷键（均提取至配置）
    public const Key OverviewToggleKey = Key.V;
    public const Key OrbitCameraKey = Key.Q;
    public const Key ResetPositionKey = Key.R;
    public const Key SkinToggleKey = Key.B;
    public const Key BasicAttackKey = Key.J;
    public const Key ThunderSkillKey = Key.K;
    public const Key DodgeKey = Key.Space;
    public const Key ArenaSwitchKey = Key.F9;
}
