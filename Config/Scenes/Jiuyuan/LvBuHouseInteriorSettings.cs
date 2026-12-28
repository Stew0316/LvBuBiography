using Godot;

namespace LvBuBiography;

// 吕布家室外前后门与纯黑虚空一、二楼室内 1:1 概念图剖面场景全部静态配置。
public static class LvBuHouseInteriorSettings
{
    // 室内家具高模与做旧水墨着色器资源路径
    public const string AssetDir = "res://Resource/Environment/Jiuyuan/Interior/";
    public const string FloorShaderPath = "res://Config/Scenes/Jiuyuan/LvBuInteriorFloor.gdshader";
    public const string WallShaderPath = "res://Config/Scenes/Jiuyuan/LvBuInteriorWall.gdshader";
    public const string TimberShaderPath = "res://Config/Scenes/Jiuyuan/LvBuInteriorTimber.gdshader";
    public const string PropShaderPath = "res://Config/Scenes/Jiuyuan/LvBuInteriorProp.gdshader";
    public const string InkPostShaderPath = "res://Config/Scenes/Jiuyuan/LvBuInkPostProcess.gdshader";

    public const string ModelDoubleDoor = AssetDir + "HanDoubleDoor.glb";
    public const string ModelBackDoor = AssetDir + "HanBackDoor.glb";
    public const string ModelDiningSet = AssetDir + "HanDiningSet.glb";
    public const string ModelFrontWallChest = AssetDir + "HanFrontWallChest.glb";
    public const string ModelKitchenHearth = AssetDir + "HanKitchenHearth.glb";
    public const string ModelWoodStaircase = AssetDir + "HanWoodStaircase.glb";
    public const string ModelStairwellDown = AssetDir + "HanStairwellDown.glb";
    public const string ModelStorageProps = AssetDir + "HanStorageProps.glb";
    public const string ModelSingleBed = AssetDir + "HanSingleBed.glb";
    public const string ModelDoubleBed = AssetDir + "HanDoubleBed.glb";
    public const string ModelLadyBed = AssetDir + "HanLadyBed.glb";
    public const string ModelDeskAndLamp = AssetDir + "HanDeskAndLamp.glb";
    public const string ModelWoodShelf = AssetDir + "HanWoodShelf.glb";
    public const string ModelClothesChest = AssetDir + "HanClothesChest.glb";
    public const string ModelLadyGarmentRack = AssetDir + "HanLadyGarmentRack.glb";
    public const string ModelDressingTable = AssetDir + "HanDressingTable.glb";
    public const string ModelIndoorWeaponStand = AssetDir + "HanIndoorWeaponStand.glb";
    public const string ModelHangingHerbs = AssetDir + "HanHangingHerbs.glb";

    // 节点与截图文件名
    public const string Floor1RootName = "LvBuHouse1F";
    public const string Floor2RootName = "LvBuHouse2F";
    public const string CaptureDoorsFile = "jiuyuan_lvbu_doors.png";
    public const string CaptureFloor1File = "jiuyuan_lvbu_1f.png";
    public const string CaptureFloor2File = "jiuyuan_lvbu_2f.png";

    // 室内房间统一建筑轮廓（14.4m × 10.0m，一楼与二楼完全对齐）
    public const float RoomHalfW = 7.2f;
    public const float RoomHalfD = 5.0f;
    public const float WallThickness = 0.36f;
    public const float OuterWallWeaponPadding = 0.34f;
    public const float MinWallColliderHeight = 2.40f;
    public const float PartitionThickness = 0.24f;
    public const float BackWallHeight = 3.25f;
    public const float EastWallHeight = 2.30f;
    public const float Floor2EastWallHeight = 1.60f;
    public const float FrontCutawayHeight = 0.92f;
    public const float PartitionHeight = 2.45f;
    public const float Floor2PartitionHeight = 1.95f;
    public const float Floor2CorridorWallHeight = 1.24f;
    public const float Floor2WainscotHeight = 0.62f;

    // 室内镜头与纯黑虚空环境参数
    public const float IndoorCameraYaw = 26f;
    public const float IndoorCameraPitch = 38f;
    public const float IndoorDefaultZoom = 16.5f;
    public const float IndoorMinZoom = 10.5f;
    public const float IndoorMaxZoom = 26.0f;
    public const float IndoorCameraFollowWeight = 0.30f;
    public static readonly Vector3 IndoorCenterFocus = new(0f, 0.85f, 0.15f);
    public static readonly Color VoidBlackColor = Colors.Black;
    public static readonly Color IndoorAmbientColor = new("3d342a");
    public const float IndoorAmbientEnergy = 0.46f;
    public static readonly Color IndoorKeyLightColor = new("eee0c8");
    public const float IndoorKeyLightEnergy = 0.74f;
    public static readonly Vector3 IndoorKeyLightRot = new(-54f, -26f, 0f);
    public static readonly Color IndoorFillLightColor = new("999084");
    public const float IndoorFillLightEnergy = 0.24f;
    public static readonly Vector3 IndoorFillLightRot = new(-32f, 150f, 0f);
    public static readonly Color HearthLightColor = new("f5923e");
    public const float HearthLightBaseEnergy = 2.65f;
    public const float HearthLightRange = 8.6f;
    public static readonly Color OilLampColor = new("f5bf70");
    public const float OilLampEnergy = 1.50f;
    public const float OilLampRange = 6.4f;
    public static readonly Color DoorGlowColor = new("f2cf8c");

