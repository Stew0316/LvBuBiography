using Godot;
using System;
using System.Collections.Generic;
using E = LvBuBiography.EnvironmentSettings;
using D = LvBuBiography.CharacterDefaults;
using C = LvBuBiography.CourtyardBuildSettings;

namespace LvBuBiography;

// 野外地形区照明火盆：提供暖色摇曳点光与黑夜/大雾局部破雾视野圈。
public partial class FieldBrazier : Node3D
{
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

        var body = new StaticBody3D { CollisionLayer = C.GroundLayer, CollisionMask = 0 };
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

// 可引爆火油桶：受击后引爆并生成持续燃烧火域，兼顾范围灼烧与黑夜/大雾破雾照明。
public partial class ExplosiveOilBarrel : StaticBody3D, IAttackTarget
{
    public float HitRadius => E.OilBarrelRadius;
    public bool IsExploded { get; private set; }
    public bool IsBurning => _fireRemaining > 0f;
    public float FireRemaining => _fireRemaining;
    public float CurrentFireRadius => _fireRadius;
    public event Action<ExplosiveOilBarrel> Exploded;

    private Node3D _intactVisual;
    private CollisionShape3D _collider;
    private MeshInstance3D _firePoolMesh, _fireGlowMesh;
    private OmniLight3D _fireLight;
    private float _hp = E.OilBarrelHitPoints;
    private float _fireRemaining, _fireTickTimer, _fireRadius = E.OilFireBaseRadius, _fireClock;
    private PhysicsBody3D _detonator;

    // 创建火油桶本体碰撞、木桶与金箍外观、以及引爆后的火域发光体与点光。
    public override void _Ready()
    {
        CollisionLayer = C.GroundLayer | AttackSettings.TargetLayer;
        CollisionMask = 0;
        _collider = new CollisionShape3D
        {
            Position = Vector3.Up * (E.OilBarrelHeight * D.Half),
            Shape = new CylinderShape3D { Radius = E.OilBarrelRadius, Height = E.OilBarrelHeight }
        };
        AddChild(_collider);

        _intactVisual = new Node3D();
        AddChild(_intactVisual);
        var bodyMat = new StandardMaterial3D { AlbedoColor = E.OilBarrelColor, Roughness = 0.78f };
        var bandMat = new StandardMaterial3D
        {
            AlbedoColor = E.OilBandColor,
            EmissionEnabled = true,
            Emission = E.OilFireCoreColor,
            EmissionEnergyMultiplier = 0.35f,
            Roughness = 0.45f
        };
        _intactVisual.AddChild(new MeshInstance3D
        {
            Position = Vector3.Up * (E.OilBarrelHeight * D.Half),
            Mesh = new CylinderMesh
            {
                TopRadius = E.OilBarrelRadius * 0.92f,
                BottomRadius = E.OilBarrelRadius,
                Height = E.OilBarrelHeight,
                RadialSegments = C.CylinderSegments
            },
            MaterialOverride = bodyMat
        });
        foreach (float ratio in new[] { 0.25f, 0.72f })
        {
            _intactVisual.AddChild(new MeshInstance3D
            {
                Position = Vector3.Up * (E.OilBarrelHeight * ratio),
                Mesh = new CylinderMesh
                {
                    TopRadius = E.OilBarrelRadius * 1.03f,
                    BottomRadius = E.OilBarrelRadius * 1.03f,
                    Height = 0.08f,
                    RadialSegments = C.CylinderSegments
                },
                MaterialOverride = bandMat
            });
        }

        var fireMat = new StandardMaterial3D
        {
            AlbedoColor = E.OilFireRimColor,
            EmissionEnabled = true,
            Emission = E.OilFireCoreColor,
            EmissionEnergyMultiplier = 2.6f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _firePoolMesh = new MeshInstance3D
        {
            Position = Vector3.Up * 0.06f,
            Mesh = new CylinderMesh { TopRadius = D.Unit, BottomRadius = D.Unit, Height = 0.05f, RadialSegments = 20 },
            MaterialOverride = fireMat,
            Visible = false
        };
        AddChild(_firePoolMesh);

        var glowMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(E.OilFireCoreColor, 0.55f),
            EmissionEnabled = true,
            Emission = E.OilFireCoreColor,
            EmissionEnergyMultiplier = 3.2f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        _fireGlowMesh = new MeshInstance3D
        {
            Position = Vector3.Up * 0.55f,
            Mesh = new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.65f, Height = 1.05f, RadialSegments = 12 },
            MaterialOverride = glowMat,
            Visible = false
        };
        AddChild(_fireGlowMesh);

        _fireLight = new OmniLight3D
        {
            Position = Vector3.Up * 1.3f,
            LightColor = E.OilFireCoreColor,
            LightEnergy = E.OilFireLightEnergy,
            OmniRange = E.OilFireLightRange,
            Visible = false
        };
        AddChild(_fireLight);
    }

    // 兼容基础接口的受击入口。
    public void ReceiveHit(AttackKind kind) => ReceiveHit(kind, E.OilBarrelHitPoints);

    // 承受攻击伤害并在耐久归零时引爆火油桶。
    public void ReceiveHit(AttackKind kind, float damage)
        => ReceiveHit(new DamageInfo(null, this, kind, damage, GlobalPosition + Vector3.Up * 0.5f, Vector3.Forward, ImpactWeight.Heavy));

    // 处理带攻击来源的真实命中，耐久归零触发范围爆燃与持续火域。
    public bool ReceiveHit(DamageInfo hit)
    {
        if (IsExploded || hit.Damage <= 0f) return false;
        _hp -= hit.Damage;
        if (_hp > 0f) return true;
        Detonate(hit.Attacker);
        return true;
    }

