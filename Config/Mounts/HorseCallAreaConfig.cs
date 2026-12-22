using Godot;
using System;
using C = LvBuBiography.HorseCallSettings;
using D = LvBuBiography.CharacterDefaults;
using Yard = LvBuBiography.CourtyardBuildSettings;

namespace LvBuBiography;

// 可复用的坐骑召马场地配置：默认兼容演武院南门与矮石坎，新野外关卡可直接用 CreateOpenField 适配任意地形。
public sealed class HorseCallAreaConfig
{
    public bool RelativeToCaller { get; init; }
    public Vector2[] ApproachOffsets { get; init; } = C.Approaches;
    public Func<float, float, float> GroundHeightSampler { get; init; } = (_, _) => 0f;
    public bool UseEntranceSill { get; init; }
    public float EntranceZ { get; init; }
    public float EntranceHalfDepth { get; init; }
    public float EntranceTopY { get; init; }
    public float OuterFloorY { get; init; }
    public float InsideGateZ { get; init; }
    public float[] GateLaneOffsets { get; init; } = Array.Empty<float>();

    // 创建演武院专属默认召马配置（100% 保持原有正门起跑、跨矮石坎与通道绕行逻辑）。
    public static HorseCallAreaConfig CreateCourtyardDefault()
    {
        float outerFloor = Yard.OuterGroundPosition.Y + Yard.OuterGroundSize.Y * D.Half;
        return new HorseCallAreaConfig
        {
            RelativeToCaller = false,
            ApproachOffsets = C.Approaches,
            GroundHeightSampler = (_, z) => z > Yard.EntrancePosition.Z ? outerFloor : 0f,
            UseEntranceSill = true,
            EntranceZ = Yard.EntrancePosition.Z,
            EntranceHalfDepth = Yard.EntranceSize.Z * D.Half,
            EntranceTopY = Yard.EntrancePosition.Y + Yard.EntranceSize.Y * D.Half,
            OuterFloorY = outerFloor,
            InsideGateZ = C.InsideGate,
            GateLaneOffsets = C.LaneOffsets
        };
    }

    // 创建任意野外/新关卡可用的开放场地召马配置（按召唤者周围屏外点位起跑并贴合场景地表高度）。
    public static HorseCallAreaConfig CreateOpenField(Func<float, float, float> groundHeightSampler = null)
        => new()
        {
            RelativeToCaller = true,
            ApproachOffsets = ComponentSettings.OpenFieldCallOffsets,
            GroundHeightSampler = groundHeightSampler ?? ((_, _) => 0f),
            UseEntranceSill = false
        };
}
