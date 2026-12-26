using Godot;
using System.Collections.Generic;
using C = LvBuBiography.SprintWindSettings;

namespace LvBuBiography;

// Wind-line reference: effect/src/fx/ice/frost-breath.js (bright head, fading tail).
// Original reference: MIT, Copyright (c) 2026 Patch, Hugo Duprez; see effect/LICENSE.
public partial class SprintWind : Node3D
{
    private sealed class Streak
    {
        public Vector3 Origin, Forward, Side;
        public float Age, Length;
    }
    private readonly List<Streak> _streaks = new();
    private readonly ImmediateMesh _mesh = new();
    private readonly RandomNumberGenerator _random = new();
    private StandardMaterial3D _material;
    private float _emitTime;
    private bool _hasGeometry;
    public int StreakCount => _streaks.Count;
    public bool Emitting { get; private set; }

    // 初始化冲刺风线特效的随机数生成器、材质与网格节点。
    public override void _Ready()
    {
        TopLevel = true;
        GlobalTransform = Transform3D.Identity;
        _random.Randomize();
        _material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            EmissionEnabled = true, Emission = C.Head, EmissionEnergyMultiplier = C.Emission
        };
        AddChild(new MeshInstance3D { Mesh = _mesh, MaterialOverride = _material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    // 清空所有冲刺风线并重置发射状态。
    public void Clear()
    {
        _streaks.Clear(); _mesh.ClearSurfaces(); _hasGeometry = false; _emitTime = 0; Emitting = false;
    }

    // Driven by the actor's simulation so pause, slow motion and reset stay synchronized.
    public void Advance(float delta, bool emitting, Vector3 position, Vector3 forward)
    {
        Emitting = emitting;
        foreach (var streak in _streaks) streak.Age += delta;
        _streaks.RemoveAll(streak => streak.Age >= C.Lifetime);
        if (emitting)
        {
            forward = forward.Normalized();
            Vector3 side = Vector3.Up.Cross(forward);
            _emitTime -= delta;
            while (_emitTime <= 0)
            {
                _emitTime += C.Interval;
                if (_streaks.Count >= C.MaxStreaks) break;
                float sign = _random.Randf() < CharacterDefaults.Half ? -CharacterDefaults.Unit : CharacterDefaults.Unit;
                _streaks.Add(new Streak
                {
                    Origin = position + Vector3.Up * _random.RandfRange(C.MinHeight, C.MaxHeight)
                        + side * C.SideOffset * sign + forward * C.FrontOffset,
                    Forward = forward, Side = side * sign,
                    Length = _random.RandfRange(C.MinLength, C.MaxLength)
                });
            }
        }
        else _emitTime = 0;
        Draw();
    }

    // 朝向相机重绘所有活跃的弯曲冲刺风线（空闲时跳过无效清除）。
    private void Draw()
    {
        var camera = GetViewport().GetCamera3D();
        if (_streaks.Count == 0 || camera == null)
        {
            if (_hasGeometry) { _mesh.ClearSurfaces(); _hasGeometry = false; }
            return;
        }
        _mesh.ClearSurfaces();
        _hasGeometry = true;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles, _material);
        foreach (var streak in _streaks)
        {
            Vector3 head = streak.Origin - streak.Forward * streak.Age * C.Drift;
            Vector3 width = streak.Forward.Cross(camera.GlobalPosition - head).Normalized() * C.Width;
            float fade = (CharacterDefaults.Unit - streak.Age / C.Lifetime)
                * Mathf.Min(CharacterDefaults.Unit, streak.Age / C.FadeIn) * C.Opacity;
            Vector3 Point(float t) => head - streak.Forward * streak.Length * (CharacterDefaults.Unit - t)
                + streak.Side * Mathf.Sin(t * Mathf.Pi) * C.Curve;
            for (int i = 0; i < C.Segments; i++)
            {
                float a = (float)i / C.Segments, b = (float)(i + 1) / C.Segments;
                Vector3 pa = Point(a), pb = Point(b);
                Vector3 wa = width * Mathf.Sin(a * Mathf.Pi), wb = width * Mathf.Sin(b * Mathf.Pi);
                Color ca = C.Tail.Lerp(C.Head, a); ca.A = fade * a;
                Color cb = C.Tail.Lerp(C.Head, b); cb.A = fade * b;
                Vertex(pa - wa, ca); Vertex(pa + wa, ca); Vertex(pb + wb, cb);
                Vertex(pa - wa, ca); Vertex(pb + wb, cb); Vertex(pb - wb, cb);
            }
        }
        _mesh.SurfaceEnd();
    }
    // 向风线即时网格写入单个带颜色的顶点。
    private void Vertex(Vector3 point, Color color)
    { _mesh.SurfaceSetColor(color); _mesh.SurfaceAddVertex(point); }
}
