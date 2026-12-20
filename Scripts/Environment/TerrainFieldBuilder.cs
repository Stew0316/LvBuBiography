using Godot;
using System.Collections.Generic;
using System.Linq;
using E = LvBuBiography.EnvironmentSettings;
using C = LvBuBiography.CourtyardBuildSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 在演武院东侧无缝搭建山坡、高台、山谷、东隘口通道及火盆/火油桶/拒马/高草等地形机关。
public partial class TerrainFieldBuilder : Node3D
{
    public IReadOnlyList<FieldBrazier> Braziers => _braziers;
    public IReadOnlyList<ExplosiveOilBarrel> OilBarrels => _oilBarrels;
    public IReadOnlyList<DestructibleBarricade> Barricades => _barricades;

    private readonly List<FieldBrazier> _braziers = new();
    private readonly List<ExplosiveOilBarrel> _oilBarrels = new();
    private readonly List<DestructibleBarricade> _barricades = new();
    private ShaderMaterial _terrainMaterial;
    private Node3D _tallGrassRoot;

    // 构造东侧地形网格、碰撞体、隘口门柱、边界围岩与全部可交互机关。
    public void Build(Node3D courtyardStage)
    {
        Name = E.FieldNodeName;
        OpenEastCourtyardGate(courtyardStage);
        BuildHeightfieldTerrain();
        BuildFieldBoundaries();
        BuildRidgeBoulders();
        BuildTallGrassPatches();
        BuildInteractiveProps();
    }

