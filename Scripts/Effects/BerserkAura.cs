using Godot;
using B = LvBuBiography.BerserkFxSettings;
using C = LvBuBiography.HitFeedbackSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 参照 effect/src/fx/status/rage.js 绘制残血狂暴状态：双拍心跳地环、炽热地裂、上升热浪与火星。
public partial class BerserkAura : Node3D
{
    public bool IsActive { get; private set; }
    private ImmediateMesh _mesh;
    private AudioStreamPlayer3D _roar;
    private float _clock, _burstAge = B.BurstLife;

    // 创建狂暴特效共用的透明混合网格与狂暴怒吼声道。
    public override void _Ready()
    {
        TopLevel = true;
        GlobalTransform = Transform3D.Identity;
        _mesh = new ImmediateMesh();
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Mix,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        AddChild(new MeshInstance3D { Mesh = _mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _roar = new AudioStreamPlayer3D
        {
            Stream = GD.Load<AudioStream>(B.RoarSound), VolumeDb = B.RoarVolumeDb,
            UnitSize = C.SoundUnitSize, MaxDistance = C.SoundMaxDistance
        };
        AddChild(_roar);
    }

    // 激活狂暴状态并播放爆发冲击波与狂暴怒吼音效。
    public void Activate(CharacterActor actor)
    {
        IsActive = true;
        _clock = 0f;
        _burstAge = 0f;
        if (_roar != null)
        {
            _roar.Position = actor.CombatOrigin + Vector3.Up * actor.ContactHeight;
            _roar.Play();
        }
        DrawAura(actor);
    }

    // 按游戏战斗时钟推进狂暴脉冲、爆发冲击波与上升火星。
    public void Advance(float elapsed, CharacterActor actor)
    {
        if (!IsActive || actor == null || actor.IsDefeated || !actor.IsBerserk || !actor.Visual.Visible)
        {
            if (IsActive) Clear();
            return;
        }
        _clock += elapsed;
        _burstAge = Mathf.Min(B.BurstLife, _burstAge + elapsed);
        DrawAura(actor);
    }

    // 同步暂停或恢复狂暴怒吼音效。
    public void SetAudioPaused(bool paused)
    {
        if (_roar != null) _roar.StreamPaused = paused;
    }

    // 清除狂暴气场网格并停止音效。
    public void Clear()
    {
        IsActive = false;
        _clock = 0f;
        _burstAge = B.BurstLife;
        _mesh?.ClearSurfaces();
        _roar?.Stop();
    }

    // 计算 rage.js 风格的心跳双拍强度（LUB 主拍 + DUB 次拍）。
    private float HeartbeatPulse()
    {
        float phase = _clock % B.CycleSeconds;
        float PulseAt(float at)
        {
            float d = ((phase - at + B.CycleSeconds * B.CycleWrapOffset) % B.CycleSeconds) - B.CycleSeconds * D.Half;
            float norm = d / B.BeatWidth;
            return Mathf.Exp(-norm * norm);
        }
        return Mathf.Clamp(PulseAt(B.LubAt) + B.DubWeight * PulseAt(B.DubAt), 0f, D.Unit);
    }

    // 绘制爆发红环、心跳地晕、炽热地裂、上升热浪条带与飞散火星。
    private void DrawAura(CharacterActor actor)
    {
        if (_mesh == null) return;
        _mesh.ClearSurfaces();
        var camera = GetViewport().GetCamera3D();
        Vector3 right = camera?.GlobalBasis.X ?? Vector3.Right;
        Vector3 up = camera?.GlobalBasis.Y ?? Vector3.Up;
        Vector3 center = actor.GlobalPosition + Vector3.Up * B.GroundLift;
        float beat = HeartbeatPulse();

        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);

        // 1. 触发瞬间的猩红爆发环。
        if (_burstAge < B.BurstLife)
        {
            float bt = _burstAge / B.BurstLife, fade = D.Unit - bt, spread = D.Unit - fade * fade;
            float r = B.BurstStartRadius + B.BurstExpand * spread;
            float th = B.BurstThickness * fade;
            Color bi = new(B.EmberGold.Lerp(B.BrightCrimson, bt), fade);
            Color bo = new(B.DeepCrimson, 0f);
            DrawRing(center, r, th, bi, bo);
        }

        // 2. 持续随心跳脉动的地面猩红热环。
        float radius = B.RingRadius + B.RingPulse * beat;
        float alpha = B.BaseAlpha + B.BeatAlphaBoost * beat;
        Color ringIn = new(B.BrightCrimson.Lerp(B.HeatOrange, beat), alpha);
        Color ringOut = new(B.DeepCrimson, 0f);
        DrawRing(center, radius, B.RingThickness, ringIn, ringOut);

        // 3. 脚下随心跳炽热闪烁的放射地裂纹。
        Color crackCore = new(B.HeatOrange.Lerp(B.EmberGold, beat), alpha);
        Color crackTip = new(B.DeepCrimson, 0f);
        for (int i = 0; i < B.CrackCount; i++)
        {
            float angle = i * Mathf.Tau / B.CrackCount + Mathf.Sin(i * C.SparkPhase) * B.CrackJitter;
            Vector3 dir = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = new Vector3(-dir.Z, 0f, dir.X) * (B.CrackWidth * (D.Half + D.Half * beat));
            Tri(center - side, center + dir * (B.CrackLength * (B.CrackBaseScale + B.CrackBeatScale * beat)), center + side, crackCore, crackTip, crackCore);
        }

        // 4. 环绕周身升腾的暗红热浪条带。
        for (int i = 0; i < B.WispCount; i++)
        {
            float u = (_clock / B.CycleSeconds + i / (float)B.WispCount) % D.Unit;
            float angle = i * C.SparkPhase + _clock * D.Half;
            float sway = Mathf.Sin(_clock * B.WispSwayFreq + i * B.WispSwayStep) * B.EmberSway;
            Vector3 pos = center + new Vector3(Mathf.Cos(angle) * B.WispRadius + sway, u * B.WispHeight, Mathf.Sin(angle) * B.WispRadius);
            float wAlpha = Mathf.Sin(u * Mathf.Pi) * alpha * B.WispAlphaScale;
            Vector3 halfW = right * (B.WispWidth * (D.Unit - u * D.Half));
            Vector3 halfH = up * (B.WispLength * D.Half);
            Color wCol = new(B.DeepCrimson.Lerp(B.BrightCrimson, beat), wAlpha);
            Tri(pos - halfW - halfH, pos + halfH, pos + halfW - halfH, wCol, new Color(B.HeatOrange, wAlpha), wCol);
        }

        // 5. 沿身侧飘升的赤金火星。
        for (int i = 0; i < B.EmberCount; i++)
        {
            float u = (_clock * B.EmberRiseRate + i / (float)B.EmberCount) % D.Unit;
            float angle = i * C.SparkPhase * B.EmberAngleScale - _clock * B.EmberSpinRate;
            float dist = B.EmberRadius * (B.EmberDistBase + B.EmberDistVar * Mathf.Sin(i * B.EmberDistPhase));
            Vector3 pos = center + new Vector3(Mathf.Cos(angle) * dist, u * B.EmberHeight, Mathf.Sin(angle) * dist);
            float eAlpha = Mathf.Sin(u * Mathf.Pi) * alpha;
            float s = B.EmberSize * (D.Unit - u * D.Half);
            Color eCol = new(B.EmberGold.Lerp(B.BrightCrimson, u), eAlpha);
            Tri(pos - right * s, pos + up * s, pos + right * s, eCol, eCol, eCol);
            Tri(pos - right * s, pos + right * s, pos - up * s, eCol, eCol, eCol);
        }

        _mesh.SurfaceEnd();
    }

    // 绘制水平地面环形带。
    private void DrawRing(Vector3 center, float radius, float thickness, Color inner, Color outer)
    {
        for (int s = 0; s < B.RingSegments; s++)
        {
            float a0 = s * Mathf.Tau / B.RingSegments, a1 = (s + 1) * Mathf.Tau / B.RingSegments;
            Vector3 d0 = new(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            Tri(center + d0 * radius, center + d0 * (radius + thickness), center + d1 * (radius + thickness), inner, outer, outer);
            Tri(center + d0 * radius, center + d1 * (radius + thickness), center + d1 * radius, inner, outer, inner);
        }
    }

    // 向狂暴气场网格写入逐顶点着色的三角形。
    private void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
    {
        _mesh.SurfaceSetColor(ca); _mesh.SurfaceAddVertex(a);
        _mesh.SurfaceSetColor(cb); _mesh.SurfaceAddVertex(b);
        _mesh.SurfaceSetColor(cc); _mesh.SurfaceAddVertex(c);
    }
}
