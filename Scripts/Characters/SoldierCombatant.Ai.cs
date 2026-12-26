using Godot;
using G = LvBuBiography.SoldierGroupSettings;
using A = LvBuBiography.SoldierAiSettings;
using S = LvBuBiography.SoldierSettings;

namespace LvBuBiography;

public partial class SoldierCombatant
{
    private A.Profile _profile;
    private Transform3D _home, _beforeView, _spawn;
    private SoldierDisplay _group;
    private float _bearing, _orbit, _entryTime, _retry;
    public bool InFront { get; internal set; }
    internal float Bearing => _bearing;
    internal bool CanEnter => !Ranged && !IsDefeated && !Staggered && _wait <= 0 && _retry <= 0;
    public bool Busy => _striking || _shot is { Flying: true };
    public string SoldierRole => _profile.Role.ToString();
    private Node3D _target;
    private float _opening, _wait, _swing, _detour, _detourTime, _retreatTime;
    private bool _striking;
    private Vector3 _aim;
    private SoldierShot _shot;
    private KinematicCollision3D _turnCollision;
    public bool IsWindingUp => _striking && _swing < _profile.Windup;
    public int Attacks { get; private set; }
    public int Hits { get; private set; }
    public float Travel { get; private set; }
    public float WindupRatio => IsWindingUp ? _swing / _profile.Windup : 0;
    internal bool Ranged => _profile.Role == A.Role.Archer;

    // 复位时重排站位，被动陪练的弓手、骑兵站在步卒外侧，切换 AI 时保留原地。
    private void ResetBrain(bool activeGroup, bool original)
    {
        _unit.Transform = Battle != null ? _rank : activeGroup || !original ? _spawn : _home;
        if (Battle == null && !activeGroup && !original)
        {
            float radius = _mounted ? G.DrillRiderRadius : Ranged ? G.DrillArcherRadius : G.DrillRadius;
            _unit.Position = Vector3.Back.Rotated(Vector3.Up, _bearing) * radius;
        }
        _orbit = _bearing;
        Attacks = Hits = 0;
        Travel = _detourTime = _detour = 0;
        StopFighting();
    }

    // 停战或换人时清除旧目标、出招和飞行物。
    internal void StopFighting()
    {
        InFront = false;
        _entryTime = _retry = 0;
        _target = Enemy = null;
        _opening = Battle == null ? _profile.FirstMove : ArmySettings.SoldierWindup + _profile.FirstMove * ArmySettings.Stagger;
        _wait = _swing = _retreatTime = 0;
        _striking = false;
        _shot?.Cancel();
        RestMotion();
    }

    // 近看改用原始贴图，返回后恢复阵营色、交战位置与动作进度。
    internal void Inspect(bool inspect, bool duel)
    {
        if (inspect)
        {
            if (Battle != null) _model.MaterialOverride = _originalCloth;
            _beforeView = _unit.Transform;
            _unit.Transform = _home;
            DisplayMotion(0, 0, 0);
        }
        else
        {
            _unit.Transform = _beforeView;
            if (_uniform != null && Battle != null) _model.MaterialOverride = _uniform;
        }
        SetActive(!inspect && !duel);
        if (!inspect) ApplyMotion();
        if (_shot != null) _shot.Visible = !inspect && !duel && _shot.Flying;
    }

    // 受击时取消尚未完成的招式，已经离手的箭继续飞行。
    private void InterruptStrike()
    {
        _striking = false;
        _wait = Mathf.Max(_wait, A.DelayAfterHit);
        RestMotion();
    }

    // 统一沿用玩家闪避、受击停顿、坐骑承伤与战败判定。
    private void DealDamage(Node3D defender, Vector3 direction)
    {
        if (defender is IAttackTarget target && AttackResolver.ApplyHit(this, defender, target, AttackKind.BasicAttack, _profile.Damage,
            direction, ImpactWeight.Light, stopAttacker: false)) Hits++;
    }

    // 扣除目标在接近方向上的半径，骑乘时按真实马身的侧面或前后端测量。
    private float Gap(Vector3 toward)
    {
        float reach = (_target as CharacterActor)?.Mount?.BodyReach(-toward) ?? ((IAttackTarget)_target).HitRadius;
        return toward.Length() - reach;
    }

