using Godot;
using System.Collections.Generic;
using System.Linq;
using C = LvBuBiography.HitFeedbackSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// Timing and directional sparks follow effect/src/fx/impacts/{hit-flash,hit-spark}.js.
// Flash shells share the original skin, without replacing armor or ultimate materials.
public partial class CharacterHitFeedback : Node3D
{
    public CharacterActor Actor { get; set; }
    public float FlashRemaining => _flash;
    private float RecoilFraction => _recoilLife > 0 ? _recoil / _recoilLife : 0;
    internal float RecoilPulse => _recoil > 0 ? _lean * Mathf.Sin(Mathf.Pi * (CharacterDefaults.Unit - RecoilFraction)) : 0;
    private ShaderMaterial _flashMaterial;
    private readonly List<(MeshInstance3D Source, MeshInstance3D Shell)> _shells = new();
    private readonly ImmediateMesh _mesh = new();
    private readonly List<Burst> _bursts = new();
    private AudioStreamPlayer3D _sound;
    private AudioStream _lightSound, _heavySound;
    private float _flash, _flashLife, _recoil, _recoilLife, _lean;
    private Vector3 _recoilDirection;
    private int _spine = -1;
    private Quaternion _originalPose;
    private bool _poseApplied;
    private sealed class Burst { public Vector3 Point, Direction; public float Age, Scale; }

