using Godot;
using System.Collections.Generic;
using System.Linq;
using E = LvBuBiography.EnvironmentSettings;
using C = LvBuBiography.CourtyardBuildSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 演武院专属环境适配器：封装演武院东墙开隘口、外围地面衔接与石砖铺地切换，使核心环境组件与演武院完全解耦。
public static class CourtyardEnvironmentAdapter
{
    // 为演武院及其东侧野外山坡山谷构建标准的 EnvironmentSceneConfig 场景配置。
    public static EnvironmentSceneConfig CreateConfig(Node3D courtyardStage)
    {
        var pavingNodes = new List<Node3D>();
        var swapGroundMeshes = new List<MeshInstance3D>();
        MeshInstance3D outerGroundMesh = null;
        Material origOuterMat = null;

        if (courtyardStage != null)
        {
            foreach (var mm in FindDescendants(courtyardStage).OfType<MultiMeshInstance3D>())
            {
                if (mm.Multimesh?.Mesh is BoxMesh)
                    pavingNodes.Add(mm);
            }
            outerGroundMesh = FindDescendants(courtyardStage).OfType<MeshInstance3D>()
                .FirstOrDefault(m => m.Mesh is BoxMesh b && b.Size.X > 60f);
            origOuterMat = outerGroundMesh?.MaterialOverride;
            var innerGroundMesh = FindDescendants(courtyardStage).OfType<MeshInstance3D>()
                .FirstOrDefault(m => m.Mesh is BoxMesh b && b.Size.X > 30f && b.Size.X < 40f && b.Size.Z > 22f);
            if (innerGroundMesh != null) swapGroundMeshes.Add(innerGroundMesh);
            if (outerGroundMesh != null) swapGroundMeshes.Add(outerGroundMesh);
        }

        return new EnvironmentSceneConfig
        {
            VisionWorldBounds = new Vector4(E.VisionWorldMinX, E.VisionWorldMaxX, E.VisionWorldMinZ, E.VisionWorldMaxZ),
            VisionOccluderLayer = C.GroundLayer,
            AllowValleyMistAt = pos => pos.X > E.FieldMinX - 2f,
            GroundHeightSampler = SampleCourtyardAndFieldHeight,
            BuildProceduralTerrain = true,
            PlayableMinX = E.FieldMinX,
            PlayableMaxX = E.FieldMaxX,
            PlayableMinZ = E.FieldMinZ,
            PlayableMaxZ = E.FieldMaxZ,
            VisualMinX = E.FieldMinX,
            VisualMaxX = E.TerrainVisualMaxX,
            VisualMinZ = E.TerrainVisualMinZ,
            VisualMaxZ = E.TerrainVisualMaxZ,
            TerrainCellSize = E.TerrainCellSize,
            PlayableHeightSampler = E.SampleFieldHeight,
            VisualHeightSampler = E.SampleVisualTerrainHeight,
            AddEastBoundary = true,
            AddWestBoundary = false,
            AddNorthBoundary = true,
            AddSouthBoundary = true,
            ScatterBounds = new Vector4(E.MeadowGrassMinX, E.MeadowGrassMaxX, E.MeadowGrassMinZ, E.MeadowGrassMaxZ),
            ScatterPointValidator = IsValidCourtyardScatterPoint,
            BoulderCoords = E.RidgeBoulderCoords,
            TallGrassCoords = E.TallGrassCoords,
            MeadowBushCoords = E.MeadowBushCoords,
            DesertScrubCoords = E.DesertScrubCoords,
            SnowCrystalCoords = E.SnowCrystalCoords,
            BrazierCoords = E.BrazierCoords,
            OilBarrelCoords = E.OilBarrelCoords,
            BarricadeConfigs = E.BarricadeConfigs,
            DirtPath = new TerrainPathSpec(true, 16.4f, 44.5f, 0.15f, 1.55f, 0f),
            BiomeSwapGroundMeshes = swapGroundMeshes,
            StoneOnlyOverlayNodes = pavingNodes,
            CustomStageSetup = terrainRoot => OpenEastCourtyardGate(courtyardStage, terrainRoot),
            OnRestoreStoneBiome = biome =>
            {
                if (origOuterMat is ShaderMaterial sm && GodotObject.IsInstanceValid(sm))
                    sm.SetShaderParameter(C.TintParameter, biome.CourtyardTint);
            }
        };
    }

