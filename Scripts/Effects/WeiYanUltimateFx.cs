using Godot;
using System.Collections.Generic;
using System.Linq;
using C = LvBuBiography.WeiYanUltimateFxSettings;
using U = LvBuBiography.WeiYanUltimateSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// Directional smear/after-images: effect/src/fx/moves/dash-strike.js.
// Crossing down/up strokes: effect/src/fx/melee/double-slash.js.
public partial class WeiYanUltimateFx : Node3D
{
    private readonly ImmediateMesh _mesh = new();
    private readonly List<Trail> _trail = new();
    private readonly List<Ghost> _ghosts = new();
    private readonly List<Wave> _waves = new();
    private AudioStreamPlayer3D _sound;
    private AudioStream _chargeSound, _slashSound, _finishSound;
    private float _clock, _cutBorn = -U.Duration;
    private Vector3 _cutOrigin, _cutForward;
    private bool _sequence;
    private int _ghostStage;
    private record Trail(Vector3 Inner, Vector3 Outer, float Born);
    private sealed class Ghost { public float Born; public StandardMaterial3D Material; public List<MeshInstance3D> Meshes = new(); }
    private sealed class Wave
    {
        public CharacterActor Source;
        public Vector3 Position, Forward;
        public float Travel, Damage, Fade;
        public bool Ended;
        public HashSet<ulong> Hits;
    }

