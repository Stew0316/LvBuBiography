using Godot;
using A = LvBuBiography.ArmorTierSettings;
using C = LvBuBiography.HitFeedbackSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterHitFeedback
{
    public bool IsShowingArmorGlint => _armorAge < A.GlintLife;
    private ImmediateMesh _armorMesh;
    private AudioStreamPlayer3D _armorSound;
    private float _armorAge = A.GlintLife;
    private Vector3 _armorOrigin;
    private ArmorTier _armorTier;

    // 懒加载霸体扛招专用的护体闪环网格与金属钝响声道。
    private void EnsureArmorVisuals()
    {
        if (_armorMesh != null) return;
        _armorMesh = new ImmediateMesh();
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Mix,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };
        AddChild(new MeshInstance3D { Mesh = _armorMesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _armorSound = new AudioStreamPlayer3D
        {
            Stream = GD.Load<AudioStream>(A.Sound), VolumeDb = A.VolumeDb,
            UnitSize = C.SoundUnitSize, MaxDistance = C.SoundMaxDistance
        };
        AddChild(_armorSound);
    }

    // 霸体成功扛下攻击时在受击点爆发分色护体金环、钝火花与护体钝响。
    internal void ShowArmorGlint(Vector3 origin, ArmorTier tier)
    {
        EnsureArmorVisuals();
        _armorAge = 0f;
        _armorOrigin = origin;
        _armorTier = tier;
        _armorSound.Position = origin;
        _armorSound.Play();
        DrawArmorMesh();
    }

    // 推进霸体闪环时钟并重绘护体特效。
    private void AdvanceArmor(float elapsed)
    {
        if (_armorAge >= A.GlintLife) return;
        _armorAge = Mathf.Min(A.GlintLife, _armorAge + elapsed);
        DrawArmorMesh();
    }

    // 同步暂停或恢复霸体钝响音效。
    private void PauseArmorAudio(bool paused)
    {
        if (_armorSound != null) _armorSound.StreamPaused = paused;
    }

    // 清除霸体闪环与音效。
    private void ClearArmor()
    {
        _armorAge = A.GlintLife;
        _armorMesh?.ClearSurfaces();
        _armorSound?.Stop();
    }

    // 按霸体等级选用淡金、烈橙或赤金配色绘制护体扩散环与金属弹开火花。
    private void DrawArmorMesh()
    {
        if (_armorMesh == null) return;
        _armorMesh.ClearSurfaces();
        if (_armorAge >= A.GlintLife) return;

        var camera = GetViewport().GetCamera3D();
        Vector3 right = camera?.GlobalBasis.X ?? Vector3.Right;
        Vector3 up = camera?.GlobalBasis.Y ?? Vector3.Up;
        float t = Mathf.Clamp(_armorAge / A.GlintLife, 0f, D.Unit);
        float fade = D.Unit - t;
        float spread = D.Unit - fade * fade;
        Color tint = _armorTier switch
        {
            ArmorTier.Unbreakable => A.UnbreakableColor,
            ArmorTier.HeavyArmor => A.HeavyColor,
            _ => A.LightColor
        };

        _armorMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        float radius = A.RingStartRadius + A.RingExpand * spread;
        float thick = A.RingThickness * fade;
        Color inner = new(A.CoreColor.Lerp(tint, t), fade);
        Color outer = new(tint, 0f);
        for (int s = 0; s < A.RingSegments; s++)
        {
            float a0 = s * Mathf.Tau / A.RingSegments, a1 = (s + 1) * Mathf.Tau / A.RingSegments;
            Vector3 d0 = right * Mathf.Cos(a0) + up * Mathf.Sin(a0);
            Vector3 d1 = right * Mathf.Cos(a1) + up * Mathf.Sin(a1);
            ArmorTri(_armorOrigin + d0 * radius, _armorOrigin + d0 * (radius + thick), _armorOrigin + d1 * (radius + thick), inner, outer, outer);
            ArmorTri(_armorOrigin + d0 * radius, _armorOrigin + d1 * (radius + thick), _armorOrigin + d1 * radius, inner, outer, inner);
        }
        for (int i = 0; i < A.SparkCount; i++)
        {
            float a = i * C.SparkPhase + t * D.Half;
            Vector3 ray = (right * Mathf.Cos(a) + up * Mathf.Sin(a)).Normalized();
            Vector3 side = (up * Mathf.Cos(a) - right * Mathf.Sin(a)).Normalized() * (A.SparkWidth * fade);
            Vector3 pos = _armorOrigin + ray * (A.SparkTravel * spread);
            Vector3 tail = ray * (A.SparkLength * fade);
            Color spark = new(A.CoreColor.Lerp(tint, t), fade);
            ArmorTri(pos - tail - side, pos + side, pos + tail + side, spark, spark, spark);
            ArmorTri(pos - tail - side, pos + tail + side, pos - side, spark, spark, spark);
        }
        _armorMesh.SurfaceEnd();
    }

    // 向霸体闪环网格写入逐顶点着色的三角形。
    private void ArmorTri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
    {
        _armorMesh.SurfaceSetColor(ca); _armorMesh.SurfaceAddVertex(a);
        _armorMesh.SurfaceSetColor(cb); _armorMesh.SurfaceAddVertex(b);
        _armorMesh.SurfaceSetColor(cc); _armorMesh.SurfaceAddVertex(c);
    }
}
