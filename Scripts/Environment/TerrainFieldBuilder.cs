using Godot;
using System;
using System.Collections.Generic;
using E = LvBuBiography.EnvironmentSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 可复用的程序化三维地形与生态装饰构建组件：完全由 EnvironmentSceneConfig 驱动，可用于演武院东侧及任意后续野外关卡。
public partial class TerrainFieldBuilder : Node3D
{
    public IReadOnlyList<FieldBrazier> Braziers => _braziers;
    public IReadOnlyList<ExplosiveOilBarrel> OilBarrels => _oilBarrels;
    public IReadOnlyList<DestructibleBarricade> Barricades => _barricades;
    public IReadOnlyList<IVisionLightSource> VisionLightSources => _visionLights;
    public ShaderMaterial TerrainMaterial => _terrainMaterial;

    private readonly List<FieldBrazier> _braziers = new();
    private readonly List<ExplosiveOilBarrel> _oilBarrels = new();
    private readonly List<DestructibleBarricade> _barricades = new();
    private readonly List<IVisionLightSource> _visionLights = new();
    private EnvironmentSceneConfig _config;
    private ShaderMaterial _terrainMaterial, _rockMaterial;
    private Node3D _tallGrassRoot, _meadowBushRoot, _desertScrubRoot, _snowCrystalRoot;

    // 按给定的 EnvironmentSceneConfig 构建三维地形网格、碰撞体、空气墙、生态装饰物与互动机关。
    public void Build(EnvironmentSceneConfig config)
    {
        Name = E.FieldNodeName;
        _config = config ?? throw new ArgumentNullException(nameof(config));

        _config.CustomStageSetup?.Invoke(this);
        _terrainMaterial = CreateTerrainMaterial(_config.DirtPath);

        if (_config.BuildProceduralTerrain)
        {
            BuildHeightfieldTerrain();
            BuildFieldBoundaries();
        }
        BuildRidgeBoulders();
        BuildTallGrassPatches();
        BuildMeadowBushes();
        BuildDesertScrubPatches();
        BuildSnowCrystalClusters();
        BuildInteractiveProps();
    }