    // 引爆火油桶：关闭实体碰撞、结算瞬时范围爆燃并按当前草地/雨天修正开启火域。
    private void Detonate(PhysicsBody3D attacker)
    {
        IsExploded = true;
        _detonator = attacker;
        _intactVisual.Visible = false;
        _collider.Disabled = true;
        CollisionLayer = 0;

        float durScale = EnvironmentDirector.Active?.FireDurationScale() ?? D.Unit;
        float radScale = EnvironmentDirector.Active?.FireRadiusScale() ?? D.Unit;
        _fireRemaining = E.OilFireBaseDuration * durScale;
        _fireRadius = E.OilFireBaseRadius * radScale;
        _fireTickTimer = E.OilFireTickInterval;
        _fireClock = 0f;

        _firePoolMesh.Scale = new Vector3(_fireRadius, D.Unit, _fireRadius);
        _firePoolMesh.Visible = true;
        _fireGlowMesh.Visible = true;
        _fireLight.Visible = true;

        ApplyAreaBurn(E.OilBlastRadius * radScale, E.OilBlastDamage, E.OilBlastPostureDamage, ImpactWeight.Heavy);
        Exploded?.Invoke(this);
    }

    // 推进燃烧火域倒计时、火焰闪烁与周期灼烧伤害。
    public void Advance(float elapsed)
    {
        if (!IsBurning) return;
        _fireClock += elapsed;
        _fireRemaining = Mathf.Max(0f, _fireRemaining - elapsed);
        float fade = Mathf.Clamp(_fireRemaining / 0.8f, 0f, D.Unit);
        float pulse = D.Unit + Mathf.Sin(_fireClock * 11f) * 0.14f;
        _fireGlowMesh.Scale = new Vector3(pulse * fade, (0.7f + 0.45f * pulse) * fade, pulse * fade);
        _fireLight.LightEnergy = E.OilFireLightEnergy * pulse * fade;
        _firePoolMesh.Scale = new Vector3(_fireRadius * Mathf.Lerp(0.45f, D.Unit, fade), D.Unit, _fireRadius * Mathf.Lerp(0.45f, D.Unit, fade));

        _fireTickTimer -= elapsed;
        if (_fireTickTimer <= 0f)
        {
            _fireTickTimer = E.OilFireTickInterval;
            ApplyAreaBurn(_fireRadius, E.OilFireTickDamage, 0f, ImpactWeight.Light);
        }

        if (_fireRemaining <= 0f)
        {
            _firePoolMesh.Visible = false;
            _fireGlowMesh.Visible = false;
            _fireLight.Visible = false;
        }
    }

    // 对爆燃或火域范围内的武将与士兵结算灼烧伤害（双向生效）。
    private void ApplyAreaBurn(float radius, float damage, float postureDamage, ImpactWeight weight)
    {
        if (!IsInsideTree()) return;
        var seen = new HashSet<ulong>();
        using var shape = new CylinderShape3D { Radius = radius, Height = 2.6f };
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = shape,
            Transform = new Transform3D(Basis.Identity, GlobalPosition + Vector3.Up * 1.1f),
            CollisionMask = AttackSettings.TargetLayer,
            Exclude = new Godot.Collections.Array<Rid> { GetRid() },
            CollideWithBodies = true,
            CollideWithAreas = false
        };
        foreach (var hit in GetWorld3D().DirectSpaceState.IntersectShape(query, AttackSettings.MaxTargets))
        {
            if (hit[AttackSettings.ColliderKey].AsGodotObject() is not Node3D collider) continue;
            var node = AttackResolver.DamageTarget(collider);
            if (node == null || node == this || node is not IAttackTarget target || !seen.Add(node.GetInstanceId())) continue;
            if (node is ExplosiveOilBarrel or DestructibleBarricade) continue;
            Vector3 dir = AttackResolver.TargetOrigin(node) - GlobalPosition;
            dir.Y = 0f;
            dir = dir.LengthSquared() > 0.001f ? dir.Normalized() : Vector3.Forward;
            var info = new DamageInfo(_detonator, node, AttackKind.Skill, damage,
                AttackResolver.TargetOrigin(node) + Vector3.Up * HitFeedbackSettings.DefaultContactHeight,
                dir, weight, HitReaction.Standard, null, postureDamage);
            target.ReceiveHit(info);
        }
    }

    // 复位火油桶至完好状态并熄灭残余火焰。
    public void ResetProp()
    {
        IsExploded = false;
        _detonator = null;
        _hp = E.OilBarrelHitPoints;
        _fireRemaining = 0f;
        _fireTickTimer = 0f;
        _intactVisual.Visible = true;
        _collider.Disabled = false;
        CollisionLayer = C.GroundLayer | AttackSettings.TargetLayer;
        _firePoolMesh.Visible = false;
        _fireGlowMesh.Visible = false;
        _fireLight.Visible = false;
    }
}

// 可破坏木制拒马：阻挡高坡与山谷隘口，受重击、技能或骑马冲撞高效破拆，击碎后畅通无阻。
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
        CollisionLayer = C.GroundLayer | AttackSettings.TargetLayer;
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

        // 主横木。
        _visual.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0f, 0.56f, 0f),
            Mesh = new BoxMesh { Size = new Vector3(E.BarricadeWidth, 0.22f, 0.22f) },
            MaterialOverride = woodMat
        });
        // 三组交叉斜桩。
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
        _visual.Visible = false;
        _collider.Disabled = true;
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
        _visual.Position = Vector3.Zero;
        _visual.Visible = true;
        _collider.Disabled = false;
        CollisionLayer = C.GroundLayer | AttackSettings.TargetLayer;
    }
}
