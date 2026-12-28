using Godot;
using System.Collections.Generic;
using I = LvBuBiography.LvBuHouseInteriorSettings;
using J = LvBuBiography.JiuyuanSettings;

namespace LvBuBiography;

// 吕布家纯黑虚空 1:1 概念图室内剖面构建器：采用水墨手绘木板/古墙着色器、榫卯木柱、二楼护墙板与多格窗、炊烟粒子及 18 套高精 UV 家具。
public sealed class LvBuHouseInteriorBuilder
{
    public OmniLight3D HearthLight { get; private set; }

    private readonly Dictionary<string, PackedScene> _modelCache = new();
    private ShaderMaterial _floorMat;
    private ShaderMaterial _wallMat;
    private ShaderMaterial _darkTimberMat;
    private ShaderMaterial _midTimberMat;
    private ShaderMaterial _wainscotMat;
    private ShaderMaterial _stonePlinthMat;
    private ShaderMaterial _inkPostMat;
    private StandardMaterial3D _windowGlowMat;
    private StandardMaterial3D _emberGlowMat;
    private StandardMaterial3D _lampFlameMat;
    private static Shader _propShader;

    // 初始化水墨做旧宽木板地板、脱皮斑驳古墙、风化木梁/护墙板/石基、水墨勾边后处理与灯火材质。
    private void EnsureMaterials()
    {
        if (_floorMat != null) return;

        _floorMat = new ShaderMaterial { Shader = GD.Load<Shader>(I.FloorShaderPath) };
        _floorMat.SetShaderParameter("room_half_size", new Vector2(I.RoomHalfW, I.RoomHalfD));

        _wallMat = new ShaderMaterial { Shader = GD.Load<Shader>(I.WallShaderPath) };
        _wallMat.SetShaderParameter("wall_height_ref", I.BackWallHeight);

        var timberShader = GD.Load<Shader>(I.TimberShaderPath);
        _darkTimberMat = CreateWeatheredTimberMat(timberShader, I.DarkTimberBeam, I.DarkTimberWorn, isStone: false, plankGrooves: false);
        _midTimberMat = CreateWeatheredTimberMat(timberShader, I.MidTimberFrame, I.MidTimberWorn, isStone: false, plankGrooves: false);
        _wainscotMat = CreateWeatheredTimberMat(timberShader, I.WainscotWoodColor, I.WainscotWornColor, isStone: false, plankGrooves: true);
        _stonePlinthMat = CreateWeatheredTimberMat(timberShader, I.StonePlinthColor, I.StonePlinthWorn, isStone: true, plankGrooves: false);

        _inkPostMat = new ShaderMaterial
        {
            Shader = GD.Load<Shader>(I.InkPostShaderPath),
            RenderPriority = 0
        };

        _windowGlowMat = new StandardMaterial3D
        {
            AlbedoColor = I.WindowLatticeGlow,
            EmissionEnabled = true,
            Emission = I.WindowLatticeGlow,
            EmissionEnergyMultiplier = 0.62f,
            Roughness = 0.90f
        };
        _emberGlowMat = new StandardMaterial3D
        {
            AlbedoColor = I.HearthLightColor,
            EmissionEnabled = true,
            Emission = I.HearthLightColor,
            EmissionEnergyMultiplier = 2.8f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _lampFlameMat = new StandardMaterial3D
        {
            AlbedoColor = I.OilLampColor,
            EmissionEnabled = true,
            Emission = I.OilLampColor,
            EmissionEnergyMultiplier = 2.4f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
    }

    // 创建带做旧风化木纹/拼板缝或古石基质感的室内结构着色器材质。
    private static ShaderMaterial CreateWeatheredTimberMat(Shader shader, Color baseCol, Color wornCol, bool isStone, bool plankGrooves)
    {
        var mat = new ShaderMaterial { Shader = shader };
        mat.SetShaderParameter("base_color", baseCol);
        mat.SetShaderParameter("worn_color", wornCol);
        mat.SetShaderParameter("is_stone", isStone ? 1.0f : 0.0f);
        mat.SetShaderParameter("plank_grooves", plankGrooves ? 1.0f : 0.0f);
        return mat;
    }

    // 为当前室内楼层挂载仅在室内生效的屏幕空间水墨勾边与古宣纸微颗粒后处理面板。
    private void AttachInkPostProcess(Node3D root)
    {
        root.AddChild(new MeshInstance3D
        {
            Name = "IndoorInkPostPass",
            Mesh = new QuadMesh { Size = new Vector2(2f, 2f), FlipFaces = true },
            MaterialOverride = _inkPostMat,
            ExtraCullMargin = 16384f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    // 构建纯黑虚空中的吕布家一楼（1:1 概念图：堂屋饭桌、前墙木箱臼篓、右侧厨房砖灶炊烟、左后杂物间挂绳、前后门与左下木楼梯）。
    public Node3D BuildFirstFloor()
    {
        EnsureMaterials();
        var root = new Node3D { Name = I.Floor1RootName };

        BuildVoidEnvironmentAndLights(root, isSecondFloor: false);
        BuildSolidFloorSlab(root, "Floor1Planks", Vector3.Zero, I.RoomHalfW * 2f, I.RoomHalfD * 2f);
        BuildFloor1WallsAndDoors(root);
        BuildFloor1Staircase(root);
        BuildFloor1Furniture(root);
        AttachInkPostProcess(root);

        return root;
    }

    // 构建纯黑虚空中的吕布家二楼（1:1 概念图：三间卧室齐平布置、南廊木护墙板与 5 扇细木格窗、左下下楼楼梯井与暖色油灯影）。
    public Node3D BuildSecondFloor()
    {
        EnsureMaterials();
        var root = new Node3D { Name = I.Floor2RootName };

        BuildVoidEnvironmentAndLights(root, isSecondFloor: true);
        BuildFloor2SlabsWithStairwellHole(root);
        BuildFloor2WallsAndBedrooms(root);
        BuildFloor2StairwellDown(root);
        BuildFloor2Furniture(root);
        AttachInkPostProcess(root);

        return root;
    }

    // 为纯黑虚空室内节点构建 #000000 漆黑背景环境、柔和主辅光与带真实投影的炉火/油灯点光源。
    private void BuildVoidEnvironmentAndLights(Node3D root, bool isSecondFloor)
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = I.VoidBlackColor,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = I.IndoorAmbientColor,
            AmbientLightEnergy = I.IndoorAmbientEnergy,
            FogEnabled = false,
            GlowEnabled = true,
            GlowIntensity = 0.24f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic
        };
        root.AddChild(new WorldEnvironment { Name = "IndoorVoidEnv", Environment = env });

        root.AddChild(new DirectionalLight3D
        {
            Name = "IndoorKeyLight",
            LightColor = I.IndoorKeyLightColor,
            LightEnergy = I.IndoorKeyLightEnergy,
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 42f,
            ShadowBias = 0.045f,
            ShadowNormalBias = 1.25f,
            RotationDegrees = I.IndoorKeyLightRot
        });

        root.AddChild(new DirectionalLight3D
        {
            Name = "IndoorFillLight",
            LightColor = I.IndoorFillLightColor,
            LightEnergy = I.IndoorFillLightEnergy,
            ShadowEnabled = false,
            RotationDegrees = I.IndoorFillLightRot
        });

        if (!isSecondFloor)
        {
            HearthLight = AddWarmPointLight(root, "HearthFireLight", I.HearthLightPos, I.HearthLightColor, I.HearthLightBaseEnergy, I.HearthLightRange, castShadow: true);
            AddWarmPointLight(root, "KitchenLanternLight", I.KitchenLanternLightPos, I.OilLampColor, I.OilLampEnergy * 1.15f, I.OilLampRange, castShadow: false);
            AddWarmPointLight(root, "DiningWarmLight", I.DiningWarmLightPos, I.OilLampColor, I.OilLampEnergy * 0.65f, I.OilLampRange + 2.0f, castShadow: false);
        }
        else
        {
            AddWarmPointLight(root, "LvBuLampLight", I.LvBuLampLightPos, I.OilLampColor, I.OilLampEnergy * 1.20f, I.OilLampRange, castShadow: true);
            AddWarmPointLight(root, "ParentsLampLight", I.ParentsLampLightPos, I.OilLampColor, I.OilLampEnergy * 1.20f, I.OilLampRange, castShadow: true);
            AddWarmPointLight(root, "LadyRoomLight", I.LadyLampLightPos, I.OilLampColor, I.OilLampEnergy * 1.00f, I.OilLampRange, castShadow: false);
            AddWarmPointLight(root, "CorridorWarmLight", I.CorridorLightPos, I.OilLampColor, I.OilLampEnergy * 0.80f, I.OilLampRange + 2.2f, castShadow: false);
        }
    }

    // 构建一楼 1:1 概念图外墙（含榫卯出头木柱、阶梯剖面墙、杂物间隔墙与前/后门暖光）。
    private void BuildFloor1WallsAndDoors(Node3D root)
    {
        var walls = new Node3D { Name = "Floor1Walls" };
        root.AddChild(walls);

        float hw = I.RoomHalfW;
        float hd = I.RoomHalfD;
        float wt = I.WallThickness;

        // 北墙（全高，后门开口 X: 0.40..2.40，外墙附加内缩防持刀穿墙碰撞）
        AddFramedWall(walls, new Vector3(-hw, 0f, -hd), new Vector3(0.40f, 0f, -hd), I.BackWallHeight, wt, I.OuterWallWeaponPadding);
        AddFramedWall(walls, new Vector3(2.40f, 0f, -hd), new Vector3(hw, 0f, -hd), I.BackWallHeight, wt, I.OuterWallWeaponPadding);
        AddWallHeader(walls, new Vector3(1.40f, 2.88f, -hd), new Vector3(2.08f, 0.74f, wt));

        // 西墙（全高，附加内缩防持刀穿墙碰撞）
        AddFramedWall(walls, new Vector3(-hw, 0f, -hd), new Vector3(-hw, 0f, hd), I.BackWallHeight, wt, I.OuterWallWeaponPadding);

        // 东墙（后段厨房高墙 + 前段低矮剖面墙，附加内缩防持刀穿墙碰撞）
        AddFramedWall(walls, new Vector3(hw, 0f, -hd), new Vector3(hw, 0f, 1.35f), I.EastWallHeight, wt, I.OuterWallWeaponPadding);
        AddFramedWall(walls, new Vector3(hw, 0f, 1.35f), new Vector3(hw, 0f, hd), I.FrontCutawayHeight, wt, I.OuterWallWeaponPadding);

        // 南侧剖面矮墙（前门开口 X: -1.05..+1.05，附加内缩防持刀穿墙碰撞）
        AddFramedWall(walls, new Vector3(-hw, 0f, hd), new Vector3(-5.55f, 0f, hd), I.BackWallHeight * 0.78f, wt, I.OuterWallWeaponPadding);
        AddFramedWall(walls, new Vector3(-5.55f, 0f, hd), new Vector3(-1.05f, 0f, hd), I.FrontCutawayHeight, wt, I.OuterWallWeaponPadding);
        AddFramedWall(walls, new Vector3(1.05f, 0f, hd), new Vector3(hw, 0f, hd), I.FrontCutawayHeight, wt, I.OuterWallWeaponPadding);

        // 左后杂物间隔墙（南隔墙 Z=-0.40 全封闭，东隔墙 X=-1.60 留宽 1.8m 敞开门洞 Z:-2.4..-0.6）
        AddFramedWall(walls, new Vector3(-hw, 0f, -0.40f), new Vector3(-1.60f, 0f, -0.40f), I.PartitionHeight, I.PartitionThickness);
        AddFramedWall(walls, new Vector3(-1.60f, 0f, -hd), new Vector3(-1.60f, 0f, -2.40f), I.PartitionHeight, I.PartitionThickness);
        AddFramedWall(walls, new Vector3(-1.60f, 0f, -0.60f), new Vector3(-1.60f, 0f, -0.40f), I.PartitionHeight, I.PartitionThickness);
        AddWallHeader(walls, new Vector3(-1.60f, 2.28f, -1.50f), new Vector3(I.PartitionThickness, 0.36f, 1.90f));

        // 榫卯出头外墙角柱与分段立柱（还原概念图汉代木构节点）
        AddMortisedCornerPost(walls, new Vector3(-hw, 0f, -hd), I.BackWallHeight, hasCornerTenon: true);
        AddMortisedCornerPost(walls, new Vector3(hw, 0f, -hd), I.BackWallHeight, hasCornerTenon: true);
        AddMortisedCornerPost(walls, new Vector3(-hw, 0f, hd), I.BackWallHeight, hasCornerTenon: true);
        AddMortisedCornerPost(walls, new Vector3(hw, 0f, hd), I.FrontCutawayHeight + 0.14f, hasCornerTenon: false);
        AddMortisedCornerPost(walls, new Vector3(-1.60f, 0f, -hd), I.BackWallHeight, hasCornerTenon: false);
        AddMortisedCornerPost(walls, new Vector3(-1.60f, 0f, -0.40f), I.PartitionHeight + 0.08f, hasCornerTenon: false);
        AddMortisedCornerPost(walls, new Vector3(-3.35f, 0f, hd), I.FrontCutawayHeight + 0.10f, hasCornerTenon: false);
        AddMortisedCornerPost(walls, new Vector3(3.45f, 0f, hd), I.FrontCutawayHeight + 0.10f, hasCornerTenon: false);
        AddMortisedCornerPost(walls, new Vector3(hw, 0f, 1.35f), I.EastWallHeight + 0.08f, hasCornerTenon: false);

        // 前门（双扇微敞木门配三块石阶）+ 后门（Z字斜撑厚木板门）+ 门缝柔和暖光
        PlaceInteriorProp(walls, "Floor1FrontDoor", I.ModelDoubleDoor, I.Floor1FrontDoorPos, yaw: 0f, scale: Vector3.One * 0.94f);
        AddWarmPointLight(walls, "FrontDoorGlow", new Vector3(0.15f, 0.65f, 4.45f), I.DoorGlowColor, 1.05f, 4.0f, castShadow: false);

        PlaceInteriorProp(walls, "Floor1BackDoor", I.ModelBackDoor, I.Floor1BackDoorPos, yaw: 0f, scale: Vector3.One * 0.96f);
        AddWarmPointLight(walls, "BackDoorGlow", new Vector3(1.40f, 0.55f, -4.45f), I.DoorGlowColor, 1.15f, 3.8f, castShadow: false);
    }

    // 放置一楼左下角拐角木楼梯模型并配置丝滑可攀爬斜坡碰撞体与侧边护栏碰撞。
    private void BuildFloor1Staircase(Node3D root)
    {
        var stairs = PlaceInteriorProp(root, "Floor1Staircase", I.ModelWoodStaircase, I.Floor1StairAnchor, yaw: 0f, scale: Vector3.One);

        var body = new StaticBody3D { Name = "StaircaseColliders", CollisionLayer = J.GroundLayer, CollisionMask = J.ActorMask };
        stairs.AddChild(body);

        AddSmoothRampCollider(body, new Vector3(1.88f, 0.0f, 0.0f), new Vector3(0.0f, 1.15f, 0.0f), width: 1.66f);
        AddBoxCollider(body, new Vector3(-0.86f, 0.575f, 0.0f), new Vector3(1.74f, 1.15f, 1.72f));
        AddSmoothRampCollider(body, new Vector3(-0.85f, 1.15f, -0.85f), new Vector3(-0.85f, 2.30f, -3.25f), width: 1.66f);
        AddBoxCollider(body, new Vector3(-0.85f, 1.15f, -3.58f), new Vector3(1.74f, 2.30f, 0.68f));

        AddBoxCollider(body, new Vector3(0.92f, 1.35f, -0.88f), new Vector3(1.90f, 2.50f, 0.14f));
        AddBoxCollider(body, I.StairEastRailPos, I.StairEastRailSize);
        // 楼梯西侧防贴墙缓冲碰撞，引导持刀吕布自然沿踏步居中偏右行进，避免朴刀与手臂穿出西外墙
        AddBoxCollider(body, I.StairWestBufferPos, I.StairWestBufferSize);
    }

    // 布置一楼全部 1:1 概念图家具：堂屋饭桌、前墙木箱臼篓柴堆、厨房砖灶水缸炊烟、悬梁吊灯草药、杂物间箱篓挂绳与兵器架。
    private void BuildFloor1Furniture(Node3D root)
    {
        var props = new Node3D { Name = "Floor1Furniture" };
        root.AddChild(props);

        var dining = PlaceInteriorProp(props, "DiningSet", I.ModelDiningSet, I.DiningSetPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(dining, new Vector3(0f, 0.55f, 0f), new Vector3(2.40f, 1.10f, 2.00f));

        var frontChest = PlaceInteriorProp(props, "FrontWallChest", I.ModelFrontWallChest, I.FrontWallChestPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(frontChest, new Vector3(0.10f, 0.35f, 0f), new Vector3(2.90f, 0.70f, 0.75f));

        var hearth = PlaceInteriorProp(props, "KitchenHearth", I.ModelKitchenHearth, I.KitchenHearthPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(hearth, new Vector3(-0.15f, 0.60f, 0.0f), new Vector3(3.30f, 1.20f, 1.30f));
        AddBoxColliderNode(hearth, new Vector3(1.16f, 0.48f, 0.92f), new Vector3(0.95f, 0.96f, 0.95f));
        AddBoxColliderNode(hearth, new Vector3(0.20f, 0.42f, 1.52f), new Vector3(1.45f, 0.84f, 0.85f));
        // 灶膛明火发光源与铁锅袅袅炊烟粒子
        hearth.AddChild(new MeshInstance3D
        {
            Name = "HearthEmberGlow",
            Position = new Vector3(-0.37f, 0.26f, 0.60f),
            MaterialOverride = _emberGlowMat,
            Mesh = new SphereMesh { Radius = 0.16f, Height = 0.24f }
        });
        AddWokSteamParticles(props, I.WokSteamPos);

        PlaceInteriorProp(props, "KitchenHangingHerbs", I.ModelHangingHerbs, I.KitchenHerbsPos, yaw: 0f, scale: Vector3.One);

        var storage = PlaceInteriorProp(props, "StorageProps", I.ModelStorageProps, I.StoragePropsPos, yaw: 0.06f, scale: Vector3.One);
        AddBoxColliderNode(storage, new Vector3(0f, 0.55f, 0f), new Vector3(2.70f, 1.10f, 1.65f));

        var weapons = PlaceInteriorProp(props, "IndoorWeaponStand", I.ModelIndoorWeaponStand, I.IndoorWeaponStandPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(weapons, new Vector3(0.40f, 0.85f, 0f), new Vector3(2.35f, 1.70f, 0.65f));
    }

    // 在厨房铁锅上方添加轻盈袅袅上升的白色炊烟粒子（呼应一楼概念图烟火气）。
    private static void AddWokSteamParticles(Node3D parent, Vector3 pos)
    {
        var steamMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.92f, 0.89f, 0.82f, 0.22f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            RenderPriority = 1
        };
        var procMat = new ParticleProcessMaterial
        {
            Direction = new Vector3(0f, 1f, 0f),
            Spread = 16f,
            InitialVelocityMin = 0.32f,
            InitialVelocityMax = 0.58f,
            Gravity = new Vector3(0.06f, 0.12f, 0f),
            ScaleMin = 0.28f,
            ScaleMax = 0.72f,
            Color = new Color(1f, 0.97f, 0.90f, 0.35f)
        };
        parent.AddChild(new GpuParticles3D
        {
            Name = "WokSteam",
            Position = pos,
            Amount = 14,
            Lifetime = 1.9f,
            Preprocess = 1.2f,
            ProcessMaterial = procMat,
            DrawPass1 = new SphereMesh { Radius = 0.16f, Height = 0.32f, RadialSegments = 8, Rings = 4, Material = steamMat }
        });
    }

    // 围绕二楼左下楼梯井开口拼接四块实心木地板，留出真实可走入的下楼楼梯井洞口。
    private void BuildFloor2SlabsWithStairwellHole(Node3D root)
    {
        var floor = new Node3D { Name = "Floor2Planks" };
        root.AddChild(floor);

        BuildSolidFloorSlab(floor, "NorthSlab", new Vector3(0.0f, 0f, -1.45f), 14.4f, 7.10f);
        BuildSolidFloorSlab(floor, "SouthEastSlab", new Vector3(1.875f, 0f, 3.55f), 10.65f, 2.90f);
        BuildSolidFloorSlab(floor, "SouthRimSlab", new Vector3(-5.325f, 0f, 4.60f), 3.75f, 0.80f);
        BuildSolidFloorSlab(floor, "WestRimSlab", new Vector3(-7.00f, 0f, 3.15f), 0.40f, 2.10f);
    }

    // 构建二楼 1:1 概念图墙体：全高木构后/西墙、带木护墙板与 5 扇细密木格窗的南走廊矮墙、以及齐平的三间卧室隔墙。
    private void BuildFloor2WallsAndBedrooms(Node3D root)
    {
        var walls = new Node3D { Name = "Floor2Walls" };
        root.AddChild(walls);

        float hw = I.RoomHalfW;
        float hd = I.RoomHalfD;
        float wt = I.WallThickness;
        float pt = I.PartitionThickness;

        // 外墙（附加内缩防持刀穿墙碰撞）
        AddFramedWall(walls, new Vector3(-hw, 0f, -hd), new Vector3(hw, 0f, -hd), I.BackWallHeight, wt, I.OuterWallWeaponPadding);
        AddFramedWall(walls, new Vector3(-hw, 0f, -hd), new Vector3(-hw, 0f, hd), I.BackWallHeight, wt, I.OuterWallWeaponPadding);
        AddFramedWall(walls, new Vector3(hw, 0f, -hd), new Vector3(hw, 0f, 1.20f), I.Floor2EastWallHeight, wt, I.OuterWallWeaponPadding);
        AddFramedWall(walls, new Vector3(hw, 0f, 1.20f), new Vector3(hw, 0f, hd), I.Floor2CorridorWallHeight, wt, I.OuterWallWeaponPadding);
        AddFramedWall(walls, new Vector3(-hw, 0f, hd), new Vector3(hw, 0f, hd), I.Floor2CorridorWallHeight, wt, I.OuterWallWeaponPadding);

        // 南侧走廊墙下段深色木护墙板 + 上段 5 扇精致汉代细格木窗（1:1 还原二楼概念图木护墙与窗棂！）
        walls.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0f, I.Floor2WainscotHeight * 0.5f, hd),
            MaterialOverride = _wainscotMat,
            Mesh = new BoxMesh { Size = new Vector3(hw * 2f + 0.16f, I.Floor2WainscotHeight, wt + 0.06f) }
        });
        walls.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0f, I.Floor2WainscotHeight, hd),
            MaterialOverride = _darkTimberMat,
            Mesh = new BoxMesh { Size = new Vector3(hw * 2f + 0.22f, 0.08f, wt + 0.12f) }
        });

        float[] windowCentersX = { -5.4f, -2.7f, 0.0f, 2.7f, 5.4f };
        foreach (float wx in windowCentersX)
        {
            // 暖纸窗芯
            walls.AddChild(new MeshInstance3D
            {
                Position = new Vector3(wx, 0.92f, hd),
                MaterialOverride = _windowGlowMat,
                Mesh = new BoxMesh { Size = new Vector3(1.65f, 0.44f, wt + 0.05f) }
            });
            // 双道横棂 + 6 道细密竖棂形成细腻方格窗
            for (int r = -1; r <= 1; r += 2)
            {
                walls.AddChild(new MeshInstance3D
                {
                    Position = new Vector3(wx, 0.92f + r * 0.11f, hd),
                    MaterialOverride = _darkTimberMat,
                    Mesh = new BoxMesh { Size = new Vector3(1.72f, 0.036f, wt + 0.09f) }
                });
            }
            for (int k = -3; k <= 3; k++)
            {
                walls.AddChild(new MeshInstance3D
                {
                    Position = new Vector3(wx + k * 0.26f, 0.92f, hd),
                    MaterialOverride = _darkTimberMat,
                    Mesh = new BoxMesh { Size = new Vector3(0.038f, 0.48f, wt + 0.09f) }
                });
            }
        }
        // 走廊分段立柱
        float[] southPostsX = { -4.05f, -1.35f, 1.35f, 4.05f };
        foreach (float px in southPostsX)
            AddMortisedCornerPost(walls, new Vector3(px, 0f, hd), I.Floor2CorridorWallHeight + 0.08f, hasCornerTenon: false);

        // 三间卧室之间的两道纵隔墙
        AddFramedWall(walls, new Vector3(-2.40f, 0f, -hd), new Vector3(-2.40f, 0f, 1.20f), I.Floor2PartitionHeight, pt);
        AddFramedWall(walls, new Vector3(2.40f, 0f, -hd), new Vector3(2.40f, 0f, 1.20f), I.Floor2PartitionHeight, pt);

        // 三间卧室朝南走廊齐平的腰高门廊隔墙与木门框柱
        float corridorWallH = 1.42f;
        AddFramedWall(walls, new Vector3(-hw, 0f, 1.20f), new Vector3(-4.15f, 0f, 1.20f), corridorWallH, pt);
        AddFramedWall(walls, new Vector3(-2.60f, 0f, 1.20f), new Vector3(-2.40f, 0f, 1.20f), corridorWallH, pt);
        AddFramedWall(walls, new Vector3(-2.40f, 0f, 1.20f), new Vector3(0.25f, 0f, 1.20f), corridorWallH, pt);
        AddFramedWall(walls, new Vector3(1.80f, 0f, 1.20f), new Vector3(2.40f, 0f, 1.20f), corridorWallH, pt);
        AddFramedWall(walls, new Vector3(2.40f, 0f, 1.20f), new Vector3(3.05f, 0f, 1.20f), corridorWallH, pt);
        AddFramedWall(walls, new Vector3(4.60f, 0f, 1.20f), new Vector3(hw, 0f, 1.20f), corridorWallH, pt);

        // 榫卯结构角柱与门框柱
        AddMortisedCornerPost(walls, new Vector3(-hw, 0f, -hd), I.BackWallHeight, hasCornerTenon: true);
        AddMortisedCornerPost(walls, new Vector3(-2.40f, 0f, -hd), I.BackWallHeight, hasCornerTenon: false);
        AddMortisedCornerPost(walls, new Vector3(2.40f, 0f, -hd), I.BackWallHeight, hasCornerTenon: false);
        AddMortisedCornerPost(walls, new Vector3(hw, 0f, -hd), I.BackWallHeight, hasCornerTenon: true);
        AddMortisedCornerPost(walls, new Vector3(-hw, 0f, hd), I.Floor2CorridorWallHeight + 0.14f, hasCornerTenon: false);
        AddMortisedCornerPost(walls, new Vector3(hw, 0f, hd), I.Floor2CorridorWallHeight + 0.14f, hasCornerTenon: false);
        AddMortisedCornerPost(walls, new Vector3(-2.40f, 0f, 1.20f), I.Floor2PartitionHeight, hasCornerTenon: false);
        AddMortisedCornerPost(walls, new Vector3(2.40f, 0f, 1.20f), I.Floor2PartitionHeight, hasCornerTenon: false);
    }

