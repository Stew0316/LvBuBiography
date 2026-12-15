using Godot;
using System.Collections.Generic;
using G = LvBuBiography.GuardSettings;
using C = LvBuBiography.HitFeedbackSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 参照 effect/src/fx/impacts/{parry,shield-block}.js 绘制普通格挡、完美格挡与拼刀的金属星芒、破环与火花。
public partial class GuardClashFx : Node3D
{
    private enum EffectKind { Block, Parry, Clash }

    private sealed class EventBurst
    {
        public EffectKind Kind;
        public Vector3 Origin, Normal;
        public float Age, Life;
    }

    private readonly ImmediateMesh _mesh = new();
    private readonly List<EventBurst> _events = new();
    private AudioStreamPlayer3D _sound;
    private AudioStream _blockSound, _parrySound, _clashSound;

    public bool HasActiveVisual => _events.Count > 0;

    // 初始化透明混合金属火星材质与格挡/弹反/拼刀独立音效通道。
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
        _sound = new AudioStreamPlayer3D
        {
            UnitSize = C.SoundUnitSize,
            MaxDistance = C.SoundMaxDistance,
            MaxPolyphony = C.SoundPolyphony
        };
        AddChild(_sound);
        _blockSound = GD.Load<AudioStream>(G.BlockSound);
        _parrySound = GD.Load<AudioStream>(G.ParrySound);
        _clashSound = GD.Load<AudioStream>(G.ClashSound);
    }

    // 随演武场暂停冻结金属碰撞音效。
    internal void SetAudioPaused(bool paused)
    {
        if (_sound != null) _sound.StreamPaused = paused;
    }

    // 触发普通格挡的护体光环、掠射火花与沉稳金属格挡声。
    internal void ShowBlock(Vector3 origin, Vector3 normal)
        => Spawn(EffectKind.Block, origin, normal, G.BlockLife, _blockSound, G.BlockVolumeDb);

    // 触发完美格挡的交叉刃闪、四芒星、碎裂金环与高亢弹反声。
    internal void ShowParry(Vector3 origin, Vector3 normal)
        => Spawn(EffectKind.Parry, origin, normal, G.ParryLife, _parrySound, G.ParryVolumeDb);

    // 触发双将拼刀的刃锋交闪、火星喷射与清脆金铁撞击声。
    internal void ShowClash(Vector3 origin, Vector3 normal)
        => Spawn(EffectKind.Clash, origin, normal, G.ClashLife, _clashSound, G.ClashVolumeDb);

    // 复位或战败时清除全部格挡与拼刀特效。
    internal void Clear()
    {
        _events.Clear();
        _mesh.ClearSurfaces();
        _sound?.Stop();
    }

    // 按战斗时钟推进并重绘所有进行中的格挡、弹反与拼刀特效。
    internal void Advance(float elapsed)
    {
        if (_events.Count == 0) return;
        foreach (var e in _events) e.Age += elapsed;
        _events.RemoveAll(e => e.Age >= e.Life);
        Draw();
    }

    // 压入新事件并播放对应金属碰撞音效。
    private void Spawn(EffectKind kind, Vector3 origin, Vector3 normal, float life, AudioStream stream, float volumeDb)
    {
        if (_events.Count >= G.MaxEvents) _events.RemoveAt(0);
        Vector3 dir = normal.LengthSquared() > DodgeSettings.DirectionEpsilon ? normal.Normalized() : Vector3.Forward;
        _events.Add(new EventBurst { Kind = kind, Origin = origin, Normal = dir, Age = 0f, Life = life });
        _sound.Position = origin;
        _sound.Stream = stream;
        _sound.VolumeDb = volumeDb;
        _sound.Play();
        Draw();
    }

    // 依据各事件进度绘制交叉刃闪、四芒星、破环与弧线火星。
    private void Draw()
    {
        _mesh.ClearSurfaces();
        if (_events.Count == 0) return;
        var camera = GetViewport().GetCamera3D();
        Vector3 right = camera?.GlobalBasis.X ?? Vector3.Right;
        Vector3 up = camera?.GlobalBasis.Y ?? Vector3.Up;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);

        foreach (var e in _events)
        {
            float t = Mathf.Clamp(e.Age / e.Life, 0f, D.Unit);
            float fade = D.Unit - t;
            float spread = D.Unit - fade * fade;

            Color primary = e.Kind switch
            {
                EffectKind.Parry => G.ParryGold,
                EffectKind.Clash => G.ClashGold,
                _ => G.BlockCyan
            };
            Color secondary = e.Kind switch
            {
                EffectKind.Parry => G.ParryDeep,
                EffectKind.Clash => G.ClashOrange,
                _ => G.BlockRim
            };
            Color sparkTint = e.Kind == EffectKind.Block ? G.BlockSpark : primary;

            // 1. 完美格挡与拼刀的 X 形双刃交闪。
            if (e.Kind != EffectKind.Block && t < G.EdgeFlashRatio)
            {
                float k = D.Unit - t / G.EdgeFlashRatio;
                float halfLen = G.EdgeFlashLength * (D.Half + D.Half * (D.Unit - k));
                float halfW = G.EdgeFlashWidth * k;
                Color edgeCol = new(G.CoreWhite.Lerp(primary, D.Unit - k), k);
                DrawOrientedLine(e.Origin, right, up, G.EdgeAngleA, halfLen, halfW, edgeCol);
                DrawOrientedLine(e.Origin, right, up, G.EdgeAngleB, halfLen, halfW, edgeCol);
            }

            // 2. 四芒中心星闪。
            if (t < G.StarFlashRatio)
            {
                float k = D.Unit - t / G.StarFlashRatio;
                float size = (e.Kind == EffectKind.Parry ? G.ParryStarSize : e.Kind == EffectKind.Clash ? G.ClashStarSize : G.BlockStarSize)
                    * (D.Half + D.Half * (D.Unit - k));
                float arm = size * G.StarArmWidth * k;
                Color starCol = new(G.CoreWhite.Lerp(primary, D.Unit - k), k);
                Quad(e.Origin - right * size, e.Origin + up * arm, e.Origin + right * size, e.Origin - up * arm, starCol);
                Quad(e.Origin - up * size, e.Origin + right * arm, e.Origin + up * size, e.Origin - right * arm, starCol);
            }

            // 3. 破环 / 护体波纹。
            float expand = e.Kind == EffectKind.Parry ? G.RingExpandParry : e.Kind == EffectKind.Clash ? G.RingExpandClash : G.RingExpandBlock;
            float ringR = G.RingStartRadius + expand * spread;
            float ringW = G.RingWidth * fade;
            float segSpan = Mathf.Tau / G.RingSegments * (e.Kind == EffectKind.Block ? D.Unit : G.RingArcFill);
            Color ringCol = new(primary.Lerp(secondary, t), fade);
            for (int s = 0; s < G.RingSegments; s++)
            {
                float cAngle = s * Mathf.Tau / G.RingSegments + t * D.Half;
                float a0 = cAngle - segSpan * D.Half;
                float a1 = cAngle + segSpan * D.Half;
                Vector3 d0 = right * Mathf.Cos(a0) + up * Mathf.Sin(a0);
                Vector3 d1 = right * Mathf.Cos(a1) + up * Mathf.Sin(a1);
                Quad(e.Origin + d0 * ringR, e.Origin + d0 * (ringR + ringW),
                    e.Origin + d1 * (ringR + ringW), e.Origin + d1 * ringR, ringCol);
            }

            // 4. 向上与两侧飞溅的金属火星。
            int count = e.Kind == EffectKind.Parry ? G.ParrySparks : e.Kind == EffectKind.Clash ? G.ClashSparks : G.BlockSparks;
            for (int i = 0; i < count; i++)
            {
                float angle = i * C.SparkPhase + (i % 2 == 0 ? D.Half : -D.Half);
                float speed = Mathf.Lerp(G.SparkSpeedMin, G.SparkSpeedMax, (i % 5) / 4f);
                Vector3 dir = (right * Mathf.Cos(angle) + up * Mathf.Sin(angle) + e.Normal * D.Half).Normalized();
                Vector3 pos = e.Origin + dir * (speed * e.Age) + Vector3.Up * (G.SparkLift * e.Age - D.Half * G.SparkGravity * e.Age * e.Age);
                Vector3 tail = dir * (G.SparkLength * fade);
                Vector3 side = (up * Mathf.Cos(angle) - right * Mathf.Sin(angle)) * (G.SparkWidth * fade);
                Color sCol = new(G.CoreWhite.Lerp(sparkTint, t), fade);
                Quad(pos - tail, pos + side, pos + tail * D.Half, pos - side, sCol);
            }
        }

        _mesh.SurfaceEnd();
    }

    // 沿镜头平面指定角度绘制一条刃锋闪光线段。
    private void DrawOrientedLine(Vector3 origin, Vector3 right, Vector3 up, float angle, float halfLen, float halfW, Color color)
    {
        Vector3 dir = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
        Vector3 perp = (-right * Mathf.Sin(angle) + up * Mathf.Cos(angle)) * halfW;
        Quad(origin - dir * halfLen - perp, origin - dir * halfLen + perp,
            origin + dir * halfLen + perp, origin + dir * halfLen - perp, color);
    }

    // 向金属特效网格写入双三角形四边形。
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        _mesh.SurfaceSetColor(color);
        _mesh.SurfaceAddVertex(a); _mesh.SurfaceAddVertex(b); _mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(a); _mesh.SurfaceAddVertex(c); _mesh.SurfaceAddVertex(d);
    }
}