    // 出手帧就预留收招与冷却，防止击杀、换目标或中途受击让普攻提前恢复。
    private void AdvanceAttack(float dt, Vector3 toward)
    {
        float before = _swing;
        _swing += dt;
        if (before < _profile.Windup && _swing >= _profile.Windup)
        {
            Attacks++;
            float archerCdScale = Ranged ? (EnvironmentDirector.Active?.ArcherCooldownScale() ?? S.Full) : S.Full;
            _wait = (_profile.Recovery + _profile.Interval) * archerCdScale;
            if (Ranged)
            {
                _shot ??= SoldierShot.Create(this);
                _shot.Launch(ToGlobal(A.Release), _aim);
            }
            else if (Gap(toward) <= _profile.Reach &&
                GlobalBasis.Z.AngleTo(toward) <= Mathf.DegToRad(_profile.Arc) * S.Half &&
                AttackResolver.HasClearPath(this, GlobalPosition, _target, A.RayHeight))
                DealDamage(_target, toward.Normalized());
        }
        if (_swing >= _profile.Windup + _profile.Recovery)
        {
            _striking = false;
            float archerCdScale = Ranged ? (EnvironmentDirector.Active?.ArcherCooldownScale() ?? S.Full) : S.Full;
            _wait = _profile.Interval * archerCdScale;
        }
    }

    // 先做连续位移检查，再提交根节点姿态，外观和碰撞始终在同一处。
    private bool Step(Vector3 motion)
    {
        if (TestMove(GlobalTransform, motion, safeMargin: S.WalkClearance)) return false;
        _unit.GlobalPosition += motion;
        return true;
    }

    private int _detourCursor;

    // 被木桩或其他士卒挡住时短暂记住绕行侧，并限制单帧绕行探测次数避免多兵种高密度扫掠尖峰。
    private bool MoveAround(Vector3 motion)
    {
        if (Step(motion)) return true;
        float side = _detourTime > 0 ? _detour : (_profile.Role == A.Role.Spear ? -S.Full : S.Full);
        int probes = Mathf.Min(2, A.Detours.Length);
        for (int p = 0; p < probes; p++)
        {
            float angle = A.Detours[(_detourCursor + p) % A.Detours.Length];
            if (!Step(motion.Rotated(Vector3.Up, angle * side)))
            {
                if (!Step(motion.Rotated(Vector3.Up, -angle * side))) continue;
                side = -side;
            }
            _detour = side;
            _detourTime = A.AvoidTime;
            _detourCursor = (_detourCursor + p) % A.Detours.Length;
            return true;
        }
        _detourCursor = (_detourCursor + 1) % A.Detours.Length;
        return false;
    }

    // 马身转向受阻时返回接触面的法线，先挪出转弯空间。
    private float Face(Vector3 toward, float dt, out Vector3 clearance)
    {
        clearance = Vector3.Zero;
        float yaw = _unit.GlobalRotation.Y;
        float target = Mathf.Atan2(toward.X, toward.Z);
        float next = Mathf.RotateToward(yaw, target, _profile.Turn * dt);
        var pose = new Transform3D(new Basis(Vector3.Up, next), GlobalPosition);
        if (_mounted && TestMove(pose, Vector3.Zero, _turnCollision ??= new KinematicCollision3D(),
            safeMargin: S.WalkClearance, recoveryAsCollision: true))
            clearance = _turnCollision.GetNormal().Slide(Vector3.Up).Normalized();
        else _unit.GlobalTransform = pose;
        return Mathf.Abs(Mathf.AngleDifference(_unit.GlobalRotation.Y, target));
    }

    // 只按实际通过碰撞检测的距离累计路程，后退时反向播放步态。
    private float Walk(Vector3 direction, float dt, bool retreat = false)
    {
        float speed = _profile.Speed * (retreat ? A.RetreatSpeed : S.Full);
        float length = Mathf.Min(dt * speed, A.TravelStep);
        if (!MoveAround(direction * length)) return 0;
        Travel += length;
        return retreat ? -length : length;
    }

    // 以武将为圆心分配近、中、远三层站位，靠墙时将目标收回场内。
    private Vector3 PostOffset(float radius, float angle)
    {
        var player = (CharacterActor)_target;
        Vector3 center = player.CombatOrigin.Slide(Vector3.Up);
        Vector3 outward = Vector3.Back.Rotated(Vector3.Up, angle);
        float support = player.Mount?.BodyReach(outward) ?? player.HitRadius;
        Vector3 post = center + outward * (radius + support);
        Vector4 bounds = _group.ArenaBounds;
        post.X = Mathf.Clamp(post.X, bounds.X + G.OuterMargin, bounds.Y - G.OuterMargin);
        post.Z = Mathf.Clamp(post.Z, bounds.Z + G.OuterMargin, bounds.W - G.OuterMargin);
        return post - GlobalPosition.Slide(Vector3.Up);
    }

    // 获得队伍出手名额才启动攻击，未获准时保持原冷却进度。
    private bool BeginStrike()
    {
        if (!AttackResolver.HasClearPath(this, GlobalPosition, _target, A.RayHeight) || !_group.TryBegin(this))
            return false;
        _striking = true;
        _retreatTime = 0;
        _swing = 0;
        float height = (_target as CharacterActor)?.ContactHeight ?? ArmySettings.FootContact;
        _aim = AttackResolver.TargetOrigin(_target) + Vector3.Up * height;
        return true;
    }

