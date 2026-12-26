using Godot;
using System;
using System.Collections.Generic;
using E = LvBuBiography.EnvironmentSettings;
using D = LvBuBiography.CharacterDefaults;
using C = LvBuBiography.CourtyardBuildSettings;

namespace LvBuBiography;

// 通用可引爆火油桶组件：实现 IVisionLightSource，受击引爆并生成持续燃烧火域，兼顾范围灼烧与黑夜/大雾破雾照明。
[GlobalClass]
public partial class ExplosiveOilBarrel : StaticBody3D, IAttackTarget, IVisionLightSource
{
    public float HitRadius => E.OilBarrelRadius;
    public bool IsExploded { get; private set; }
    public bool IsBurning => _fireRemaining > 0f;
    public float FireRemaining => _fireRemaining;
    public float CurrentFireRadius => _fireRadius;
    public Vector3 LightWorldPosition => GlobalPosition;
    public float VisionLightRadius => E.OilFireVisionRadius;
    public bool IsVisionLightActive => IsBurning && IsInsideTree();
    public event Action<ExplosiveOilBarrel> Exploded;

    private static StandardMaterial3D _sharedBodyMat, _sharedBandMat, _sharedFireMat, _sharedGlowMat;
    private static CylinderMesh _sharedBarrelMesh, _sharedBandMesh, _sharedFirePoolMesh, _sharedFireGlowMesh;
    private static CylinderShape3D _sharedColliderShape;
    private Node3D _intactVisual;
    private CollisionShape3D _collider;
    private MeshInstance3D _firePoolMesh, _fireGlowMesh;
    private OmniLight3D _fireLight;
    private float _hp = E.OilBarrelHitPoints;
    private float _fireRemaining, _fireTickTimer, _fireRadius = E.OilFireBaseRadius, _fireClock;
    private PhysicsBody3D _detonator;