    public override void _Ready()
    {
        TopLevel = true; GlobalTransform = Transform3D.Identity;
        var material = new StandardMaterial3D {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            EmissionEnabled = true, Emission = C.Core, EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply,
            EmissionEnergyMultiplier = C.Emission };
        AddChild(new MeshInstance3D { Mesh = _mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _sound = new AudioStreamPlayer3D { VolumeDb = HitFeedbackSettings.SoundVolumeDb, UnitSize = HitFeedbackSettings.SoundUnitSize,
            MaxDistance = HitFeedbackSettings.SoundMaxDistance };
        AddChild(_sound);
        _chargeSound = GD.Load<AudioStream>(C.ChargeSound); _slashSound = GD.Load<AudioStream>(C.SlashSound); _finishSound = GD.Load<AudioStream>(C.FinishSound);
    }

    public void Begin(CharacterActor actor)
    {
        _sequence = true; _ghostStage = 0; _trail.Clear();
        _sound.Position = actor.GlobalPosition; _sound.Stream = _chargeSound; _sound.Play();
    }
    public void Cut(CharacterActor actor, bool finish)
    {
        _cutBorn = _clock; _cutOrigin = actor.GlobalPosition + Vector3.Up * C.WaveHeight; _cutForward = actor.WolfForward;
        _sound.Position = actor.GlobalPosition; _sound.Stream = finish ? _finishSound : _slashSound; _sound.Play();
    }
    public void LaunchCross(CharacterActor actor, float damage, HashSet<ulong> hits)
    {
        Cut(actor, true);
        _waves.Add(new Wave { Source = actor, Forward = actor.WolfForward,
            Position = actor.GlobalPosition + Vector3.Up * C.WaveHeight + actor.WolfForward * C.WaveSpawn,
            Damage = damage, Hits = new HashSet<ulong>(hits) });
        Draw(actor);
    }
    public void SetAudioPaused(bool paused) { if (_sound != null) _sound.StreamPaused = paused; }
    public void CancelAction() { _sequence = false; _trail.Clear(); _sound?.Stop(); }
    public void Clear()
    {
        CancelAction(); _waves.Clear(); _mesh.ClearSurfaces(); _cutBorn = -U.Duration;
        foreach (var ghost in _ghosts) foreach (var mesh in ghost.Meshes) mesh.Free();
        _ghosts.Clear();
    }

    public void Advance(float delta, CharacterActor actor)
    {
        _clock += delta;
        _trail.RemoveAll(t => _clock - t.Born > C.TrailLife);
        foreach (var ghost in _ghosts)
            ghost.Material.AlbedoColor = new Color(C.Ink, C.GhostOpacity * Mathf.Max(0, D.Unit - (_clock - ghost.Born) / C.GhostLife));
        for (int i = _ghosts.Count - 1; i >= 0; i--)
            if (_clock - _ghosts[i].Born >= C.GhostLife)
            { foreach (var mesh in _ghosts[i].Meshes) mesh.Free(); _ghosts.RemoveAt(i); }
        if (_sequence && actor.IsWolfUltimate)
        {
            float t = actor.WolfTime;
            if (_ghostStage == 0 && t >= C.GhostFirst) { Snapshot(actor); _ghostStage++; }
            if (_ghostStage == 1 && t >= C.GhostSecond) { Snapshot(actor); _ghostStage++; }
            bool cutting = t >= U.Windup && t <= U.DashEnd || t >= C.SecondTrailStart && t <= C.SecondTrailEnd || t >= C.FinalTrailStart && t <= U.FinalHit;
            if (cutting)
            {
                _trail.Add(new Trail(actor.BladeInner, actor.BladeTip, _clock));
                if (_trail.Count > C.TrailLimit) _trail.RemoveAt(0);
            }
        }
        foreach (var wave in _waves) AdvanceWave(wave, delta);
        _waves.RemoveAll(w => w.Ended && w.Fade >= C.WaveFade);
        Draw(actor);
    }

    private void Snapshot(CharacterActor actor)
    {
        if (DisplayServer.GetName() == C.Headless) return;
        var ghost = new Ghost { Born = _clock, Material = new StandardMaterial3D {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(C.Ink, C.GhostOpacity) } };
        foreach (var source in actor.BodyMeshes.Values.Concat(actor.OutfitMeshes).Concat(actor.WeaponMeshes))
        {
            if (!source.IsVisibleInTree()) continue;
            var baked = source.BakeMeshFromCurrentSkeletonPose();
            var mesh = new MeshInstance3D { Mesh = baked, Transform = source.GlobalTransform, MaterialOverride = ghost.Material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(mesh); ghost.Meshes.Add(mesh);
        }
        _ghosts.Add(ghost);
    }

    private void AdvanceWave(Wave wave, float delta)
    {
        if (wave.Ended) { wave.Fade += delta; return; }
        if (!GodotObject.IsInstanceValid(wave.Source)) { wave.Ended = true; return; }
        float step = Mathf.Min(C.WaveSpeed * delta, C.WaveRange - wave.Travel);
        var basis = Basis.Identity.Rotated(Vector3.Up, Mathf.Atan2(wave.Forward.X, wave.Forward.Z));
        using var shape = new BoxShape3D { Size = new Vector3(C.WaveWidth, C.WaveBoxHeight, C.WaveDepth) };
        using var query = new PhysicsShapeQueryParameters3D { Shape = shape, Transform = new Transform3D(basis, wave.Position),
            CollisionMask = D.GroundLayer, CollideWithBodies = true, CollideWithAreas = false };
        var space = GetWorld3D().DirectSpaceState;
        if (space.IntersectShape(query).Count > 0) { wave.Ended = true; return; }
        query.Motion = wave.Forward * step;
        var fractions = space.CastMotion(query);
        bool blocked = fractions.Length > 0 && fractions[0] < D.Unit;
        if (blocked) step *= fractions[0];
        query.Motion = Vector3.Zero; query.CollisionMask = AttackSettings.TargetLayer;
        query.Exclude = new Godot.Collections.Array<Rid> { wave.Source.GetRid() };
        int samples = Mathf.Max(1, Mathf.CeilToInt(step / U.TravelSample));
        for (int i = 0; i <= samples; i++)
        {
            Vector3 point = wave.Position + wave.Forward * step * i / samples;
            query.Transform = new Transform3D(basis, point);
            foreach (var result in space.IntersectShape(query, AttackSettings.MaxTargets))
            {
                if(result[AttackSettings.ColliderKey].AsGodotObject() is not Node3D collider)continue;
                var target=AttackResolver.DamageTarget(collider);
                if (target is IAttackTarget attackTarget && target!=wave.Source && !wave.Hits.Contains(target.GetInstanceId()) &&
                    AttackResolver.HasClearPath(wave.Source, point - Vector3.Up * C.WaveHeight, target, HitFeedbackSettings.DefaultContactHeight))
                {
                    wave.Hits.Add(target.GetInstanceId());
                    AttackResolver.ApplyHit(wave.Source, target, attackTarget, AttackKind.Skill, wave.Damage, wave.Forward, ImpactWeight.Heavy, false);
                }
            }
        }
        wave.Position += wave.Forward * step; wave.Travel += step;
        if (blocked || wave.Travel >= C.WaveRange) wave.Ended = true;
    }

    public void Draw(CharacterActor actor)
    {
        _mesh.ClearSurfaces();
        bool charging = _sequence && actor.IsWolfUltimate && actor.WolfTime < U.Windup;
        bool cut = _clock - _cutBorn < C.CutLife;
        if (!charging && !cut && _waves.Count == 0 && _trail.Count < 2) return;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        if (charging)
        {
            float t = actor.WolfTime / U.Windup;
            Vector3 center = actor.GlobalPosition + Vector3.Up * C.GroundHeight;
            for (int i = 0; i < C.Segments; i++)
            {
                Vector3 a = Vector3.Back.Rotated(Vector3.Up, Mathf.Tau * i / C.Segments);
                Vector3 b = Vector3.Back.Rotated(Vector3.Up, Mathf.Tau * (i + D.Unit) / C.Segments);
                Quad(center + a * C.ChargeRadius, center + b * C.ChargeRadius, center + b * (C.ChargeRadius - C.ChargeWidth), center + a * (C.ChargeRadius - C.ChargeWidth), new Color(C.Edge, t));
            }
            var camera = GetViewport().GetCamera3D();
            Vector3 right = (camera?.GlobalBasis.X ?? Vector3.Right) * C.GlintSize * t, up = Vector3.Up * C.GlintSize * t;
            Vector3 tip = actor.BladeTip;
            Quad(tip - right, tip + up, tip + right, tip - up, C.Core);
        }
        for (int i = 1; i < _trail.Count; i++)
        {
            var a = _trail[i - 1]; var b = _trail[i]; float fade = D.Unit - (_clock - a.Born) / C.TrailLife;
            Quad(a.Inner, a.Outer, b.Outer, b.Inner, new Color(C.Green, fade * C.TrailOpacity));
            Vector3 w = Vector3.Up * C.CoreWidth;
            Quad(a.Outer - w, a.Outer + w, b.Outer + w, b.Outer - w, new Color(C.Core, fade));
        }
        if (cut)
        {
            float fade = D.Unit - (_clock - _cutBorn) / C.CutLife;
            for (int i = 0; i < C.Segments; i++)
            {
                float u = (float)i / C.Segments, v = (i + D.Unit) / C.Segments;
                Vector3 a = _cutForward.Rotated(Vector3.Up, (u - D.Half) * C.CutSpan), b = _cutForward.Rotated(Vector3.Up, (v - D.Half) * C.CutSpan);
                float wa = Mathf.Sin(u * Mathf.Pi) * C.CutWidth * fade, wb = Mathf.Sin(v * Mathf.Pi) * C.CutWidth * fade;
                Quad(_cutOrigin + a * C.CutRadius, _cutOrigin + b * C.CutRadius, _cutOrigin + b * (C.CutRadius - wb), _cutOrigin + a * (C.CutRadius - wa), new Color(C.Green, fade));
                Quad(_cutOrigin + a * C.CutRadius, _cutOrigin + b * C.CutRadius, _cutOrigin + b * (C.CutRadius - C.CoreWidth * fade), _cutOrigin + a * (C.CutRadius - C.CoreWidth * fade), new Color(C.Core, fade));
            }
        }
        if (_sequence && actor.IsWolfUltimate && actor.WolfTime >= U.CrossStart && actor.WolfTime < U.FinalHit)
            Cross(actor.GlobalPosition + Vector3.Up * C.WaveHeight + actor.WolfForward * C.WaveSpawn, actor.WolfForward,
                (actor.WolfTime - U.CrossStart) / (U.FinalHit - U.CrossStart));
        foreach (var wave in _waves) Cross(wave.Position, wave.Forward, wave.Ended ? D.Unit - wave.Fade / C.WaveFade : D.Unit);
        _mesh.SurfaceEnd();
    }

    private void Cross(Vector3 center, Vector3 forward, float alpha)
    {
        Vector3 side = Vector3.Up.Cross(forward);
        foreach (float sign in new[] { -D.Unit, D.Unit })
        {
            Vector3 axis = (side + Vector3.Up * sign * C.CrossRise).Normalized(), normal = forward.Cross(axis).Normalized();
            for (int i = 0; i < C.Segments; i++)
            {
                float u = (float)i / C.Segments, v = (i + D.Unit) / C.Segments;
                Vector3 a = center + axis * ((u - D.Half) * C.CrossRadius / D.Half) + forward * (Mathf.Sin(u * Mathf.Pi) * C.CrossBow);
                Vector3 b = center + axis * ((v - D.Half) * C.CrossRadius / D.Half) + forward * (Mathf.Sin(v * Mathf.Pi) * C.CrossBow);
                Vector3 wa = normal * Mathf.Sin(u * Mathf.Pi) * C.CrossWidth, wb = normal * Mathf.Sin(v * Mathf.Pi) * C.CrossWidth;
                Quad(a - wa, a + wa, b + wb, b - wb, new Color(C.Green, alpha));
                Quad(a - wa * D.Half, a + wa * D.Half, b + wb * D.Half, b - wb * D.Half, new Color(C.Edge, alpha));
                Vector3 core = normal * C.CoreWidth;
                Quad(a - core, a + core, b + core, b - core, new Color(C.Core, alpha));
            }
        }
    }
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        _mesh.SurfaceSetColor(color);
        _mesh.SurfaceAddVertex(a); _mesh.SurfaceAddVertex(b); _mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(a); _mesh.SurfaceAddVertex(c); _mesh.SurfaceAddVertex(d);
    }
}