    // 建筑做旧木构、磨损棱色、风化石基与窗格色彩板
    public static readonly Color DarkTimberBeam = new("3b2c1f");
    public static readonly Color DarkTimberWorn = new("695642");
    public static readonly Color MidTimberFrame = new("523f2c");
    public static readonly Color MidTimberWorn = new("7a654d");
    public static readonly Color WainscotWoodColor = new("473524");
    public static readonly Color WainscotWornColor = new("6c5843");
    public static readonly Color StonePlinthColor = new("686359");
    public static readonly Color StonePlinthWorn = new("8d8778");
    public static readonly Color WindowLatticeGlow = new("dfbc7b");

    // 室外九原吕布家主屋前门与后门挂载点、交互点与出屋落点
    public static readonly Vector3 ExteriorFrontDoorPos = new(-17.5f, 0.56f, -5.58f);
    public const float ExteriorFrontDoorYaw = 0f;
    public const float ExteriorFrontDoorScale = 0.95f;
    public static readonly Vector3 ExteriorFrontInteractPos = new(-17.5f, 0.04f, -4.15f);
    public static readonly Vector3 ExteriorFrontBadgePos = new(-17.5f, 2.05f, -5.25f);
    public static readonly Vector3 ExteriorFrontExitSpawn = new(-17.5f, 0.04f, -3.55f);
    public const float ExteriorFrontExitHeading = 0f;

    public static readonly Vector3 ExteriorBackDoorPos = new(-11.55f, 0.48f, -9.8f);
    public const float ExteriorBackDoorYaw = Mathf.Pi * 0.5f;
    public const float ExteriorBackDoorScale = 0.92f;
    public static readonly Vector3 ExteriorBackInteractPos = new(-10.45f, 0.04f, -9.8f);
    public static readonly Vector3 ExteriorBackBadgePos = new(-11.25f, 1.95f, -9.8f);
    public static readonly Vector3 ExteriorBackExitSpawn = new(-9.80f, 0.04f, -9.8f);
    public const float ExteriorBackExitHeading = Mathf.Pi * 0.5f;

    public const float DoorInteractRadius = 2.55f;

    // 室内一楼门点、家具点位与上楼楼梯参数
    public static readonly Vector3 Floor1FrontDoorPos = new(0.0f, 0f, 4.92f);
    public static readonly Vector3 Floor1FrontInteractPos = new(0.0f, 0.04f, 3.85f);
    public static readonly Vector3 Floor1FrontBadgePos = new(0.0f, 1.55f, 4.90f);
    public static readonly Vector3 Floor1FrontSpawn = new(0.0f, 0.04f, 3.40f);
    public const float Floor1FrontSpawnHeading = Mathf.Pi;

    public static readonly Vector3 Floor1BackDoorPos = new(1.4f, 0f, -4.90f);
    public static readonly Vector3 Floor1BackInteractPos = new(1.4f, 0.04f, -3.85f);
    public static readonly Vector3 Floor1BackBadgePos = new(1.4f, 1.55f, -4.85f);
    public static readonly Vector3 Floor1BackSpawn = new(1.4f, 0.04f, -3.35f);
    public const float Floor1BackSpawnHeading = 0f;

    public static readonly Vector3 Floor1StairAnchor = new(-5.25f, 0f, 3.65f);
    public static readonly Vector3 Floor1StairReturnSpawn = new(-5.55f, 1.20f, 3.65f);
    public const float Floor1StairReturnHeading = Mathf.Pi * 0.5f;
    public static readonly Rect2 Floor1StairUpTriggerXZ = new(-7.1f, -0.45f, 2.2f, 2.70f);
    public const float Floor1StairUpMinY = 1.36f;
    public static readonly Vector3 StairWestBufferPos = new(-1.10f, 2.35f, -1.55f);
    public static readonly Vector3 StairWestBufferSize = new(1.00f, 3.60f, 4.95f);
    public static readonly Vector3 StairEastRailPos = new(0.16f, 2.25f, -2.35f);
    public static readonly Vector3 StairEastRailSize = new(0.14f, 2.60f, 3.05f);

