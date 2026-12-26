using Godot;
using G = LvBuBiography.GrievousSettings;
using C = LvBuBiography.HitFeedbackSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterHitFeedback
{
    public bool IsShowingGrievous => _grievousAge < G.Lifetime;
    public bool IsShowingGrievousWindup => _windupAge < G.WindupGlintLife;
    public bool IsShowingBreakWindow { get; private set; }
    private ImmediateMesh _grievousMesh;
    private AudioStreamPlayer3D _grievousSound, _windupSound;
    private float _grievousAge = G.Lifetime, _windupAge = G.WindupGlintLife;
    private Vector3 _grievousOrigin, _grievousDirection, _windupOrigin;
    private bool _grievousFatal;

    // 懒加载重创起手、命中与破防窗口共用的透明网格和两路专属音效。
    private void EnsureGrievousVisuals()
    {
        if (_grievousMesh != null) return;
        _grievousMesh = new ImmediateMesh();
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Mix,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        AddChild(new MeshInstance3D { Mesh = _grievousMesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _grievousSound = new AudioStreamPlayer3D
        {
            Stream = GD.Load<AudioStream>(G.Sound), VolumeDb = G.VolumeDb,
            UnitSize = C.SoundUnitSize, MaxDistance = C.SoundMaxDistance
        };
        _windupSound = new AudioStreamPlayer3D
        {
            Stream = GD.Load<AudioStream>(G.WindupSound), VolumeDb = G.WindupVolumeDb,
            UnitSize = C.SoundUnitSize, MaxDistance = C.SoundMaxDistance
        };
        AddChild(_grievousSound);
        AddChild(_windupSound);
    }

    // 发动专属重创起手时播放金芒闪光、收束聚势环与抽刃蓄势音效。
    internal void ShowGrievousWindup(Vector3 origin)
    {
        EnsureGrievousVisuals();
        _windupAge = 0;
        _windupOrigin = origin;
        _windupSound.Position = origin;
        _windupSound.Play();
        DrawGrievousMesh();
    }

    // 播放专属重创命中：白炽星芒、交叉血色斩痕、地面裂纹与冲击环、四散火星、强闪白与深后仰及重创音效。
    internal void ShowGrievous(Vector3 origin, Vector3 direction, bool fatal)
    {
        EnsureGrievousVisuals();
        _grievousAge = 0;
        _grievousOrigin = origin;
        _grievousDirection = direction;
        _grievousFatal = fatal;
        _flashLife = _flash = G.VictimFlash;
        _recoilLife = _recoil = G.VictimRecoil;
        _lean = Mathf.DegToRad(G.VictimLeanDegrees);
        _recoilDirection = direction;
        UpdateFlash();
        _grievousSound.Position = origin;
        _grievousSound.Play();
        DrawGrievousMesh();
    }

    // 推进重创起手与命中特效时钟，并在破防期间刷新脚下的重创窗口提示环与上升金芒。
    private void AdvanceGrievous(float elapsed)
    {
        bool window = Actor != null && Actor.IsPostureBroken && !Actor.IsDefeated && !Actor.IsMounted;
        if (_grievousAge >= G.Lifetime && _windupAge >= G.WindupGlintLife && !window && !IsShowingBreakWindow) return;
        _grievousAge = Mathf.Min(G.Lifetime, _grievousAge + elapsed);
        _windupAge = Mathf.Min(G.WindupGlintLife, _windupAge + elapsed);
        IsShowingBreakWindow = window;
        DrawGrievousMesh();
    }

    // 同步暂停或恢复重创起手与命中音效。
    private void PauseGrievousAudio(bool paused)
    {
        if (_grievousSound != null) _grievousSound.StreamPaused = paused;
        if (_windupSound != null) _windupSound.StreamPaused = paused;
    }

    // 清除重创特效、起手闪光与破防窗口提示。
    private void ClearGrievous()
    {
        _grievousAge = G.Lifetime;
        _windupAge = G.WindupGlintLife;
        IsShowingBreakWindow = false;
        _grievousMesh?.ClearSurfaces();
        _grievousSound?.Stop();
        _windupSound?.Stop();
    }

    // 重绘破防窗口、重创起手聚势与重创命中三部分特效网格。
    private void DrawGrievousMesh()
    {
        if (_grievousMesh == null) EnsureGrievousVisuals();
        _grievousMesh.ClearSurfaces();
        if (_grievousAge >= G.Lifetime && _windupAge >= G.WindupGlintLife && !IsShowingBreakWindow) return;
        var camera = GetViewport().GetCamera3D();
        Vector3 right = camera?.GlobalBasis.X ?? Vector3.Right, up = camera?.GlobalBasis.Y ?? Vector3.Up;
        _grievousMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        if (IsShowingBreakWindow) DrawBreakWindow(right, up);
        if (_windupAge < G.WindupGlintLife) DrawGrievousWindup(right, up);
        if (_grievousAge < G.Lifetime) DrawGrievousImpact(right, up);
        _grievousMesh.SurfaceEnd();
    }

    // 敌将脚下的金色收缩环与上升金芒：半径随破防剩余时间缩小，临近结束转为橙红并加快脉动。
    private void DrawBreakWindow(Vector3 right, Vector3 up)
    {
        if (Actor == null || !GodotObject.IsInstanceValid(Actor)) return;
        float remain = Mathf.Clamp(Actor.BreakRemaining / PostureSettings.BreakSeconds, 0f, D.Unit);
        float pulse = D.Unit + G.WindowPulseAmount * Mathf.Sin(Actor.PosturePulse * Mathf.Tau + remain * G.WindowPulseRate);
        float radius = Mathf.Lerp(G.WindowMinRadius, G.WindowRadius, remain) * pulse;
        Color baseColor = G.WindowUrgent.Lerp(G.WindowColor, remain);
        Color color = new(baseColor, G.WindowAlpha);
        Color highlight = new(G.WindowHighlight, G.WindowAlpha);
        Color edge = new(baseColor, 0f);
        Vector3 center = Actor.GlobalPosition + Vector3.Up * G.WindowLift;
        for (int s = 0; s < G.WindowSegments; s++)
        {
            float a0 = s * Mathf.Tau / G.WindowSegments, a1 = (s + 1) * Mathf.Tau / G.WindowSegments;
            Vector3 d0 = new(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            Vector3 m0 = center + d0 * Mathf.Max(0f, radius - G.WindowInnerRim);
            Vector3 m1 = center + d1 * Mathf.Max(0f, radius - G.WindowInnerRim);
            Vector3 i0 = center + d0 * radius, i1 = center + d1 * radius;
            Vector3 o0 = center + d0 * (radius + G.WindowThickness), o1 = center + d1 * (radius + G.WindowThickness);
            GrievousTri(m0, i0, i1, edge, highlight, highlight);
            GrievousTri(m0, i1, m1, edge, highlight, edge);
            GrievousTri(i0, o0, o1, color, edge, edge);
            GrievousTri(i0, o1, i1, color, edge, color);
        }
        float clock = (PostureSettings.BreakSeconds - Actor.BreakRemaining) * G.WindowMoteSpeed;
        for (int i = 0; i < G.WindowMotes; i++)
        {
            float phase = (clock + i / (float)G.WindowMotes) % D.Unit;
            float angle = i * C.SparkPhase + phase * D.Half;
            Vector3 dir = new(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 pos = center + dir * (radius * (D.Unit - phase * D.Half)) + Vector3.Up * (phase * G.WindowMoteHeight);
            float alpha = Mathf.Sin(phase * Mathf.Pi) * G.WindowMoteAlpha;
            float size = G.WindowMoteSize * (D.Unit - phase * D.Half);
            Color mote = new(G.WindowHighlight.Lerp(baseColor, phase), alpha);
            GrievousTri(pos - right * size, pos + up * size, pos + right * size, mote, mote, mote);
            GrievousTri(pos - right * size, pos + right * size, pos - up * size, mote, mote, mote);
        }
    }

    // 重创起手高举武器瞬间的金芒十字闪光与向内收束的聚势光环。
    private void DrawGrievousWindup(Vector3 right, Vector3 up)
    {
        float t = Mathf.Clamp(_windupAge / G.WindupGlintLife, 0f, D.Unit);
        float fade = D.Unit - t;
        float glintScale = Mathf.Sin(t * Mathf.Pi);
        Vector3 glintPos = Actor != null ? Actor.BladeTip : _windupOrigin;
        float extent = G.WindupGlintExtent * glintScale;
        float width = G.WindupGlintWidth * glintScale;
        Color core = new(G.WindupCore, fade);
        Color edge = new(G.WindupEdge, fade * D.Half);
        GrievousTri(glintPos - right * extent, glintPos + up * width, glintPos + right * extent, edge, core, edge);
        GrievousTri(glintPos - right * extent, glintPos + right * extent, glintPos - up * width, edge, edge, core);
        GrievousTri(glintPos - up * extent, glintPos + right * width, glintPos + up * extent, edge, core, edge);
        GrievousTri(glintPos - up * extent, glintPos + up * extent, glintPos - right * width, edge, edge, core);

        Vector3 ground = (Actor != null ? Actor.GlobalPosition : _windupOrigin) + Vector3.Up * G.WindupRingLift;
        float radius = Mathf.Lerp(G.WindupRingStart, G.WindupRingEnd, D.Unit - fade * fade);
        float thick = G.WindupRingThickness * fade;
        Color ringIn = new(G.WindupCore, fade), ringOut = new(G.WindupEdge, 0f);
        for (int s = 0; s < G.WindupRingSegments; s++)
        {
            float a0 = s * Mathf.Tau / G.WindupRingSegments, a1 = (s + 1) * Mathf.Tau / G.WindupRingSegments;
            Vector3 d0 = new(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            GrievousTri(ground + d0 * radius, ground + d0 * (radius + thick), ground + d1 * (radius + thick), ringIn, ringOut, ringOut);
            GrievousTri(ground + d0 * radius, ground + d1 * (radius + thick), ground + d1 * radius, ringIn, ringOut, ringIn);
        }
    }

    // 命中初期闪现白炽星芒与交叉斩痕，地面裂纹与冲击环向外扩散，火星沿受击方向迸射后下坠。
    private void DrawGrievousImpact(Vector3 right, Vector3 up)
    {
        float t = Mathf.Clamp(_grievousAge / G.Lifetime, 0f, D.Unit), fade = D.Unit - t;
        float spread = D.Unit - fade * fade;
        if (_grievousAge < G.StarWindow)
        {
            float starFade = D.Unit - _grievousAge / G.StarWindow;
            Color centerCol = new(G.StarCore, starFade);
            Color tipCol = new(G.StarRim, starFade * D.Half);
            for (int i = 0; i < G.StarSpikes; i++)
            {
                float a = i * Mathf.Tau / G.StarSpikes;
                float len = G.StarExtent * (i % 2 == 0 ? D.Unit : G.StarAltRatio) * (D.Half + D.Half * starFade);
                float w = G.StarWidth * starFade;
                Vector3 dir = (right * Mathf.Cos(a) + up * Mathf.Sin(a)).Normalized();
                Vector3 side = (up * Mathf.Cos(a) - right * Mathf.Sin(a)).Normalized() * w;
                GrievousTri(_grievousOrigin - side, _grievousOrigin + dir * len, _grievousOrigin + side, centerCol, tipCol, centerCol);
            }
        }
        if (_grievousAge < G.SlashWindow)
        {
            float slashFade = D.Unit - _grievousAge / G.SlashWindow;
            float length = G.SlashLength * (D.Half + D.Half * spread);
            float width = G.SlashWidth * slashFade;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 axis = (right + up * (G.SlashTilt * i)).Normalized();
                Vector3 side = (up - right * (G.SlashTilt * i)).Normalized() * width;
                Color core = new(G.SlashCore, slashFade), edge = new(G.SlashEdge, slashFade);
                Vector3 a = _grievousOrigin - axis * length, b = _grievousOrigin + axis * length;
                GrievousTri(a, _grievousOrigin + side, b, edge, core, edge);
                GrievousTri(a, b, _grievousOrigin - side, edge, edge, core);
            }
        }

        float groundY = Actor != null && GodotObject.IsInstanceValid(Actor) ? Actor.GlobalPosition.Y : _grievousOrigin.Y;
        Vector3 ground = new(_grievousOrigin.X, groundY + G.ShockHeight, _grievousOrigin.Z);
        float fatalScale = _grievousFatal ? G.FatalShockScale : D.Unit;
        float radius = G.ShockStartRadius + G.ShockExpand * spread * fatalScale;
        float thick = G.ShockThickness * fade;
        Color inner = new(G.ShockInner, fade), outer = new(G.ShockOuter, 0f);
        for (int s = 0; s < G.ShockSegments; s++)
        {
            float a0 = s * Mathf.Tau / G.ShockSegments, a1 = (s + 1) * Mathf.Tau / G.ShockSegments;
            Vector3 d0 = new(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            GrievousTri(ground + d0 * radius, ground + d0 * (radius + thick), ground + d1 * (radius + thick), inner, outer, outer);
            GrievousTri(ground + d0 * radius, ground + d1 * (radius + thick), ground + d1 * radius, inner, outer, inner);
        }

        Vector3 crackBase = new(_grievousOrigin.X, groundY + G.CrackHeight, _grievousOrigin.Z);
        float crackLen = G.CrackReach * spread * fatalScale;
        float crackWidth = G.CrackWidth * fade;
        Color crackCore = new(G.CrackHot.Lerp(G.CrackCool, t), fade);
        Color crackTip = new(G.CrackCool, 0f);
        for (int i = 0; i < G.CrackCount; i++)
        {
            float a = i * Mathf.Tau / G.CrackCount + Mathf.Sin(i * C.SparkPhase) * G.CrackJitter;
            Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 side = new Vector3(-dir.Z, 0f, dir.X) * crackWidth;
            GrievousTri(crackBase - side, crackBase + dir * crackLen, crackBase + side, crackCore, crackTip, crackCore);
        }

        for (int i = 0; i < G.Embers; i++)
        {
            float angle = i * C.SparkPhase;
            Vector3 ray = (_grievousDirection + right * Mathf.Cos(angle) + up * Mathf.Sin(angle)).Normalized();
            Vector3 point = _grievousOrigin + ray * (G.EmberTravel * spread) + Vector3.Up * (G.EmberLift * t - G.EmberGravity * t * t * D.Half);
            Vector3 tail = ray * G.EmberLength * fade, width = up * G.EmberWidth * fade;
            Color hot = new(G.EmberHot.Lerp(G.EmberCool, t), fade);
            GrievousTri(point - tail - width, point + width, point + tail + width, hot, hot, hot);
            GrievousTri(point - tail - width, point + tail + width, point - width, hot, hot, hot);
        }
    }

    // 向重创网格写入逐顶点着色的三角形。
    private void GrievousTri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
    {
        _grievousMesh.SurfaceSetColor(ca); _grievousMesh.SurfaceAddVertex(a);
        _grievousMesh.SurfaceSetColor(cb); _grievousMesh.SurfaceAddVertex(b);
        _grievousMesh.SurfaceSetColor(cc); _grievousMesh.SurfaceAddVertex(c);
    }
}