    // 演武院与东侧野外统一的全局地表高度查询（演武院平地为 0，东侧采样真实山坡/山谷高度）。
    private static float SampleCourtyardAndFieldHeight(float x, float z)
    {
        if (x >= E.FieldMinX) return E.SampleVisualTerrainHeight(x, z);
        return Mathf.Abs(z) <= E.EastWallHalfSpan ? 0f : E.OuterGroundTopY;
    }

    // 校验草地散点落位是否避开演武院四周墙基、歇息棚与东侧古道踩踏土路中心。
    private static bool IsValidCourtyardScatterPoint(float x, float z, bool avoidCenter)
    {
        if (Mathf.Abs(x - E.EastWallX) < 1.1f && Mathf.Abs(z) > E.EastGateHalfWidth - 0.3f) return false;
        if (x < E.FieldMinX && (Mathf.Abs(z + 12.8f) < 1.0f || Mathf.Abs(z - 13.0f) < 0.9f || x < -15.2f)) return false;
        if (x < -8.4f && z < -8.6f) return false;
        if (avoidCenter && x < 14.0f && Mathf.Abs(z) < 9.5f) return false;
        if (x >= 16.5f && x <= 42.5f)
        {
            float pathZ = Mathf.Sin((x - 17.0f) * 0.15f) * 1.55f;
            if (Mathf.Abs(z - pathZ) < 1.75f) return false;
        }
        return true;
    }

