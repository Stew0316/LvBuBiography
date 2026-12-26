using Godot;
using H = LvBuBiography.HeavyAttackSettings;
using C = LvBuBiography.HitFeedbackSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 参照 effect/src/fx/arcane/spell-charge.js 绘制重击蓄力聚能环、收束流光与满蓄闪光。
public partial class HeavyChargeFx : Node3D
{
    private readonly ImmediateMesh _mesh = new();
    private AudioStreamPlayer3D _chargeSound, _readySound;
    private float _clock, _readyFlashAge = H.ReadyFlashLife;
    private Vector3 _readyOrigin;
    private bool _hasGeometry;

    // 初始化透明混合金焰材质与蓄力/满蓄独立音效通道（复用共享材质）。
    public override void _Ready()
    {
        TopLevel = true;
        GlobalTransform = Transform3D.Identity;
        AddChild(new MeshInstance3D
        {
            Mesh = _mesh,
            MaterialOverride = VfxMeshBuilder.SharedMixMaterial,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        _chargeSound = AudioUtils.CreateCombatPlayer3D(this, H.ChargeSound, H.ChargeVolumeDb);
        _readySound = AudioUtils.CreateCombatPlayer3D(this, H.ReadySound, H.ReadyVolumeDb, H.ReadyPitchScale);
    }

    // 开始重击蓄力并播放聚能音效。
    internal void StartCharge(CharacterActor actor)
    {
        _chargeSound.Position = actor.CombatOrigin;
        _chargeSound.Play();
    }

    // 达到满蓄时触发金色爆发环与清脆提示音。
    internal void NotifyChargeReady(CharacterActor actor)
    {
        _readyFlashAge = 0f;
        _readyOrigin = actor.BladeTip;
        _readySound.Position = _readyOrigin;
        _readySound.Play();
    }

    // 结束或打断蓄力时停止蓄力循环音效。
    internal void StopCharge() => _chargeSound?.Stop();

    // 复位或战败时清除全部蓄力网格与音效。
    internal void Clear()
    {
        _readyFlashAge = H.ReadyFlashLife;
        _chargeSound?.Stop();
        _readySound?.Stop();
        _mesh.ClearSurfaces();
        _hasGeometry = false;
    }

    // 随演武场暂停同步冻结蓄力与满蓄音效。
    internal void SetAudioPaused(bool paused)
    {
        if (_chargeSound != null) _chargeSound.StreamPaused = paused;
        if (_readySound != null) _readySound.StreamPaused = paused;
    }

    // 按战斗时钟更新蓄力聚能环、戟尖流光与满蓄爆发闪光（空闲时跳过无效清除）。
    internal void Advance(float elapsed, CharacterActor actor)
    {
        _clock += elapsed;
        if (_readyFlashAge < H.ReadyFlashLife) _readyFlashAge += elapsed;

        bool charging = actor.IsChargingHeavy && !actor.IsDefeated;
        bool flashing = _readyFlashAge < H.ReadyFlashLife;
        if (!charging && !flashing)
        {
            if (_hasGeometry) { _mesh.ClearSurfaces(); _hasGeometry = false; }
            return;
        }
        _mesh.ClearSurfaces();
        _hasGeometry = true;

        SpatialUtils.GetCameraAxes(this, out Vector3 right, out Vector3 up);
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);

        if (charging)
        {
            float ratio = actor.HeavyChargeRatio;
            bool ready = actor.IsChargeReady;
            float pulse = D.Half + D.Half * Mathf.Sin(_clock * H.PulseFrequency);
            Vector3 groundCenter = actor.GlobalPosition + Vector3.Up * H.RingHeight;
            float radius = Mathf.Lerp(H.RingBaseRadius, H.RingMinRadius, ratio);
            Color ringColor = ready ? H.ChargeHot.Lerp(H.ChargeGold, pulse) : H.ChargeGold.Lerp(H.ChargeEmber, D.Unit - ratio);
            DrawRing(groundCenter, radius, H.RingWidth, new Color(ringColor, D.Half + D.Half * ratio));
            DrawRing(groundCenter, radius * H.InnerRingScale, H.RingWidth * D.Half, new Color(H.ChargeHot, (D.Half + D.Half * pulse) * ratio));

            for (int i = 0; i < H.BodyEmbers; i++)
            {
                float phase = (_clock * H.EmberSpeed + (float)i / H.BodyEmbers) % D.Unit;
                float angle = i * C.SparkPhase + _clock * H.EmberSpeed;
                float radial = Mathf.Lerp(H.EmberRadius, H.EmberRadius * H.InnerRingScale, phase);
                Vector3 pos = groundCenter + new Vector3(Mathf.Cos(angle) * radial, phase * H.EmberHeight, Mathf.Sin(angle) * radial);
                Vector3 halfW = right * H.EmberWidth;
                Vector3 streak = Vector3.Up * (H.EmberLength * (D.Half + D.Half * ratio));
                Color emberColor = new(ready ? H.ChargeHot : H.ChargeGold.Lerp(H.ChargeEmber, D.Unit - phase), Mathf.Sin(Mathf.Pi * phase));
                Quad(pos - halfW, pos + halfW, pos + streak + halfW, pos + streak - halfW, emberColor);
            }

            Vector3 tip = actor.BladeTip;
            for (int i = 0; i < H.GatherSparks; i++)
            {
                float phase = (_clock * H.SparkSpeed + (float)i / H.GatherSparks) % D.Unit;
                float angle = i * C.SparkPhase + _clock * H.SparkSpeed;
                Vector3 dir = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                float dist = Mathf.Lerp(H.SparkOuterRadius, H.TipGlowRadius * D.Half, phase * phase);
                Vector3 pos = tip + dir * dist;
                Vector3 tail = dir * (H.SparkLength * (D.Unit - phase * D.Half));
                Vector3 width = (up * Mathf.Cos(angle) - right * Mathf.Sin(angle)) * H.SparkWidth;
                Color sparkColor = new(ready ? H.ChargeHot : H.ChargeGold.Lerp(H.ChargeHot, phase), Mathf.Sin(Mathf.Pi * phase));
                Quad(pos - tail, pos + width, pos + tail * D.Half, pos - width, sparkColor);
            }

            float glow = (ready ? H.TipReadyRadius : H.TipGlowRadius) * (D.Half + D.Half * ratio) * (H.TipPulseBase + H.TipPulseRange * pulse);
            Color coreColor = new(ready ? H.ChargeHot : H.ChargeGold, H.TipCoreAlpha);
            Quad(tip - right * glow, tip + up * (glow * D.Half), tip + right * glow, tip - up * (glow * D.Half), coreColor);
            Quad(tip - up * glow, tip + right * (glow * D.Half), tip + up * glow, tip - right * (glow * D.Half), coreColor);
        }

        if (flashing)
        {
            float t = _readyFlashAge / H.ReadyFlashLife;
            float fade = D.Unit - t;
            float flashRadius = Mathf.Lerp(H.TipGlowRadius, H.ReadyFlashRadius, D.Unit - fade * fade);
            DrawCameraRing(_readyOrigin, right, up, flashRadius, H.ReadyFlashWidth * fade, new Color(H.ChargeHot.Lerp(H.ChargeGold, t), fade));
        }

        _mesh.SurfaceEnd();
    }

    // 绘制脚下水平聚能环（委托共享特效网格工具）。
    private void DrawRing(Vector3 center, float radius, float width, Color color)
        => VfxMeshBuilder.HorizontalRing(_mesh, center, radius, width, H.RingSegments, color);

    // 绘制面向镜头的满蓄爆发金环（委托共享特效网格工具）。
    private void DrawCameraRing(Vector3 center, Vector3 right, Vector3 up, float radius, float width, Color color)
        => VfxMeshBuilder.CameraRing(_mesh, center, right, up, radius, width, H.RingSegments, color);

    // 向蓄力特效网格写入双三角形四边形（委托共享特效网格工具）。
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        => VfxMeshBuilder.Quad(_mesh, a, b, c, d, color);
}