    public static readonly Vector3 DiningSetPos = new(0.45f, 0f, 0.35f);
    public static readonly Vector3 FrontWallChestPos = new(3.70f, 0f, 3.72f);
    public static readonly Vector3 KitchenHearthPos = new(4.80f, 0f, -3.55f);
    public static readonly Vector3 KitchenHerbsPos = new(4.85f, 2.76f, -2.05f);
    public static readonly Vector3 StoragePropsPos = new(-4.55f, 0f, -3.45f);
    public static readonly Vector3 IndoorWeaponStandPos = new(-0.65f, 0f, -4.45f);
    public static readonly Vector3 HearthLightPos = new(4.42f, 0.65f, -2.62f);
    public static readonly Vector3 KitchenLanternLightPos = new(2.90f, 2.15f, -1.10f);
    public static readonly Vector3 DiningWarmLightPos = new(0.45f, 2.30f, 0.35f);
    public static readonly Vector3 WokSteamPos = new(4.43f, 1.18f, -3.53f);

    // 室内二楼楼梯井、三间卧室家具点位与下楼触发区
    public static readonly Vector3 Floor2StairAnchor = new(-3.45f, 0f, 3.15f);
    public static readonly Vector3 Floor2ArriveSpawn = new(-2.45f, 0.04f, 3.15f);
    public const float Floor2ArriveHeading = Mathf.Pi * 0.5f;
    public static readonly Rect2 Floor2StairDownTriggerXZ = new(-6.85f, 2.10f, 2.10f, 2.15f);
    public const float Floor2StairDownMaxY = -0.58f;

    // 2F 左间：吕布简约卧室（一床 + 一桌 + 一木架）
    public static readonly Vector3 LvBuBedPos = new(-6.05f, 0f, -2.55f);
    public static readonly Vector3 LvBuDeskPos = new(-4.55f, 0f, -4.15f);
    public static readonly Vector3 LvBuShelfPos = new(-3.12f, 0f, -3.85f);
    public static readonly Vector3 LvBuLampLightPos = new(-4.80f, 1.38f, -4.05f);

    // 2F 中室：吕布父母卧室（双人床 + 床头油灯案 + 铜扣木衣箱）
    public static readonly Vector3 ParentsBedPos = new(-1.15f, 0f, -3.20f);
    public static readonly Vector3 ParentsChestPos = new(1.02f, 0f, -4.15f);
    public static readonly Vector3 ParentsLampLightPos = new(0.22f, 1.18f, -4.05f);

    // 2F 右间：女子衣裳房 / 貂蝉常住厢房（汉服衣架 + 素雅床 + 椭圆铜镜梳妆案与桃花瓶）
    public static readonly Vector3 LadyBedPos = new(5.85f, 0f, -3.35f);
    public static readonly Vector3 LadyRackPos = new(3.60f, 0f, -4.25f);
    public static readonly Vector3 LadyDressingPos = new(5.32f, 0f, -0.82f);
    public static readonly Vector3 LadyLampLightPos = new(4.80f, 1.85f, -1.75f);
    public static readonly Vector3 CorridorLightPos = new(1.10f, 1.95f, 3.20f);

    // 室内分区判定矩形（用于左上角当前位置显示）
    public static readonly Rect2 Floor1ZoneStorage = new(-7.2f, -5.0f, 5.6f, 4.6f);
    public static readonly Rect2 Floor1ZoneKitchen = new(3.0f, -5.0f, 4.2f, 10.0f);
    public static readonly Rect2 Floor2ZoneLvBuRoom = new(-7.2f, -5.0f, 4.8f, 6.2f);
    public static readonly Rect2 Floor2ZoneParentsRoom = new(-2.4f, -5.0f, 4.8f, 6.2f);
    public static readonly Rect2 Floor2ZoneLadyRoom = new(2.4f, -5.0f, 4.8f, 6.2f);

    // 淡黑转场、门上 E 键帽与交互样式参数
    public const Key InteractKey = Key.E;
    public const string InteractKeyLabel = "E";
    public static readonly Vector2 KeyBadgeSize = new(42f, 42f);
    public const int KeyBadgeFontSize = 20;
    public const float KeyBadgeFadeSpeed = 7.5f;
    public const float FadeOutSeconds = 0.22f;
    public const float FadeHoldSeconds = 0.08f;
    public const float FadeInSeconds = 0.24f;
    public const float StairTriggerCooldownSeconds = 0.65f;
    public const float HearthFlickerSpeed = 7.5f;
    public const float HearthFlickerAmplitude = 0.45f;
    public static readonly Color PromptBgColor = new(0.11f, 0.09f, 0.07f, 0.94f);
    public static readonly Color PromptBorderColor = new("e0bc70");
    public static readonly Color PromptTextColor = new("fff2cc");

    // 视觉验证自动截图机位（室外前后门近景含门上 E、纯黑一楼、纯黑二楼）
    public static readonly Vector3 CaptureDoorsFocus = new(-14.6f, 1.4f, -7.2f);
    public const float CaptureDoorsZoom = 18.5f;
    public static readonly Vector3 CaptureFloor1Focus = new(0.0f, 0.85f, 0.15f);
    public const float CaptureFloor1Zoom = 16.5f;
    public static readonly Vector3 CaptureFloor2Focus = new(0.0f, 0.75f, 0.15f);
    public const float CaptureFloor2Zoom = 16.5f;
}