    // 懒初始化并复用火油桶与火域的共享网格、材质和碰撞体形状，减少多桶显存与材质重复创建。
    private static void EnsureSharedResources()
    {
        if (!GodotObject.IsInstanceValid(_sharedBodyMat))
            _sharedBodyMat = new StandardMaterial3D { AlbedoColor = E.OilBarrelColor, Roughness = 0.78f };
        if (!GodotObject.IsInstanceValid(_sharedBandMat))
        {
            _sharedBandMat = new StandardMaterial3D
            {
                AlbedoColor = E.OilBandColor,
                EmissionEnabled = true,
                Emission = E.OilFireCoreColor,
                EmissionEnergyMultiplier = 0.35f,
                Roughness = 0.45f
            };
        }
        if (!GodotObject.IsInstanceValid(_sharedFireMat))
        {
            _sharedFireMat = new StandardMaterial3D
            {
                AlbedoColor = E.OilFireRimColor,
                EmissionEnabled = true,
                Emission = E.OilFireCoreColor,
                EmissionEnergyMultiplier = 2.6f,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
            };
        }
        if (!GodotObject.IsInstanceValid(_sharedGlowMat))
        {
            _sharedGlowMat = new StandardMaterial3D
            {
                AlbedoColor = new Color(E.OilFireCoreColor, 0.55f),
                EmissionEnabled = true,
                Emission = E.OilFireCoreColor,
                EmissionEnergyMultiplier = 3.2f,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
            };
        }
        if (!GodotObject.IsInstanceValid(_sharedBarrelMesh))
        {
            _sharedBarrelMesh = new CylinderMesh
            {
                TopRadius = E.OilBarrelRadius * 0.92f,
                BottomRadius = E.OilBarrelRadius,
                Height = E.OilBarrelHeight,
                RadialSegments = C.CylinderSegments
            };
        }
        if (!GodotObject.IsInstanceValid(_sharedBandMesh))
        {
            _sharedBandMesh = new CylinderMesh
            {
                TopRadius = E.OilBarrelRadius * 1.03f,
                BottomRadius = E.OilBarrelRadius * 1.03f,
                Height = 0.08f,
                RadialSegments = C.CylinderSegments
            };
        }
        if (!GodotObject.IsInstanceValid(_sharedFirePoolMesh))
            _sharedFirePoolMesh = new CylinderMesh { TopRadius = D.Unit, BottomRadius = D.Unit, Height = 0.05f, RadialSegments = 20 };
        if (!GodotObject.IsInstanceValid(_sharedFireGlowMesh))
            _sharedFireGlowMesh = new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.65f, Height = 1.05f, RadialSegments = 12 };
        if (!GodotObject.IsInstanceValid(_sharedColliderShape))
            _sharedColliderShape = new CylinderShape3D { Radius = E.OilBarrelRadius, Height = E.OilBarrelHeight };
    }

    // 创建火油桶本体碰撞、木桶与金箍外观、以及引爆后的火域发光体与点光（共享网格与材质）。
    public override void _Ready()
    {
        EnsureSharedResources();
        CollisionLayer = E.TerrainCollisionLayer | AttackSettings.TargetLayer;
        CollisionMask = 0;
        _collider = new CollisionShape3D
        {
            Position = Vector3.Up * (E.OilBarrelHeight * D.Half),
            Shape = _sharedColliderShape
        };
        AddChild(_collider);

        _intactVisual = new Node3D();
        AddChild(_intactVisual);
        _intactVisual.AddChild(new MeshInstance3D
        {
            Position = Vector3.Up * (E.OilBarrelHeight * D.Half),
            Mesh = _sharedBarrelMesh,
            MaterialOverride = _sharedBodyMat
        });
        foreach (float ratio in new[] { 0.25f, 0.72f })
        {
            _intactVisual.AddChild(new MeshInstance3D
            {
                Position = Vector3.Up * (E.OilBarrelHeight * ratio),
                Mesh = _sharedBandMesh,
                MaterialOverride = _sharedBandMat
            });
        }

        _firePoolMesh = new MeshInstance3D
        {
            Position = Vector3.Up * 0.06f,
            Mesh = _sharedFirePoolMesh,
            MaterialOverride = _sharedFireMat,
            Visible = false
        };
        AddChild(_firePoolMesh);

        _fireGlowMesh = new MeshInstance3D
        {
            Position = Vector3.Up * 0.55f,
            Mesh = _sharedFireGlowMesh,
            MaterialOverride = _sharedGlowMat,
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
        _collider.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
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
        PhysicsBody3D validDetonator = GodotObject.IsInstanceValid(_detonator) ? _detonator : null;
        if (validDetonator == null) _detonator = null;
        foreach (var hit in GetWorld3D().DirectSpaceState.IntersectShape(query, AttackSettings.MaxTargets))
        {
            if (hit[AttackSettings.ColliderKey].AsGodotObject() is not Node3D collider) continue;
            var node = AttackResolver.DamageTarget(collider);
            if (!GodotObject.IsInstanceValid(node) || node == this || node is not IAttackTarget target || !seen.Add(node.GetInstanceId())) continue;
            if (node is ExplosiveOilBarrel or DestructibleBarricade) continue;
            if (node is CharacterActor { IsDefeated: true } or SoldierCombatant { IsDefeated: true }) continue;
            Vector3 dir = AttackResolver.TargetOrigin(node) - GlobalPosition;
            dir.Y = 0f;
            dir = dir.LengthSquared() > 0.001f ? dir.Normalized() : Vector3.Forward;
            var info = new DamageInfo(validDetonator, node, AttackKind.Skill, damage,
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
        if (_intactVisual != null) _intactVisual.Visible = true;
        _collider?.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
        CollisionLayer = E.TerrainCollisionLayer | AttackSettings.TargetLayer;
        if (_firePoolMesh != null) _firePoolMesh.Visible = false;
        if (_fireGlowMesh != null) _fireGlowMesh.Visible = false;
        if (_fireLight != null) _fireLight.Visible = false;
    }
}