    // 创建并初始化多生态世界空间地形材质（按场景配置自动开启或关闭古道土路）。
    private static ShaderMaterial CreateTerrainMaterial(TerrainPathSpec path)
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>(E.TerrainShaderPath) };
        Vector4 pathVec = path.Enabled
            ? new Vector4(path.StartX, path.EndX, path.CurveFreq, path.CurveAmp)
            : Vector4.Zero;
        mat.SetShaderParameter(E.ParamPathParams, pathVec);
        mat.SetShaderParameter(E.ParamPathCenterZ, path.CenterZ);
        return mat;
    }

    // 构造“可玩区高密度 + 远景裙边低密度”的一维采样坐标序列，保证可玩区顶点与物理高度图严格重合。
    private static float[] BuildAxisCoords(float visMin, float playMin, float playMax, float visMax, float fineStep, float coarseStep)
    {
        var coords = new List<float>();
        if (visMin < playMin - 0.01f)
        {
            for (float v = visMin; v < playMin - 0.01f; v += coarseStep)
                coords.Add(v);
        }
        int playCount = Mathf.Max(1, Mathf.RoundToInt((playMax - playMin) / fineStep));
        for (int i = 0; i <= playCount; i++)
            coords.Add(playMin + i * fineStep);
        float lastPlay = playMin + playCount * fineStep;
        if (visMax > lastPlay + 0.01f)
        {
            for (float v = lastPlay + coarseStep; v < visMax - 0.01f; v += coarseStep)
                coords.Add(v);
            coords.Add(visMax);
        }
        return coords.ToArray();
    }

    // 生成覆盖远景地平线的非均匀精度视觉地形网格（AddSurfaceFromArrays 批量提交），以及可玩区 O(1) 原生 HeightMapShape3D 物理碰撞体。
    private void BuildHeightfieldTerrain()
    {
        float step = Mathf.Max(0.25f, _config.TerrainCellSize);
        float skirtStep = step * 4f;
        var visSampler = _config.VisualHeightSampler ?? _config.PlayableHeightSampler;

        float[] xs = BuildAxisCoords(_config.VisualMinX, _config.PlayableMinX, _config.PlayableMaxX, _config.VisualMaxX, step, skirtStep);
        float[] zs = BuildAxisCoords(_config.VisualMinZ, _config.PlayableMinZ, _config.PlayableMaxZ, _config.VisualMaxZ, step, skirtStep);
        int nx = xs.Length - 1;
        int nz = zs.Length - 1;
        int stride = nz + 1;
        int vertCount = (nx + 1) * stride;

        var verts = new Vector3[vertCount];
        for (int ix = 0; ix <= nx; ix++)
        {
            float x = xs[ix];
            int row = ix * stride;
            for (int iz = 0; iz <= nz; iz++)
            {
                float z = zs[iz];
                verts[row + iz] = new Vector3(x, visSampler(x, z), z);
            }
        }

        var normals = new Vector3[vertCount];
        for (int ix = 0; ix <= nx; ix++)
        {
            int row = ix * stride;
            int prevRow = Mathf.Max(0, ix - 1) * stride;
            int nextRow = Mathf.Min(nx, ix + 1) * stride;
            for (int iz = 0; iz <= nz; iz++)
            {
                Vector3 left = verts[prevRow + iz];
                Vector3 right = verts[nextRow + iz];
                Vector3 back = verts[row + Mathf.Max(0, iz - 1)];
                Vector3 fwd = verts[row + Mathf.Min(nz, iz + 1)];
                Vector3 normal = (fwd - back).Cross(right - left).Normalized();
                if (normal.Y < 0f) normal = -normal;
                normals[row + iz] = normal;
            }
        }

        var indices = new int[nx * nz * 6];
        int ii = 0;
        for (int ix = 0; ix < nx; ix++)
        {
            int row0 = ix * stride;
            int row1 = (ix + 1) * stride;
            for (int iz = 0; iz < nz; iz++)
            {
                int i00 = row0 + iz;
                int i10 = row1 + iz;
                int i11 = row1 + iz + 1;
                int i01 = row0 + iz + 1;
                indices[ii++] = i00; indices[ii++] = i10; indices[ii++] = i11;
                indices[ii++] = i00; indices[ii++] = i11; indices[ii++] = i01;
            }
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = verts;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        AddChild(new MeshInstance3D { Name = "TerrainSurface", Mesh = mesh, MaterialOverride = _terrainMaterial });

        // 仅针对可玩区构建原生 O(1) HeightMapShape3D（采用等比 Scale=step 并按 invStep 预缩高度数据，避免非等比缩放告警且与视觉顶点完全重合）。
        int playNx = Mathf.Max(1, Mathf.RoundToInt((_config.PlayableMaxX - _config.PlayableMinX) / step));
        int playNz = Mathf.Max(1, Mathf.RoundToInt((_config.PlayableMaxZ - _config.PlayableMinZ) / step));
        int mapWidth = playNx + 1;
        int mapDepth = playNz + 1;
        var playSampler = _config.PlayableHeightSampler;
        float invStep = D.Unit / step;
        var mapData = new float[mapWidth * mapDepth];
        for (int iz = 0; iz < mapDepth; iz++)
        {
            float z = _config.PlayableMinZ + iz * step;
            int row = iz * mapWidth;
            for (int ix = 0; ix < mapWidth; ix++)
            {
                float x = _config.PlayableMinX + ix * step;
                mapData[row + ix] = playSampler(x, z) * invStep;
            }
        }

        var heightShape = new HeightMapShape3D
        {
            MapWidth = mapWidth,
            MapDepth = mapDepth,
            MapData = mapData
        };
        var body = new StaticBody3D { Name = "TerrainCollider", CollisionLayer = _config.VisionOccluderLayer, CollisionMask = 0 };
        body.AddChild(new CollisionShape3D
        {
            Position = new Vector3(_config.PlayableMinX + playNx * step * D.Half, 0f, _config.PlayableMinZ + playNz * step * D.Half),
            Scale = new Vector3(step, step, step),
            Shape = heightShape
        });
        AddChild(body);
    }

    // 按场景配置在可玩区四周生成隐形边界空气墙，防止角色和坐骑掉出可玩区域。
    private void BuildFieldBoundaries()
    {
        float lenX = _config.PlayableMaxX - _config.PlayableMinX;
        float lenZ = _config.PlayableMaxZ - _config.PlayableMinZ;
        float midX = (_config.PlayableMinX + _config.PlayableMaxX) * D.Half;
        float midZ = (_config.PlayableMinZ + _config.PlayableMaxZ) * D.Half;

        if (_config.AddEastBoundary)
            AddBoundaryWall(new Vector3(_config.PlayableMaxX, E.FieldBoundaryWallHeight * D.Half, midZ),
                new Vector3(E.FieldBoundaryWallThickness, E.FieldBoundaryWallHeight * 2f, lenZ));
        if (_config.AddWestBoundary)
            AddBoundaryWall(new Vector3(_config.PlayableMinX, E.FieldBoundaryWallHeight * D.Half, midZ),
                new Vector3(E.FieldBoundaryWallThickness, E.FieldBoundaryWallHeight * 2f, lenZ));
        if (_config.AddNorthBoundary)
            AddBoundaryWall(new Vector3(midX, E.FieldBoundaryWallHeight * D.Half, _config.PlayableMinZ),
                new Vector3(lenX, E.FieldBoundaryWallHeight * 2f, E.FieldBoundaryWallThickness));
        if (_config.AddSouthBoundary)
            AddBoundaryWall(new Vector3(midX, E.FieldBoundaryWallHeight * D.Half, _config.PlayableMaxZ),
                new Vector3(lenX, E.FieldBoundaryWallHeight * 2f, E.FieldBoundaryWallThickness));
    }

    // 添加单条隐形边界碰撞墙。
    private void AddBoundaryWall(Vector3 position, Vector3 size)
    {
        var body = new StaticBody3D { Position = position, CollisionLayer = _config.VisionOccluderLayer, CollisionMask = 0 };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        AddChild(body);
    }

    // 按场景坐标配置点缀多面棱角天然山岩（使用 MultiMesh 合批为单次 Draw Call）。
    private void BuildRidgeBoulders()
    {
        if (_config.BoulderCoords == null || _config.BoulderCoords.Length == 0) return;
        _rockMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(E.RockShaderPath) };
        ArrayMesh rockMesh = BuildSculptedRockMesh(E.RidgeBoulderRadius);
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = rockMesh,
            InstanceCount = _config.BoulderCoords.Length
        };
        for (int i = 0; i < _config.BoulderCoords.Length; i++)
        {
            Vector2 p = _config.BoulderCoords[i];
            float y = _config.GroundHeightSampler(p.X, p.Y);
            float scale = 0.82f + (i % 3) * 0.28f;
            Vector3 pos = new(p.X, y + E.RidgeBoulderRadius * 0.24f * scale, p.Y);
            Vector3 rotRad = new(Mathf.DegToRad((i % 3 - 1) * 5f), Mathf.DegToRad(i * 53f), Mathf.DegToRad(((i + 1) % 3 - 1) * 4f));
            Vector3 sc = new(scale * 1.24f, scale * 0.78f, scale * (0.92f + (i % 2) * 0.20f));
            mm.SetInstanceTransform(i, new Transform3D(Basis.FromEuler(rotRad).ScaledLocal(sc), pos));
        }
        AddChild(new MultiMeshInstance3D
        {
            Name = "RidgeBoulders",
            Multimesh = mm,
            MaterialOverride = _rockMaterial
        });
    }

    // 构造多面棱角天然岩块网格，底面微收平以便稳固嵌入沙土与坡面。
    private static ArrayMesh BuildSculptedRockMesh(float radius)
    {
        int segs = E.RockMeshSegments;
        int rings = E.RockMeshRings;
        var grid = new Vector3[rings + 1, segs];

        for (int r = 0; r <= rings; r++)
        {
            float phi = Mathf.Pi * r / rings;
            float sinP = Mathf.Sin(phi);
            float cosP = Mathf.Cos(phi);
            for (int s = 0; s < segs; s++)
            {
                float theta = Mathf.Tau * s / segs;
                Vector3 dir = new(sinP * Mathf.Cos(theta), cosP, sinP * Mathf.Sin(theta));
                float displace = 0.78f
                    + 0.18f * Mathf.Sin(dir.X * 3.4f + dir.Y * 2.7f) * Mathf.Cos(dir.Z * 3.1f - dir.X * 1.9f)
                    + 0.11f * Mathf.Sin(dir.Y * 5.8f + dir.Z * 4.5f + dir.X * 2.1f);
                Vector3 v = dir * (radius * displace);
                if (v.Y < -radius * 0.22f) v.Y *= 0.62f;
                grid[r, s] = v;
            }
        }

        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < segs; s++)
            {
                int ns = (s + 1) % segs;
                Vector3 a = grid[r, s];
                Vector3 b = grid[r, ns];
                Vector3 c = grid[r + 1, ns];
                Vector3 d = grid[r + 1, s];
                if (r > 0) { st.AddVertex(a); st.AddVertex(c); st.AddVertex(b); }
                if (r < rings - 1) { st.AddVertex(a); st.AddVertex(d); st.AddVertex(c); }
            }
        }
        st.GenerateNormals();
        st.Index();
        return st.Commit();
    }

    // 生成草地生态下显示的成簇高草、广域短草绒毡与零星野花，全部共用微风轻摆着色器。
    private void BuildTallGrassPatches()
    {
        _tallGrassRoot = new Node3D { Name = "TallGrassPatches", Visible = false };
        if (_config.TallGrassCoords != null && _config.TallGrassCoords.Length > 0)
        {
            _tallGrassRoot.AddChild(BuildFoliagePatchGroup(
                "TallGrassClumps",
                _config.TallGrassCoords,
                E.TallGrassPatchRadius,
                E.TallGrassTuftsPerPatch,
                BuildCurvedTuftMesh(E.TallGrassBladeWidth, E.TallGrassBladeHeight, bladeCount: 3, spread: 0.24f),
                E.TallGrassColor,
                E.TallGrassTipColor,
                E.TallGrassWindStrength,
                E.TerrainDecorRngSeed,
                visibleByDefault: true));
        }

        _tallGrassRoot.AddChild(BuildMeadowScatterLayer(
            E.MeadowShortGrassCount,
            BuildCurvedTuftMesh(E.MeadowShortGrassWidth, E.MeadowShortGrassHeight, bladeCount: 3, spread: 0.16f),
            E.MeadowShortGrassBase,
            E.MeadowShortGrassTip,
            E.MeadowShortGrassWind,
            E.MeadowGrassRngSeed,
            avoidCenter: false));

        _tallGrassRoot.AddChild(BuildMeadowScatterLayer(
            E.WildflowerCount,
            BuildCurvedTuftMesh(E.WildflowerWidth, E.WildflowerHeight, bladeCount: 4, spread: 0.18f),
            E.WildflowerBaseColor,
            E.WildflowerTipColor,
            E.WildflowerWind,
            E.WildflowerRngSeed,
            avoidCenter: true));

        AddChild(_tallGrassRoot);
    }

    // 生成草地生态专属的低矮蓬松圆叶灌木丛（MultiMesh 合批为单次 Draw Call，无碰撞）。
    private void BuildMeadowBushes()
    {
        _meadowBushRoot = new Node3D { Name = "MeadowBushes", Visible = false };
        if (_config.MeadowBushCoords == null || _config.MeadowBushCoords.Length == 0)
        {
            AddChild(_meadowBushRoot);
            return;
        }
        var bushMat = new ShaderMaterial { Shader = GD.Load<Shader>(E.RockShaderPath) };
        bushMat.SetShaderParameter(E.ParamRockBaseColor, E.MeadowBushBaseColor);
        bushMat.SetShaderParameter(E.ParamRockTopColor, E.MeadowBushTopColor);
        bushMat.SetShaderParameter(E.ParamRockTopAmount, E.MeadowBushTopAmount);

        ArrayMesh bushMesh = BuildSculptedRockMesh(E.MeadowBushRadius);
        var rng = new RandomNumberGenerator { Seed = E.MeadowBushRngSeed };
        int totalInstances = _config.MeadowBushCoords.Length * 4;
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = bushMesh,
            InstanceCount = totalInstances
        };
        int idx = 0;
        foreach (Vector2 center in _config.MeadowBushCoords)
        {
            float baseY = _config.GroundHeightSampler(center.X, center.Y);
            for (int i = 0; i < 4; i++)
            {
                float ang = Mathf.Tau * i / 4f + rng.RandfRange(-0.35f, 0.35f);
                float dist = i == 0 ? 0f : rng.RandfRange(0.28f, 0.56f);
                float sc = i == 0 ? rng.RandfRange(0.95f, 1.25f) : rng.RandfRange(0.58f, 0.88f);
                Vector3 pos = new(center.X + Mathf.Cos(ang) * dist, baseY + sc * E.MeadowBushRadius * 0.42f, center.Y + Mathf.Sin(ang) * dist);
                Vector3 rotRad = new(Mathf.DegToRad(rng.RandfRange(-10f, 10f)), Mathf.DegToRad(rng.RandfRange(0f, 360f)), Mathf.DegToRad(rng.RandfRange(-10f, 10f)));
                mm.SetInstanceTransform(idx++, new Transform3D(Basis.FromEuler(rotRad).ScaledLocal(new Vector3(sc * 1.15f, sc * 0.85f, sc)), pos));
            }
        }
        _meadowBushRoot.AddChild(new MultiMeshInstance3D
        {
            Multimesh = mm,
            MaterialOverride = bushMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.On
        });
        AddChild(_meadowBushRoot);
    }

    // 生成沙漠生态专属的耐旱枯灌木/沙棘簇（无碰撞，增强大漠苍凉氛围）。
    private void BuildDesertScrubPatches()
    {
        if (_config.DesertScrubCoords == null || _config.DesertScrubCoords.Length == 0) return;
        _desertScrubRoot = BuildFoliagePatchGroup(
            "DesertScrubPatches",
            _config.DesertScrubCoords,
            E.DesertScrubPatchRadius,
            E.DesertScrubTuftsPerPatch,
            BuildCurvedTuftMesh(E.DesertScrubBladeWidth, E.DesertScrubHeight, bladeCount: 5, spread: 0.34f),
            E.DesertScrubBaseColor,
            E.DesertScrubTipColor,
            E.DesertScrubWindStrength,
            E.DesertScrubRngSeed,
            visibleByDefault: false);
        AddChild(_desertScrubRoot);
    }

    // 生成雪地生态专属的晶莹六棱冰凌晶簇（硬朗冰晶柱簇，彻底区别于草地柔软植被与沙漠枯灌木）。
    private void BuildSnowCrystalClusters()
    {
        _snowCrystalRoot = new Node3D { Name = "SnowCrystalClusters", Visible = false };
        if (_config.SnowCrystalCoords == null || _config.SnowCrystalCoords.Length == 0)
        {
            AddChild(_snowCrystalRoot);
            return;
        }
        var iceMat = new StandardMaterial3D
        {
            AlbedoColor = E.SnowCrystalColor,
            EmissionEnabled = true,
            Emission = E.SnowCrystalEmission,
            EmissionEnergyMultiplier = E.SnowCrystalEmissionEnergy,
            Roughness = E.SnowCrystalRoughness,
            SpecularMode = BaseMaterial3D.SpecularModeEnum.SchlickGgx,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha
        };
        ArrayMesh spireMesh = BuildIceSpireMesh(E.SnowCrystalRadius, E.SnowCrystalHeight);
        var rng = new RandomNumberGenerator { Seed = E.SnowCrystalRngSeed };
        int totalInstances = _config.SnowCrystalCoords.Length * 5;
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = spireMesh,
            InstanceCount = totalInstances
        };
        int idx = 0;
        foreach (Vector2 center in _config.SnowCrystalCoords)
        {
            float baseY = _config.GroundHeightSampler(center.X, center.Y) - 0.06f;
            for (int i = 0; i < 5; i++)
            {
                float yaw = Mathf.Tau * i / 5f + rng.RandfRange(-0.28f, 0.28f);
                float tilt = i == 0 ? rng.RandfRange(4f, 12f) : rng.RandfRange(18f, 36f);
                float hScale = i == 0 ? rng.RandfRange(0.95f, 1.32f) : rng.RandfRange(0.48f, 0.86f);
                float rScale = i == 0 ? rng.RandfRange(0.90f, 1.15f) : rng.RandfRange(0.62f, 0.92f);
                float offset = i == 0 ? 0f : rng.RandfRange(0.14f, 0.34f);
                Vector3 pos = new(center.X + Mathf.Cos(yaw) * offset, baseY, center.Y + Mathf.Sin(yaw) * offset);
                Vector3 rotRad = new(Mathf.DegToRad(tilt), yaw, Mathf.DegToRad(rng.RandfRange(-8f, 8f)));
                mm.SetInstanceTransform(idx++, new Transform3D(Basis.FromEuler(rotRad).ScaledLocal(new Vector3(rScale, hScale, rScale)), pos));
            }
        }
        _snowCrystalRoot.AddChild(new MultiMeshInstance3D
        {
            Multimesh = mm,
            MaterialOverride = iceMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.On
        });
        AddChild(_snowCrystalRoot);
    }

    // 构造六棱锥尖冰晶柱网格（硬朗棱面，适合雪原冰凌晶簇）。
    private static ArrayMesh BuildIceSpireMesh(float radius, float height)
    {
        const int sides = 6;
        float shoulderY = height * 0.68f;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        var bottom = new Vector3[sides];
        var shoulder = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = Mathf.Tau * i / sides;
            float rMod = 0.88f + (i % 2) * 0.20f;
            bottom[i] = new Vector3(Mathf.Cos(a) * radius * rMod, 0f, Mathf.Sin(a) * radius * rMod);
            shoulder[i] = new Vector3(Mathf.Cos(a) * radius * 0.72f * rMod, shoulderY, Mathf.Sin(a) * radius * 0.72f * rMod);
        }
        Vector3 apex = new(0f, height, 0f);

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            // Godot 外向顺时针绕序：侧面柱体 + 尖顶锥面。
            st.AddVertex(bottom[i]); st.AddVertex(shoulder[next]); st.AddVertex(shoulder[i]);
            st.AddVertex(bottom[i]); st.AddVertex(bottom[next]); st.AddVertex(shoulder[next]);
            st.AddVertex(shoulder[i]); st.AddVertex(shoulder[next]); st.AddVertex(apex);
        }
        st.GenerateNormals();
        st.Index();
        return st.Commit();
    }

    // 在场景配置范围内铺设短草绒毡或野花簇，并按场景注入的避让函数过滤禁区。
    private MultiMeshInstance3D BuildMeadowScatterLayer(
        int count,
        ArrayMesh tuftMesh,
        Color baseColor,
        Color tipColor,
        float windStrength,
        uint seed,
        bool avoidCenter)
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>(E.GrassShaderPath) };
        mat.SetShaderParameter(E.ParamGrassBaseColor, baseColor);
        mat.SetShaderParameter(E.ParamGrassTipColor, tipColor);
        mat.SetShaderParameter(E.ParamGrassWindStrength, windStrength);

        var transforms = new List<Transform3D>(count);
        var rng = new RandomNumberGenerator { Seed = seed };
        Vector4 bounds = _config.ScatterBounds;
        int maxAttempts = count * 4;
        for (int attempt = 0; attempt < maxAttempts && transforms.Count < count; attempt++)
        {
            float x = rng.RandfRange(bounds.X, bounds.Y);
            float z = rng.RandfRange(bounds.Z, bounds.W);
            if (_config.ScatterPointValidator != null && !_config.ScatterPointValidator(x, z, avoidCenter)) continue;

            float y = _config.GroundHeightSampler(x, z);
            float xzScale = rng.RandfRange(0.70f, 1.38f);
            float yScale = rng.RandfRange(0.68f, 1.35f);
            var basis = Basis.FromEuler(new Vector3(rng.RandfRange(-0.12f, 0.12f), rng.RandfRange(0f, Mathf.Tau), rng.RandfRange(-0.12f, 0.12f)))
                .ScaledLocal(new Vector3(xzScale, yScale, xzScale));
            transforms.Add(new Transform3D(basis, new Vector3(x, y - 0.025f, z)));
        }

        var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = tuftMesh, InstanceCount = transforms.Count };
        for (int i = 0; i < transforms.Count; i++)
            multi.SetInstanceTransform(i, transforms[i]);
        return new MultiMeshInstance3D { Multimesh = multi, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    // 按给定坐标群与弯曲叶簇网格批量构建 MultiMesh 植被层。
    private Node3D BuildFoliagePatchGroup(
        string nodeName,
        Vector2[] centers,
        float patchRadius,
        int tuftsPerPatch,
        ArrayMesh tuftMesh,
        Color baseColor,
        Color tipColor,
        float windStrength,
        uint seed,
        bool visibleByDefault)
    {
        var root = new Node3D { Name = nodeName, Visible = visibleByDefault };
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>(E.GrassShaderPath) };
        mat.SetShaderParameter(E.ParamGrassBaseColor, baseColor);
        mat.SetShaderParameter(E.ParamGrassTipColor, tipColor);
        mat.SetShaderParameter(E.ParamGrassWindStrength, windStrength);

        int total = centers.Length * tuftsPerPatch;
        var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = tuftMesh, InstanceCount = total };
        var rng = new RandomNumberGenerator { Seed = seed };
        int idx = 0;
        foreach (Vector2 center in centers)
        {
            for (int i = 0; i < tuftsPerPatch; i++)
            {
                float angle = rng.RandfRange(0f, Mathf.Tau);
                float radius = Mathf.Sqrt(rng.Randf()) * patchRadius;
                float x = center.X + Mathf.Cos(angle) * radius;
                float z = center.Y + Mathf.Sin(angle) * radius;
                float y = _config.GroundHeightSampler(x, z);
                float xzScale = rng.RandfRange(0.75f, 1.30f);
                float yScale = rng.RandfRange(0.72f, 1.32f);
                var basis = Basis.FromEuler(new Vector3(rng.RandfRange(-0.10f, 0.10f), rng.RandfRange(0f, Mathf.Tau), rng.RandfRange(-0.10f, 0.10f)))
                    .ScaledLocal(new Vector3(xzScale, yScale, xzScale));
                multi.SetInstanceTransform(idx++, new Transform3D(basis, new Vector3(x, y - 0.03f, z)));
            }
        }
        root.AddChild(new MultiMeshInstance3D { Multimesh = multi, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        return root;
    }

    // 构造由多片交错外弯锥形叶片组成的轻柔草簇网格（顶点红通道存叶尖权重供着色器渐变与风摆）。
    private static ArrayMesh BuildCurvedTuftMesh(float bladeWidth, float bladeHeight, int bladeCount, float spread)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        float[] ys = { 0f, 0.36f, 0.72f, 1.0f };
        float[] ws = { 0.50f, 0.40f, 0.22f, 0.0f };
        float[] bends = { 0f, 0.06f, 0.20f, 0.42f };

        for (int b = 0; b < bladeCount; b++)
        {
            float yaw = Mathf.Tau * b / bladeCount + (b % 2) * 0.28f;
            Vector3 right = new(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
            Vector3 outward = new(-Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            float hMul = 0.84f + (b % 3) * 0.11f;
            float baseOffset = bladeWidth * 0.65f;

            for (int seg = 0; seg < 3; seg++)
            {
                float y0 = ys[seg] * bladeHeight * hMul;
                float y1 = ys[seg + 1] * bladeHeight * hMul;
                float w0 = ws[seg] * bladeWidth;
                float w1 = ws[seg + 1] * bladeWidth;
                float o0 = baseOffset + bends[seg] * spread;
                float o1 = baseOffset + bends[seg + 1] * spread;

                Vector3 c0 = outward * o0 + Vector3.Up * y0;
                Vector3 c1 = outward * o1 + Vector3.Up * y1;
                Color col0 = new(ys[seg], 0f, 0f, 1f);
                Color col1 = new(ys[seg + 1], 0f, 0f, 1f);

                Vector3 bl = c0 - right * w0;
                Vector3 br = c0 + right * w0;
                if (seg < 2)
                {
                    Vector3 tl = c1 - right * w1;
                    Vector3 tr = c1 + right * w1;
                    st.SetColor(col0); st.AddVertex(bl);
                    st.SetColor(col0); st.AddVertex(br);
                    st.SetColor(col1); st.AddVertex(tr);
                    st.SetColor(col0); st.AddVertex(bl);
                    st.SetColor(col1); st.AddVertex(tr);
                    st.SetColor(col1); st.AddVertex(tl);
                }
                else
                {
                    st.SetColor(col0); st.AddVertex(bl);
                    st.SetColor(col0); st.AddVertex(br);
                    st.SetColor(col1); st.AddVertex(c1);
                }
            }
        }
        st.GenerateNormals();
        st.Index();
        return st.Commit();
    }

    // 按场景配置放置照明火盆、可引爆火油桶与可破坏木制拒马，并自动汇入通用视野光源列表。
    private void BuildInteractiveProps()
    {
        if (_config.BrazierCoords != null)
        {
            foreach (Vector2 p in _config.BrazierCoords)
            {
                var brazier = new FieldBrazier { Position = new Vector3(p.X, _config.GroundHeightSampler(p.X, p.Y), p.Y) };
                AddChild(brazier);
                _braziers.Add(brazier);
                _visionLights.Add(brazier);
            }
        }

        if (_config.OilBarrelCoords != null)
        {
            foreach (Vector2 p in _config.OilBarrelCoords)
            {
                var barrel = new ExplosiveOilBarrel { Position = new Vector3(p.X, _config.GroundHeightSampler(p.X, p.Y), p.Y) };
                AddChild(barrel);
                _oilBarrels.Add(barrel);
                _visionLights.Add(barrel);
            }
        }

        if (_config.BarricadeConfigs != null)
        {
            foreach (var (pos, yaw) in _config.BarricadeConfigs)
            {
                var barricade = new DestructibleBarricade
                {
                    Position = new Vector3(pos.X, _config.GroundHeightSampler(pos.X, pos.Y), pos.Y),
                    RotationDegrees = new Vector3(0f, yaw, 0f)
                };
                AddChild(barricade);
                _barricades.Add(barricade);
            }
        }
    }

    // 按当前地表生态与天气（积雪量）实时更新地形着色器、岩石覆层以及四大生态专属装饰显示。
    public void ApplyBiomeAndWeather(TerrainBiomeSpec biome, WeatherType weather)
    {
        float snowAmount = biome.Biome == TerrainBiome.Snowfield ? 0.85f
            : weather == WeatherType.Snowfall ? 0.45f : 0f;

        if (_terrainMaterial != null)
        {
            _terrainMaterial.SetShaderParameter(E.ParamBiomeId, (int)biome.Biome);
            _terrainMaterial.SetShaderParameter(E.ParamFlatColor, biome.FlatColor);
            _terrainMaterial.SetShaderParameter(E.ParamSlopeColor, biome.SlopeColor);
            _terrainMaterial.SetShaderParameter(E.ParamValleyColor, biome.ValleyColor);
            _terrainMaterial.SetShaderParameter(E.ParamAccentColor, biome.AccentColor);
            _terrainMaterial.SetShaderParameter(E.ParamSnowAmount, snowAmount);
        }
        if (_rockMaterial != null)
        {
            Color topCol = weather == WeatherType.Snowfall && biome.Biome != TerrainBiome.Snowfield
                ? biome.RockTopColor.Lerp(E.BoulderSnowCapColor, E.SnowfallRockTopBoost)
                : biome.RockTopColor;
            float topAmt = weather == WeatherType.Snowfall
                ? Mathf.Max(biome.RockTopAmount, E.SnowfallRockTopBoost)
                : biome.RockTopAmount;
            _rockMaterial.SetShaderParameter(E.ParamRockBaseColor, biome.RockBaseColor);
            _rockMaterial.SetShaderParameter(E.ParamRockTopColor, topCol);
            _rockMaterial.SetShaderParameter(E.ParamRockTopAmount, topAmt);
        }
        if (_tallGrassRoot != null) _tallGrassRoot.Visible = biome.ShowTallGrass;
        if (_meadowBushRoot != null) _meadowBushRoot.Visible = biome.ShowMeadowBushes;
        if (_desertScrubRoot != null) _desertScrubRoot.Visible = biome.ShowDesertScrub;
        if (_snowCrystalRoot != null) _snowCrystalRoot.Visible = biome.ShowSnowCrystals;
    }

    // 按当前时段更新全部火盆照明强度。
    public void ApplyTimeOfDay(TimeOfDayLightingSpec time)
    {
        foreach (var brazier in _braziers)
            brazier.SetLightScale(time.BrazierLightScale);
    }

    // 推进全部火盆摇曳、燃烧火域与拒马震颤反馈。
    public void Advance(float elapsed)
    {
        foreach (var brazier in _braziers) brazier.Advance(elapsed);
        foreach (var barrel in _oilBarrels) barrel.Advance(elapsed);
        foreach (var barricade in _barricades) barricade.Advance(elapsed);
    }

    // 复位所有火油桶与拒马至初始完好状态。
    public void ResetProps()
    {
        foreach (var barrel in _oilBarrels) barrel.ResetProp();
        foreach (var barricade in _barricades) barricade.ResetProp();
    }
}
