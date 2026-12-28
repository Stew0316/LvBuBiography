using Godot;
using System;
using System.Collections.Generic;
using I = LvBuBiography.LvBuHouseInteriorSettings;
using J = LvBuBiography.JiuyuanSettings;

namespace LvBuBiography;

// 九原边塞聚落三维场景构建器：加载并复用混元 3D 高模建筑、精雕物件与 8 套树形变体资产，结合概念图地板着色器实现 1:1 场景还原。
public sealed class JiuyuanVillageBuilder
{
    public Node3D StageRoot { get; private set; }
    public List<ShaderMaterial> AnimatedFlags { get; } = new();
    public List<TrainingDummy> BackyardDummies { get; } = new();

    private Shader _grainShader;
    private readonly Dictionary<Color, Material> _grainMaterials = new();
    private readonly Dictionary<string, PackedScene> _modelCache = new();
    private Random _treeRng;

    // 构建完整的九原高模三维聚落节点树、水墨日光、概念图地板与可交互后院设施。
    public Node3D Build()
    {
        _grainShader = GD.Load<Shader>(J.GrainShaderPath);
        _treeRng = new Random(J.TreeVariationSeed);
        StageRoot = new Node3D { Name = J.StageRootName };

        BuildLightingAndSky();
        BuildTerrainAndFloor();
        BuildLvBuCompound();
        BuildGaoShunHome();
        BuildDiaochanHome();
        BuildCentralCrossroads();
        BuildEdgeCottagesAndNorthYard();
        BuildPalisadeAndOutpost();
        BuildNaturalSurroundings();

        return StageRoot;
    }