    public override void _Ready()
    {
        TopLevel = true; GlobalTransform = Transform3D.Identity;
        _flashMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(C.ShaderPath) };
        _flashMaterial.SetShaderParameter(C.ColorParameter, C.FlashColor);
        _flashMaterial.SetShaderParameter(C.ExpansionParameter, C.FlashExpansion);
        var material = new StandardMaterial3D {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        AddChild(new MeshInstance3D { Mesh = _mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _sound = new AudioStreamPlayer3D { VolumeDb = C.SoundVolumeDb, UnitSize = C.SoundUnitSize,
            MaxDistance = C.SoundMaxDistance, MaxPolyphony = C.SoundPolyphony };
        AddChild(_sound);
        _lightSound = GD.Load<AudioStream>(C.LightSound); _heavySound = GD.Load<AudioStream>(C.HeavySound);
        foreach (string bone in C.RecoilBones)
        { _spine = Actor.Skeleton.FindBone(bone); if (_spine >= 0) break; }
        RebuildShells();
    }

    // 普通命中、破防、重创与霸体音效一起随战斗暂停。
    public void SetAudioPaused(bool paused)
    {
        if (_sound != null) _sound.StreamPaused = paused;
        if (_breakSound != null) _breakSound.StreamPaused = paused;
        PauseGrievousAudio(paused);
        PauseArmorAudio(paused);
    }

    public void RebuildShells()
    {
        foreach (var pair in _shells) if (GodotObject.IsInstanceValid(pair.Shell)) pair.Shell.Free();
        _shells.Clear();
        foreach (var source in Actor.BodyMeshes.Values.Concat(Actor.OutfitMeshes).Concat(Actor.HeadgearMeshes))
        {
            var shell = new MeshInstance3D { Name = C.OverlayName, Mesh = source.Mesh, Skin = source.Skin,
                Transform = source.Transform, MaterialOverride = _flashMaterial, Visible = false,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            source.GetParent().AddChild(shell);
            if (source.Skin != null) shell.Skeleton = shell.GetPathTo(source.GetNode(source.Skeleton));
            _shells.Add((source, shell));
        }
    }

    // 应用受击闪白、方向性上身受挫与火花，支持按霸体等级缩放受挫幅度。
    public void Receive(DamageInfo hit, float recoilScale = D.Unit)
    {
        bool heavy = hit.Weight == ImpactWeight.Heavy;
        _flashLife = heavy ? C.HeavyFlash : C.LightFlash; _flash = _flashLife;
        _recoilLife = heavy ? C.HeavyRecoil : C.LightRecoil; _recoil = _recoilLife;
        _lean = Mathf.DegToRad(heavy ? C.HeavyLeanDegrees : C.LightLeanDegrees) * recoilScale;
        _recoilDirection = hit.Direction;
        ShowContact(hit); UpdateFlash();
        if(Actor.IsMounted)Actor.RefreshMountedCombatPose();
        else if(!Actor.IsRecoveringFromFall)ApplyPose();
    }

    public void ShowContact(DamageInfo hit)
    {
        if (_bursts.Count >= C.MaxBursts) _bursts.RemoveAt(0);
        _bursts.Add(new Burst { Point = hit.Position, Direction = hit.Direction,
            Scale = hit.Weight == ImpactWeight.Heavy ? C.HeavyBurstScale : D.Unit });
        _sound.Position = hit.Position;
        _sound.Stream = hit.Weight == ImpactWeight.Heavy ? _heavySound : _lightSound;
        _sound.Play(); Draw();
    }

    internal void PlayLanding(Vector3 position)
    {
        _sound.Position = position;
        _sound.Stream = _heavySound;
        _sound.Play();
    }

    // 同步推进普通命中、破防、破防窗口与重创反馈。
    public void Advance(float elapsed)
    {
        if (_breakAge < PosturePresentation.Lifetime)
        {
            _breakAge += elapsed;
            DrawPostureBreakMesh();
        }
        AdvanceGrievous(elapsed);
        AdvanceArmor(elapsed);
        _flash = Mathf.Max(0, _flash - elapsed); _recoil = Mathf.Max(0, _recoil - elapsed);
        foreach (var burst in _bursts) burst.Age += elapsed;
        _bursts.RemoveAll(b => b.Age >= C.BurstLife);
        UpdateFlash(); Draw();
    }

    private void UpdateFlash()
    {
        _flashMaterial.SetShaderParameter(C.FlashParameter, _flashLife > 0 ? C.FlashOpacity * _flash / _flashLife : 0);
        foreach (var (source, shell) in _shells)
        {
            if (!GodotObject.IsInstanceValid(source)) continue;
            // Mounting swaps the cape and leg meshes. Flash the current riding seams too.
            if (_flash > 0 && shell.Mesh != source.Mesh) shell.Mesh = source.Mesh;
            shell.Visible = _flash > 0 && source.IsVisibleInTree();
        }
    }

    public void RestorePose()
    {
        if (!_poseApplied || _spine < 0) return;
        Actor.Skeleton.SetBonePoseRotation(_spine, _originalPose); _poseApplied = false;
    }

    public void ApplyPose()
    {
        RestorePose();
        bool held = Actor.IsCapturedByCombo;
        if ((!held && _recoil <= 0) || _spine < 0 || Actor.IsDefeated) return;
        _originalPose = Actor.Skeleton.GetBonePoseRotation(_spine);
        int parent = Actor.Skeleton.GetBoneParent(_spine);
        Basis parentBasis = Actor.Skeleton.GlobalBasis;
        if (parent >= 0) parentBasis *= Actor.Skeleton.GetBoneGlobalPose(parent).Basis;
        Vector3 axis = parentBasis.Inverse() * Vector3.Up.Cross(_recoilDirection);
        if (axis.LengthSquared() <= 0) return;
        float fade = RecoilFraction;
        float lean = Mathf.Max(_lean * fade * fade, held ? Mathf.DegToRad(C.ComboHoldLeanDegrees) : 0);
        Actor.Skeleton.SetBonePoseRotation(_spine, new Quaternion(axis.Normalized(), lean) * _originalPose);
        _poseApplied = true;
    }

    // 复位受击姿态、粒子、闪白与音效。
    public void Clear()
    {
        ClearPostureBreak();
        ClearGrievous();
        ClearArmor();
        RestorePose(); _flash = _recoil = 0; _bursts.Clear(); _mesh.ClearSurfaces();
        _sound?.Stop(); if (_flashMaterial != null) UpdateFlash();
    }

    // 绘制普通受击的接触火花。
    private void Draw()
    {
        _mesh.ClearSurfaces();
        if (_bursts.Count == 0) return;
        var camera = GetViewport().GetCamera3D();
        Vector3 right = camera?.GlobalBasis.X ?? Vector3.Right, up = camera?.GlobalBasis.Y ?? Vector3.Up;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        foreach (var burst in _bursts)
        {
            float t = burst.Age / C.BurstLife, fade = D.Unit - t;
            float core = C.BurstSize * burst.Scale * fade * fade;
            Quad(burst.Point - right * core, burst.Point + up * core, burst.Point + right * core, burst.Point - up * core, new Color(C.CoreColor, fade));
            for (int i = 0; i < C.SparkCount; i++)
            {
                float angle = i * C.SparkPhase;
                Vector3 ray = (burst.Direction + right * Mathf.Cos(angle) + up * Mathf.Sin(angle)).Normalized();
                Vector3 point = burst.Point + ray * (C.SparkTravel * burst.Scale * t) + Vector3.Up * (C.SparkLift * t - C.SparkGravity * t * t * D.Half);
                Vector3 tail = ray * C.SparkLength * fade, width = up * C.SparkWidth * fade;
                Quad(point - tail - width, point + width, point + tail + width, point - width, new Color(C.SparkColor, fade));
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
