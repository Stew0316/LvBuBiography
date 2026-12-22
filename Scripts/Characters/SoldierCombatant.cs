using Godot;
using G = LvBuBiography.SoldierGroupSettings;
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
    public Vector3 BarAnchor => _mounted ? _model.GlobalPosition + Vector3.Up * S.BarHeight :
        GlobalPosition + Vector3.Up * (S.BarHeight + _height - _tilt * G.BodyCenter);
    internal System.Func<CharacterActor> ControlledActor { get; set; }

    private Node3D _unit;
    private MeshInstance3D _model;
    private MeshInstance3D[] _parts;
    private Transform3D _rest;
    private ShaderMaterial _flash;
    private bool _mounted, _active;
    private float _previousRatio, _hitAge, _flashTime, _recoilTime, _lean;
    private Vector3 _axis, _push;
    private float _age, _duration, _stun, _height, _tilt, _spawnDistance;
    private bool _fall;
    public bool VisionHidden { get; private set; }
    public bool Staggered => _age < _stun;
    public bool Airborne => _fall && _age < G.LaunchTime;
    public bool Down => _fall && !Airborne && _age < G.LaunchTime + G.FallHold;
    private float FadeStart => _fall ? G.LaunchTime + G.DefeatHold : _recoilTime;

    // 绑定兵种动作与碰撞体，骑乘时同时覆盖马身与上方骑手。
    internal void Bind(MeshInstance3D model, int index, SoldierDisplay group)
    {
        _unit = GetParent<Node3D>();
        _model = model;
        _rest = model.Transform;
        _group = group;
        var post = G.Posts[index];
        _profile = A.Profiles[(int)post.Role];
        _bearing = Mathf.DegToRad(post.Angle);
        _spawnDistance = post.Distance;
        UpdateSpawnOrigin(group.FormationOrigin);
        bool mounted = _mounted = post.Role == A.Role.Rider;
        _home = _unit.Transform;
        _parts = SoldierDisplay.Parts<MeshInstance3D>(_unit).ToArray();
        MaxHealth = S.Health[(int)post.Role];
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

    // 按当前场景配置的编队中心点更新该士卒的出生位置与朝向。
    internal void UpdateSpawnOrigin(Vector3 originPoint)
    {
        Vector3 origin = originPoint.Slide(Vector3.Up);
        _spawn = new Transform3D(new Basis(Vector3.Up, _bearing + Mathf.Pi),
            origin + Vector3.Back.Rotated(Vector3.Up, _bearing) * _spawnDistance);
    }

    // 复位生命值、位置、进攻节奏和受击状态。
    internal void ResetUnit(bool active, bool activeGroup, bool original)
    {
        Position = Vector3.Zero;
        Health = MaxHealth;
        _previousRatio = D.Unit;
        _hitAge = _flashTime = _recoilTime = 0;
        _age = _duration = _stun = _height = _tilt = 0;
        _fall = false;
        ResetBrain(activeGroup, original);
        SetActive(active);
    }

    // 近看时展示原始模型，离开后延续之前的伤势和退场进度。
    internal void SetActive(bool active)
    {
        _active = active;
        bool solid = active && !IsDefeated;
        CollisionLayer = solid ? D.ActorLayer | AttackSettings.TargetLayer : 0;
        CollisionMask = solid ? D.ActorLayer | D.GroundLayer : active && _age < _duration ? D.GroundLayer : 0;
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

    // 混战中接收敌方武将和士卒的命中，围攻中仅接收玩家攻击。
    public bool ReceiveHit(DamageInfo hit)
    {
        if (!_active || IsDefeated || hit.Damage <= 0) return false;
        if (Battle?.Over == true) return false;
        if (hit.Attacker != null && (Battle != null ? !ArmyBattle.CanHit(hit.Attacker,this) :
            ControlledActor != null && hit.Attacker != ControlledActor())) return false;
        _previousRatio = LossRatio;
        Health = Mathf.Max(0, Health - hit.Damage);
        InterruptStrike();
        _hitAge = 0;
        bool heavy = hit.Weight == ImpactWeight.Heavy || hit.Reaction == HitReaction.ComboFinish ||
            (hit.Attacker is CharacterActor actor && actor.ActiveSkill?.Id == LvBuSkillSettings.SweepId);
        _flashTime = heavy ? F.HeavyFlash : F.LightFlash;
        if (!_fall || !Staggered)
        {
            Vector3 push = (hit.Knockback?.Direction ?? hit.Direction).Slide(Vector3.Up).Normalized();
            StartReaction(push, heavy || IsDefeated, hit.Knockback?.Distance);
        }
        if (IsDefeated)
        {
            CollisionLayer = 0;
            CollisionMask = _age < _duration ? D.GroundLayer : 0;
        }
        ShowReaction();
        return true;
    }

    // 小跑擦碰只推开步卒，不产生伤害与连击。
    internal bool Nudge(CharacterActor rider, Vector3 push)
    {
        if (!_active || _mounted || IsDefeated || Staggered || rider != ControlledActor?.Invoke() || !ArmyBattle.CanHit(rider,this)) return false;
        InterruptStrike();
        StartReaction(push.Normalized(), false, Mathf.Max(G.TrotClearance, push.Length()));
        _stun = _duration = G.TrotTime;
        return true;
    }

    // 轻击短退，重击抛飞步卒，骑兵连人带马后退并保持骑手贴鞍。
    private void StartReaction(Vector3 direction, bool heavy, float? distance)
    {
        if (direction.IsZeroApprox()) direction = -GlobalBasis.Z;
        _fall = heavy && !_mounted;
        _age = _height = _tilt = 0;
        _duration = !heavy ? G.LightTime : _mounted ? G.RiderSlideTime : G.LaunchTime;
        _stun = !heavy ? G.LightStun : _mounted ? G.RiderStun : G.LaunchTime + G.FallHold + G.RiseTime;
        float travel = distance ?? (!heavy ? G.LightPush : _mounted ? G.RiderPush : G.LaunchDistance);
        _push = direction * travel;
        _recoilTime = heavy ? F.HeavyRecoil : F.LightRecoil;
        _lean = Mathf.DegToRad(heavy ? G.RiderLean : F.LightLeanDegrees);
        _axis = Vector3.Up.Cross(direction).Normalized();
    }

    // 分帧检查退路，碰墙时停止水平位移，抛物线与倒地动作继续。
    private void AdvancePush(float previous)
    {
        float before = Mathf.Min(D.Unit, previous / _duration);
        float after = Mathf.Min(D.Unit, _age / _duration);
        float progress = _fall ? after - before : (after - before) * (D.Unit + D.Unit - before - after);
        var motion = _push * progress;
        if (!motion.IsZeroApprox() && !Step(motion)) _push = Vector3.Zero;
        if (IsDefeated && after >= D.Unit) CollisionMask = 0;
        if (_fall && after >= D.Unit) _group.Land(GlobalPosition, _axis.Cross(Vector3.Up));
    }

    // 受击和退场共享演武场时钟，倒地期间仍可被追击。
    internal void AdvanceReaction(float dt)
    {
        if (!_active || dt <= 0) return;
        float finish = IsDefeated ? FadeStart + S.FadeTime : _stun;
        if (_age >= finish && (_flashTime <= 0 || _hitAge >= S.LossHold + S.LossDrain)) return;
        float previous = _age;
        _age += dt;
        _hitAge += dt;
        if (previous < _duration) AdvancePush(previous);
        ShowReaction();
    }

    // 供方案 A 战争阴影系统控制视野外未惊动士卒的显隐，不影响碰撞与逻辑状态。
    internal void SetVisionHidden(bool hidden)
    {
        if (VisionHidden == hidden) return;
        VisionHidden = hidden;
        if (_unit != null && _active && !IsDefeated)
            _unit.Visible = !hidden;
    }

    // 以躯干中心控制翻倒、落地回弹和起身，马背只允许上半身后仰。
    private void ShowReaction()
    {
        bool flash = _active && _hitAge < _flashTime;
        if (flash) _flash.SetShaderParameter(F.FlashParameter, F.FlashOpacity * (D.Unit - _hitAge / _flashTime));
        float fade = _active && IsDefeated ? Mathf.SmoothStep(FadeStart, FadeStart + S.FadeTime, _age) : 0;
        _unit.Visible = !VisionHidden && fade < D.Unit;
        foreach (var part in _parts)
        {
            part.MaterialOverlay = flash ? _flash : null;
            part.Transparency = fade;
        }
        _model.Transform = _rest;
        _height = _tilt = 0;
        if (!_active || _axis.IsZeroApprox()) return;
        float angle;
        if (_fall)
        {
            float t = Mathf.Min(D.Unit, _age / G.LaunchTime);
            float bounce = Mathf.Clamp((_age - G.LaunchTime) / G.BounceTime, 0, D.Unit);
            float rise = IsDefeated ? 0 : Mathf.SmoothStep(G.LaunchTime + G.FallHold, _stun, _age);
            _tilt = Mathf.SmoothStep(0, D.Unit, t) * (D.Unit - rise);
            float arc = (t / S.Half) * ((D.Unit - t) / S.Half);
            _height = G.LaunchHeight * arc + Mathf.Sin(bounce * Mathf.Pi) * G.LandingBounce;
            angle = Mathf.DegToRad(G.FallAngle) * _tilt;
        }
        else
        {
            if (_age >= _recoilTime) return;
            angle = _lean * Mathf.Sin(Mathf.Pi * _age / _recoilTime);
        }
        var frame = _model.GetParent<Node3D>().GlobalBasis.Orthonormalized();
        var rotation = new Basis(frame.Inverse() * _axis, angle);
        var pivot = Vector3.Up * (_mounted ? S.SeatHeight : G.BodyCenter);
        var origin = pivot + rotation * (_rest.Origin - pivot);
        origin.Y += _height - (D.Unit - Mathf.Cos(angle)) * (G.BodyCenter - G.BodyLift) * _tilt;
        _model.Transform = new Transform3D(rotation * _rest.Basis, origin);
    }
}
