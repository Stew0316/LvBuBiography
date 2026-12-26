using Godot;
using System.Collections.Generic;
using C = LvBuBiography.MartialSkillFxSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// Uses the tapered sweep/inner echo from effect/src/fx/melee/spin-slash.js
// and directional streaks from effect/src/fx/moves/dash-strike.js as visual references.
public partial class MartialSkillFx : Node3D
{
    private record Streak(Vector3 From, Vector3 To, Vector3 Right, float Born);
    private readonly List<Streak> _streaks = new();
    private readonly ImmediateMesh _mesh = new();
    private StandardMaterial3D _material;
    private float _clock, _sweepBorn = -C.Life, _sweepHeading, _sweepRadius, _sweepAngle, _sweepStart;
    private Vector3 _sweepCenter, _lastDash;
    private bool _dashing, _hasGeometry;

    // 初始化武技特效的即时网格与叠加发光材质。
    public override void _Ready()
    {
        TopLevel = true;
        GlobalTransform = Transform3D.Identity;
        _material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            EmissionEnabled = true, Emission = C.EmissionTint,
            EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply,
            EmissionEnergyMultiplier = C.Emission
        };
        AddChild(new MeshInstance3D { Mesh = _mesh, MaterialOverride = _material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    // 清空横扫与突刺武技的残影条带及特效网格。
    public void Clear()
    {
        _streaks.Clear();_dashing = false;_sweepBorn = _clock - C.Life;
        _mesh.ClearSurfaces();
        _hasGeometry = false;
    }

    // 根据角色当前武技阶段推进横扫弧光与突刺速度线并重绘。
    public void Advance(float delta, CharacterActor actor)
    {
        _clock += delta;
        var skill = actor.ActiveSkill;
        bool isSweep = skill != null && (skill.Id == LvBuSkillSettings.SweepId ||
            skill.Id == HeavyAttackSettings.DeriveSweepId || skill.Id == HeavyAttackSettings.SpinSweepId);
        if (isSweep && actor.ActionPhase >= skill.TrailStartPhase && actor.ActionPhase <= skill.TrailEndPhase)
        {
            float progress = Mathf.Clamp((actor.ActionPhase - skill.TrailStartPhase) / (skill.TrailEndPhase - skill.TrailStartPhase), 0, D.Unit);
            _sweepCenter = actor.GlobalPosition + Vector3.Up * C.Height;
            _sweepHeading = actor.Heading;
            _sweepRadius = skill.HitRange;
            _sweepStart = -Mathf.DegToRad(skill.HitArcDegrees) * D.Half;
            _sweepAngle = Mathf.Lerp(_sweepStart, -_sweepStart, progress);
            _sweepBorn = _clock;
        }
        bool dash = skill?.Id == LvBuSkillSettings.DashId && !actor.IsMountedRecovering && actor.ActionPhase >= skill.AdvanceStartPhase && actor.ActionPhase <= skill.AdvanceEndPhase;
        if (dash)
        {
            Vector3 position = actor.CombatOrigin + Vector3.Up * C.Height;
            if (_dashing && position.DistanceTo(_lastDash) >= C.DashMinTravel)
            {
                Vector3 right = Vector3.Right.Rotated(Vector3.Up, actor.Heading);
                _streaks.Add(new(_lastDash, position, right, _clock));
                if (_streaks.Count > C.MaxTrails) _streaks.RemoveAt(0);
            }
            _lastDash = position;
        }
        _dashing = dash;
        _streaks.RemoveAll(streak => _clock - streak.Born >= C.Life);
        Draw(actor, dash);
    }

    // 绘制横扫主副弧光、突刺速度线与锋尖闪光（空闲时跳过无效清除）。
    private void Draw(CharacterActor actor, bool dash)
    {
        float fade = Mathf.Clamp(D.Unit - (_clock - _sweepBorn) / C.Life, 0, D.Unit);
        if (fade <= 0 && _streaks.Count == 0 && !dash)
        {
            if (_hasGeometry) { _mesh.ClearSurfaces(); _hasGeometry = false; }
            return;
        }
        _mesh.ClearSurfaces();
        _hasGeometry = true;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles, _material);
        if (fade > 0)
        {
            Arc(_sweepRadius, C.SweepWidth, new Color(C.Sweep, fade * C.BodyOpacity));
            Arc(_sweepRadius, C.CoreWidth, new Color(C.Core, fade));
            Arc(_sweepRadius * C.EchoScale, C.SweepWidth * D.Half, new Color(C.Sweep, fade * C.EchoOpacity));
        }
        foreach (var streak in _streaks)
        {
            float alpha = D.Unit - (_clock - streak.Born) / C.Life;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 offset = streak.Right * C.DashHalfWidth * side;
                Vector3 width = Vector3.Up * C.DashWidth;
                Quad(streak.From + offset, streak.To + offset, streak.To + offset + width, streak.From + offset + width, new Color(C.Dash, alpha));
            }
        }
        if (dash)
        {
            Vector3 tip = actor.BladeTip;
            Vector3 forward = Vector3.Back.Rotated(Vector3.Up, actor.Heading);
            Vector3 right = Vector3.Up.Cross(forward) * C.DashTipWidth;
            Quad(tip - forward * C.DashTipLength, tip + right, tip + forward * C.DashTipLength, tip - right, C.Core);
        }
        _mesh.SurfaceEnd();
    }

    // 按当前横扫进度绘制两端渐细的扇形刀光弧带。
    private void Arc(float radius, float width, Color color)
    {
        float start = Mathf.Max(_sweepStart, _sweepAngle - Mathf.DegToRad(C.TailDegrees));
        for (int i = 0; i < C.Segments; i++)
        {
            float u = (float)i / C.Segments, v = (float)(i + 1) / C.Segments;
            float a = Mathf.Lerp(start, _sweepAngle, u) + _sweepHeading;
            float b = Mathf.Lerp(start, _sweepAngle, v) + _sweepHeading;
            Vector3 pa = Vector3.Back.Rotated(Vector3.Up, a), pb = Vector3.Back.Rotated(Vector3.Up, b);
            float wa = width * Mathf.Sin(Mathf.Pi * u), wb = width * Mathf.Sin(Mathf.Pi * v);
            Quad(_sweepCenter + pa * radius, _sweepCenter + pb * radius,
                _sweepCenter + pb * (radius - wb), _sweepCenter + pa * (radius - wa), color);
        }
    }

    // 向武技即时网格写入一个彩色四边形（委托共享特效网格工具）。
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        => VfxMeshBuilder.Quad(_mesh, a, b, c, d, color);
}
