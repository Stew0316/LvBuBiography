using Godot;
using System.Collections.Generic;
using System.Linq;
using C = LvBuBiography.DodgeFxSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// Brief low stance, trailing silhouette and ground dust: effect/src/fx/moves/dash-strike.js.
public partial class DodgeFx : Node3D
{
    private sealed class Puff { public Vector3 Position, Direction; public float Age; }
    private readonly List<Puff> _puffs = new();
    private readonly List<MeshInstance3D> _ghosts = new();
    private readonly ImmediateMesh _mesh = new();
    private StandardMaterial3D _ghostMaterial;
    private AudioStreamPlayer3D _sound;
    private float _emit, _ghostAge;
    private bool _ghostTaken;

    public override void _Ready()
    {
        TopLevel = true; GlobalTransform = Transform3D.Identity;
        var material = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        AddChild(new MeshInstance3D { Mesh = _mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _sound = new AudioStreamPlayer3D { Stream = GD.Load<AudioStream>(C.Sound), VolumeDb = C.SoundVolumeDb,
            UnitSize = HitFeedbackSettings.SoundUnitSize, MaxDistance = HitFeedbackSettings.SoundMaxDistance };
        AddChild(_sound);
    }
    public void Begin(CharacterActor actor)
    {
        _emit = 0; _ghostTaken = false;
        _sound.Position = actor.GlobalPosition; _sound.Play();
    }
    public void Cancel() => _sound?.Stop();
    public void SetAudioPaused(bool paused) { if (_sound != null) _sound.StreamPaused = paused; }
    public void Clear()
    {
        Cancel(); _puffs.Clear(); _mesh.ClearSurfaces(); ClearGhost();
    }
    private void ClearGhost()
    {
        foreach (var ghost in _ghosts) ghost.Free();
        _ghosts.Clear(); _ghostMaterial = null;
    }
    public void Advance(float elapsed)
    {
        _emit -= elapsed;
        foreach (var puff in _puffs) puff.Age += elapsed;
        _puffs.RemoveAll(p => p.Age >= C.Life);
        _ghostAge += elapsed;
        if (_ghostAge >= C.GhostLife) ClearGhost();
        else if (_ghostMaterial != null) _ghostMaterial.AlbedoColor = new Color(C.Ghost, C.GhostOpacity * (D.Unit - _ghostAge / C.GhostLife));
        Draw();
    }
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
        }
        Draw();
    }
    private void Snapshot(CharacterActor actor)
    {
        ClearGhost(); _ghostAge = 0;
        _ghostMaterial = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(C.Ghost, C.GhostOpacity) };
        foreach (var source in actor.BodyMeshes.Values.Concat(actor.OutfitMeshes).Concat(actor.WeaponMeshes).Concat(actor.HeadgearMeshes))
        {
            if (!source.IsVisibleInTree()) continue;
            var ghost = new MeshInstance3D { Mesh = source.BakeMeshFromCurrentSkeletonPose(), Transform = source.GlobalTransform,
                MaterialOverride = _ghostMaterial, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(ghost); _ghosts.Add(ghost);
        }
    }
    private void Draw()
    {
        _mesh.ClearSurfaces();
        if (_puffs.Count == 0) return;
        var camera = GetViewport().GetCamera3D();
        Vector3 right = camera?.GlobalBasis.X ?? Vector3.Right, up = camera?.GlobalBasis.Y ?? Vector3.Up;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        foreach (var puff in _puffs)
        {
            float t = puff.Age / C.Life, fade = D.Unit - t;
            Vector3 side = Vector3.Up.Cross(puff.Direction);
            foreach (float sign in new[] { -D.Unit, D.Unit })
            {
                Vector3 center = puff.Position + side * sign * C.DustSpread * t + Vector3.Up * C.DustLift * t;
                float radius = C.DustRadius + C.DustGrowth * t;
                Quad(center - right * radius, center + up * radius, center + right * radius, center - up * radius,
                    new Color(C.Dust, fade * fade * C.DustOpacity));
                Vector3 head = puff.Position + Vector3.Up * C.WindHeight + side * sign * C.WindSide;
                Vector3 tail = head - puff.Direction * C.WindLength * fade;
                Quad(head, tail + up * C.WindWidth, tail - puff.Direction * C.WindLength * D.Half, tail - up * C.WindWidth,
                    new Color(C.Wind, fade * fade * C.WindOpacity));
            }
        }
        _mesh.SurfaceEnd();
    }
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        _mesh.SurfaceSetColor(color);
        _mesh.SurfaceAddVertex(a); _mesh.SurfaceAddVertex(b); _mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(a); _mesh.SurfaceAddVertex(c); _mesh.SurfaceAddVertex(d);
    }
}
