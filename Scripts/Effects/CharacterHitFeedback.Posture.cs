using Godot;
using F = LvBuBiography.PosturePresentation;
using C = LvBuBiography.HitFeedbackSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterHitFeedback
{
    public bool IsShowingPostureBreak => _breakAge < F.Lifetime;
    private AudioStreamPlayer3D _breakSound;
    private ImmediateMesh _breakMesh;
    private float _breakAge = F.Lifetime;
    private Vector3 _breakOrigin;

    // 使用常规透明混合材质绘制金色碎块，避免在明亮石砖地面上叠加成纯白。
    private void EnsurePostureBreakVisuals()
    {
        if (_breakMesh != null) return;
        _breakMesh = new ImmediateMesh();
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
            Mesh = _breakMesh,
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    // 独立声道播放破防音效并触发金色碎片与碎环迸发，不被后续普通受击覆盖。
    internal void ShowPostureBreak(Vector3 origin)
    {
        EnsurePostureBreakVisuals();
        _breakAge = 0;
        _breakOrigin = origin;
        if (_breakSound == null)
        {
            _breakSound = new AudioStreamPlayer3D
            {
                Stream = GD.Load<AudioStream>(F.Sound),
                VolumeDb = F.VolumeDb,
                UnitSize = C.SoundUnitSize,
                MaxDistance = C.SoundMaxDistance
            };
            AddChild(_breakSound);
        }
        _breakSound.Position = origin;
        _breakSound.Play();
        DrawPostureBreakMesh();
    }

    // 战败或重开时立即清除破防碎片与音效。
    internal void ClearPostureBreak()
    {
        _breakAge = F.Lifetime;
        _breakMesh?.ClearSurfaces();
        _breakSound?.Stop();
    }

    // 参照 effect/src/fx/impacts/crit-hit.js 与 ice-shatter.js 绘制碎裂金环、星芒与双色立体金片。
    private void DrawPostureBreakMesh()
    {
        if (_breakMesh == null) return;
        _breakMesh.ClearSurfaces();
        if (_breakAge >= F.Lifetime) return;

        var camera = GetViewport().GetCamera3D();
        Vector3 right = camera?.GlobalBasis.X ?? Vector3.Right;
        Vector3 up = camera?.GlobalBasis.Y ?? Vector3.Up;
        Vector3 depth = right.Cross(up).Normalized();

        float t = Mathf.Clamp(_breakAge / F.Lifetime, 0f, D.Unit);
        float fade = D.Unit - t;
        float spread = D.Unit - fade * fade;

        _breakMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);

        if (_breakAge < F.FlashWindow)
        {
            float flashFade = D.Unit - _breakAge / F.FlashWindow;
            float extent = F.FlashExtent * (D.Half + D.Half * flashFade);
            float width = F.FlashWidth * flashFade;
            Color starColor = new(F.Core.Lerp(F.BrightGold, D.Unit - flashFade), flashFade);
            BreakQuad(_breakOrigin - right * extent, _breakOrigin + up * width, _breakOrigin + right * extent, _breakOrigin - up * width, starColor);
            BreakQuad(_breakOrigin - up * extent, _breakOrigin + right * width, _breakOrigin + up * extent, _breakOrigin - right * width, starColor);
        }

        float ringRadius = F.RingStartRadius + F.RingExpand * spread;
        float arcSpan = Mathf.Tau / F.RingSegments * F.RingArcFill * Mathf.Lerp(D.Unit, F.MinScale, t);
        float ringThick = F.RingThickness * fade;
        Color ringOuter = new(F.DeepAmber, fade);
        Color ringInner = new(F.BrightGold.Lerp(F.RichGold, t), fade);
        for (int s = 0; s < F.RingSegments; s++)
        {
            float centerAngle = s * Mathf.Tau / F.RingSegments + t * D.Half;
            float a0 = centerAngle - arcSpan * D.Half;
            float a1 = centerAngle + arcSpan * D.Half;
            Vector3 dir0 = new(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
            Vector3 dir1 = new(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
            Vector3 lift = Vector3.Up * (F.RingHeight * Mathf.Sin(s + t * F.Twist));
            Vector3 inner0 = _breakOrigin + lift + dir0 * ringRadius;
            Vector3 outer0 = _breakOrigin + lift + dir0 * (ringRadius + ringThick);
            Vector3 outer1 = _breakOrigin + lift + dir1 * (ringRadius + ringThick);
            Vector3 inner1 = _breakOrigin + lift + dir1 * ringRadius;
            BreakTri(inner0, outer0, outer1, ringInner, ringOuter, ringOuter);
            BreakTri(inner0, outer1, inner1, ringInner, ringOuter, ringInner);
        }

        for (int i = 0; i < F.Shards; i++)
        {
            float angle = i * C.SparkPhase + Mathf.Sin(i) * D.Half;
            Vector3 planar = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
            Vector3 ray = (planar + depth * (Mathf.Cos(i * F.Twist) * F.DepthSpread)).Normalized();
            float travel = (F.ArcRadius + F.Scatter * Mathf.Sin(i * F.RingArcFill)) * spread;
            Vector3 center = _breakOrigin + ray * travel + Vector3.Up * (F.Height * t - F.Fall * t * t);

            float spin = angle + t * F.Twist * (i % 2 == 0 ? D.Unit : -D.Unit);
            Vector3 axis = (right * Mathf.Cos(spin) + up * Mathf.Sin(spin)).Normalized();
            float tumble = Mathf.Max(F.MinScale, Mathf.Abs(Mathf.Cos(i + _breakAge * F.TumbleRate)));
            Vector3 side = (up * Mathf.Cos(spin) - right * Mathf.Sin(spin)).Normalized();

            float scale = Mathf.Lerp(D.Unit, F.MinScale, t * t);
            Vector3 tip = center + axis * (F.ShardLength * scale);
            Vector3 tail = center - axis * (F.ShardLength * scale * F.RingArcFill);
            Vector3 leftWing = center + side * (F.ShardWidth * scale * tumble);
            Vector3 rightWing = center - side * (F.ShardWidth * scale * tumble);

            Color litColor = new(F.Core.Lerp(F.BrightGold, t), fade);
            Color shadeColor = new(F.RichGold.Lerp(F.DeepAmber, t), fade);
            BreakTri(tail, leftWing, tip, shadeColor, litColor, litColor);
            BreakTri(tail, tip, rightWing, shadeColor, litColor, shadeColor);
        }

        _breakMesh.SurfaceEnd();
    }

    // 向破防网格写入单色四边形。
    private void BreakQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        _breakMesh.SurfaceSetColor(color);
        _breakMesh.SurfaceAddVertex(a); _breakMesh.SurfaceAddVertex(b); _breakMesh.SurfaceAddVertex(c);
        _breakMesh.SurfaceAddVertex(a); _breakMesh.SurfaceAddVertex(c); _breakMesh.SurfaceAddVertex(d);
    }

    // 向破防网格写入逐顶点渐变的三角形切面，强化金属金片立体反光。
    private void BreakTri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
    {
        _breakMesh.SurfaceSetColor(ca); _breakMesh.SurfaceAddVertex(a);
        _breakMesh.SurfaceSetColor(cb); _breakMesh.SurfaceAddVertex(b);
        _breakMesh.SurfaceSetColor(cc); _breakMesh.SurfaceAddVertex(c);
    }
}
