using Godot;
using System.Linq;
using D = LvBuBiography.CharacterDefaults;
using F = LvBuBiography.HitFeedbackSettings;
using S = LvBuBiography.SoldierSettings;
using A = LvBuBiography.SoldierAiSettings;

namespace LvBuBiography;

// 每个士卒对应一个物理目标，骑手和马共用生命与命中记录。
public partial class SoldierCombatant : CharacterBody3D, IAttackTarget
{
    public float Health { get; private set; }
    public float MaxHealth { get; private set; }
    public float HitRadius { get; private set; }
    public bool IsDefeated => Health <= 0;
    public float HealthRatio => Health / MaxHealth;
    public float LossRatio => Mathf.Lerp(_previousRatio, HealthRatio,
        Mathf.SmoothStep(S.LossHold, S.LossHold + S.LossDrain, _hitAge));
    public Vector3 BarAnchor => _model.GlobalPosition + Vector3.Up * S.BarHeight;
    internal System.Func<CharacterActor> ControlledActor { get; set; }

    private Node3D _unit;
    private MeshInstance3D _model;
    private MeshInstance3D[] _parts;
    private Transform3D _rest;
    private ShaderMaterial _flash;
    private bool _mounted, _active;
    private float _previousRatio, _hitAge, _flashTime, _recoilTime, _lean;
    private Vector3 _axis;

    // 绑定兵种动作与碰撞体，骑乘时同时覆盖马身与上方骑手。
    internal void Bind(MeshInstance3D model, float health, A.Profile profile)
    {
        _unit = GetParent<Node3D>();
        _model = model;
        _rest = model.Transform;
        _profile = profile;
        bool mounted = _mounted = profile.Role == A.Role.Rider;
        _home = _unit.Transform;
        _parts = SoldierDisplay.Parts<MeshInstance3D>(_unit).ToArray();
        MaxHealth = health;
        HitRadius = mounted ? S.HorseSize.Z * D.Half : S.FootRadius;
        if (mounted)
            AddChild(new CollisionShape3D {
                Shape = new BoxShape3D { Size = S.HorseSize },
                Position = Vector3.Up * S.HorseSize.Y * D.Half });
        float height = mounted ? S.RiderHeight : S.FootHeight;
        AddChild(new CollisionShape3D {
            Shape = new CapsuleShape3D { Radius = mounted ? S.RiderRadius : S.FootRadius, Height = height },
            Position = Vector3.Up * (height * D.Half + (mounted ? S.RiderBase : 0)) });
        _flash = new ShaderMaterial { Shader = GD.Load<Shader>(F.ShaderPath) };
        _flash.SetShaderParameter(F.ColorParameter, F.FlashColor);
        _flash.SetShaderParameter(F.ExpansionParameter, F.FlashExpansion);
        BindMotion();
    }

    // 复位生命值、位置、进攻节奏和受击状态。
    internal void ResetUnit(bool active)
    {
        Health = MaxHealth;
        _previousRatio = D.Unit;
        _hitAge = _flashTime = _recoilTime = 0;
        ResetBrain();
        SetActive(active);
    }

    // 近看时展示原始模型，离开后延续之前的伤势和退场进度。
    internal void SetActive(bool active)
    {
        _active = active;
        bool solid = active && !IsDefeated;
        CollisionLayer = solid ? D.ActorLayer | AttackSettings.TargetLayer : 0;
        CollisionMask = solid ? D.ActorLayer | D.GroundLayer : 0;
        ShowReaction();
    }

    // 以巡场下一帧的位置和朝向试探阻挡，防止转弯时马身扫过武将。
    internal bool CanPatrol(Transform3D next)
        => _active && !IsDefeated && !TestMove(next, Vector3.Zero,
            safeMargin: S.WalkClearance, recoveryAsCollision: true);

    // 支持按攻击种类传入的默认演武伤害。
    public void ReceiveHit(AttackKind kind)
        => ReceiveHit(kind, kind == AttackKind.BasicAttack ? BattleSettings.BasicDamage : BattleSettings.SkillDamage);

    // 没有攻击来源时以士卒自身朝向补齐受击方向。
    public void ReceiveHit(AttackKind kind, float damage)
        => ReceiveHit(new DamageInfo(null, this, kind, damage, GlobalPosition, -GlobalBasis.Z, ImpactWeight.Light));

    // 玩家命中可打断士卒起手，致命一击立即撤掉碰撞和当前攻击。
    public bool ReceiveHit(DamageInfo hit)
    {
        if (!_active || IsDefeated || hit.Damage <= 0) return false;
        if (hit.Attacker != null && ControlledActor != null && hit.Attacker != ControlledActor()) return false;
        _previousRatio = LossRatio;
        Health = Mathf.Max(0, Health - hit.Damage);
        InterruptStrike();
        _hitAge = 0;
        bool heavy = hit.Weight == ImpactWeight.Heavy;
        _flashTime = heavy ? F.HeavyFlash : F.LightFlash;
        _recoilTime = heavy ? F.HeavyRecoil : F.LightRecoil;
        _lean = Mathf.DegToRad(heavy ? F.HeavyLeanDegrees : F.LightLeanDegrees);
        _axis = Vector3.Up.Cross(hit.Direction).Normalized();
        if (IsDefeated) CollisionLayer = CollisionMask = 0;
        ShowReaction();
        return true;
    }

    // 与演武场共用暂停和慢放时钟。
    internal void AdvanceReaction(float dt)
    {
        if (!_active || _flashTime <= 0) return;
        float life = Mathf.Max(S.LossHold + S.LossDrain, IsDefeated ? S.FadeTime : _recoilTime);
        if (_hitAge >= Mathf.Max(life, _flashTime)) return;
        _hitAge += dt;
        ShowReaction();
    }

    // 只让外观后仰，避免受击形变挪动碰撞体或破坏马背跟随。
    private void ShowReaction()
    {
        bool flash = _active && _hitAge < _flashTime;
        if (flash) _flash.SetShaderParameter(F.FlashParameter, F.FlashOpacity * (D.Unit - _hitAge / _flashTime));
        float fade = _active && IsDefeated ? Mathf.SmoothStep(0, S.FadeTime, _hitAge) : 0;
        _unit.Visible = fade < D.Unit;
        foreach (var part in _parts)
        {
            part.MaterialOverlay = flash ? _flash : null;
            part.Transparency = fade;
        }
        _model.Transform = _rest;
        if (!_active || _hitAge >= _recoilTime || _axis.IsZeroApprox()) return;
        float angle = _lean * Mathf.Sin(Mathf.Pi * _hitAge / _recoilTime);
        var parentBasis = _model.GetParent<Node3D>().GlobalBasis.Orthonormalized();
        var rotation = new Basis(parentBasis.Inverse() * _axis, angle);
        var pivot = _mounted ? Vector3.Up * S.SeatHeight : Vector3.Zero;
        _model.Transform = new Transform3D(rotation * _rest.Basis, pivot + rotation * (_rest.Origin - pivot));
    }
}