    // 打开演武院东墙中段 6m 通道并裁切外围地面东侧，使山谷下凹不被原外围平地遮挡。
    private void OpenEastCourtyardGate(Node3D stage)
    {
        if (stage == null) return;
        foreach (Node child in stage.GetChildren())
        {
            // 将演武院外围底板（原 X∈[-38, +38]）东边界收至 X=+17，避免平底横穿东侧山谷。
            if (child is MeshInstance3D outerMesh && outerMesh.Mesh is BoxMesh outerBox && outerBox.Size.X > 60f)
            {
                float newSizeX = E.FieldMinX - (-outerBox.Size.X * D.Half);
                float newCenterX = -outerBox.Size.X * D.Half + newSizeX * D.Half;
                outerMesh.Mesh = new BoxMesh { Size = new Vector3(newSizeX, outerBox.Size.Y, outerBox.Size.Z) };
                outerMesh.Position = new Vector3(newCenterX, outerMesh.Position.Y, outerMesh.Position.Z);
                continue;
            }
            if (child is StaticBody3D outerBody)
            {
                var outerCol = outerBody.GetChildren().OfType<CollisionShape3D>().FirstOrDefault();
                if (outerCol?.Shape is BoxShape3D ob && ob.Size.X > 60f)
                {
                    float newSizeX = E.FieldMinX - (-ob.Size.X * D.Half);
                    float newCenterX = -ob.Size.X * D.Half + newSizeX * D.Half;
                    outerCol.Shape = new BoxShape3D { Size = new Vector3(newSizeX, ob.Size.Y, ob.Size.Z) };
                    outerBody.Position = new Vector3(newCenterX, outerBody.Position.Y, outerBody.Position.Z);
                    continue;
                }
            }
            if (child is MeshInstance3D mesh &&
                Mathf.Abs(mesh.Position.X - E.EastWallX) <= E.EastWallTolerance &&
                Mathf.Abs(mesh.Position.Z) <= E.EastWallTolerance &&
                mesh.Mesh is BoxMesh box && box.Size.Z > E.EastWallHalfSpan)
            {
                mesh.Visible = false;
                BuildSplitWallVisual(mesh.Position.Y, box.Size.X, box.Size.Y, mesh.MaterialOverride);
            }
            else if (child is StaticBody3D body &&
                Mathf.Abs(body.Position.X - E.EastWallX) <= E.EastWallTolerance &&
                Mathf.Abs(body.Position.Z) <= E.EastWallTolerance)
            {
                var col = body.GetChildren().OfType<CollisionShape3D>().FirstOrDefault();
                if (col?.Shape is BoxShape3D b && b.Size.Z > E.EastWallHalfSpan)
                {
                    col.Disabled = true;
                    BuildSplitWallCollider(body.Position.Y, b.Size.X, b.Size.Y);
                }
            }
        }

        // 在东隘口两侧修建木石门柱与门楣，清晰标识野外地形入口。
        var woodMat = new StandardMaterial3D { AlbedoColor = E.GateWoodColor, Roughness = 0.85f };
        var stoneMat = new StandardMaterial3D { AlbedoColor = E.GateStoneColor, Roughness = 0.9f };
        foreach (float side in new[] { -D.Unit, D.Unit })
        {
            float z = side * (E.EastGateHalfWidth + E.EastGatePostWidth * D.Half);
            AddChild(new MeshInstance3D
            {
                Position = new Vector3(E.EastWallX, 0.25f, z),
                Mesh = new BoxMesh { Size = new Vector3(0.75f, 0.5f, 0.75f) },
                MaterialOverride = stoneMat
            });
            AddChild(new MeshInstance3D
            {
                Position = new Vector3(E.EastWallX, E.EastGatePostHeight * D.Half, z),
                Mesh = new BoxMesh { Size = new Vector3(E.EastGatePostWidth, E.EastGatePostHeight, E.EastGatePostWidth) },
                MaterialOverride = woodMat
            });
            var postBody = new StaticBody3D { Position = new Vector3(E.EastWallX, E.EastGatePostHeight * D.Half, z), CollisionLayer = C.GroundLayer, CollisionMask = 0 };
            postBody.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.65f, E.EastGatePostHeight, 0.65f) } });
            AddChild(postBody);
        }
        AddChild(new MeshInstance3D
        {
            Position = new Vector3(E.EastWallX, E.EastGateBeamHeight, 0f),
            Mesh = new BoxMesh { Size = new Vector3(0.36f, E.EastGateBeamThickness, E.EastGateHalfWidth * 2f + 1.2f) },
            MaterialOverride = woodMat
        });
    }

    // 保留东墙南北两段视觉墙体，仅留出中段 6m 通道。
    private void BuildSplitWallVisual(float y, float widthX, float heightY, Material mat)
    {
        float segLen = E.EastWallHalfSpan - E.EastGateHalfWidth;
        foreach (float sign in new[] { -D.Unit, D.Unit })
        {
            float centerZ = sign * (E.EastGateHalfWidth + segLen * D.Half);
            AddChild(new MeshInstance3D
            {
                Position = new Vector3(E.EastWallX, y, centerZ),
                Mesh = new BoxMesh { Size = new Vector3(widthX, heightY, segLen) },
                MaterialOverride = mat
            });
        }
    }

    // 保留东墙南北两段实体碰撞体，中段通道允许步战与骑马自由穿过。
    private void BuildSplitWallCollider(float y, float widthX, float heightY)
    {
        float segLen = E.EastWallHalfSpan - E.EastGateHalfWidth;
        foreach (float sign in new[] { -D.Unit, D.Unit })
        {
            float centerZ = sign * (E.EastGateHalfWidth + segLen * D.Half);
            var body = new StaticBody3D { Position = new Vector3(E.EastWallX, y, centerZ), CollisionLayer = C.GroundLayer, CollisionMask = 0 };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(widthX, heightY, segLen) } });
            AddChild(body);
        }
    }

    // 生成连续起伏的三维山坡、瞭望高台与山谷网格及其配套凹多边形地面碰撞体。
    private void BuildHeightfieldTerrain()
    {
        int nx = E.TerrainGridX;
        int nz = E.TerrainGridZ;
        float dx = (E.FieldMaxX - E.FieldMinX) / nx;
        float dz = (E.FieldMaxZ - E.FieldMinZ) / nz;

        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);

        var vertices = new Vector3[nx + 1, nz + 1];
        for (int ix = 0; ix <= nx; ix++)
        {
            float x = E.FieldMinX + ix * dx;
            for (int iz = 0; iz <= nz; iz++)
            {
                float z = E.FieldMinZ + iz * dz;
                vertices[ix, iz] = new Vector3(x, E.SampleFieldHeight(x, z), z);
            }
        }

        var faces = new Vector3[nx * nz * 6];
        int fi = 0;
        for (int ix = 0; ix < nx; ix++)
        {
            for (int iz = 0; iz < nz; iz++)
            {
                Vector3 a = vertices[ix, iz];
                Vector3 b = vertices[ix + 1, iz];
                Vector3 c = vertices[ix + 1, iz + 1];
                Vector3 d = vertices[ix, iz + 1];

                // Godot 正面绕序（自 +Y 俯视顺时针），法线朝上；碰撞体开启双面防穿透。
                st.AddVertex(a); st.AddVertex(b); st.AddVertex(c);
                st.AddVertex(a); st.AddVertex(c); st.AddVertex(d);
                faces[fi++] = a; faces[fi++] = b; faces[fi++] = c;
                faces[fi++] = a; faces[fi++] = c; faces[fi++] = d;
            }
        }
        st.GenerateNormals();
        ArrayMesh mesh = st.Commit();

        _terrainMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(E.TerrainShaderPath) };
        AddChild(new MeshInstance3D { Name = "TerrainSurface", Mesh = mesh, MaterialOverride = _terrainMaterial });

        var body = new StaticBody3D { Name = "TerrainCollider", CollisionLayer = C.GroundLayer, CollisionMask = 0 };
        body.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = faces, BackfaceCollision = true } });
        AddChild(body);
    }

    // 在野外地形北、南、东三面设置不可见边界围挡，防止角色和坐骑掉出地形外缘。
    private void BuildFieldBoundaries()
    {
        float lenX = E.FieldMaxX - E.FieldMinX;
        float lenZ = E.FieldMaxZ - E.FieldMinZ;
        float midX = (E.FieldMinX + E.FieldMaxX) * D.Half;
        float midZ = (E.FieldMinZ + E.FieldMaxZ) * D.Half;

        AddBoundaryWall(new Vector3(E.FieldMaxX, E.FieldBoundaryWallHeight * D.Half, midZ),
            new Vector3(E.FieldBoundaryWallThickness, E.FieldBoundaryWallHeight * 2f, lenZ));
        AddBoundaryWall(new Vector3(midX, E.FieldBoundaryWallHeight * D.Half, E.FieldMinZ),
            new Vector3(lenX, E.FieldBoundaryWallHeight * 2f, E.FieldBoundaryWallThickness));
        AddBoundaryWall(new Vector3(midX, E.FieldBoundaryWallHeight * D.Half, E.FieldMaxZ),
            new Vector3(lenX, E.FieldBoundaryWallHeight * 2f, E.FieldBoundaryWallThickness));
    }

    // 添加单条隐形边界碰撞墙。
    private void AddBoundaryWall(Vector3 position, Vector3 size)
    {
        var body = new StaticBody3D { Position = position, CollisionLayer = C.GroundLayer, CollisionMask = 0 };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        AddChild(body);
    }

    // 在山脊和边缘点缀岩块，增强山坡与山谷的轮廓层次感。
    private void BuildRidgeBoulders()
    {
        var rockMat = new StandardMaterial3D { AlbedoColor = E.BoulderColor, Roughness = 0.92f };
        for (int i = 0; i < E.RidgeBoulderCoords.Length; i++)
        {
            Vector2 p = E.RidgeBoulderCoords[i];
            float y = E.SampleFieldHeight(p.X, p.Y);
            float scale = 0.85f + (i % 3) * 0.25f;
            AddChild(new MeshInstance3D
            {
                Position = new Vector3(p.X, y + E.RidgeBoulderRadius * 0.35f * scale, p.Y),
                Scale = new Vector3(scale * 1.2f, scale * 0.75f, scale),
                RotationDegrees = new Vector3(0f, i * 47f, 0f),
                Mesh = new SphereMesh { Radius = E.RidgeBoulderRadius, Height = E.RidgeBoulderRadius * 1.6f, RadialSegments = 7, Rings = 4 },
                MaterialOverride = rockMat
            });
        }
    }

    // 生成草地生态下显示的成簇高草/芦苇丛，贴合地形高度起伏。
    private void BuildTallGrassPatches()
    {
        _tallGrassRoot = new Node3D { Name = "TallGrassPatches", Visible = false };
        AddChild(_tallGrassRoot);
        var grassMat = new StandardMaterial3D
        {
            AlbedoColor = E.TallGrassColor,
            Roughness = 0.9f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        var bladeMesh = new BoxMesh { Size = new Vector3(E.TallGrassBladeWidth, E.TallGrassBladeHeight, 0.03f) };
        int total = E.TallGrassCoords.Length * E.TallGrassBladesPerPatch;
        var multi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = bladeMesh, InstanceCount = total };
        var rng = new RandomNumberGenerator { Seed = 202608 };
        int idx = 0;
        foreach (Vector2 center in E.TallGrassCoords)
        {
            for (int i = 0; i < E.TallGrassBladesPerPatch; i++)
            {
                float angle = rng.RandfRange(0f, Mathf.Tau);
                float radius = Mathf.Sqrt(rng.Randf()) * E.TallGrassPatchRadius;
                float x = center.X + Mathf.Cos(angle) * radius;
                float z = center.Y + Mathf.Sin(angle) * radius;
                float y = E.SampleFieldHeight(x, z);
                float hScale = rng.RandfRange(0.75f, 1.32f);
                var basis = Basis.FromEuler(new Vector3(rng.RandfRange(-0.18f, 0.18f), rng.RandfRange(0f, Mathf.Tau), rng.RandfRange(-0.16f, 0.16f)))
                    .Scaled(new Vector3(D.Unit, hScale, D.Unit));
                multi.SetInstanceTransform(idx++, new Transform3D(basis, new Vector3(x, y + E.TallGrassBladeHeight * hScale * 0.45f, z)));
            }
        }
        _tallGrassRoot.AddChild(new MultiMeshInstance3D { Multimesh = multi, MaterialOverride = grassMat });
    }

    // 放置 5 座照明火盆、3 个可引爆火油桶与 2 组可破坏木制拒马。
    private void BuildInteractiveProps()
    {
        foreach (Vector2 p in E.BrazierCoords)
        {
            var brazier = new FieldBrazier { Position = new Vector3(p.X, E.SampleFieldHeight(p.X, p.Y), p.Y) };
            AddChild(brazier);
            _braziers.Add(brazier);
        }

        foreach (Vector2 p in E.OilBarrelCoords)
        {
            var barrel = new ExplosiveOilBarrel { Position = new Vector3(p.X, E.SampleFieldHeight(p.X, p.Y), p.Y) };
            AddChild(barrel);
            _oilBarrels.Add(barrel);
        }

        foreach (var (pos, yaw) in E.BarricadeConfigs)
        {
            var barricade = new DestructibleBarricade
            {
                Position = new Vector3(pos.X, E.SampleFieldHeight(pos.X, pos.Y), pos.Y),
                RotationDegrees = new Vector3(0f, yaw, 0f)
            };
            AddChild(barricade);
            _barricades.Add(barricade);
        }
    }

    // 按当前地表生态与天气（积雪量）实时更新山坡山谷着色器配色与高草显示。
    public void ApplyBiomeAndWeather(TerrainBiomeSpec biome, WeatherType weather)
    {
        if (_terrainMaterial != null)
        {
            _terrainMaterial.SetShaderParameter(E.ParamFlatColor, biome.FlatColor);
            _terrainMaterial.SetShaderParameter(E.ParamSlopeColor, biome.SlopeColor);
            _terrainMaterial.SetShaderParameter(E.ParamValleyColor, biome.ValleyColor);
            float snowAmount = biome.Biome == TerrainBiome.Snowfield ? 0.85f
                : weather == WeatherType.Snowfall ? 0.45f : 0f;
            _terrainMaterial.SetShaderParameter(E.ParamSnowAmount, snowAmount);
        }
        if (_tallGrassRoot != null)
            _tallGrassRoot.Visible = biome.ShowTallGrass;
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
