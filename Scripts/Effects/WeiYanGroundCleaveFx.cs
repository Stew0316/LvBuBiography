using Godot;
using C = LvBuBiography.WeiYanGroundCleaveSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// Ground cracks, a low shock front and dust follow effect/src/fx/impacts/ground-slam.js.
public partial class WeiYanGroundCleaveFx : Node3D
{
    private readonly ImmediateMesh _mesh = new();
    private AudioStreamPlayer3D _sound;
    private AudioStream _chargeSound, _impactSound;
    private Vector3 _origin;
    private float _heading, _range, _arc, _age;
    private bool _active, _struck, _hasGeometry;

    // 初始化魏延裂地斩特效网格与音效节点（复用共享透明材质）。
    public override void _Ready()
    {
        TopLevel = true; GlobalTransform = Transform3D.Identity;
        AddChild(new MeshInstance3D { Mesh = _mesh, MaterialOverride = VfxMeshBuilder.SharedMixMaterial, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _sound = AudioUtils.CreateCombatPlayer3D(this);
        _chargeSound = AudioUtils.LoadCached(C.ChargeSound); _impactSound = AudioUtils.LoadCached(C.ImpactSound);
    }

    // 启动裂地斩蓄力预警扇区并播放蓄力音效。
    public void Start(CharacterActor actor, CharacterSkillDefinition skill)
    {
        if (skill.Id != WeiYanSkillSettings.GroundCleaveId) return;
        _origin = actor.GlobalPosition + Vector3.Up * C.GroundHeight;
        _heading = actor.Heading; _range = skill.HitRange; _arc = Mathf.DegToRad(skill.HitArcDegrees);
        _active = true; _struck = false; _age = 0;
        _sound.Position = _origin; _sound.Stream = _chargeSound; _sound.Play();
    }

    // 切换裂地斩至砸地冲击阶段并播放重击音效。
    public void Strike()
    {
        if (!_active || _struck) return;
        _struck = true; _age = 0;
        _sound.Stream = _impactSound; _sound.Play();
    }

    // 暂停或恢复裂地斩音效播放。
    public void SetAudioPaused(bool paused) { if (_sound != null) _sound.StreamPaused = paused; }

    // 中断裂地斩特效并清空网格与音效。
    public void Cancel() { _active = false; _mesh.ClearSurfaces(); _hasGeometry = false; _sound?.Stop(); }

    // 按蓄力与砸地阶段推进并绘制预警扇区、地裂、烟尘与刀光（空闲时跳过无效清除）。
    public void Advance(float delta, CharacterActor actor)
    {
        if (!_active)
        {
            if (_hasGeometry) { _mesh.ClearSurfaces(); _hasGeometry = false; }
            return;
        }
        if (_struck)
        {
            _age += delta;
            if (_age >= C.ImpactLife)
            {
                _active = false;
                if (_hasGeometry) { _mesh.ClearSurfaces(); _hasGeometry = false; }
                return;
            }
        }
        else if (actor.ActiveSkill?.Id != WeiYanSkillSettings.GroundCleaveId) { Cancel(); return; }
        _mesh.ClearSurfaces();
        _hasGeometry = true;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        if (!_struck)
        {
            float charge = Mathf.Clamp(actor.ActionPhase / actor.ActiveSkill.ImpactPhase, 0, D.Unit);
            float pulse = C.WarningOpacity + C.WarningPulse * charge * (D.Unit + Mathf.Sin(charge * C.PulseRate));
            Arc(_range, _range, new Color(C.Warning, pulse));
            Arc(_range, C.BoundaryWidth, new Color(C.Warning, D.Half + charge * D.Half));
            Vector3 left = Forward(-_arc * D.Half), right = Forward(_arc * D.Half);
            Line(_origin, _origin + left * _range, C.BoundaryWidth, C.Warning);
            Line(_origin, _origin + right * _range, C.BoundaryWidth, C.Warning);
            var camera = GetViewport().GetCamera3D();
            Vector3 x = camera?.GlobalBasis.X ?? Vector3.Right, y = camera?.GlobalBasis.Y ?? Vector3.Up;
            Vector3 tip = actor.BladeTip;
            float size = C.ChargeGlowSize + C.ChargeGlowGrowth * charge;
            Quad(tip - x * size, tip + y * size, tip + x * size, tip - y * size, new Color(C.Core, charge));
        }
        else
        {
            float t = _age / C.ImpactLife, fade = D.Unit - t;
            Arc(_range * Mathf.Sqrt(t), C.ShockWidth * fade, new Color(C.Warning, fade));
            for (int i = 0; i < C.Cracks; i++)
            {
                float spread = ((float)i / (C.Cracks - D.Unit) - D.Half) * _arc;
                Vector3 ray = Forward(spread), side = Vector3.Up.Cross(ray);
                Vector3 middle = _origin + ray * _range * C.CrackMidpoint + side * C.CrackSideOffset;
                Line(_origin, middle, C.CrackWidth * fade, new Color(C.Crack, fade));
                Line(middle, _origin + ray * _range, C.CrackWidth * fade * D.Half, new Color(C.Core, fade));
            }
            var camera = GetViewport().GetCamera3D();
            Vector3 right = camera?.GlobalBasis.X ?? Vector3.Right;
            for (int i = 0; i < C.DustCount; i++)
            {
                float fraction = (float)i / C.DustCount;
                Vector3 p = _origin + Forward((fraction - D.Half) * _arc) * _range * Mathf.Sqrt(t);
                p += Vector3.Up * C.DustHeight * Mathf.Sin(Mathf.Pi * t);
                Vector3 w = right * C.DustSize * (D.Unit + t), h = Vector3.Up * C.DustSize * fade;
                Quad(p - w, p + h, p + w, p - h, new Color(C.Dust, fade * C.DustOpacity));
            }
            if (_age < C.CutLife)
            {
                Vector3 forward = Forward(0), side = Vector3.Up.Cross(forward);
                float strength = D.Unit - _age / C.CutLife;
                for (int i = 0; i < C.Segments; i++)
                {
                    float u = (float)i / C.Segments, v = (i + D.Unit) / C.Segments;
                    Vector3 a = _origin + forward * (_range * Mathf.Sin(u * Mathf.Pi * D.Half)) + Vector3.Up * (C.CutHeight * Mathf.Cos(u * Mathf.Pi * D.Half));
                    Vector3 b = _origin + forward * (_range * Mathf.Sin(v * Mathf.Pi * D.Half)) + Vector3.Up * (C.CutHeight * Mathf.Cos(v * Mathf.Pi * D.Half));
                    Vector3 wa = side * C.CutWidth * Mathf.Sin(u * Mathf.Pi) * strength;
                    Vector3 wb = side * C.CutWidth * Mathf.Sin(v * Mathf.Pi) * strength;
                    Quad(a - wa, a + wa, b + wb, b - wb, new Color(C.Warning, strength * C.CutOpacity));
                    Quad(a - wa * C.CutCoreRatio, a + wa * C.CutCoreRatio, b + wb * C.CutCoreRatio, b - wb * C.CutCoreRatio, new Color(C.Core, strength));
                }
            }
        }
        _mesh.SurfaceEnd();
    }

    // 计算相对技能朝向偏移指定角度后的水平前向向量。
    private Vector3 Forward(float offset) => Vector3.Back.Rotated(Vector3.Up, _heading + offset);
    // 在技能扇形角度范围内绘制贴地弧形条带。
    private void Arc(float radius, float width, Color color)
    {
        for (int i = 0; i < C.Segments; i++)
        {
            Vector3 a = Forward(((float)i / C.Segments - D.Half) * _arc), b = Forward(((i + D.Unit) / C.Segments - D.Half) * _arc);
            Quad(_origin + a * radius, _origin + b * radius, _origin + b * (radius - width), _origin + a * (radius - width), color);
        }
    }
    // 在两点之间绘制指定宽度的贴地直线条带。
    private void Line(Vector3 a, Vector3 b, float width, Color color)
    {
        Vector3 side = Vector3.Up.Cross(b - a).Normalized() * width;
        Quad(a - side, a + side, b + side, b - side, color);
    }
    // 向裂地斩即时网格追加一个彩色四边形（委托共享特效网格工具）。
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        => VfxMeshBuilder.Quad(_mesh, a, b, c, d, color);
}
