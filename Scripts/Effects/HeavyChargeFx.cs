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

    // 初始化透明混合金焰材质与蓄力/满蓄独立音效通道。
    public override void _Ready()
    {
        TopLevel = true;
        GlobalTransform = Transform3D.Identity;
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Mix,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        AddChild(new MeshInstance3D
        {
            Mesh = _mesh,
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        _chargeSound = new AudioStreamPlayer3D
        {
            Stream = GD.Load<AudioStream>(H.ChargeSound),
            VolumeDb = H.ChargeVolumeDb,
            UnitSize = C.SoundUnitSize,
            MaxDistance = C.SoundMaxDistance
        };
        _readySound = new AudioStreamPlayer3D
        {
            Stream = GD.Load<AudioStream>(H.ReadySound),
            VolumeDb = H.ReadyVolumeDb,
            PitchScale = H.ReadyPitchScale,
            UnitSize = C.SoundUnitSize,
            MaxDistance = C.SoundMaxDistance
        };
        AddChild(_chargeSound);
        AddChild(_readySound);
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
    }

    // 随演武场暂停同步冻结蓄力与满蓄音效。
    internal void SetAudioPaused(bool paused)
    {
        if (_chargeSound != null) _chargeSound.StreamPaused = paused;
        if (_readySound != null) _readySound.StreamPaused = paused;
    }

    // 按战斗时钟更新蓄力聚能环、戟尖流光与满蓄爆发闪光。
    internal void Advance(float elapsed, CharacterActor actor)
    {
        _clock += elapsed;
        if (_readyFlashAge < H.ReadyFlashLife) _readyFlashAge += elapsed;
        _mesh.ClearSurfaces();

        bool charging = actor.IsChargingHeavy && !actor.IsDefeated;
        bool flashing = _readyFlashAge < H.ReadyFlashLife;
        if (!charging && !flashing) return;

        var camera = GetViewport().GetCamera3D();
        Vector3 right = camera?.GlobalBasis.X ?? Vector3.Right;
        Vector3 up = camera?.GlobalBasis.Y ?? Vector3.Up;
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

    // 绘制脚下水平聚能环。
    private void DrawRing(Vector3 center, float radius, float width, Color color)
    {
        for (int i = 0; i < H.RingSegments; i++)
        {
            float a0 = i * Mathf.Tau / H.RingSegments;
            float a1 = (i + 1) * Mathf.Tau / H.RingSegments;
            Vector3 d0 = new(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            Vector3 d1 = new(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            Quad(center + d0 * radius, center + d0 * (radius + width), center + d1 * (radius + width), center + d1 * radius, color);
        }
    }

    // 绘制面向镜头的满蓄爆发金环。
    private void DrawCameraRing(Vector3 center, Vector3 right, Vector3 up, float radius, float width, Color color)
    {
        for (int i = 0; i < H.RingSegments; i++)
        {
            float a0 = i * Mathf.Tau / H.RingSegments;
            float a1 = (i + 1) * Mathf.Tau / H.RingSegments;
            Vector3 d0 = right * Mathf.Cos(a0) + up * Mathf.Sin(a0);
            Vector3 d1 = right * Mathf.Cos(a1) + up * Mathf.Sin(a1);
            Quad(center + d0 * radius, center + d0 * (radius + width), center + d1 * (radius + width), center + d1 * radius, color);
        }
    }

    // 向蓄力特效网格写入双三角形四边形。
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        _mesh.SurfaceSetColor(color);
        _mesh.SurfaceAddVertex(a); _mesh.SurfaceAddVertex(b); _mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(a); _mesh.SurfaceAddVertex(c); _mesh.SurfaceAddVertex(d);
    }
}
