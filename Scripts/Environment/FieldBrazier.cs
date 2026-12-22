using Godot;
using E = LvBuBiography.EnvironmentSettings;
using D = LvBuBiography.CharacterDefaults;
using C = LvBuBiography.CourtyardBuildSettings;

namespace LvBuBiography;

// 通用照明火盆组件：实现 IVisionLightSource，提供暖色摇曳点光与黑夜/大雾局部破雾视野圈，可挂载到任意场景。
[GlobalClass]
public partial class FieldBrazier : Node3D, IVisionLightSource
{
    public Vector3 LightWorldPosition => GlobalPosition;
    public float VisionLightRadius => E.BrazierVisionRadius;
    public bool IsVisionLightActive => Visible && IsInsideTree();

    private OmniLight3D _light;
    private float _clock, _baseScale = D.Unit;

    // 构建铁脚、火盆碗体、炭火发光面与暖色点光源。
    public override void _Ready()
    {
        var metalMat = new StandardMaterial3D { AlbedoColor = new Color(C.BrazierMetalColor), Roughness = 0.72f };
        var coalMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(C.CoalAlbedo),
            EmissionEnabled = true,
            Emission = new Color(C.CoalEmission),
            EmissionEnergyMultiplier = 1.8f,
            Roughness = C.CoalRoughness
        };

        foreach (float lx in C.BrazierLegOffsets)
        {
            foreach (float lz in C.BrazierLegOffsets)
            {
                AddChild(new MeshInstance3D
                {
                    Position = new Vector3(lx, C.BrazierLegHeight, lz),
                    Mesh = new BoxMesh { Size = C.BrazierLegSize },
                    MaterialOverride = metalMat
                });
            }
        }
        AddChild(new MeshInstance3D
        {
            Position = C.BrazierBowlPosition,
            Mesh = new CylinderMesh
            {
                TopRadius = C.BrazierBowlRadius * C.BrazierBowlTaper,
                BottomRadius = C.BrazierBowlRadius * 0.72f,
                Height = C.BrazierBowlHeight,
                RadialSegments = C.CylinderSegments
            },
            MaterialOverride = metalMat
        });
        AddChild(new MeshInstance3D
        {
            Position = C.CoalPosition,
            Mesh = new CylinderMesh
            {
                TopRadius = C.CoalRadius,
                BottomRadius = C.CoalRadius,
                Height = C.CoalThickness,
                RadialSegments = C.CylinderSegments
            },
            MaterialOverride = coalMat
        });

        _light = new OmniLight3D
        {
            Position = C.BrazierLightPosition,
            LightColor = new Color(C.BrazierLightColor),
            LightEnergy = E.BrazierLightBaseEnergy,
            OmniRange = E.BrazierLightRange
        };
        AddChild(_light);

        var body = new StaticBody3D { CollisionLayer = E.TerrainCollisionLayer, CollisionMask = 0 };
        body.AddChild(new CollisionShape3D
        {
            Position = C.BrazierColliderPosition,
            Shape = new BoxShape3D { Size = C.BrazierColliderSize }
        });
        AddChild(body);
    }

    // 根据当前时段预设缩放火盆照明亮度。
    public void SetLightScale(float scale) => _baseScale = scale;

    // 按战斗时钟更新火光自然摇曳效果。
    public void Advance(float elapsed)
    {
        if (_light == null) return;
        _clock += elapsed;
        float flicker = D.Unit + Mathf.Sin(_clock * E.BrazierFlickerSpeed + GlobalPosition.X) * E.BrazierFlickerAmp;
        _light.LightEnergy = E.BrazierLightBaseEnergy * _baseScale * flicker;
    }
}