    // 打开演武院东墙中段 6m 通道、裁切演武院外围底板东边界并搭建木石门柱（幂等保护避免重复裁切）。
    private static void OpenEastCourtyardGate(Node3D stage, Node3D terrainRoot)
    {
        if (stage == null || terrainRoot == null) return;
        const string gateOpenedMeta = "courtyard_east_gate_opened";
        if (stage.HasMeta(gateOpenedMeta)) return;
        stage.SetMeta(gateOpenedMeta, true);
        float extendedDepthZ = E.TerrainVisualMaxZ - E.TerrainVisualMinZ;
        foreach (Node child in stage.GetChildren())
        {
            if (child is MeshInstance3D outerMesh && outerMesh.Mesh is BoxMesh outerBox && outerBox.Size.X > 60f)
            {
                float westEdge = outerMesh.Position.X - outerBox.Size.X * D.Half;
                float newSizeX = E.FieldMinX - westEdge;
                float newCenterX = westEdge + newSizeX * D.Half;
                outerMesh.Mesh = new BoxMesh { Size = new Vector3(newSizeX, outerBox.Size.Y, Mathf.Max(outerBox.Size.Z, extendedDepthZ)) };
                outerMesh.Position = new Vector3(newCenterX, outerMesh.Position.Y, outerMesh.Position.Z);
                continue;
            }
            if (child is StaticBody3D outerBody)
            {
                var outerCol = outerBody.GetChildren().OfType<CollisionShape3D>().FirstOrDefault();
                if (outerCol?.Shape is BoxShape3D ob && ob.Size.X > 60f)
                {
                    float westEdge = outerBody.Position.X - ob.Size.X * D.Half;
                    float newSizeX = E.FieldMinX - westEdge;
                    float newCenterX = westEdge + newSizeX * D.Half;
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
                BuildSplitWallVisual(terrainRoot, mesh.Position.Y, box.Size.X, box.Size.Y, mesh.MaterialOverride);
            }
            else if (child is StaticBody3D body &&
                Mathf.Abs(body.Position.X - E.EastWallX) <= E.EastWallTolerance &&
                Mathf.Abs(body.Position.Z) <= E.EastWallTolerance)
            {
                var col = body.GetChildren().OfType<CollisionShape3D>().FirstOrDefault();
                if (col?.Shape is BoxShape3D b && b.Size.Z > E.EastWallHalfSpan)
                {
                    col.Disabled = true;
                    BuildSplitWallCollider(terrainRoot, body.Position.Y, b.Size.X, b.Size.Y);
                }
            }
        }

        var woodMat = new StandardMaterial3D { AlbedoColor = E.GateWoodColor, Roughness = 0.85f };
        var stoneMat = new StandardMaterial3D { AlbedoColor = E.GateStoneColor, Roughness = 0.9f };
        foreach (float side in new[] { -D.Unit, D.Unit })
        {
            float z = side * (E.EastGateHalfWidth + E.EastGatePostWidth * D.Half);
            terrainRoot.AddChild(new MeshInstance3D
            {
                Position = new Vector3(E.EastWallX, 0.25f, z),
                Mesh = new BoxMesh { Size = new Vector3(0.75f, 0.5f, 0.75f) },
                MaterialOverride = stoneMat
            });
            terrainRoot.AddChild(new MeshInstance3D
            {
                Position = new Vector3(E.EastWallX, E.EastGatePostHeight * D.Half, z),
                Mesh = new BoxMesh { Size = new Vector3(E.EastGatePostWidth, E.EastGatePostHeight, E.EastGatePostWidth) },
                MaterialOverride = woodMat
            });
            var postBody = new StaticBody3D { Position = new Vector3(E.EastWallX, E.EastGatePostHeight * D.Half, z), CollisionLayer = C.GroundLayer, CollisionMask = 0 };
            postBody.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.65f, E.EastGatePostHeight, 0.65f) } });
            terrainRoot.AddChild(postBody);
        }
        terrainRoot.AddChild(new MeshInstance3D
        {
            Position = new Vector3(E.EastWallX, E.EastGateBeamHeight, 0f),
            Mesh = new BoxMesh { Size = new Vector3(0.36f, E.EastGateBeamThickness, E.EastGateHalfWidth * 2f + 1.2f) },
            MaterialOverride = woodMat
        });
    }

    // 保留演武院东墙南北两段视觉墙体，仅留出中段 6m 隘口。
    private static void BuildSplitWallVisual(Node3D parent, float y, float widthX, float heightY, Material mat)
    {
        float segLen = E.EastWallHalfSpan - E.EastGateHalfWidth;
        foreach (float sign in new[] { -D.Unit, D.Unit })
        {
            float centerZ = sign * (E.EastGateHalfWidth + segLen * D.Half);
            parent.AddChild(new MeshInstance3D
            {
                Position = new Vector3(E.EastWallX, y, centerZ),
                Mesh = new BoxMesh { Size = new Vector3(widthX, heightY, segLen) },
                MaterialOverride = mat
            });
        }
    }

    // 保留演武院东墙南北两段实体碰撞体，中段通道允许步战与骑马自由穿过。
    private static void BuildSplitWallCollider(Node3D parent, float y, float widthX, float heightY)
    {
        float segLen = E.EastWallHalfSpan - E.EastGateHalfWidth;
        foreach (float sign in new[] { -D.Unit, D.Unit })
        {
            float centerZ = sign * (E.EastGateHalfWidth + segLen * D.Half);
            var body = new StaticBody3D { Position = new Vector3(E.EastWallX, y, centerZ), CollisionLayer = C.GroundLayer, CollisionMask = 0 };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(widthX, heightY, segLen) } });
            parent.AddChild(body);
        }
    }

    // 递归遍历节点子树以定位演武院地面与铺石节点。
    private static IEnumerable<Node> FindDescendants(Node root)
    {
        if (root == null) yield break;
        yield return root;
        foreach (Node child in root.GetChildren())
            foreach (Node found in FindDescendants(child))
                yield return found;
    }
}
