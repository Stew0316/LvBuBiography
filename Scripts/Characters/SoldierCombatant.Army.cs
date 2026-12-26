using Godot;
using A = LvBuBiography.SoldierAiSettings;
using C = LvBuBiography.ArmySettings;
using S = LvBuBiography.SoldierSettings;

namespace LvBuBiography;

public partial class SoldierCombatant
{
    public ArmySide Side { get; private set; }
    public Node3D Enemy { get; internal set; }
    internal ArmyBattle Battle => _group.Battle;
    internal A.Role Role => _profile.Role;
    private static readonly System.Collections.Generic.Dictionary<(A.Role, ArmySide), ShaderMaterial> SharedUniforms = new();
    private Transform3D _rank;
    private ShaderMaterial _uniform;
    private Material _originalCloth;
    private bool _capturedOriginalCloth;

    // 为单个模型改用按（兵种, 阵营）共享的布料着色器材质，减少重复材质实例。
    internal void Join(ArmySide side, Vector2 post)
    {
        Side = side;
        Enemy = null;
        if (!_capturedOriginalCloth)
        {
            _originalCloth = _model.MaterialOverride;
            _capturedOriginalCloth = true;
        }
        if (side == ArmySide.None)
        {
            _uniform = null;
            _model.MaterialOverride = _originalCloth;
            return;
        }
        bool red = side == ArmySide.Red;
        float sign = red ? S.Full : -S.Full;
        _rank = new Transform3D(new Basis(Vector3.Up, sign * Mathf.Pi * S.Half),
            new Vector3(-sign * post.X, 0, sign * post.Y));
        var key = (Role, side);
        if (!SharedUniforms.TryGetValue(key, out var uniform) || !GodotObject.IsInstanceValid(uniform))
        {
            if (_model.GetActiveMaterial(0) is not BaseMaterial3D material || material.AlbedoTexture == null) return;
            uniform = new ShaderMaterial { Shader = GD.Load<Shader>(C.UniformShader) };
            uniform.SetShaderParameter(C.Albedo, material.AlbedoTexture);
            uniform.SetShaderParameter(C.Dye, red ? C.RedCloth : C.BlueCloth);
            SharedUniforms[key] = uniform;
        }
        _uniform = uniform;
        _model.MaterialOverride = uniform;
    }

    // 混战按目标实际方位接敌，弓手保留射距，骑兵收招后往侧面拉开。
    private float PressEnemy(float dt, Vector3 toward)
    {
        float gap = Gap(toward);
        bool retreat = Ranged && gap < A.Retreat;
        _retreatTime = retreat ? _retreatTime + dt : 0;
        bool loop = _mounted && _wait > _profile.Interval - C.HorseBreak;
        Vector3 approach = toward.Normalized();
        if (loop) approach = (-approach).Rotated(Vector3.Up, Side == ArmySide.Red ? C.HorseFlank : -C.HorseFlank);
        float angle = Face(approach, dt, out var clearance);
        if (angle >= A.TurnTolerance && !clearance.IsZeroApprox()) return Walk(clearance, dt);
        if (angle > (_mounted ? SoldierGroupSettings.HorseTurn : A.AimTolerance)) return 0;
        float reach = _profile.Reach * (Ranged ? (EnvironmentDirector.Active?.ArcherRangeScale() ?? S.Full) : S.Full);
        if (!loop && _wait <= 0 && gap <= reach - A.StopTolerance && angle <= A.TurnTolerance &&
            (!retreat || _retreatTime >= A.RetreatTime) && BeginStrike()) return 0;
        if (retreat) return Walk(-approach, dt, true);
        if (loop || gap > _profile.Approach + A.StopTolerance) return Walk(approach, dt);
        if (Ranged && !AttackResolver.HasClearPath(this,GlobalPosition,_target,A.RayHeight))
            return Walk(Vector3.Up.Cross(approach), dt);
        return 0;
    }

    // 旧目标战败后取消未落下的攻击，已发射的箭仍按原轨迹飞行。
    private float FightArmy(float dt)
    {
        if (_shot is { Flying: true } && _shot.Advance(dt, out var incoming) is Node3D struck)
            DealDamage(struck, incoming);
        if (!GodotObject.IsInstanceValid(Enemy) || Enemy is SoldierCombatant { IsDefeated:true } or CharacterActor { IsDefeated:true } or CharacterActor { IsRecoveringFromFall:true })
            Enemy = null;
        if (_target != Enemy)
        {
            if (_striking) InterruptStrike();
            _target = Enemy;
        }
        _detourTime -= dt;
        _wait -= dt;
        _opening -= dt;
        float distance = 0;
        if (_target != null && !Battle.Over)
        {
            Vector3 toward = (AttackResolver.TargetOrigin(_target) - GlobalPosition).Slide(Vector3.Up);
            if (_striking) AdvanceAttack(dt, toward);
            else if (!Staggered)
            {
                var aside = _group.PlayerHorse?.PassageFor(GlobalPosition,HitRadius) ?? Vector3.Zero;
                if (!aside.IsZeroApprox()) distance = Walk(aside, dt);
                else if (_opening <= 0 && !toward.IsZeroApprox()) distance = PressEnemy(dt, toward);
            }
        }
        AnimateMotion(dt, distance);
        return Mathf.Abs(distance);
    }
}