    // 到达超时、遭到打断或收招后交还近身位置，下一位从外圈补上。
    internal void RotateFront(float dt)
    {
        _retry -= dt;
        if (!InFront) return;
        _entryTime += dt;
        if (_striking || (CanEnter && _entryTime < G.EntryTime)) return;
        if (_entryTime >= G.EntryTime) _retry = G.RetryTime;
        _entryTime = 0;
        InFront = false;
    }

    // 近战沿空位围拢，弓手保持射距，骑兵收招后从侧面拉开再接近。
    private float Pursue(float dt, Vector3 toward)
    {
        float gap = Gap(toward);
        bool retreat = Ranged && gap < A.Retreat;
        _retreatTime = retreat ? _retreatTime + dt : 0;
        _orbit += dt * G.OrbitSpeed;
        float bearing = _bearing + Mathf.Sin(_orbit) * G.Sidestep;
        bool waiting = !Ranged && !InFront;
        bool loop = _mounted && waiting && _wait > _profile.Interval - G.RepositionTime;
        float radius = !waiting ? _profile.Approach : _mounted ? _profile.Approach + G.RiderLoop :
            G.WaitRadius + (_profile.Role == A.Role.Spear ? G.SpearSpacing : 0);
        if (loop) bearing += G.RiderArc;
        var offset = PostOffset(radius, bearing);
        float distance = offset.Length();
        float effectiveReach = Ranged ? _profile.Reach * (EnvironmentDirector.Active?.ArcherRangeScale() ?? S.Full) : _profile.Reach;
        bool inReach = gap <= effectiveReach - A.StopTolerance;
        bool onSide = (-toward).AngleTo(Vector3.Back.Rotated(Vector3.Up, bearing)) < G.AimSlack;
        bool ready = !waiting && inReach && _wait <= 0 && (!retreat || _retreatTime >= A.RetreatTime);
        bool flanking = !Ranged && !onSide && distance > G.PostMargin && !inReach;
        Vector3 heading = _mounted && (waiting || !inReach) && distance > G.PostMargin ? offset : toward;
        float angle = Face(heading, dt, out var clearance);
        if (angle >= A.TurnTolerance && !clearance.IsZeroApprox()) return Walk(clearance, dt);
        if (ready && !flanking && angle < A.TurnTolerance && BeginStrike()) return 0;
        if (retreat) return Walk(-toward.Normalized(), dt, true);
        if (distance <= G.PostMargin && (inReach || waiting)) return 0;
        if (_mounted && angle > G.HorseTurn) return 0;
        var direction = distance > G.PostMargin ? offset.Normalized() : toward.Normalized();
        if (flanking && gap < radius + G.WaitingGap)
        {
            var side = Vector3.Up.Cross(toward).Normalized();
            direction = side.Dot(offset) > 0 ? side : -side;
        }
        return Walk(direction, dt, !_mounted && direction.Dot(toward) < 0);
    }

    // 决策、在途投射物和表现共用演武场时钟，返回实际行程驱动马的步态。
    internal float Fight(float dt, CharacterActor player)
    {
        if (!_active) return 0;
        if (IsDefeated)
        {
            if (_shot is { Flying: true } && _shot.Advance(dt, out var dyingDir) is Node3D dyingStruck)
                DealDamage(dyingStruck, dyingDir);
            return 0;
        }
        if (Battle != null) return FightArmy(dt);
        if (_shot is { Flying: true } && _shot.Advance(dt, out var incoming) is Node3D struck)
            DealDamage(struck, incoming);
        if (!GodotObject.IsInstanceValid(player) || player.IsDefeated || player.IsRecoveringFromFall)
        {
            if (_target != null) StopFighting();
            return 0;
        }
        if (_target != player)
        {
            if (_target != null) StopFighting();
            _target = player;
        }
        Vector3 toward = player.CombatOrigin - GlobalPosition;
        toward.Y = 0;
        _detourTime -= dt;
        _wait -= dt;
        _opening -= dt;
        float distance = 0;
        if (_striking) AdvanceAttack(dt, toward);
        else if (!Staggered)
        {
            Vector3 aside = _group.PlayerHorse?.PassageFor(GlobalPosition, HitRadius) ?? Vector3.Zero;
            if (!aside.IsZeroApprox()) distance = Walk(aside, dt);
            else if (_opening <= 0 && toward.Length() <= A.AggroRange * (EnvironmentDirector.Active?.EnemySightMultiplier(GlobalPosition) ?? S.Full) && !toward.IsZeroApprox())
                distance = Pursue(dt, toward);
        }
        AnimateMotion(dt, distance);
        return Mathf.Abs(distance);
    }
}