    // 创建贴合水墨边塞日光氛围的天空环境、雾效及主辅方向光。
    private void BuildLightingAndSky()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = J.SkyBgColor,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = J.AmbientColor,
            AmbientLightEnergy = J.AmbientEnergy,
            FogEnabled = true,
            FogLightColor = J.FogColor,
            FogDensity = J.FogDensity,
            GlowEnabled = true,
            GlowIntensity = J.GlowIntensity,
            TonemapMode = Godot.Environment.ToneMapper.Filmic
        };
        StageRoot.AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = env });

        StageRoot.AddChild(new DirectionalLight3D
        {
            Name = "SunLight",
            LightColor = J.SunColor,
            LightEnergy = J.SunEnergy,
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = J.ShadowDistance,
            DirectionalShadowPancakeSize = J.ShadowPancakeSize,
            ShadowBias = J.ShadowBias,
            ShadowNormalBias = J.ShadowNormalBias,
            RotationDegrees = J.SunRotation
        });

        StageRoot.AddChild(new DirectionalLight3D
        {
            Name = "FillLight",
            LightColor = J.FillColor,
            LightEnergy = J.FillEnergy,
            ShadowEnabled = false,
            RotationDegrees = J.FillRotation
        });
    }

    // 生成还原概念图地板的布局贴图、起伏高度场网格、碰撞体与院内青石汀步。
    private void BuildTerrainAndFloor()
    {
        var terrainRoot = new Node3D { Name = J.TerrainNodeName };
        StageRoot.AddChild(terrainRoot);

        var layoutTexture = GenerateFloorLayoutTexture();
        var groundMat = new ShaderMaterial { Shader = GD.Load<Shader>(J.GroundShaderPath) };
        groundMat.SetShaderParameter(J.ParamLayoutMap, layoutTexture);
        groundMat.SetShaderParameter(J.ParamMapOrigin, J.LayoutMapOrigin);
        groundMat.SetShaderParameter(J.ParamMapSize, J.LayoutMapSize);

        var terrainMesh = BuildTerrainMesh();
        terrainRoot.AddChild(new MeshInstance3D
        {
            Name = "GroundMesh",
            Mesh = terrainMesh,
            MaterialOverride = groundMat
        });

        var body = new StaticBody3D
        {
            Name = "GroundBody",
            CollisionLayer = J.GroundLayer,
            CollisionMask = J.ActorMask
        };
        body.AddChild(new CollisionShape3D { Shape = terrainMesh.CreateTrimeshShape() });
        terrainRoot.AddChild(body);

        BuildWalkableBoundaryWalls(terrainRoot);
        BuildDecorativeSteppingStones(terrainRoot);
        BuildGrassTufts(terrainRoot);
    }

    // 在内存生成 RGBA 地板分布贴图（R=乡间黄土路，G=院内夯土，B=石板/井台，A=池岸湿泥阴影）。
    private static ImageTexture GenerateFloorLayoutTexture()
    {
        int res = J.LayoutMapResolution;
        var img = Image.CreateEmpty(res, res, false, Image.Format.Rgba8);
        float originX = J.LayoutMapOrigin.X;
        float originZ = J.LayoutMapOrigin.Y;
        float sizeX = J.LayoutMapSize.X;
        float sizeZ = J.LayoutMapSize.Y;

        for (int py = 0; py < res; py++)
        {
            float wz = originZ + (py + 0.5f) / res * sizeZ;
            for (int px = 0; px < res; px++)
            {
                float wx = originX + (px + 0.5f) / res * sizeX;
                var p = new Vector2(wx, wz);

                float road = SampleRoadMask(p);
                float yard = SampleYardMask(p);
                float stone = SampleStoneMask(p);
                float shade = SampleBankShadeMask(p);

                img.SetPixel(px, py, new Color(road, yard, stone, shade));
            }
        }
        return ImageTexture.CreateFromImage(img);
    }

    // 计算世界坐标点落在村内弯曲黄土路网与村心小广场上的柔和权重。
    private static float SampleRoadMask(Vector2 p)
    {
        float best = 0f;
        foreach (var seg in J.DirtRoads)
        {
            float dist = DistanceToSegment(p, seg.Start, seg.End);
            float w = 1f - Smoothstep(seg.HalfWidth * 0.62f, seg.HalfWidth * 1.38f, dist);
            if (w > best) best = w;
        }
        Vector2 plazaCenter = new(J.CenterPlazaCircle.Position.X, J.CenterPlazaCircle.Position.Y);
        float plazaRadius = J.CenterPlazaCircle.Size.X;
        float plazaWeight = 1f - Smoothstep(plazaRadius * 0.55f, plazaRadius * 1.15f, p.DistanceTo(plazaCenter));
        return Mathf.Clamp(Mathf.Max(best, plazaWeight), 0f, 1f);
    }

    // 计算世界坐标点落在各户夯土院落内的权重。
    private static float SampleYardMask(Vector2 p)
    {
        float best = 0f;
        best = Mathf.Max(best, SoftRectWeight(p, J.LvBuFrontYardRect, 0.65f));
        best = Mathf.Max(best, SoftRectWeight(p, J.LvBuBackyardRect, 0.65f));
        best = Mathf.Max(best, SoftRectWeight(p, J.GaoShunYardRect, 0.70f));
        best = Mathf.Max(best, SoftRectWeight(p, J.SouthWestCottageYardRect, 0.70f));
        best = Mathf.Max(best, SoftRectWeight(p, J.DiaochanYardRect, 0.65f) * 0.32f);
        return Mathf.Clamp(best, 0f, 1f);
    }

    // 计算世界坐标点落在青石阶、汀步与水井石台上的权重。
    private static float SampleStoneMask(Vector2 p)
    {
        float best = 0f;
        foreach (var rect in J.StonePavingRects)
            best = Mathf.Max(best, SoftRectWeight(p, rect, 0.25f));
        return Mathf.Clamp(best, 0f, 1f);
    }

    // 计算后院水塘岸边湿泥与村心大树下阴凉地表的权重。
    private static float SampleBankShadeMask(Vector2 p)
    {
        float dx = (p.X - J.BackyardPondCenter.X) / (J.BackyardPondRadii.X + 0.9f);
        float dz = (p.Y - J.BackyardPondCenter.Z) / (J.BackyardPondRadii.Y + 0.9f);
        float pondBank = 1f - Smoothstep(0.75f, 1.30f, Mathf.Sqrt(dx * dx + dz * dz));

        float wellTreeDist = p.DistanceTo(new Vector2(J.CentralTreePos.X, J.CentralTreePos.Z));
        float treeShade = (1f - Smoothstep(1.2f, 3.6f, wellTreeDist)) * 0.45f;
        return Mathf.Clamp(Mathf.Max(pondBank, treeShade), 0f, 1f);
    }

    // 构建九原地面网格：村内平缓适合走动，村外向四周自然隆起边塞土坡。
    private static ArrayMesh BuildTerrainMesh()
    {
        float half = J.TerrainHalfExtent;
        float step = J.TerrainStep;
        int cells = Mathf.RoundToInt(half * 2f / step);
        int side = cells + 1;

        var verts = new Vector3[side * side];
        var uvs = new Vector2[side * side];
        for (int iz = 0; iz < side; iz++)
        {
            float z = -half + iz * step;
            for (int ix = 0; ix < side; ix++)
            {
                float x = -half + ix * step;
                int idx = iz * side + ix;
                verts[idx] = new Vector3(x, SampleTerrainHeight(x, z), z);
                uvs[idx] = new Vector2((x + half) / (half * 2f), (z + half) / (half * 2f));
            }
        }

        var normals = new Vector3[side * side];
        for (int iz = 0; iz < side; iz++)
        {
            for (int ix = 0; ix < side; ix++)
            {
                int idx = iz * side + ix;
                Vector3 left = verts[iz * side + Mathf.Max(0, ix - 1)];
                Vector3 right = verts[iz * side + Mathf.Min(side - 1, ix + 1)];
                Vector3 back = verts[Mathf.Max(0, iz - 1) * side + ix];
                Vector3 fwd = verts[Mathf.Min(side - 1, iz + 1) * side + ix];
                normals[idx] = (fwd - back).Cross(right - left).Normalized();
            }
        }

        var indices = new int[cells * cells * 6];
        int ptr = 0;
        for (int iz = 0; iz < cells; iz++)
        {
            for (int ix = 0; ix < cells; ix++)
            {
                int a = iz * side + ix;
                int b = a + 1;
                int c = (iz + 1) * side + ix;
                int d = c + 1;
                indices[ptr++] = a; indices[ptr++] = b; indices[ptr++] = c;
                indices[ptr++] = b; indices[ptr++] = d; indices[ptr++] = c;
            }
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = verts;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.Index] = indices;

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return mesh;
    }

    // 采样九原某世界坐标的地面高度：村内平坦、水塘微凹、村外按边塞缓坡隆起（避开东南官道与东北小道）。
    public static float SampleTerrainHeight(float x, float z)
    {
        float pdx = (x - J.BackyardPondCenter.X) / J.BackyardPondRadii.X;
        float pdz = (z - J.BackyardPondCenter.Z) / J.BackyardPondRadii.Y;
        float pondR = Mathf.Sqrt(pdx * pdx + pdz * pdz);
        if (pondR < 1.15f)
            return -0.26f * (1f - Smoothstep(0.45f, 1.15f, pondR));

        float dist = Mathf.Sqrt(x * x + z * z);
        float outer = Smoothstep(J.VillageFlatRadius, J.TerrainHalfExtent - 2f, dist);
        if (outer <= 0.001f) return 0f;

        float seRoadDist = DistanceToSegment(new Vector2(x, z), J.SeRoadCarveStart, J.SeRoadCarveEnd);
        float neRoadDist = DistanceToSegment(new Vector2(x, z), J.NeRoadCarveStart, J.NeRoadCarveEnd);
        float roadCarve = Mathf.Min(Smoothstep(2.4f, 6.5f, seRoadDist), Smoothstep(2.2f, 5.5f, neRoadDist));

        float ridge = Mathf.Sin(x * 0.14f + 0.8f) * Mathf.Cos(z * 0.13f - 0.5f) * 0.5f + 0.5f;
        float northLift = Smoothstep(4f, -34f, z) * 3.8f;
        return outer * roadCarve * (1.8f + ridge * 3.2f + northLift);
    }

    // 在可通行村落边缘布置隐形防越界碰撞墙，防止角色跑出场景外围。
    private static void BuildWalkableBoundaryWalls(Node3D parent)
    {
        var bounds = new StaticBody3D { Name = "WalkableBounds", CollisionLayer = J.GroundLayer, CollisionMask = J.ActorMask };
        parent.AddChild(bounds);
        float width = J.WalkableMaxX - J.WalkableMinX;
        float depth = J.WalkableMaxZ - J.WalkableMinZ;
        float cx = (J.WalkableMinX + J.WalkableMaxX) * 0.5f;
        float cz = (J.WalkableMinZ + J.WalkableMaxZ) * 0.5f;

        AddBoxCollider(bounds, new Vector3(cx, 2.5f, J.WalkableMinZ - 0.5f), new Vector3(width + 4f, 6f, 1f));
        AddBoxCollider(bounds, new Vector3(cx, 2.5f, J.WalkableMaxZ + 0.5f), new Vector3(width + 4f, 6f, 1f));
        AddBoxCollider(bounds, new Vector3(J.WalkableMinX - 0.5f, 2.5f, cz), new Vector3(1f, 6f, depth + 4f));
        AddBoxCollider(bounds, new Vector3(J.WalkableMaxX + 0.5f, 2.5f, cz), new Vector3(1f, 6f, depth + 4f));
    }

    // 在貂蝉家庭院正门到正屋间铺设微凸青石板汀步，直通开放大门。
    private void BuildDecorativeSteppingStones(Node3D parent)
    {
        var stoneRoot = new Node3D { Name = "SteppingStones" };
        parent.AddChild(stoneRoot);
        var stoneMat = GetGrainMaterial(J.StoneGrayColor);

        foreach (var pos in J.DiaochanSteppingStones)
            AddBoxVisual(stoneRoot, pos, new Vector3(1.25f, 0.06f, 0.90f), stoneMat, yaw: 0.15f);
    }

    // 在草地、栅栏脚与坡边批量散播细叶丛生三维野草，丰富地面水墨野草层次。
    private static void BuildGrassTufts(Node3D parent)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        // 5 株向四周微弯的细长草叶，避免三角锥发白
        for (int b = 0; b < 5; b++)
        {
            float ang = b * Mathf.Tau / 5f + 0.2f;
            Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Vector3 tangent = new Vector3(-radial.Z, 0f, radial.X) * 0.055f;
            Vector3 root = radial * 0.06f;
            Vector3 tip = radial * 0.24f + Vector3.Up * (0.28f + (b % 2) * 0.10f);
            st.SetNormal(Vector3.Up); st.AddVertex(root - tangent);
            st.SetNormal(Vector3.Up); st.AddVertex(root + tangent);
            st.SetNormal(Vector3.Up); st.AddVertex(tip);
        }
        var tuftMesh = st.Commit();
        var mat = new StandardMaterial3D
        {
            AlbedoColor = Colors.White,
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
            Roughness = 1.0f,
            MetallicSpecular = 0f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };

        var rng = new Random(1777);
        var placements = new List<(Transform3D xform, Color col)>(J.GrassTuftCount);
        for (int attempt = 0; attempt < J.GrassTuftCount * 4 && placements.Count < J.GrassTuftCount; attempt++)
        {
            float wx = (float)(rng.NextDouble() * 2.0 - 1.0) * J.GrassScatterHalfX;
            float wz = (float)(rng.NextDouble() * 2.0 - 1.0) * J.GrassScatterHalfZ;
            var p = new Vector2(wx, wz);
            if (SampleRoadMask(p) > 0.14f || SampleYardMask(p) > 0.12f) continue;

            float wy = SampleTerrainHeight(wx, wz);
            float sc = 0.72f + (float)rng.NextDouble() * 0.95f;
            var basis = Basis.FromEuler(new Vector3(0f, (float)(rng.NextDouble() * Mathf.Tau), 0f))
                .Scaled(new Vector3(sc, sc * (0.75f + (float)rng.NextDouble() * 0.55f), sc));
            Color col = J.GrassTuftDark.Lerp(J.GrassTuftDry, (float)rng.NextDouble());
            placements.Add((new Transform3D(basis, new Vector3(wx, wy - 0.03f, wz)), col));
        }

        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            Mesh = tuftMesh,
            InstanceCount = placements.Count
        };
        for (int i = 0; i < placements.Count; i++)
        {
            mm.SetInstanceTransform(i, placements[i].xform);
            mm.SetInstanceColor(i, placements[i].col);
        }
        parent.AddChild(new MultiMeshInstance3D
        {
            Name = "VillageGrassTufts",
            Multimesh = mm,
            MaterialOverride = mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    // 构建吕布家高模两层主屋、连体院墙大门楼与直接贯通的后院演武区。
    private void BuildLvBuCompound()
    {
        var root = new Node3D { Name = "LvBuCompound" };
        StageRoot.AddChild(root);

        // 1. 吕布家两层汉代主屋（混元 3D 高模，按比例加大气势；留出前门与后门靠近交互空间）
        var houseNode = PlaceHighPolyModel(root, "LvBuTwoStoryHouse", J.ModelLvBuTwoStoryHouse,
            J.LvBuHouseCenter, yaw: 0f, scale: Vector3.One * J.LvBuHouseScale);
        AddStaticBoxColliderNode(houseNode, new Vector3(0f, 3.8f * J.LvBuHouseScale, 0f),
            new Vector3(9.9f, 7.6f, 7.1f) * J.LvBuHouseScale);

        // 1.1 吕布家室外可进出双扇木前门（正南台阶正中）与通往后院的后门（东侧）及石阶
        var extFrontDoor = PlaceHighPolyModel(root, "LvBuExteriorFrontDoor", I.ModelDoubleDoor,
            I.ExteriorFrontDoorPos, yaw: I.ExteriorFrontDoorYaw, scale: Vector3.One * I.ExteriorFrontDoorScale);
        LvBuHouseInteriorBuilder.ApplyInteriorFurnitureMaterial(extFrontDoor);
        var extBackDoor = PlaceHighPolyModel(root, "LvBuExteriorBackDoor", I.ModelDoubleDoor,
            I.ExteriorBackDoorPos, yaw: I.ExteriorBackDoorYaw, scale: Vector3.One * I.ExteriorBackDoorScale);
        LvBuHouseInteriorBuilder.ApplyInteriorFurnitureMaterial(extBackDoor);
        AddBoxVisual(root, I.ExteriorBackDoorPos + new Vector3(0.72f, -0.34f, 0f), new Vector3(0.95f, 0.28f, 2.25f), GetGrainMaterial(J.StoneGrayColor));
        AddExteriorDoorWarmLight(root, I.ExteriorFrontDoorPos + new Vector3(0f, 1.15f, 0.55f));
        AddExteriorDoorWarmLight(root, I.ExteriorBackDoorPos + new Vector3(0.55f, 1.15f, 0f));

        // 2. 包裹两层主屋与后院的完整连体院墙（无内部隔断）与高模门楼
        BuildLvBuUnifiedWalls(root);

        // 3. 后院设施（混元 3D 马棚、枣红马、干草堆、卵石小池塘、三尊木桩、兵器架）
        BuildLvBuBackyardProps(root);
    }

    // 构建包裹吕布家两层主屋与宽敞后院的 L 形连体白灰瓦顶院墙（前院南探开大门、后院东延折角、院内无任何隔断）。
    private void BuildLvBuUnifiedWalls(Node3D parent)
    {
        var walls = new Node3D { Name = "LvBuUnifiedWalls" };
        parent.AddChild(walls);

        float westX = J.LvBuFrontYardRect.Position.X;     // -22.5
        float stepX = J.LvBuFrontYardRect.End.X;          // -5.0（L 形前院与后院折角处）
        float eastX = J.LvBuBackyardRect.End.X;           // +13.5
        float northZ = J.LvBuFrontYardRect.Position.Y;    // -19.5
        float frontSouthZ = J.LvBuFrontYardRect.End.Y;    // +7.5
        float backSouthZ = J.LvBuBackyardRect.End.Y;      // +2.2

        float gateLeft = J.LvBuFrontGateCenterX - J.GatehouseWallOpeningHalf;
        float gateRight = J.LvBuFrontGateCenterX + J.GatehouseWallOpeningHalf;

        // 北墙、西墙、东墙连体合围
        AddCourtyardWallSegment(walls, new Vector3(westX, 0f, northZ), new Vector3(eastX, 0f, northZ));
        AddCourtyardWallSegment(walls, new Vector3(westX, 0f, northZ), new Vector3(westX, 0f, frontSouthZ));
        AddCourtyardWallSegment(walls, new Vector3(eastX, 0f, northZ), new Vector3(eastX, 0f, backSouthZ));

        // L 形南墙：前院大门左侧 -> 门楼 -> 前院大门右侧 -> 向北内折 -> 后院宽敞南墙
        AddCourtyardWallSegment(walls, new Vector3(westX, 0f, frontSouthZ), new Vector3(gateLeft, 0f, frontSouthZ));
        AddCourtyardWallSegment(walls, new Vector3(gateRight, 0f, frontSouthZ), new Vector3(stepX, 0f, frontSouthZ));
        AddCourtyardWallSegment(walls, new Vector3(stepX, 0f, frontSouthZ), new Vector3(stepX, 0f, backSouthZ));
        AddCourtyardWallSegment(walls, new Vector3(stepX, 0f, backSouthZ), new Vector3(eastX, 0f, backSouthZ));

        PlaceCourtyardGatehouse(walls, "LvBuFrontGate", new Vector3(J.LvBuFrontGateCenterX, 0f, frontSouthZ), yaw: 0f);
    }

    // 在吕布家连体后院布置混元 3D 马棚、枣红马、干草堆、小池塘、三尊可打练武木桩与兵器架。
    private void BuildLvBuBackyardProps(Node3D parent)
    {
        var backyard = new Node3D { Name = "LvBuBackyardProps" };
        parent.AddChild(backyard);

        // 1. 混元 3D 茅草马棚（贴北墙紧凑比例，前敞口留出充裕空间）
        var shelter = PlaceHighPolyModel(backyard, "HorseShelter", J.ModelHorseShelter,
            J.HorseShelterCenter, yaw: 0f, scale: Vector3.One);
        AddStaticBoxColliderNode(shelter, new Vector3(0f, 1.6f, -2.2f), new Vector3(5.8f, 3.2f, 0.55f));
        AddStaticBoxColliderNode(shelter, new Vector3(-2.9f, 1.6f, 0f), new Vector3(0.45f, 3.2f, 4.4f));
        AddStaticBoxColliderNode(shelter, new Vector3(2.9f, 1.6f, 0f), new Vector3(0.45f, 3.2f, 4.4f));

        // 2. 干草堆
        var hay = PlaceHighPolyModel(backyard, "BackyardHaystack", J.ModelHaystack,
            J.HayStackPos, yaw: 0.4f, scale: Vector3.One * 0.96f);
        AddStaticBoxColliderNode(hay, new Vector3(0f, 0.8f, 0f), new Vector3(2.1f, 1.6f, 2.1f));

        // 3. 复用项目现成的混元 3D 枣红马模型
        var horseScene = GD.Load<PackedScene>(J.ChestnutHorseModelPath);
        if (horseScene != null)
        {
            var horseHolder = new StaticBody3D
            {
                Name = "BackyardChestnutHorse",
                Position = J.ChestnutHorsePos,
                Rotation = new Vector3(0f, J.ChestnutHorseYaw, 0f),
                CollisionLayer = J.GroundLayer,
                CollisionMask = J.ActorMask
            };
            var horseVisual = horseScene.Instantiate<Node3D>();
            horseVisual.Scale = Vector3.One * J.ChestnutHorseScale;
            horseHolder.AddChild(horseVisual);
            AddBoxCollider(horseHolder, new Vector3(0f, 0.9f, 0f), new Vector3(0.85f, 1.7f, 2.0f));
            backyard.AddChild(horseHolder);
        }

        // 4. 后院小池塘（淡青水墨水面 + 复用混元 3D 岩石围边）
        BuildBackyardPond(backyard);

        // 5. 复用项目现成的 3 尊可受击训练木桩
        var dummyScene = GD.Load<PackedScene>(TrainingDummySettings.ScenePath);
        if (dummyScene != null)
        {
            for (int i = 0; i < J.BackyardDummyPositions.Length; i++)
            {
                var dummy = dummyScene.Instantiate<TrainingDummy>();
                dummy.Name = J.DummyPrefix + (i + 1);
                dummy.Position = J.BackyardDummyPositions[i];
                backyard.AddChild(dummy);
                BackyardDummies.Add(dummy);
            }
        }

        // 6. 兵器架（陈列方天戟、长枪与朴刀）
        var rack = PlaceHighPolyModel(backyard, "WeaponRack", J.ModelWeaponRack,
            J.WeaponRackPos, yaw: J.WeaponRackYaw, scale: Vector3.One);
        AddStaticBoxColliderNode(rack, new Vector3(0f, 0.9f, 0f), new Vector3(1.9f, 1.8f, 0.7f));
    }

    // 构建后院小池塘与微动水墨水面，并用缩小的混元 3D 岩石模型拼出自然池岸。
    private void BuildBackyardPond(Node3D parent)
    {
        var pondRoot = new Node3D { Name = "BackyardPond", Position = J.BackyardPondCenter };
        parent.AddChild(pondRoot);

        var waterMat = new ShaderMaterial { Shader = GD.Load<Shader>(J.WaterShaderPath) };
        pondRoot.AddChild(new MeshInstance3D
        {
            Name = "PondWater",
            Position = new Vector3(0f, -0.02f, 0f),
            Scale = new Vector3(J.BackyardPondRadii.X, 1f, J.BackyardPondRadii.Y),
            Mesh = new CylinderMesh { TopRadius = 1.0f, BottomRadius = 1.0f, Height = 0.05f, RadialSegments = 24, Rings = 2 },
            MaterialOverride = waterMat
        });

        int rockCount = 28;
        var rng = new Random(901);
        for (int i = 0; i < rockCount; i++)
        {
            float angle = i / (float)rockCount * Mathf.Tau;
            float rx = Mathf.Cos(angle) * (J.BackyardPondRadii.X + 0.14f);
            float rz = Mathf.Sin(angle) * (J.BackyardPondRadii.Y + 0.14f);
            float sc = J.PondStoneScale * (0.76f + (float)rng.NextDouble() * 0.48f);
            PlaceHighPolyModel(pondRoot, $"PondRock_{i}", J.ModelPondStone,
                new Vector3(rx, -0.02f, rz), yaw: (float)rng.NextDouble() * Mathf.Tau,
                scale: new Vector3(sc * 1.15f, sc * 0.85f, sc));
        }

        var pondCollider = new StaticBody3D { Name = "PondCollider", CollisionLayer = J.GroundLayer, CollisionMask = J.ActorMask };
        pondCollider.AddChild(new CollisionShape3D
        {
            Position = new Vector3(0f, 0.45f, 0f),
            Shape = new CylinderShape3D { Radius = Mathf.Min(J.BackyardPondRadii.X, J.BackyardPondRadii.Y) * 0.82f, Height = 1.0f }
        });
        pondRoot.AddChild(pondCollider);
    }

    // 构建紧邻吕布家西侧隔壁的高顺家（复用混元 3D 单层灰瓦民居 + 规整木栅栏小院 + 干草木箱）。
    private void BuildGaoShunHome()
    {
        var root = new Node3D { Name = "GaoShunHome" };
        StageRoot.AddChild(root);

        var house = PlaceHighPolyModel(root, "GaoShunHouse", J.ModelHanSingleTileHouse,
            J.GaoShunHouseCenter, yaw: 0.30f, scale: Vector3.One);
        AddStaticBoxColliderNode(house, new Vector3(0f, 2.6f, 0f), new Vector3(8.4f, 5.2f, 6.2f));

        AddModularPalisadeSegment(root, new Vector3(-43.5f, 0f, -0.5f), new Vector3(-43.5f, 0f, 14.5f), heightScale: 0.72f);
        AddModularPalisadeSegment(root, new Vector3(-43.5f, 0f, 14.5f), new Vector3(-37.5f, 0f, 14.5f), heightScale: 0.72f);
        AddModularPalisadeSegment(root, new Vector3(-33.3f, 0f, 14.5f), new Vector3(-30.5f, 0f, 14.5f), heightScale: 0.72f);
        AddModularPalisadeSegment(root, new Vector3(-30.5f, 0f, 14.5f), new Vector3(-30.5f, 0f, 7.5f), heightScale: 0.72f);

        var crateMat = GetGrainMaterial(J.WarmTimberColor);
        AddSolidBox(root, new Vector3(-33.2f, 0.48f, 9.2f), new Vector3(1.28f, 0.96f, 0.92f), crateMat, yaw: 0.25f);
        AddSolidBox(root, new Vector3(-32.0f, 0.40f, 8.3f), new Vector3(1.06f, 0.80f, 0.84f), crateMat, yaw: 0.25f);
        PlaceHighPolyModel(root, "GaoShunHay", J.ModelHaystack, new Vector3(-40.2f, 0f, 11.4f), yaw: 1.2f, scale: Vector3.One * 0.68f);
    }

    // 构建吕布家对街东侧的貂蝉家（在正南墙开设宽敞大门楼直通乡道，院内三棵真实古桃树错落点缀）。
    private void BuildDiaochanHome()
    {
        var root = new Node3D { Name = "DiaochanHome" };
        StageRoot.AddChild(root);

        var house = PlaceHighPolyModel(root, "DiaochanHouse", J.ModelHanSingleTileHouse,
            J.DiaochanHouseCenter, yaw: J.DiaochanHouseYaw, scale: Vector3.One * 0.94f);
        AddStaticBoxColliderNode(house, new Vector3(0f, 2.6f, 0f), new Vector3(8.0f, 5.2f, 6.0f));

        float x0 = J.DiaochanYardRect.Position.X;
        float x1 = J.DiaochanYardRect.End.X;
        float z0 = J.DiaochanYardRect.Position.Y;
        float z1 = J.DiaochanYardRect.End.Y;
        float gateLeft = J.DiaochanGateCenterX - J.DiaochanGateOpeningHalf;
        float gateRight = J.DiaochanGateCenterX + J.DiaochanGateOpeningHalf;

        // 北墙、东墙、西墙完整合围，正南墙在正门位置留出畅通无阻的宽敞门洞
        AddCourtyardWallSegment(root, new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), height: 2.10f);
        AddCourtyardWallSegment(root, new Vector3(x1, 0f, z0), new Vector3(x1, 0f, z1), height: 2.10f);
        AddCourtyardWallSegment(root, new Vector3(x0, 0f, z0), new Vector3(x0, 0f, z1), height: 2.10f);
        AddCourtyardWallSegment(root, new Vector3(x0, 0f, z1), new Vector3(gateLeft, 0f, z1), height: 2.10f);
        AddCourtyardWallSegment(root, new Vector3(gateRight, 0f, z1), new Vector3(x1, 0f, z1), height: 2.10f);

        // 貂蝉家正南大门楼（面向乡道，敞开双扇木门供吕布直接走入庭院）
        PlaceCourtyardGatehouse(root, "DiaochanGate", new Vector3(J.DiaochanGateCenterX, 0f, z1), yaw: 0f, scale: J.DiaochanGateScale);

        for (int i = 0; i < J.PeachTreePositions.Length; i++)
        {
            int variant = J.PeachTreeVariantIndices[i % J.PeachTreeVariantIndices.Length];
            string modelPath = J.ModelPeachTrees[variant % J.ModelPeachTrees.Length];
            Color tint = J.PeachFoliageTints[i % J.PeachFoliageTints.Length];
            var tree = PlaceVariedTree(root, $"PeachTree_{i}", modelPath,
                J.PeachTreePositions[i], J.PeachTreeYaws[i], J.PeachTreeBaseScales[i], tint);
            AddStaticCylinderColliderNode(tree, 0.42f, 2.6f);
        }
    }

    // 构建村心路口混元 3D 石砌古井。
    private void BuildCentralCrossroads()
    {
        var root = new Node3D { Name = "CentralCrossroads" };
        StageRoot.AddChild(root);

        var well = PlaceHighPolyModel(root, "VillageWell", J.ModelStoneWell,
            J.CentralWellPos, yaw: 0.25f, scale: Vector3.One);
        AddStaticCylinderColliderNode(well, 1.32f, 2.2f);
    }

    // 构建村边三间朴素民居与北侧柴草空地角。
    private void BuildEdgeCottagesAndNorthYard()
    {
        var root = new Node3D { Name = J.BuildingsNodeName };
        StageRoot.AddChild(root);

        var sw = PlaceHighPolyModel(root, "SwThatchedCottage", J.ModelThatchedCottage,
            J.SwCottagePos, yaw: J.SwCottageYaw, scale: Vector3.One);
        AddStaticBoxColliderNode(sw, new Vector3(0f, 2.2f, 0f), new Vector3(6.6f, 4.4f, 5.2f));
        AddModularPalisadeSegment(root, new Vector3(-18.8f, 0f, 21.5f), new Vector3(-18.8f, 0f, 29.5f), heightScale: 0.66f);
        AddModularPalisadeSegment(root, new Vector3(-18.8f, 0f, 29.5f), new Vector3(-8.8f, 0f, 29.5f), heightScale: 0.66f);

        var sh = PlaceHighPolyModel(root, "SouthGreyHut", J.ModelHanSingleTileHouse,
            J.SouthHutPos, yaw: J.SouthHutYaw, scale: Vector3.One * J.SouthHutModelScale);
        AddStaticBoxColliderNode(sh, new Vector3(0f, 2.2f, 0f), new Vector3(6.4f, 4.4f, 5.0f));

        var ec = PlaceHighPolyModel(root, "EastThatchedCottage", J.ModelThatchedCottage,
            J.EastCottagePos, yaw: J.EastCottageYaw, scale: Vector3.One);
        AddStaticBoxColliderNode(ec, new Vector3(0f, 2.2f, 0f), new Vector3(6.6f, 4.4f, 5.2f));

        var northHay = PlaceHighPolyModel(root, "NorthHayMound", J.ModelHaystack,
            J.NorthHayPos, yaw: 2.1f, scale: Vector3.One * 1.05f);
        AddStaticCylinderColliderNode(northHay, 1.3f, 1.9f);

        var woodMat = GetGrainMaterial(J.WarmTimberColor);
        AddSolidBox(root, J.NorthTimberLogA, new Vector3(2.2f, 0.36f, 0.52f), woodMat, yaw: 0.3f);
        AddSolidBox(root, J.NorthTimberLogB, new Vector3(1.9f, 0.36f, 0.48f), woodMat, yaw: 0.3f);
    }

    // 构建外围模块化原木栅栏与东南哨口（混元 3D 原木哨门、混元 3D 木瞭望架、木拒马与风动边旗）。
    private void BuildPalisadeAndOutpost()
    {
        var root = new Node3D { Name = J.PalisadeNodeName };
        StageRoot.AddChild(root);

        // 1. 复用原木栅栏模块化段围合村落外围
        foreach (var chain in J.PalisadeChains)
        {
            for (int i = 0; i < chain.Length - 1; i++)
            {
                Vector3 a = new(chain[i].X, 0f, chain[i].Y);
                Vector3 b = new(chain[i + 1].X, 0f, chain[i + 1].Y);
                AddModularPalisadeSegment(root, a, b, heightScale: 1.0f);
            }
        }

        // 2. 东南哨口混元 3D 原木门框与半开木门（左右门柱留碰撞，中间留宽敞通道）
        var gate = PlaceHighPolyModel(root, "OutpostGate", J.ModelOutpostTimberGate,
            J.OutpostGateCenter, yaw: J.OutpostGateYaw, scale: Vector3.One);
        AddStaticBoxColliderNode(gate, new Vector3(-3.65f, 2.8f, 0f), new Vector3(0.95f, 5.6f, 1.25f));
        AddStaticBoxColliderNode(gate, new Vector3(3.65f, 2.8f, 0f), new Vector3(0.95f, 5.6f, 1.25f));

        // 3. 复用两组精雕木拒马
        for (int i = 0; i < J.ChevauxPositions.Length; i++)
        {
            var barrier = PlaceHighPolyModel(root, $"ChevauxDeFrise_{i}", J.ModelChevauxDeFrise,
                J.ChevauxPositions[i], yaw: J.OutpostGateYaw + (i == 0 ? 0.12f : -0.18f), scale: Vector3.One);
            AddStaticBoxColliderNode(barrier, new Vector3(0f, 0.8f, 0f), new Vector3(3.1f, 1.6f, 1.2f));
        }

        // 4. 混元 3D 高脚原木瞭望架
        var tower = PlaceHighPolyModel(root, "WatchScaffold", J.ModelWatchScaffold,
            J.WatchTowerPos, yaw: 0.35f, scale: Vector3.One);
        AddStaticBoxColliderNode(tower, new Vector3(0f, 3.6f, 0f), new Vector3(3.8f, 7.2f, 3.8f));

        // 5. 哨口旁随风摆动的赤褐边塞布旗
        BuildFrontierBanner(root, J.BannerPolePos, GetGrainMaterial(J.DarkTimberColor));
    }

    // 在两点之间平铺复用精雕原木栅栏段并挂接平滑静态阻挡体。
    private void AddModularPalisadeSegment(Node3D parent, Vector3 start, Vector3 end, float heightScale)
    {
        Vector3 delta = end - start;
        float len = delta.Length();
        if (len < 0.25f) return;

        float yaw = Mathf.Atan2(-delta.Z, delta.X);
        var segRoot = new Node3D { Position = (start + end) * 0.5f, Rotation = new Vector3(0f, yaw, 0f) };
        parent.AddChild(segRoot);

        int count = Mathf.Max(1, Mathf.RoundToInt(len / J.PalisadeSectionLength));
        float pieceLen = len / count;
        float sx = pieceLen / J.PalisadeSectionLength;

        for (int i = 0; i < count; i++)
        {
            float lx = -len * 0.5f + (i + 0.5f) * pieceLen;
            PlaceHighPolyModel(segRoot, $"Palisade_{i}", J.ModelPalisadeSection,
                new Vector3(lx, 0f, 0f), yaw: 0f, scale: new Vector3(sx, heightScale, 1f));
        }

        var body = new StaticBody3D { CollisionLayer = J.GroundLayer, CollisionMask = J.ActorMask };
        AddBoxCollider(body, new Vector3(0f, 0.85f * heightScale, 0f), new Vector3(len, 1.7f * heightScale, 0.36f));
        segRoot.AddChild(body);
    }

    // 构建哨口旁随风摆动的赤褐边塞布旗。
    private void BuildFrontierBanner(Node3D parent, Vector3 pos, Material poleMat)
    {
        var banner = new Node3D { Name = "FrontierBanner", Position = pos };
        parent.AddChild(banner);

        banner.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0f, 3.4f, 0f),
            MaterialOverride = poleMat,
            Mesh = new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.11f, Height = 6.8f, RadialSegments = 8 }
        });

        var flagMat = new ShaderMaterial { Shader = GD.Load<Shader>(J.FlagShaderPath) };
        flagMat.SetShaderParameter(J.ParamCampColor, J.FrontierBannerColor);
        AnimatedFlags.Add(flagMat);

        banner.AddChild(new MeshInstance3D
        {
            Position = new Vector3(1.12f, 5.95f, 0f),
            Rotation = new Vector3(Mathf.Pi * 0.5f, 0.22f, 0f),
            Mesh = new PlaneMesh { Size = new Vector2(2.15f, 1.35f), SubdivideWidth = 8, SubdivideDepth = 4 },
            MaterialOverride = flagMat
        });
    }

    // 构建村内外繁茂古樟树、北坡细针古松、边塞巨石与远景阴山轮廓。
    private void BuildNaturalSurroundings()
    {
        var foliage = new Node3D { Name = J.FoliageNodeName };
        StageRoot.AddChild(foliage);

        // 主力树种：3 套古樟树变体错开排布并叠加单株宽/高微调、自然微倾与叶色冷暖差异
        for (int i = 0; i < J.CamphorTreeSpecs.Length; i++)
        {
            var spec = J.CamphorTreeSpecs[i];
            float y = SampleTerrainHeight(spec.X, spec.Y);
            int variant = J.CamphorTreeVariantIndices[i % J.CamphorTreeVariantIndices.Length];
            string modelPath = J.ModelCamphorTrees[variant % J.ModelCamphorTrees.Length];
            Color tint = J.CamphorFoliageTints[i % J.CamphorFoliageTints.Length];
            var tree = PlaceVariedTree(foliage, $"CamphorTree_{i}", modelPath,
                new Vector3(spec.X, y - 0.04f, spec.Y), spec.W, spec.Z, tint);
            AddStaticCylinderColliderNode(tree, 0.52f, 2.6f);
        }

        // 北侧山坡细针古松：2 套不同枝干形态交替排布
        for (int i = 0; i < J.PineTreeSpecs.Length; i++)
        {
            var spec = J.PineTreeSpecs[i];
            float y = SampleTerrainHeight(spec.X, spec.Y);
            int variant = J.PineTreeVariantIndices[i % J.PineTreeVariantIndices.Length];
            string modelPath = J.ModelPineTrees[variant % J.ModelPineTrees.Length];
            Color tint = J.PineFoliageTints[i % J.PineFoliageTints.Length];
            PlaceVariedTree(foliage, $"PineTree_{i}", modelPath,
                new Vector3(spec.X, y - 0.06f, spec.Y), spec.W, spec.Z, tint);
        }

        // 复用混元 3D 边塞岩石
        for (int i = 0; i < J.FrontierBoulderSpecs.Length; i++)
        {
            var b = J.FrontierBoulderSpecs[i];
            float y = SampleTerrainHeight(b.X, b.Y);
            PlaceHighPolyModel(foliage, $"FrontierBoulder_{i}", J.ModelFrontierBoulder,
                new Vector3(b.X, y - 0.12f, b.Y), yaw: b.W, scale: Vector3.One * b.Z);
        }

        // 远景北山（放大并拉高混元 3D 岩石模型形成水墨阴山山峰轮廓）
        var mountains = new Node3D { Name = J.MountainsNodeName };
        StageRoot.AddChild(mountains);
        for (int i = 0; i < J.DistantMountainSpecs.Length; i++)
        {
            var m = J.DistantMountainSpecs[i];
            PlaceHighPolyModel(mountains, $"DistantPeak_{i}", J.ModelFrontierBoulder,
                new Vector3(m.X, -1.2f, m.Y), yaw: i * 1.15f,
                scale: new Vector3(m.Z * 0.55f, m.W * 0.62f, m.Z * 0.48f));
        }
    }

    // 在院墙开口处放置混元 3D 院落门楼并在左右门墩配置不挡门的碰撞体。
    private void PlaceCourtyardGatehouse(Node3D parent, string name, Vector3 center, float yaw, float scale = 1f)
    {
        var gate = PlaceHighPolyModel(parent, name, J.ModelCourtyardGatehouse, center, yaw, Vector3.One * scale);
        AddStaticBoxColliderNode(gate, new Vector3(-2.65f * scale, 1.9f, 0f), new Vector3(2.0f * scale, 3.8f, 1.25f * scale));
        AddStaticBoxColliderNode(gate, new Vector3(2.65f * scale, 1.9f, 0f), new Vector3(2.0f * scale, 3.8f, 1.25f * scale));
    }

    // 在两点之间生成一段精致白灰瓦顶院墙（含青石墙基、双坡压顶灰瓦与实体碰撞）。
    private void AddCourtyardWallSegment(Node3D parent, Vector3 start, Vector3 end, float height = 0f)
    {
        float wallH = height > 0f ? height : J.CompoundWallHeight;
        Vector3 delta = end - start;
        float len = delta.Length();
        if (len < 0.15f) return;

        var seg = new Node3D { Position = (start + end) * 0.5f, Rotation = new Vector3(0f, Mathf.Atan2(delta.X, delta.Z), 0f) };
        parent.AddChild(seg);

        float t = J.CompoundWallThickness;
        var baseMat = GetGrainMaterial(J.WallFoundationColor);
        var wallMat = GetGrainMaterial(J.PlasterWallColor);
        var tileMat = GetGrainMaterial(J.GreyRoofTileColor);
        var ridgeMat = GetGrainMaterial(J.GreyRoofRidgeColor);

        AddBoxVisual(seg, new Vector3(0f, 0.22f, 0f), new Vector3(t + 0.10f, 0.44f, len + 0.10f), baseMat);
        AddSolidBox(seg, new Vector3(0f, wallH * 0.5f, 0f), new Vector3(t, wallH, len + 0.04f), wallMat);

        // 双坡瓦檐墙帽与正脊，与混元 3D 门楼屋瓦无缝衔接
        AddBoxVisual(seg, new Vector3(0.14f, wallH + 0.11f, 0f), new Vector3(0.38f, 0.10f, len + 0.22f), tileMat, roll: -0.35f);
        AddBoxVisual(seg, new Vector3(-0.14f, wallH + 0.11f, 0f), new Vector3(0.38f, 0.10f, len + 0.22f), tileMat, roll: 0.35f);
        AddBoxVisual(seg, new Vector3(0f, wallH + 0.20f, 0f), new Vector3(0.14f, 0.12f, len + 0.24f), ridgeMat);
    }

    // 按确定性随机为单株树木叠加非均匀宽/高缩放、微幅自然倾角与叶簇冷暖色偏，消除场景中树木雷同感。
    private Node3D PlaceVariedTree(Node3D parent, string name, string resPath, Vector3 position, float yaw, float baseScale, Color foliageTint)
    {
        float widthFactor = 1f + NextSignedJitter(J.TreeWidthScaleJitter);
        float sx = baseScale * widthFactor * (1f + NextSignedJitter(J.TreeEccentricityJitter));
        float sz = baseScale * widthFactor * (1f + NextSignedJitter(J.TreeEccentricityJitter));
        float sy = baseScale * (1f + NextSignedJitter(J.TreeHeightScaleJitter));
        float pitch = NextSignedJitter(J.TreeMaxNaturalTiltRad);
        float roll = NextSignedJitter(J.TreeMaxNaturalTiltRad);

        return PlaceHighPolyModel(parent, name, resPath, position, yaw,
            new Vector3(sx, sy, sz), new Vector2(pitch, roll), foliageTint);
    }

    // 生成区间 [-amplitude, +amplitude] 内的确定性随机微扰值。
    private float NextSignedJitter(float amplitude)
    {
        return ((float)_treeRng.NextDouble() * 2f - 1f) * amplitude;
    }

    // 缓存并实例化一个已导出的高模 GLB 场景节点到指定位置、朝向、缩放与可选倾角及叶色微调。
    private Node3D PlaceHighPolyModel(
        Node3D parent,
        string name,
        string resPath,
        Vector3 position,
        float yaw,
        Vector3 scale,
        Vector2? tiltPitchRoll = null,
        Color? foliageTint = null)
    {
        Vector2 tilt = tiltPitchRoll ?? Vector2.Zero;
        var holder = new Node3D
        {
            Name = name,
            Position = position,
            Rotation = new Vector3(tilt.X, yaw, tilt.Y)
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
            EnableVertexColorAlbedo(instance, foliageTint);
            holder.AddChild(instance);
        }
        else
        {
            GD.PushWarning($"Missing Jiuyuan high-poly model: {resPath}");
        }
        return holder;
    }

    // 在吕布家室外前门与后门门洞处添加微弱室内透出的暖点光，让门体自然显眼且不破坏地表质感。
    private static void AddExteriorDoorWarmLight(Node3D parent, Vector3 pos)
    {
        parent.AddChild(new OmniLight3D
        {
            Position = pos,
            LightColor = I.DoorGlowColor,
            LightEnergy = 0.75f,
            OmniRange = 3.2f,
            OmniAttenuation = 1.8f,
            ShadowEnabled = false
        });
    }

    // 为带有 glTF 顶点色或镂空叶面贴图的高模材质启用顶点色反照率、单株叶色微调与双面 Alpha 裁切，并锁定最高精度 LOD 防止移动时模型跳变。
    public static void ApplyHighPolyVertexMaterial(Node root, Color? foliageTint = null) => EnableVertexColorAlbedo(root, foliageTint);

    // 内部实现：遍历节点网格表面并覆写高模材质属性与 LOD 锁定。
    private static void EnableVertexColorAlbedo(Node root, Color? foliageTint = null)
    {
        foreach (var node in NodeUtils.Descendants(root))
        {
            if (node is not MeshInstance3D meshInst || meshInst.Mesh == null) continue;
            meshInst.LodBias = J.HighPolyLodBias;
            int surfaceCount = meshInst.Mesh.GetSurfaceCount();
            for (int i = 0; i < surfaceCount; i++)
            {
                var arrays = meshInst.Mesh.SurfaceGetArrays(i);
                bool hasVertexColor = arrays.Count > (int)Mesh.ArrayType.Color
                    && arrays[(int)Mesh.ArrayType.Color].VariantType != Variant.Type.Nil;
                var srcMat = meshInst.GetActiveMaterial(i) ?? meshInst.Mesh.SurfaceGetMaterial(i);
                bool hasTexture = srcMat is StandardMaterial3D texStd && texStd.AlbedoTexture != null;
                if (!hasVertexColor && !hasTexture) continue;

                StandardMaterial3D mat = srcMat is StandardMaterial3D std
                    ? (StandardMaterial3D)std.Duplicate()
                    : new StandardMaterial3D();
                mat.Roughness = J.HighPolyRoughness;
                mat.MetallicSpecular = J.HighPolySpecular;
                if (hasVertexColor)
                {
                    mat.AlbedoColor = hasTexture && foliageTint.HasValue ? foliageTint.Value : Colors.White;
                    mat.VertexColorUseAsAlbedo = true;
                    mat.VertexColorIsSrgb = false;
                }
                if (hasTexture && hasVertexColor)
                {
                    mat.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor;
                    mat.AlphaScissorThreshold = J.FoliageAlphaScissor;
                    mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
                }
                meshInst.SetSurfaceOverrideMaterial(i, mat);
            }
        }
    }

    // 为高模容器附加一个盒形静态阻挡碰撞体。
    private static void AddStaticBoxColliderNode(Node3D parent, Vector3 localPos, Vector3 size)
    {
        var body = new StaticBody3D { CollisionLayer = J.GroundLayer, CollisionMask = J.ActorMask };
        AddBoxCollider(body, localPos, size);
        parent.AddChild(body);
    }

    // 为高模容器附加一个圆柱形静态阻挡碰撞体（适用于树干、古井与草堆）。
    private static void AddStaticCylinderColliderNode(Node3D parent, float radius, float height)
    {
        var body = new StaticBody3D { CollisionLayer = J.GroundLayer, CollisionMask = J.ActorMask };
        body.AddChild(new CollisionShape3D
        {
            Position = new Vector3(0f, height * 0.5f, 0f),
            Shape = new CylinderShape3D { Radius = radius, Height = height }
        });
        parent.AddChild(body);
    }

    // 获取或缓存统一手绘颗粒着色器材质。
    private Material GetGrainMaterial(Color color)
    {
        if (!_grainMaterials.TryGetValue(color, out var mat))
        {
            var shaderMat = new ShaderMaterial { Shader = _grainShader };
            shaderMat.SetShaderParameter(J.ParamTint, color);
            mat = shaderMat;
            _grainMaterials[color] = mat;
        }
        return mat;
    }

    // 添加仅用于视觉呈现的方块网格（支持偏航与横滚角用于院墙双坡瓦檐）。
    private static MeshInstance3D AddBoxVisual(Node3D parent, Vector3 pos, Vector3 size, Material material, float yaw = 0f, float roll = 0f)
    {
        var mesh = new MeshInstance3D
        {
            Position = pos,
            Rotation = new Vector3(0f, yaw, roll),
            MaterialOverride = material,
            Mesh = new BoxMesh { Size = size }
        };
        parent.AddChild(mesh);
        return mesh;
    }

    // 添加同时带有视觉方块与静态碰撞体的实体结构。
    private static StaticBody3D AddSolidBox(Node3D parent, Vector3 pos, Vector3 size, Material material, float yaw = 0f)
    {
        var body = new StaticBody3D
        {
            Position = pos,
            Rotation = new Vector3(0f, yaw, 0f),
            CollisionLayer = J.GroundLayer,
            CollisionMask = J.ActorMask
        };
        body.AddChild(new MeshInstance3D { MaterialOverride = material, Mesh = new BoxMesh { Size = size } });
        AddBoxCollider(body, Vector3.Zero, size);
        parent.AddChild(body);
        return body;
    }

    // 向静态碰撞体附加指定位置与尺寸的盒形碰撞形状。
    private static void AddBoxCollider(StaticBody3D body, Vector3 pos, Vector3 size)
    {
        body.AddChild(new CollisionShape3D { Position = pos, Shape = new BoxShape3D { Size = size } });
    }

    // 计算二维点到线段的最短欧氏距离。
    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.LengthSquared();
        if (lenSq < 1e-6f) return p.DistanceTo(a);
        float t = Mathf.Clamp((p - a).Dot(ab) / lenSq, 0f, 1f);
        return p.DistanceTo(a + ab * t);
    }

    // 计算二维点落在矩形内的边缘柔化权重。
    private static float SoftRectWeight(Vector2 p, Rect2 rect, float feather)
    {
        float dx = Mathf.Max(rect.Position.X - p.X, Mathf.Max(0f, p.X - rect.End.X));
        float dz = Mathf.Max(rect.Position.Y - p.Y, Mathf.Max(0f, p.Y - rect.End.Y));
        return 1f - Smoothstep(0f, feather, Mathf.Sqrt(dx * dx + dz * dz));
    }

    // 标准平滑插值函数，等价于 GLSL smoothstep。
    private static float Smoothstep(float edge0, float edge1, float x)
    {
        if (Mathf.IsEqualApprox(edge0, edge1)) return x < edge0 ? 0f : 1f;
        float t = Mathf.Clamp((x - edge0) / (edge1 - edge0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }
}
