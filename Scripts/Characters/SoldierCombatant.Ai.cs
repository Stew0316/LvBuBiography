using Godot;
using A = LvBuBiography.SoldierAiSettings;
using S = LvBuBiography.SoldierSettings;

namespace LvBuBiography;

public partial class SoldierCombatant
{
    private A.Profile _profile;
    private Transform3D _home, _beforeView;
    private CharacterActor _target;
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
    private bool Ranged => _profile.Role == A.Role.Archer;

    // 复位时才返回初始站位，战斗中切换 AI 不瞬移士卒。
    private void ResetBrain()
    {
        _unit.Transform = _home;
        Attacks = Hits = 0;
        Travel = _detourTime = _detour = 0;
        StopFighting();
    }

    // 停战或换人时清除旧目标、出招和飞行物。
    internal void StopFighting()
    {
        _target = null;
        _opening = _profile.FirstMove;
        _wait = _swing = _retreatTime = 0;
        _striking = false;
        _shot?.Cancel();
        RestMotion();
    }

    // 近看保存交战位置与动作进度，返回后继续原来的回合。
    internal void Inspect(bool inspect, bool duel)
    {
        if (inspect)
        {
            _beforeView = _unit.Transform;
            _unit.Transform = _home;
            DisplayMotion(0, 0, 0);
        }
        else _unit.Transform = _beforeView;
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
        if (IsDefeated) _shot?.Cancel();
    }

    // 统一沿用玩家闪避、受击停顿、坐骑承伤与战败判定。
    private void DealDamage(Vector3 direction)
    {
        if (AttackResolver.ApplyHit(this, _target, _target, AttackKind.BasicAttack, _profile.Damage,
            direction, ImpactWeight.Light, stopAttacker: false)) Hits++;
    }

    // 扣除目标在接近方向上的半径，骑乘时按真实马身的侧面或前后端测量。
    private float Gap(Vector3 toward)
    {
        float reach = _target.Mount?.BodyReach(-toward) ?? _target.HitRadius;
        return toward.Length() - reach;
    }

    // 锁定本次起手朝向，近战只在命中帧复查距离、朝向和遮挡。
    private void AdvanceAttack(float dt, Vector3 toward)
    {
        float before = _swing;
        _swing += dt;
        if (before < _profile.Windup && _swing >= _profile.Windup)
        {
            Attacks++;
            if (Ranged)
            {
                _shot ??= SoldierShot.Create(this);
                _shot.Launch(ToGlobal(A.Release), _aim);
            }
            else if (Gap(toward) <= _profile.Reach &&
                GlobalBasis.Z.AngleTo(toward) <= Mathf.DegToRad(_profile.Arc) * S.Half &&
                AttackResolver.HasClearPath(this, GlobalPosition, _target, A.RayHeight))
                DealDamage(toward.Normalized());
        }
        if (_swing >= _profile.Windup + _profile.Recovery)
        {
            _striking = false;
            _wait = _profile.Interval;
        }
    }

    // 先做连续位移检查，再提交根节点姿态，外观和碰撞始终在同一处。
    private bool Step(Vector3 motion)
    {
        if (TestMove(GlobalTransform, motion, safeMargin: S.WalkClearance)) return false;
        _unit.GlobalPosition += motion;
        return true;
    }

    // 被木桩或其他士卒挡住时短暂记住绕行侧，减少左右交替抖动。
    private bool MoveAround(Vector3 motion)
    {
        if (Step(motion)) return true;
        float side = _detourTime > 0 ? _detour : (_profile.Role == A.Role.Spear ? -S.Full : S.Full);
        foreach (float angle in A.Detours)
        {
            if (!Step(motion.Rotated(Vector3.Up, angle * side)))
            {
                if (!Step(motion.Rotated(Vector3.Up, -angle * side))) continue;
                side = -side;
            }
            _detour = side;
            _detourTime = A.AvoidTime;
            return true;
        }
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

    // 弓手被逼近时先拉开距离，靠墙时限制后撤时间，近战则在冷却期间继续追击。
    private float Pursue(float dt, Vector3 toward)
    {
        float angle = Face(toward, dt, out var clearance);
        if (angle >= A.TurnTolerance && !clearance.IsZeroApprox()) return Walk(clearance, dt);
        float gap = Gap(toward);
        bool retreat = Ranged && gap < A.Retreat;
        _retreatTime = retreat ? _retreatTime + dt : 0;
        bool close = gap <= _profile.Approach + A.StopTolerance;
        bool ready = _wait <= 0 && angle < A.TurnTolerance && gap <= _profile.Reach &&
            (!retreat || _retreatTime >= A.RetreatTime);
        if (ready && (close || gap <= _profile.Reach - A.StopTolerance) &&
            AttackResolver.HasClearPath(this, GlobalPosition, _target, A.RayHeight))
        {
            _striking = true;
            _retreatTime = 0;
            _swing = 0;
            _aim = _target.CombatOrigin + Vector3.Up * _target.ContactHeight;
            return 0;
        }
        if (!retreat && close && !ready) return 0;
        if (angle > A.AimTolerance && !_mounted) return 0;
        Vector3 direction = toward.Normalized();
        if (retreat) direction = -direction;
        else if (close) direction = Vector3.Up.Cross(direction);
        else if (_mounted && angle > A.AimTolerance)
        {
            if (angle > Mathf.Pi * S.Half) return 0;
            direction = GlobalBasis.Z;
        }
        return Walk(direction, dt, retreat);
    }

    // 决策、在途投射物和表现共用演武场时钟，返回实际行程驱动马的步态。
    internal float Fight(float dt, CharacterActor player)
    {
        if (!_active || IsDefeated) return 0;
        if (player == null || player.IsDefeated || player.IsRecoveringFromFall)
        {
            if (_target != null) StopFighting();
            return 0;
        }
        if (_target != player)
        {
            StopFighting();
            _target = player;
        }
        Vector3 toward = player.CombatOrigin - GlobalPosition;
        toward.Y = 0;
        if (_shot is { Flying: true } && _shot.Advance(dt, player, out var incoming)) DealDamage(incoming);
        _detourTime -= dt;
        _wait -= dt;
        _opening -= dt;
        float distance = 0;
        if (_striking) AdvanceAttack(dt, toward);
        else if (_opening <= 0 && _hitAge >= _recoilTime && toward.Length() <= A.AggroRange && !toward.IsZeroApprox())
            distance = Pursue(dt, toward);
        AnimateMotion(dt, distance);
        return Mathf.Abs(distance);
    }
}
