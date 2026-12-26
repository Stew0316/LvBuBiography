using Godot;
using System;
using E = LvBuBiography.EnvironmentSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 通用可破坏木制拒马组件：阻挡高坡与关隘通道，受重击、技能或骑马冲撞高效破拆，击碎后畅通无阻。
[GlobalClass]
public partial class DestructibleBarricade : StaticBody3D, IAttackTarget
{
    public float HitRadius => E.BarricadeWidth * 0.45f;
    public bool IsDestroyed { get; private set; }
    public float HitPoints => _hp;
    public event Action<DestructibleBarricade> Destroyed;

    private Node3D _visual;
    private CollisionShape3D _collider;
    private float _hp = E.BarricadeHitPoints;
    private float _shakeTimer;

    // 构建拒马碰撞体及交叉木梁与铁尖外观。
    public override void _Ready()
    {
        CollisionLayer = E.TerrainCollisionLayer | AttackSettings.TargetLayer;
        CollisionMask = 0;
        _collider = new CollisionShape3D
        {
            Position = Vector3.Up * (E.BarricadeHeight * D.Half),
            Shape = new BoxShape3D { Size = new Vector3(E.BarricadeWidth, E.BarricadeHeight, E.BarricadeDepth) }
        };
        AddChild(_collider);

        _visual = new Node3D();
        AddChild(_visual);
        var woodMat = new StandardMaterial3D { AlbedoColor = E.BarricadeWoodColor, Roughness = 0.88f };
        var spikeMat = new StandardMaterial3D { AlbedoColor = E.BarricadeSpikeColor, Roughness = 0.45f, Metallic = 0.45f };

        _visual.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0f, 0.56f, 0f),
            Mesh = new BoxMesh { Size = new Vector3(E.BarricadeWidth, 0.22f, 0.22f) },
            MaterialOverride = woodMat
        });
        foreach (float x in new[] { -0.92f, 0f, 0.92f })
        {
            foreach (float tilt in new[] { 34f, -34f })
            {
                var stake = new MeshInstance3D
                {
                    Position = new Vector3(x, 0.58f, 0f),
                    RotationDegrees = new Vector3(tilt, 0f, 0f),
                    Mesh = new CylinderMesh { TopRadius = 0.045f, BottomRadius = 0.085f, Height = 1.38f, RadialSegments = 6 },
                    MaterialOverride = woodMat
                };
                _visual.AddChild(stake);
                var tip = new MeshInstance3D
                {
                    Position = new Vector3(x, 0.58f, 0f) + new Vector3(0f, Mathf.Cos(Mathf.DegToRad(tilt)), Mathf.Sin(Mathf.DegToRad(tilt))) * 0.72f,
                    RotationDegrees = new Vector3(tilt, 0f, 0f),
                    Mesh = new CylinderMesh { TopRadius = 0.005f, BottomRadius = 0.055f, Height = 0.24f, RadialSegments = 6 },
                    MaterialOverride = spikeMat
                };
                _visual.AddChild(tip);
            }
        }
    }

    // 兼容基础接口的受击入口。
    public void ReceiveHit(AttackKind kind) => ReceiveHit(kind, E.BarricadeLightDamage);

    // 承受攻击伤害入口。
    public void ReceiveHit(AttackKind kind, float damage)
        => ReceiveHit(new DamageInfo(null, this, kind, damage, GlobalPosition + Vector3.Up * 0.6f, Vector3.Forward, ImpactWeight.Light));

    // 按轻击/重击/骑马冲撞折算拆毁伤害，耐久归零时碎裂并解除通路阻挡。
    public bool ReceiveHit(DamageInfo hit)
    {
        if (IsDestroyed || hit.Damage <= 0f) return false;
        float dealt = hit.Kind == AttackKind.HorseImpact ? E.BarricadeHorseImpactDamage
            : (hit.Weight == ImpactWeight.Heavy || hit.Kind == AttackKind.Skill) ? E.BarricadeHeavyDamage
            : E.BarricadeLightDamage;
        _hp = Mathf.Max(0f, _hp - dealt);
        _shakeTimer = 0.18f;
        if (_hp > 0f) return true;

        IsDestroyed = true;
        _shakeTimer = 0f;
        if (_visual != null)
        {
            _visual.Position = Vector3.Zero;
            _visual.Visible = false;
        }
        _collider?.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        CollisionLayer = 0;
        Destroyed?.Invoke(this);
        return true;
    }

    // 推进受击震颤动画反馈。
    public void Advance(float elapsed)
    {
        if (_shakeTimer <= 0f || _visual == null) return;
        _shakeTimer = Mathf.Max(0f, _shakeTimer - elapsed);
        _visual.Position = _shakeTimer > 0f
            ? new Vector3(Mathf.Sin(_shakeTimer * 75f) * 0.07f, 0f, 0f)
            : Vector3.Zero;
    }

    // 复位拒马至完好状态并恢复实体阻挡。
    public void ResetProp()
    {
        IsDestroyed = false;
        _hp = E.BarricadeHitPoints;
        _shakeTimer = 0f;
        if (_visual != null)
        {
            _visual.Position = Vector3.Zero;
            _visual.Visible = true;
        }
        _collider?.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
        CollisionLayer = E.TerrainCollisionLayer | AttackSettings.TargetLayer;
    }
}