    // 放置二楼左下角下楼楼梯井模型并配置平滑下楼斜坡碰撞与护栏碰撞。
    private void BuildFloor2StairwellDown(Node3D root)
    {
        var down = PlaceInteriorProp(root, "Floor2StairwellDown", I.ModelStairwellDown, I.Floor2StairAnchor, yaw: 0f, scale: Vector3.One);

        var body = new StaticBody3D { Name = "StairwellDownColliders", CollisionLayer = J.GroundLayer, CollisionMask = J.ActorMask };
        down.AddChild(body);

        AddSmoothRampCollider(body, new Vector3(-3.20f, -1.44f, 0.0f), new Vector3(0.0f, 0.0f, 0.0f), width: 1.88f);
        AddBoxCollider(body, new Vector3(-1.65f, -1.55f, 0.0f), new Vector3(3.40f, 0.16f, 2.04f));
        AddBoxCollider(body, new Vector3(-1.65f, 0.50f, -1.06f), new Vector3(3.45f, 1.60f, 0.16f));
        AddBoxCollider(body, new Vector3(-3.36f, 0.10f, 0.0f), new Vector3(0.18f, 2.40f, 2.20f));
    }

    // 布置二楼三间卧室全部 1:1 概念图精雕家具与油灯微焰。
    private void BuildFloor2Furniture(Node3D root)
    {
        var props = new Node3D { Name = "Floor2Furniture" };
        root.AddChild(props);

        // 1. 左间 · 吕布卧室（镂空竖棂单人床 + 书桌油灯 + 三层木架叠衣）
        var lvbuBed = PlaceInteriorProp(props, "LvBuBed", I.ModelSingleBed, I.LvBuBedPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(lvbuBed, new Vector3(0f, 0.50f, 0f), new Vector3(1.34f, 1.00f, 2.30f));

        var lvbuDesk = PlaceInteriorProp(props, "LvBuDesk", I.ModelDeskAndLamp, I.LvBuDeskPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(lvbuDesk, new Vector3(0f, 0.45f, 0f), new Vector3(1.44f, 0.90f, 0.82f));
        AddLampFlameTip(lvbuDesk, new Vector3(-0.26f, 1.08f, -0.04f));

        var lvbuShelf = PlaceInteriorProp(props, "LvBuShelf", I.ModelWoodShelf, I.LvBuShelfPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(lvbuShelf, new Vector3(0f, 0.68f, 0f), new Vector3(1.10f, 1.36f, 0.54f));

        // 2. 中室 · 吕布父母卧室（镂空竖棂双人床 + 床头油灯案 + 铜扣木衣箱）
        var parentsBed = PlaceInteriorProp(props, "ParentsBed", I.ModelDoubleBed, I.ParentsBedPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(parentsBed, new Vector3(0f, 0.50f, 0f), new Vector3(1.96f, 1.00f, 2.32f));

        var parentsChest = PlaceInteriorProp(props, "ParentsChest", I.ModelClothesChest, I.ParentsChestPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(parentsChest, new Vector3(-0.18f, 0.42f, 0f), new Vector3(2.26f, 0.84f, 0.80f));
        AddLampFlameTip(parentsChest, new Vector3(-0.80f, 0.80f, -0.06f));

        // 3. 右间 · 女子衣裳房（翘头木衣架挂褶裙汉服 + 素雅竖棂床 + 椭圆铜镜梳妆案与桃花瓷瓶）
        var ladyBed = PlaceInteriorProp(props, "LadyBed", I.ModelLadyBed, I.LadyBedPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(ladyBed, new Vector3(0f, 0.50f, 0f), new Vector3(1.40f, 1.00f, 2.30f));

        var ladyRack = PlaceInteriorProp(props, "LadyGarmentRack", I.ModelLadyGarmentRack, I.LadyRackPos, yaw: 0f, scale: Vector3.One);
        AddBoxColliderNode(ladyRack, new Vector3(0f, 0.90f, 0f), new Vector3(1.62f, 1.80f, 0.62f));

        var ladyDressing = PlaceInteriorProp(props, "LadyDressingTable", I.ModelDressingTable, I.LadyDressingPos, yaw: -Mathf.Pi * 0.25f, scale: Vector3.One);
        AddBoxColliderNode(ladyDressing, new Vector3(-0.15f, 0.45f, -0.18f), new Vector3(1.85f, 0.90f, 1.08f));
    }

    // 在油灯灯芯处添加暖亮无阴影发光小焰心，强化概念图温暖烛光氛围。
    private void AddLampFlameTip(Node3D parent, Vector3 localPos)
    {
        parent.AddChild(new MeshInstance3D
        {
            Position = localPos,
            MaterialOverride = _lampFlameMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new SphereMesh { Radius = 0.055f, Height = 0.11f, RadialSegments = 8, Rings = 4 }
        });
    }

    // 创建一块带水墨宽木板地板着色器与顶面静态碰撞的实心室内楼板。
    private void BuildSolidFloorSlab(Node3D parent, string name, Vector3 centerXZ, float width, float depth)
    {
        const float slabH = 0.30f;
        var body = new StaticBody3D
        {
            Name = name,
            Position = new Vector3(centerXZ.X, -slabH * 0.5f, centerXZ.Z),
            CollisionLayer = J.GroundLayer,
            CollisionMask = J.ActorMask
        };
        body.AddChild(new MeshInstance3D
        {
            MaterialOverride = _floorMat,
            Mesh = new BoxMesh { Size = new Vector3(width, slabH, depth) }
        });
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(width, slabH, depth) } });
        parent.AddChild(body);
    }

    // 在两点之间生成一段带石质护脚、水墨古旧夯土灰墙着色器、木顶梁与可选防穿模内缩碰撞的室内剖面墙。
    private void AddFramedWall(Node3D parent, Vector3 start, Vector3 end, float height, float thickness, float extraCollisionPadding = 0f)
    {
        Vector3 delta = end - start;
        float len = delta.Length();
        if (len < 0.05f) return;

        var seg = new StaticBody3D
        {
            Position = (start + end) * 0.5f,
            Rotation = new Vector3(0f, Mathf.Atan2(delta.X, delta.Z), 0f),
            CollisionLayer = J.GroundLayer,
            CollisionMask = J.ActorMask
        };
        parent.AddChild(seg);

        seg.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0f, height * 0.5f, 0f),
            MaterialOverride = _wallMat,
            Mesh = new BoxMesh { Size = new Vector3(thickness, height, len) }
        });
        // 底部木踢脚/石质基脚
        seg.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0f, 0.10f, 0f),
            MaterialOverride = _stonePlinthMat,
            Mesh = new BoxMesh { Size = new Vector3(thickness + 0.06f, 0.20f, len + 0.04f) }
        });
        // 顶部深色木构压顶梁
        seg.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0f, height + 0.055f, 0f),
            MaterialOverride = _darkTimberMat,
            Mesh = new BoxMesh { Size = new Vector3(thickness + 0.09f, 0.12f, len + 0.08f) }
        });

        float colHeight = Mathf.Max(height, I.MinWallColliderHeight);
        seg.AddChild(new CollisionShape3D
        {
            Position = new Vector3(0f, colHeight * 0.5f, 0f),
            Shape = new BoxShape3D { Size = new Vector3(thickness + extraCollisionPadding * 2f, colHeight, len) }
        });
    }

    // 在门洞上方添加水墨古墙过梁与深木门楣。
    private void AddWallHeader(Node3D parent, Vector3 center, Vector3 size)
    {
        parent.AddChild(new MeshInstance3D
        {
            Position = center,
            MaterialOverride = _wallMat,
            Mesh = new BoxMesh { Size = size }
        });
        parent.AddChild(new MeshInstance3D
        {
            Position = center + new Vector3(0f, size.Y * 0.5f + 0.055f, 0f),
            MaterialOverride = _darkTimberMat,
            Mesh = new BoxMesh { Size = new Vector3(size.X + 0.09f, 0.12f, size.Z + 0.09f) }
        });
    }

    // 竖立带石柱础与出头十字木榫的汉代建筑立柱（1:1 还原概念图墙角交错木榫）。
    private void AddMortisedCornerPost(Node3D parent, Vector3 basePos, float height, bool hasCornerTenon)
    {
        parent.AddChild(new MeshInstance3D
        {
            Position = basePos + new Vector3(0f, height * 0.5f + 0.04f, 0f),
            MaterialOverride = _darkTimberMat,
            Mesh = new BoxMesh { Size = new Vector3(0.44f, height + 0.08f, 0.44f) }
        });
        parent.AddChild(new MeshInstance3D
        {
            Position = basePos + new Vector3(0f, 0.13f, 0f),
            MaterialOverride = _stonePlinthMat,
            Mesh = new BoxMesh { Size = new Vector3(0.54f, 0.26f, 0.54f) }
        });
        if (hasCornerTenon)
        {
            parent.AddChild(new MeshInstance3D
            {
                Position = basePos + new Vector3(0f, height + 0.055f, 0f),
                MaterialOverride = _midTimberMat,
                Mesh = new BoxMesh { Size = new Vector3(0.76f, 0.14f, 0.20f) }
            });
            parent.AddChild(new MeshInstance3D
            {
                Position = basePos + new Vector3(0f, height + 0.055f, 0f),
                MaterialOverride = _midTimberMat,
                Mesh = new BoxMesh { Size = new Vector3(0.20f, 0.14f, 0.76f) }
            });
        }
    }

    // 添加室内局部暖色点光源（支持为炉火与卧房油灯开启柔和实时阴影）。
    private static OmniLight3D AddWarmPointLight(Node3D parent, string name, Vector3 pos, Color color, float energy, float range, bool castShadow)
    {
        var light = new OmniLight3D
        {
            Name = name,
            Position = pos,
            LightColor = color,
            LightEnergy = energy,
            OmniRange = range,
            OmniAttenuation = 1.55f,
            ShadowEnabled = castShadow,
            ShadowBias = 0.05f
        };
        parent.AddChild(light);
        return light;
    }

    // 实例化室内精雕 UV 贴图家具 GLB 并应用不透明手绘材质与最高精度 LOD 锁定。
    private Node3D PlaceInteriorProp(Node3D parent, string name, string resPath, Vector3 position, float yaw, Vector3 scale)
    {
        var holder = new Node3D
        {
            Name = name,
            Position = position,
            Rotation = new Vector3(0f, yaw, 0f)
        };
        parent.AddChild(holder);

        if (!_modelCache.TryGetValue(resPath, out var packed))
        {
            packed = GD.Load<PackedScene>(resPath);
            _modelCache[resPath] = packed;
        }
        if (packed != null)
        {
            var instance = packed.Instantiate<Node3D>();
            instance.Scale = scale;
            ApplyInteriorFurnitureMaterial(instance);
            holder.AddChild(instance);
        }
        else
        {
            GD.PushWarning($"Missing Lv Bu interior asset: {resPath}");
        }
        return holder;
    }

    // 为携带 1024px 手绘工艺图集与顶点色 AO 的室内家具/门体应用做旧落灰水墨着色器并锁定 LOD0。
    public static void ApplyInteriorFurnitureMaterial(Node root)
    {
        _propShader ??= GD.Load<Shader>(I.PropShaderPath);
        foreach (var node in NodeUtils.Descendants(root))
        {
            if (node is not MeshInstance3D meshInst || meshInst.Mesh == null) continue;
            meshInst.LodBias = J.HighPolyLodBias;
            int surfaceCount = meshInst.Mesh.GetSurfaceCount();
            for (int i = 0; i < surfaceCount; i++)
            {
                var srcMat = meshInst.GetActiveMaterial(i) ?? meshInst.Mesh.SurfaceGetMaterial(i);
                Texture2D albedoTex = srcMat is StandardMaterial3D std ? std.AlbedoTexture : null;
                if (_propShader != null && albedoTex != null)
                {
                    var shaderMat = new ShaderMaterial { Shader = _propShader };
                    shaderMat.SetShaderParameter("albedo_tex", albedoTex);
                    meshInst.SetSurfaceOverrideMaterial(i, shaderMat);
                }
                else
                {
                    StandardMaterial3D mat = srcMat is StandardMaterial3D fallback
                        ? (StandardMaterial3D)fallback.Duplicate()
                        : new StandardMaterial3D();
                    mat.AlbedoColor = Colors.White;
                    mat.VertexColorUseAsAlbedo = true;
                    mat.VertexColorIsSrgb = false;
                    mat.Transparency = BaseMaterial3D.TransparencyEnum.Disabled;
                    mat.CullMode = BaseMaterial3D.CullModeEnum.Back;
                    mat.Roughness = 0.92f;
                    mat.MetallicSpecular = 0.06f;
                    meshInst.SetSurfaceOverrideMaterial(i, mat);
                }
            }
        }
    }

    // 根据低点与高点中心精确构建顶面完全贴合台阶坡面的平滑斜坡碰撞板，保证角色丝滑上下楼。
    private static void AddSmoothRampCollider(StaticBody3D body, Vector3 lowTopCenter, Vector3 highTopCenter, float width)
    {
        const float slabThickness = 0.24f;
        Vector3 delta = highTopCenter - lowTopCenter;
        float length = delta.Length();
        if (length < 0.05f) return;

        Vector3 forward = delta / length;
        Vector3 right = forward.Cross(Vector3.Up).Normalized();
        Vector3 up = right.Cross(forward).Normalized();
        var basis = new Basis(right, up, -forward);
        Vector3 topMid = (lowTopCenter + highTopCenter) * 0.5f;
        Vector3 boxCenter = topMid - up * (slabThickness * 0.5f);

        body.AddChild(new CollisionShape3D
        {
            Transform = new Transform3D(basis, boxCenter),
            Shape = new BoxShape3D { Size = new Vector3(width, slabThickness, length) }
        });
    }

    // 向静态碰撞体附加指定位置与尺寸的盒形碰撞形状。
    private static void AddBoxCollider(StaticBody3D body, Vector3 pos, Vector3 size)
    {
        body.AddChild(new CollisionShape3D { Position = pos, Shape = new BoxShape3D { Size = size } });
    }

    // 为室内家具节点附加一个盒形静态阻挡碰撞体。
    private static void AddBoxColliderNode(Node3D parent, Vector3 localPos, Vector3 size)
    {
        var body = new StaticBody3D { CollisionLayer = J.GroundLayer, CollisionMask = J.ActorMask };
        AddBoxCollider(body, localPos, size);
        parent.AddChild(body);
    }
}
