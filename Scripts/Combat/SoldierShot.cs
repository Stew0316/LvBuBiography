using Godot;
using A = LvBuBiography.SoldierAiSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 一名弓手复用一条飞行轨迹，飞行过程中不跟踪目标。
public partial class SoldierShot : Node3D
{
    public bool Flying { get; private set; }
    private Vector3 _start, _velocity;
    private float _time, _duration;
    private PhysicsRayQueryParameters3D _ray;
    private SoldierCombatant _shooter;
    private Godot.Collections.Array<Rid> _drillSkip;

    // 参照 effect 的箭矢亮边和尾迹配色，使用世界坐标独立于弓手的后续走位。
    internal static SoldierShot Create(SoldierCombatant shooter)
    {
        var shot = new SoldierShot { Name = A.ShotName, TopLevel = true, Visible = false };
        shooter.AddChild(shot);
        shot.AddStreak(A.ShotLength, A.ShotWidth, A.ShotColor, 0);
        shot.AddStreak(A.ShotLength * A.TailRatio, A.TailWidth, A.TailColor, A.ShotLength);
        shot._ray = PhysicsRayQueryParameters3D.Create(Vector3.Zero, Vector3.Up, D.GroundLayer | D.ActorLayer);
        var skip = new Godot.Collections.Array<Rid>();
        foreach (var ally in shooter.GetParent().GetParent<SoldierDisplay>().Combatants) skip.Add(ally.GetRid());
        shot._drillSkip = skip;
        shot._shooter = shooter;
        return shot;
    }

    // 让高亮主体和半透明尾迹沿飞行方向伸展。
    private void AddStreak(float length, float width, Color color, float offset)
    {
        var material = new StandardMaterial3D {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = color,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        AddChild(new MeshInstance3D {
            Mesh = new BoxMesh { Size = new Vector3(width, width, length), Material = material },
            Position = Vector3.Back * (offset + length * D.Half),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    // 每次发射更新友方排除列表，固定瞄准方向以便走位或闪避。
    internal void Launch(Vector3 start, Vector3 aim)
    {
        _ray.Exclude = _shooter.Battle?.FriendlyBodies(_shooter) ?? _drillSkip;
        _start = start;
        _duration = Mathf.Max(A.TravelStep, start.DistanceTo(aim)) / A.ShotSpeed;
        _velocity = (aim - start) / _duration;
        _time = 0;
        GlobalPosition = start;
        if (!_velocity.IsZeroApprox()) LookAt(aim);
        Flying = Visible = true;
    }

    // 扫描前后两帧之间的弧线段，地形、木桩和其他武将都能阻挡飞行物。
    internal Node3D Advance(float dt, out Vector3 direction)
    {
        _time += dt;
        float t = _time / _duration;
        Vector3 next = _start + _velocity * _time + Vector3.Up * (A.ShotRise * Mathf.Sin(Mathf.Pi * Mathf.Min(D.Unit, t)));
        direction = new Vector3(_velocity.X, 0, _velocity.Z).Normalized();
        _ray.From = GlobalPosition;
        _ray.To = next;
        using var collision = GetWorld3D().DirectSpaceState.IntersectRay(_ray);
        if (collision.Count > 0)
        {
            Cancel();
            return collision[AttackSettings.ColliderKey].AsGodotObject() is Node3D body ?
                AttackResolver.DamageTarget(body) : null;
        }
        if (GlobalPosition != next) LookAt(next);
        GlobalPosition = next;
        if (_time >= A.ArrowLife) Cancel();
        return null;
    }

    // 复位、切换武将或弓手退场时清掉残留投射物。
    internal void Cancel() => Flying = Visible = false;
}
