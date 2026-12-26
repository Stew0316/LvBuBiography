using Godot;
using H = LvBuBiography.CombatHudSettings;
using E = LvBuBiography.EnvironmentSettings;

namespace LvBuBiography;

// 左下角可复用玄铁青铜八角战场小地图组件（方案 1 风格）：顶沿玄铁雕花地理铭牌（仅显示「城池 - 相对太守府八方位」）+ 实时地形等高线 + 方案 A 战争阴影 + 火盆与敌我标点。
public partial class BattleMinimapWidget : Control
{
    private const int MapTexSize = 112;
    private const int FogTexSize = 48;
    private const float FogUpdateInterval = 0.12f;

    private CombatHudContext _ctx;
    private Control _nameplateHost;
    private Label _locationLabel;
    private Control _mapCanvas;
    private Texture2D _frameTex, _plaqueTex;
    private Image _terrainImage, _fogImage;
    private ImageTexture _terrainTex, _fogTex;
    private readonly byte[] _terrainBytes = new byte[MapTexSize * MapTexSize * 4];
    private readonly byte[] _fogBytes = new byte[FogTexSize * FogTexSize * 4];
    private TerrainBiome _cachedBiome = (TerrainBiome)(-1);
    private TimeOfDayPreset _cachedTime = (TimeOfDayPreset)(-1);
    private float _fogTimer;
    private bool _wasFogActive;
    private Vector3 _lastCaptionPos = new(float.NaN, 0f, 0f);
    private string _lastCaptionLang = string.Empty;
    private bool _lastPausedStatic;
    private CharacterActor _lastPausedActor;
    private readonly Vector2[] _arrowPoly = new Vector2[4];
    private readonly Vector2[] _arrowOutline = new Vector2[5];

    public string CurrentLocationText => _locationLabel?.Text ?? string.Empty;

    // 初始化左下角锚点、顶沿玄铁雕花地理铭牌与下方八角青铜小地图画布。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _frameTex = H.LoadHudTexture(H.TexMinimapFrame);
        _plaqueTex = H.LoadHudTexture(H.TexIronMenuPlaque);

        float totalHeight = H.MinimapSize + H.MinimapCaptionHeight + 2f;
        AnchorLeft = 0f;
        AnchorTop = 1f;
        AnchorRight = 0f;
        AnchorBottom = 1f;
        OffsetLeft = H.MinimapLeft;
        OffsetRight = H.MinimapLeft + H.MinimapSize + 12f;
        OffsetTop = -H.MinimapBottom - totalHeight;
        OffsetBottom = -H.MinimapBottom;

