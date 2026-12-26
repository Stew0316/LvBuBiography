using Godot;
using System.Collections.Generic;
using C = LvBuBiography.DodgeFxSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// Brief low stance, trailing silhouette and ground dust: effect/src/fx/moves/dash-strike.js.
public partial class DodgeFx : Node3D
{
    private sealed class Puff { public Vector3 Position, Direction; public float Age; }
    private readonly List<Puff> _puffs = new();
    private ActorGhostTrail _ghostTrail;
    private readonly ImmediateMesh _mesh = new();
    private AudioStreamPlayer3D _sound;
    private float _emit;
    private bool _ghostTaken;

    // 初始化闪避特效节点，复用共享无光照透明材质、残影池与闪避音效。
    public override void _Ready()
    {
        TopLevel = true; GlobalTransform = Transform3D.Identity;
        _ghostTrail = new ActorGhostTrail(this, BaseMaterial3D.BlendModeEnum.Mix);
        AddChild(new MeshInstance3D { Mesh = _mesh, MaterialOverride = VfxMeshBuilder.SharedMixMaterial, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _sound = AudioUtils.CreateCombatPlayer3D(this, C.Sound, C.SoundVolumeDb);
    }
    // 启动闪避特效采样状态并在角色位置播放闪避音效。
    public void Begin(CharacterActor actor)
    {
        _emit = 0; _ghostTaken = false;
        _sound.Position = actor.GlobalPosition; _sound.Play();
    }
    // 停止当前正在播放的闪避音效。
    public void Cancel() => _sound?.Stop();
    // 暂停或恢复闪避音效播放。
    public void SetAudioPaused(bool paused) { if (_sound != null) _sound.StreamPaused = paused; }
    // 清空闪避音效、尘烟粒子、网格及残影。
    public void Clear()
    {
        Cancel(); _puffs.Clear(); _mesh.ClearSurfaces(); _hasGeometry = false; _ghostTrail?.Clear();
    }
    // 退出场景树时安全释放残影池节点。
    public override void _ExitTree() => _ghostTrail?.DisposeNodes();

    private bool _hasGeometry;

    // 推进闪避尘烟和残影衰减并按需重绘。
    public void Advance(float elapsed)
    {
        _emit -= elapsed;
        for (int i = _puffs.Count - 1; i >= 0; i--)
        {
            _puffs[i].Age += elapsed;
            if (_puffs[i].Age >= C.Life) _puffs.RemoveAt(i);
        }
        _ghostTrail?.Advance(elapsed);
        Draw();
    }
    // 闪避移动时采样尘烟并触发残影快照（仅在新增尘烟时补绘）。
    public void Sample(CharacterActor actor, Vector3 previous)
    {
        if (new Vector2(actor.GlobalPosition.X - previous.X, actor.GlobalPosition.Z - previous.Z).Length() < C.MinimumTravel) return;
        if (!_ghostTaken && actor.DodgeTime >= C.GhostAt)
        {
            _ghostTaken = true;
            if (DisplayServer.GetName() != C.Headless) Snapshot(actor);
        }
        if (_emit <= 0 && actor.IsOnFloor())
        {
            _emit = C.Interval;
            if (_puffs.Count >= C.Limit) _puffs.RemoveAt(0);
            _puffs.Add(new Puff { Position = previous + Vector3.Up * C.GroundHeight, Direction = actor.DodgeDirection });
            Draw();
        }
    }
    // 烘焙角色当前骨架姿势到复用的半透明闪避残影槽位。
    private void Snapshot(CharacterActor actor)
        => _ghostTrail?.Snapshot(actor, C.GhostLife, C.Ghost, C.GhostOpacity, includeHeadgear: true, clearExisting: true);
    // 绘制闪避尘烟与风线（无粒子时跳过空闲 ClearSurfaces）。
    private void Draw()
    {
        if (_puffs.Count == 0)
        {
            if (_hasGeometry) { _mesh.ClearSurfaces(); _hasGeometry = false; }
            return;
        }
        _mesh.ClearSurfaces();
        _hasGeometry = true;
        SpatialUtils.GetCameraAxes(this, out Vector3 right, out Vector3 up);
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        foreach (var puff in _puffs)
        {
            float t = puff.Age / C.Life, fade = D.Unit - t;
            Vector3 side = Vector3.Up.Cross(puff.Direction);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 center = puff.Position + side * (sign * C.DustSpread * t) + Vector3.Up * C.DustLift * t;
                float radius = C.DustRadius + C.DustGrowth * t;
                Quad(center - right * radius, center + up * radius, center + right * radius, center - up * radius,
                    new Color(C.Dust, fade * fade * C.DustOpacity));
                Vector3 head = puff.Position + Vector3.Up * C.WindHeight + side * (sign * C.WindSide);
                Vector3 tail = head - puff.Direction * C.WindLength * fade;
                Quad(head, tail + up * C.WindWidth, tail - puff.Direction * C.WindLength * D.Half, tail - up * C.WindWidth,
                    new Color(C.Wind, fade * fade * C.WindOpacity));
            }
        }
        _mesh.SurfaceEnd();
    }
    // 向闪避特效即时网格写入一个彩色四边形（委托共享特效网格工具）。
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        => VfxMeshBuilder.Quad(_mesh, a, b, c, d, color);
}