        // 顶沿玄铁雕花地理铭牌（如「并州 - 西南侧」「演武院 - 中庭」，不显示昼夜/生态/天气等调试字样）。
        float plaqueW = 132f;
        _nameplateHost = new NameplateBackdrop(this)
        {
            Position = new Vector2((H.MinimapSize - plaqueW) * 0.5f, 0f),
            Size = new Vector2(plaqueW, H.MinimapCaptionHeight),
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(_nameplateHost);

        _locationLabel = new Label
        {
            Position = Vector2.Zero,
            Size = new Vector2(plaqueW, H.MinimapCaptionHeight),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Theme = H.CreateSongtiTheme(H.MinimapCaptionFont),
            MouseFilter = MouseFilterEnum.Ignore
        };
        _locationLabel.AddThemeColorOverride("font_color", H.IvoryText);
        _locationLabel.AddThemeConstantOverride("outline_size", 3);
        _locationLabel.AddThemeColorOverride("font_outline_color", new Color(0.02f, 0.02f, 0.02f, 0.96f));
        _nameplateHost.AddChild(_locationLabel);

        _mapCanvas = new MinimapOctagonCanvas(this)
        {
            Position = new Vector2(0f, H.MinimapCaptionHeight - 2f),
            Size = new Vector2(H.MinimapSize, H.MinimapSize),
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(_mapCanvas);

        _terrainImage = Image.CreateEmpty(MapTexSize, MapTexSize, false, Image.Format.Rgba8);
        _terrainTex = ImageTexture.CreateFromImage(_terrainImage);
        _fogImage = Image.CreateEmpty(FogTexSize, FogTexSize, false, Image.Format.Rgba8);
        _fogTex = ImageTexture.CreateFromImage(_fogImage);
    }

    // 绑定战斗 HUD 上下文并烘焙首帧地形底图与地理方位文字。
    public void Bind(CombatHudContext context)
    {
        _ctx = context;
        _cachedBiome = (TerrainBiome)(-1);
        RefreshLocationCaption();
        RebuildTerrainTextureIfNeeded();
        RebuildFogTexture();
        _mapCanvas?.QueueRedraw();
    }

    // 切换语言后刷新小地图地理方位文案。
    public void RefreshLocalized()
    {
        RefreshLocationCaption();
        _mapCanvas?.QueueRedraw();
    }

    // 推进地理方位计算、战争阴影贴图刷新与实时单位标点重绘（暂停静止时跳过无效重绘）。
    public void Advance(float delta)
    {
        RefreshLocationCaption();
        TerrainBiome prevBiome = _cachedBiome;
        TimeOfDayPreset prevTime = _cachedTime;
        RebuildTerrainTextureIfNeeded();
        bool fogUpdated = false;
        _fogTimer -= delta;
        if (_fogTimer <= 0f)
        {
            _fogTimer = FogUpdateInterval;
            RebuildFogTexture();
            fogUpdated = true;
        }
        bool paused = _ctx?.IsPaused?.Invoke() == true;
        var actor = _ctx?.GetActor?.Invoke();
        bool staticUnchanged = paused && delta <= 0f && !fogUpdated && prevBiome == _cachedBiome && prevTime == _cachedTime && _lastPausedStatic && _lastPausedActor == actor;
        if (staticUnchanged) return;
        _lastPausedStatic = paused;
        _lastPausedActor = actor;
        _mapCanvas?.QueueRedraw();
    }

    // 根据主控武将相对当前城池中心地标（太守府/中庭）的方位，仅在移动或语言变化时更新位置文字。
    private void RefreshLocationCaption()
    {
        if (_locationLabel == null) return;
        var actor = _ctx?.GetActor?.Invoke();
        MapRegionSpec region = _ctx?.GetMapRegion?.Invoke() ?? H.CourtyardRegion;
        Vector3 pos = actor != null && GodotObject.IsInstanceValid(actor) ? actor.GlobalPosition : region.CenterPoint;
        string lang = Localization.CurrentLanguage;
        if (!float.IsNaN(_lastCaptionPos.X) && lang == _lastCaptionLang && pos.DistanceSquaredTo(_lastCaptionPos) < 0.0625f)
            return;
        _lastCaptionPos = pos;
        _lastCaptionLang = lang;
        string text = region.FormatLocation(pos);
        if (_locationLabel.Text != text) _locationLabel.Text = text;
    }

    // 将单个 RGBA 像素写入连续字节缓冲区，替代逐像素 SetPixel 原生跨界调用。
    private static void WriteRgba(byte[] buf, int pixelIndex, Color c)
    {
        int o = pixelIndex * 4;
        buf[o] = (byte)Mathf.Clamp(Mathf.RoundToInt(c.R * 255f), 0, 255);
        buf[o + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(c.G * 255f), 0, 255);
        buf[o + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(c.B * 255f), 0, 255);
        buf[o + 3] = (byte)Mathf.Clamp(Mathf.RoundToInt(c.A * 255f), 0, 255);
    }

    // 仅在生态或昼夜切换时烘焙古风舆图风格地形、等高线、泥土古道与演武院城墙底图（批量 SetData 上传）。
    private void RebuildTerrainTextureIfNeeded()
    {
        var env = _ctx?.GetEnvironment?.Invoke();
        TerrainBiome biome = env?.Biome ?? TerrainBiome.Stone;
        TimeOfDayPreset time = env?.TimeOfDay ?? TimeOfDayPreset.Day;
        if (biome == _cachedBiome && time == _cachedTime) return;
        _cachedBiome = biome;
        _cachedTime = time;

        Vector4 bounds = env?.Vision?.WorldBounds ?? new Vector4(E.VisionWorldMinX, E.VisionWorldMaxX, E.VisionWorldMinZ, E.VisionWorldMaxZ);
        Color baseColor = biome switch
        {
            TerrainBiome.Grassland => new Color(0.41f, 0.45f, 0.27f, 0.98f),
            TerrainBiome.Desert => new Color(0.66f, 0.52f, 0.32f, 0.98f),
            TerrainBiome.Snowfield => new Color(0.66f, 0.72f, 0.78f, 0.98f),
            _ => new Color(0.44f, 0.42f, 0.34f, 0.98f)
        };
        Color roadColor = biome == TerrainBiome.Snowfield
            ? new Color(0.55f, 0.59f, 0.64f, 0.98f)
            : new Color(0.68f, 0.58f, 0.41f, 0.98f);
        if (time == TimeOfDayPreset.Night) { baseColor = baseColor.Darkened(0.42f); roadColor = roadColor.Darkened(0.42f); }
        else if (time == TimeOfDayPreset.Dusk) { baseColor = baseColor.Lerp(new Color(0.52f, 0.34f, 0.20f, 0.98f), 0.30f); }

        float spanX = Mathf.Max(0.01f, bounds.Y - bounds.X);
        float spanZ = Mathf.Max(0.01f, bounds.W - bounds.Z);

        for (int py = 0; py < MapTexSize; py++)
        {
            float v = (py + 0.5f) / MapTexSize;
            float wz = bounds.Z + v * spanZ;
            int rowBase = py * MapTexSize;
            for (int px = 0; px < MapTexSize; px++)
            {
                float u = (px + 0.5f) / MapTexSize;
                float wx = bounds.X + u * spanX;
                if (!IsInsideInnerOctagon(u, v))
                {
                    WriteRgba(_terrainBytes, rowBase + px, Colors.Transparent);
                    continue;
                }

                float h = wx >= E.FieldMinX ? E.SampleFieldHeight(wx, wz) : 0f;
                Color c = baseColor;

                if (wx >= -14.5f && wx <= 14.5f && wz >= -13.5f && wz <= 13.5f)
                    c = c.Lerp(new Color(0.58f, 0.52f, 0.41f, 0.98f), 0.45f);

                float roadDist = Mathf.Abs(wz - Mathf.Sin(wx * 0.10f) * 2.2f);
                if (wx >= 11.5f && roadDist < 2.2f)
                    c = c.Lerp(roadColor, 1f - roadDist / 2.2f);

                if (h > 0.30f)
                {
                    float t = Mathf.Clamp(h / 3.4f, 0f, 1f);
                    c = c.Lerp(new Color(0.76f, 0.65f, 0.44f, 0.98f), t * 0.58f);
                }
                else if (h < -0.30f)
                {
                    float t = Mathf.Clamp(-h / 2.4f, 0f, 1f);
                    c = c.Lerp(new Color(0.18f, 0.28f, 0.35f, 0.98f), t * 0.68f);
                }

                float contour = Mathf.Abs(Mathf.PosMod(h * 1.25f + 0.5f, 1f) - 0.5f);
                if (Mathf.Abs(h) > 0.38f && contour < 0.065f)
                    c = c.Darkened(0.38f);

                bool onWest = Mathf.Abs(wx - (-14.5f)) < 0.95f && wz >= -13.5f && wz <= 13.5f;
                bool onNS = (Mathf.Abs(wz - (-13.5f)) < 0.95f || Mathf.Abs(wz - 13.5f) < 0.95f) && wx >= -14.5f && wx <= 14.5f;
                bool onEastWall = Mathf.Abs(wx - 14.5f) < 0.95f && wz >= -13.5f && wz <= 13.5f && Mathf.Abs(wz) > 3.6f;
                bool onEastGate = Mathf.Abs(wx - 14.5f) < 0.95f && Mathf.Abs(wz) <= 3.6f;
                if (onWest || onNS || onEastWall)
                    c = new Color(0.62f, 0.61f, 0.57f, 1f);
                else if (onEastGate)
                    c = new Color(0.68f, 0.44f, 0.24f, 1f);

                float edgeMargin = InnerOctagonEdgeMargin(u, v);
                if (edgeMargin < 0.08f)
                    c = c.Darkened((1f - edgeMargin / 0.08f) * 0.46f);

                WriteRgba(_terrainBytes, rowBase + px, c);
            }
        }
        _terrainImage.SetData(MapTexSize, MapTexSize, false, Image.Format.Rgba8, _terrainBytes);
        _terrainTex.Update(_terrainImage);
    }

    // 按方案 A 战争阴影当前探索贴图同步刷新八角小地图暗雾层（无阴影时直接跳过零上传）。
    private void RebuildFogTexture()
    {
        var vision = _ctx?.GetEnvironment?.Invoke()?.Vision;
        bool active = vision != null && vision.IsShadowActive;
        if (!active)
        {
            if (!_wasFogActive) return;
            _wasFogActive = false;
            System.Array.Clear(_fogBytes, 0, _fogBytes.Length);
            _fogImage.SetData(FogTexSize, FogTexSize, false, Image.Format.Rgba8, _fogBytes);
            _fogTex.Update(_fogImage);
            return;
        }
        _wasFogActive = true;
        Vector4 bounds = vision.WorldBounds;
        float spanX = Mathf.Max(0.01f, bounds.Y - bounds.X);
        float spanZ = Mathf.Max(0.01f, bounds.W - bounds.Z);

        for (int py = 0; py < FogTexSize; py++)
        {
            float v = (py + 0.5f) / FogTexSize;
            float wz = bounds.Z + v * spanZ;
            int rowBase = py * FogTexSize;
            for (int px = 0; px < FogTexSize; px++)
            {
                float u = (px + 0.5f) / FogTexSize;
                int o = (rowBase + px) * 4;
                if (!IsInsideInnerOctagon(u, v))
                {
                    _fogBytes[o] = _fogBytes[o + 1] = _fogBytes[o + 2] = _fogBytes[o + 3] = 0;
                    continue;
                }
                float wx = bounds.X + u * spanX;
                float vis = vision.SampleVisibility(wx, wz);
                byte alphaByte = (byte)Mathf.Clamp(Mathf.RoundToInt((1f - vis) * 0.68f * 255f), 0, 174);
                _fogBytes[o] = 5;
                _fogBytes[o + 1] = 9;
                _fogBytes[o + 2] = 15;
                _fogBytes[o + 3] = alphaByte;
            }
        }
        _fogImage.SetData(FogTexSize, FogTexSize, false, Image.Format.Rgba8, _fogBytes);
        _fogTex.Update(_fogImage);
    }

    // 匹配 Minimap_Frame.png 精确内窗口的八角裁剪判定。
    private static bool IsInsideInnerOctagon(float u, float v)
    {
        float dx = Mathf.Abs(u - 0.5f);
        float dy = Mathf.Abs(v - 0.5f);
        return dx <= 0.422f && dy <= 0.422f && (dx + dy) <= 0.602f;
    }

    // 返回点到八角内窗口边界的最小归一化距离。
    private static float InnerOctagonEdgeMargin(float u, float v)
    {
        float dx = Mathf.Abs(u - 0.5f);
        float dy = Mathf.Abs(v - 0.5f);
        return Mathf.Min(Mathf.Min(0.422f - dx, 0.422f - dy), 0.602f - (dx + dy));
    }

    // 将世界 X/Z 坐标映射到八角小地图内窗像素坐标。
    private Vector2 WorldToMap(Vector3 worldPos, Vector4 bounds, float size)
    {
        float u = Mathf.Clamp((worldPos.X - bounds.X) / Mathf.Max(0.01f, bounds.Y - bounds.X), 0.10f, 0.90f);
        float v = Mathf.Clamp((worldPos.Z - bounds.Z) / Mathf.Max(0.01f, bounds.W - bounds.Z), 0.10f, 0.90f);
        return new Vector2(u * size, v * size);
    }

    // 绘制小地图外投影、舆图底图、战争阴影、火盆光点、敌我标点与顶层青铜回纹八角外框。
    private void DrawOctagonMap(Control canvas)
    {
        float s = H.MinimapSize;
        Rect2 fullRect = new(Vector2.Zero, new Vector2(s, s));

        // 11 点钟外投影（右下偏移柔和暗影）
        canvas.DrawCircle(new Vector2(s * 0.5f + 3f, s * 0.5f + 4f), s * 0.46f, H.DropShadowOuter);

        if (_terrainTex != null) canvas.DrawTextureRect(_terrainTex, fullRect, false);
        if (_fogTex != null) canvas.DrawTextureRect(_fogTex, fullRect, false);

        var env = _ctx?.GetEnvironment?.Invoke();
        Vector4 bounds = env?.Vision?.WorldBounds ?? new Vector4(E.VisionWorldMinX, E.VisionWorldMaxX, E.VisionWorldMinZ, E.VisionWorldMaxZ);

        var lights = env?.VisionLightSources;
        if (lights != null)
        {
            for (int i = 0; i < lights.Count; i++)
            {
                var src = lights[i];
                if (src == null || !src.IsVisionLightActive) continue;
                Vector2 pt = WorldToMap(src.LightWorldPosition, bounds, s);
                if (!IsInsideInnerOctagon(pt.X / s, pt.Y / s)) continue;
                canvas.DrawCircle(pt, 6.2f, new Color(1.0f, 0.68f, 0.22f, 0.28f));
                canvas.DrawCircle(pt, 3.0f, H.MinimapLightDot);
                canvas.DrawCircle(pt, 1.4f, new Color(1.0f, 0.96f, 0.78f, 0.95f));
            }
        }

        var soldiers = _ctx?.GetSoldiers?.Invoke();
        if (soldiers != null)
        {
            foreach (var unit in soldiers)
            {
                if (unit == null || !GodotObject.IsInstanceValid(unit) || unit.IsDefeated || unit.VisionHidden) continue;
                Vector2 pt = WorldToMap(unit.GlobalPosition, bounds, s);
                if (!IsInsideInnerOctagon(pt.X / s, pt.Y / s)) continue;
                canvas.DrawCircle(pt, 3.2f, new Color(0.12f, 0.04f, 0.03f, 0.85f));
                canvas.DrawCircle(pt, 2.2f, new Color(0.86f, 0.25f, 0.16f, 0.95f));
            }
        }

        var actor = _ctx?.GetActor?.Invoke();
        var enemies = _ctx?.GetEnemyGenerals?.Invoke();
        if (enemies != null)
        {
            foreach (var enemy in enemies)
            {
                if (enemy == null || !GodotObject.IsInstanceValid(enemy) || enemy == actor || enemy.IsDefeated || enemy.VisionHidden || !enemy.Visible)
                    continue;
                Vector2 pt = WorldToMap(enemy.GlobalPosition, bounds, s);
                if (!IsInsideInnerOctagon(pt.X / s, pt.Y / s)) continue;
                canvas.DrawCircle(pt, 5.2f, new Color(0.08f, 0.03f, 0.02f, 0.92f));
                canvas.DrawCircle(pt, 3.8f, H.MinimapEnemyDot);
                canvas.DrawArc(pt, 3.8f, 0f, Mathf.Tau, 18, H.BronzeBright, 1.1f, true);
            }
        }

        if (actor != null && GodotObject.IsInstanceValid(actor))
        {
            Vector2 p = WorldToMap(actor.GlobalPosition, bounds, s);
            Vector3 fwd = Vector3.Back.Rotated(Vector3.Up, actor.Heading);
            Vector2 dir = new Vector2(fwd.X, fwd.Z).Normalized();
            if (dir.LengthSquared() < 0.01f) dir = Vector2.Right;
            Vector2 perp = new(-dir.Y, dir.X);
            _arrowPoly[0] = p + dir * 8.5f;
            _arrowPoly[1] = p - dir * 5.6f + perp * 5.5f;
            _arrowPoly[2] = p - dir * 2.4f;
            _arrowPoly[3] = p - dir * 5.6f - perp * 5.5f;
            _arrowOutline[0] = _arrowPoly[0];
            _arrowOutline[1] = _arrowPoly[1];
            _arrowOutline[2] = _arrowPoly[2];
            _arrowOutline[3] = _arrowPoly[3];
            _arrowOutline[4] = _arrowPoly[0];
            canvas.DrawColoredPolygon(_arrowPoly, new Color(0.99f, 0.90f, 0.56f, 1f));
            canvas.DrawPolyline(_arrowOutline, new Color(0.16f, 0.10f, 0.04f, 0.96f), 1.4f, true);
        }

        if (_frameTex != null)
            canvas.DrawTextureRect(_frameTex, fullRect, false);
    }

    // 顶沿玄铁雕花地理铭牌背景绘制子控件。
    private sealed partial class NameplateBackdrop : Control
    {
        private readonly BattleMinimapWidget _owner;

        // 绑定宿主小地图组件。
        public NameplateBackdrop(BattleMinimapWidget owner) => _owner = owner;

        // 使用方案 1 实绘玄铁雕花牌匾贴图承托地理方位文字。
        public override void _Draw()
        {
            Rect2 r = new(Vector2.Zero, Size);
            DrawRect(new Rect2(r.Position + new Vector2(2f, 3f), r.Size), H.DropShadowOuter, true);
            if (_owner._plaqueTex != null)
                DrawTextureRect(_owner._plaqueTex, r, false);
            else
                DrawRect(r, H.ForgedIronDark, true);
        }
    }

    // 内部八角地图绘制子控件。
    private sealed partial class MinimapOctagonCanvas : Control
    {
        private readonly BattleMinimapWidget _owner;

        // 绑定宿主小地图组件。
        public MinimapOctagonCanvas(BattleMinimapWidget owner) => _owner = owner;

        // 委托宿主绘制八角小地图所有图层。
        public override void _Draw() => _owner.DrawOctagonMap(this);
    }
}
