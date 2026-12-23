using Godot;
using H = LvBuBiography.CombatHudSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 左上角可复用武将状态组件：1:1 还原效果图古铜破框头像（吕布手绘立绘与破框双雉鸡翎）+ 动态古铜盾形 Lv.x 徽章 + 光泽斜切红血条/金架势条 + 立体朱红战意珠。
public partial class HeroStatusWidget : Control
{
    private CombatHudContext _ctx;
    private Font _font;
    private Texture2D _lvBuPortraitTex;
    private float _clock;

    // 初始化左上角锚点、绘图字体并加载吕布手绘破框头像贴图。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _font = Localization.CreateTheme(H.HeroNameFont).DefaultFont;
        _lvBuPortraitTex = H.LoadHudTexture(H.TexPortraitLvBu);

        AnchorLeft = 0f;
        AnchorTop = 0f;
        AnchorRight = 0f;
        AnchorBottom = 0f;
        OffsetLeft = H.HeroLeft;
        OffsetTop = H.HeroTop;
        OffsetRight = H.HeroLeft + H.HeroWidth;
        OffsetBottom = H.HeroTop + H.HeroHeight;
    }

    // 绑定战斗 HUD 数据源。
    public void Bind(CombatHudContext context)
    {
        _ctx = context;
        QueueRedraw();
    }

    // 推进破防闪烁与武神光效时钟并请求重绘。
    public void Advance(float delta)
    {
        _clock += delta;
        QueueRedraw();
    }

    // 绘制 1:1 效果图风格的武将状态区（右侧斜切双条 + 战意珠 + 左侧破框立绘头像 + 左下盾形等级徽章）。
    public override void _Draw()
    {
        var actor = _ctx?.GetActor?.Invoke();
        if (actor == null || _font == null) return;

        bool isLvBu = actor.Definition.HasWarGodUltimate;
        bool isWeiYan = !isLvBu && actor.Definition.UltimateSkill == WeiYanUltimateSettings.SkillId;
        bool isZhaoYun = !isLvBu && !isWeiYan;

        Vector2 center = new(H.PortraitCenterX, H.PortraitCenterY);
        float barX = H.BarStartX;
        float barW = H.BarWidth;

        // 1. 右侧深墨底衬（与效果图一致的柔和暗青黑斜切金属框，托起姓名、双条与战意珠）。
        var plate = new Vector2[]
        {
            new(center.X + 18f, 34f),
            new(barX + barW + 18f, 34f),
            new(barX + barW - 2f, 108f),
            new(center.X + 18f, 108f)
        };
        DrawColoredPolygon(plate, new Color(0.055f, 0.058f, 0.052f, 0.86f));
        DrawPolyline(new Vector2[] { plate[0], plate[1], plate[2], plate[3] }, new Color(0.76f, 0.65f, 0.43f, 0.72f), 1.6f, true);
        DrawLine(new Vector2(center.X + 26f, 36.5f), new Vector2(barX + barW + 14f, 36.5f), new Color(0.95f, 0.86f, 0.62f, 0.28f), 1.0f, true);

        // 2. 武将姓名。
        string name = Localization.TrText(actor.Definition.DisplayName);
        Color nameColor = actor.IsUltimateActive ? H.GoldHighlight : H.IvoryText;
        DrawOutlinedText(name, new Vector2(barX + 6f, 52f), H.HeroNameFont, nameColor);

        // 3. 生命条（朱红立体渐变斜切条 + 顶沿金属高光）。
        float maxHp = Mathf.Max(1f, actor.EffectiveMaxHealth);
        float shownHp = Mathf.Clamp(_ctx.GetDisplayedHealth?.Invoke() ?? actor.Health, 0f, maxHp);
        float hpRatio = shownHp / maxHp;
        Rect2 hpRect = new(barX + 4f, 57f, barW, H.HpBarHeight);
        DrawGlossySlantedBar(hpRect, hpRatio,
            new Color(0.62f, 0.12f, 0.10f, 1f),
            new Color(0.88f, 0.24f, 0.17f, 1f),
            new Color(0.98f, 0.56f, 0.44f, 0.58f),
            actor.IsUltimateActive ? H.GoldHighlight : H.BronzeBorder);
        string hpText = $"{Mathf.CeilToInt(shownHp)} / {Mathf.CeilToInt(maxHp)}";
        DrawOutlinedText(hpText, new Vector2(hpRect.Position.X + 8f, hpRect.Position.Y + 13.5f), H.HeroNumFont, H.IvoryText);

        // 4. 架势条（古铜鎏金光泽条，破防时脉冲告警）。
        if (actor.MaxPosture > 0f)
        {
            float postureRatio = Mathf.Clamp(actor.Posture / actor.MaxPosture, 0f, D.Unit);
            Rect2 poRect = new(barX + 4f, 79f, barW - 18f, H.PostureBarHeight);
            Color poBot = actor.IsPostureBroken
                ? H.CrimsonFill.Lerp(new Color(0.68f, 0.46f, 0.15f, 1f), 0.5f + 0.5f * Mathf.Sin(_clock * 11f))
                : new Color(0.66f, 0.47f, 0.16f, 1f);
            Color poTop = actor.IsPostureBroken ? H.CrimsonGlow : new Color(0.93f, 0.77f, 0.36f, 1f);
            DrawGlossySlantedBar(poRect, postureRatio, poBot, poTop, new Color(1f, 0.96f, 0.76f, 0.55f), H.BronzeBorder);
            string poText = $"{Mathf.CeilToInt(actor.Posture)} / {Mathf.CeilToInt(actor.MaxPosture)}";
            DrawOutlinedText(poText, new Vector2(poRect.Position.X + 8f, poRect.Position.Y + 11.2f), H.HeroLevelFont - 1, H.IvoryText);
        }

        // 5. 立体光泽战意红珠（1:1 对应效果图血条下方的发光朱红圆珠）。
        if (actor.SupportsPeerlessMomentum)
        {
            int maxPips = Mathf.Clamp(actor.EffectivePeerlessMaxStacks, 1, 6);
            int filled = Mathf.Clamp(actor.PeerlessStacks, 0, maxPips);
            float pipY = 100f;
            for (int i = 0; i < maxPips; i++)
                DrawRubyOrbPip(new Vector2(barX + 10f + i * H.PipGap, pipY), H.PipSize * 0.48f, i < filled, filled >= maxPips);
        }

        // 6. 左侧 1:1 效果图破框古铜圆头像（吕布直接贴手绘高清图；切换魏延/赵云时绘制同风格古铜圆徽）。
        if (isLvBu && _lvBuPortraitTex != null)
        {
            // Portrait_LvBu.png 原尺寸 124x124，圆心在 (74, 75)，完整覆盖破框双红翎。
            Rect2 dst = new(center.X - 74f, center.Y - 75f, 124f, 124f);
            if (actor.IsUltimateActive)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(_clock * 6f);
                DrawCircle(center, H.PortraitRadius + 5f, new Color(1.0f, 0.45f, 0.15f, 0.28f * pulse));
            }
            DrawTextureRect(_lvBuPortraitTex, dst, false);
        }
        else
        {
            DrawSecondaryGeneralPortrait(center, H.PortraitRadius, isWeiYan, isZhaoYun, actor.IsUltimateActive);
        }

        // 7. 左下角古铜盾形等级徽章（精确覆盖原 Lv.4 位置，动态显示真实 Lv.1~Lv.20）。
        int level = isLvBu ? (_ctx.GetProgression?.Invoke()?.Level ?? 1) : 1;
        DrawLevelShieldBadge(new Vector2(center.X - 33f, center.Y + 20f), $"Lv.{level}");
    }

    // 绘制带上下质感渐变与斜切右端的立体金属状态条。
    private void DrawGlossySlantedBar(Rect2 rect, float ratio, Color botColor, Color topColor, Color sheenColor, Color borderColor)
    {
        float slant = rect.Size.Y * 0.55f;
        var track = new Vector2[]
        {
            rect.Position,
            rect.Position + new Vector2(rect.Size.X, 0f),
            rect.Position + new Vector2(rect.Size.X - slant, rect.Size.Y),
            rect.Position + new Vector2(0f, rect.Size.Y)
        };
        DrawColoredPolygon(track, new Color(0.06f, 0.05f, 0.045f, 0.94f));

        float fw = Mathf.Clamp(ratio, 0f, 1f) * rect.Size.X;
        if (fw > 2f)
        {
            float fSlant = Mathf.Min(slant, fw * 0.45f);
            float midY = rect.Position.Y + rect.Size.Y * 0.50f;
            float midSlant = fSlant * 0.50f;
            // 上半亮色高光层
            DrawColoredPolygon(new Vector2[]
            {
                rect.Position + new Vector2(1f, 1f),
                rect.Position + new Vector2(fw - 0.5f, 1f),
                new Vector2(rect.Position.X + Mathf.Max(1f, fw - midSlant), midY),
                new Vector2(rect.Position.X + 1f, midY)
            }, topColor);
            // 下半厚重暗色层
            DrawColoredPolygon(new Vector2[]
            {
                new Vector2(rect.Position.X + 1f, midY),
                new Vector2(rect.Position.X + Mathf.Max(1f, fw - midSlant), midY),
                rect.Position + new Vector2(Mathf.Max(1f, fw - fSlant), rect.Size.Y - 1f),
                rect.Position + new Vector2(1f, rect.Size.Y - 1f)
            }, botColor);
            // 顶部细镜面高光丝
            DrawLine(rect.Position + new Vector2(2f, 2f), rect.Position + new Vector2(Mathf.Max(2f, fw - 3f), 2f), sheenColor, 1.4f, true);
        }
        DrawPolyline(new Vector2[] { track[0], track[1], track[2], track[3], track[0] }, borderColor, 1.4f, true);
    }

    // 绘制效果图同款立体光泽朱红战意圆珠（点亮时带高光与红晕，未点亮时为暗红凹槽珠）。
    private void DrawRubyOrbPip(Vector2 center, float r, bool lit, bool maxed)
    {
        DrawCircle(center, r + 1.2f, new Color(0.04f, 0.03f, 0.03f, 0.92f));
        if (lit)
        {
            Color glow = maxed ? new Color(1.0f, 0.72f, 0.22f, 0.42f) : new Color(0.96f, 0.24f, 0.16f, 0.36f);
            DrawCircle(center, r + 3.2f, glow);
            DrawCircle(center, r, maxed ? new Color(0.95f, 0.62f, 0.16f, 1f) : new Color(0.84f, 0.18f, 0.13f, 1f));
            DrawCircle(center + new Vector2(-r * 0.30f, -r * 0.30f), r * 0.36f, new Color(1f, 0.92f, 0.84f, 0.85f));
            DrawArc(center, r, 0f, Mathf.Tau, 20, H.BronzeBright, 1.0f, true);
        }
        else
        {
            DrawCircle(center, r, new Color(0.24f, 0.09f, 0.08f, 0.88f));
            DrawCircle(center + new Vector2(-r * 0.25f, -r * 0.25f), r * 0.24f, new Color(0.55f, 0.26f, 0.22f, 0.45f));
            DrawArc(center, r, 0f, Mathf.Tau, 18, H.BronzeDim, 1.0f, true);
        }
    }

    // 绘制与效果图同款古铜尖底盾形 Lv.x 等级徽章。
    private void DrawLevelShieldBadge(Vector2 c, string text)
    {
        float w = 21f;
        float h = 19f;
        Vector2[] shield =
        {
            c + new Vector2(0f, -h),
            c + new Vector2(w * 0.86f, -h * 0.42f),
            c + new Vector2(w * 0.94f, h * 0.30f),
            c + new Vector2(0f, h),
            c + new Vector2(-w * 0.94f, h * 0.30f),
            c + new Vector2(-w * 0.86f, -h * 0.42f)
        };
        Vector2[] closed = { shield[0], shield[1], shield[2], shield[3], shield[4], shield[5], shield[0] };
        DrawColoredPolygon(shield, new Color(0.10f, 0.095f, 0.085f, 0.98f));
        DrawPolyline(closed, new Color(0.22f, 0.18f, 0.12f, 1f), 3.4f, true);
        DrawPolyline(closed, new Color(0.78f, 0.67f, 0.44f, 0.96f), 1.8f, true);

        Vector2 ts = _font.GetStringSize(text, HorizontalAlignment.Left, -1, H.HeroLevelFont);
        DrawOutlinedText(text, c + new Vector2(-ts.X * 0.5f, ts.Y * 0.30f), H.HeroLevelFont, new Color(0.96f, 0.91f, 0.78f, 1f));
    }

    // 切换魏延/赵云时绘制同配色古铜双环武将头像徽章。
    private void DrawSecondaryGeneralPortrait(Vector2 c, float r, bool isWeiYan, bool isZhaoYun, bool ultimateActive)
    {
        Color bg = isWeiYan ? new Color(0.07f, 0.16f, 0.11f, 1f) : new Color(0.08f, 0.14f, 0.22f, 1f);
        Color accent = isWeiYan ? new Color(0.45f, 0.78f, 0.50f, 1f) : new Color(0.76f, 0.88f, 1.0f, 1f);
        DrawCircle(c, r + 2f, H.ObsidianDeep);
        DrawCircle(c, r - 2f, bg);
        string initial = isWeiYan ? "魏" : isZhaoYun ? "赵" : "将";
        Vector2 s = _font.GetStringSize(initial, HorizontalAlignment.Left, -1, 30);
        DrawOutlinedText(initial, c + new Vector2(-s.X * 0.5f, s.Y * 0.32f), 30, ultimateActive ? H.GoldHighlight : accent);
        DrawArc(c, r + 0.5f, 0f, Mathf.Tau, 48, H.BronzeBorder, 3.2f, true);
        DrawArc(c, r - 3.5f, 0f, Mathf.Tau, 48, H.BronzeDim, 1.2f, true);
    }

    // 绘制带 4 向深黑描边的清晰端游文字。
    private void DrawOutlinedText(string text, Vector2 pos, int fontSize, Color color)
    {
        Color o = new(0.02f, 0.02f, 0.02f, 0.90f);
        DrawString(_font, pos + new Vector2(-1f, 0f), text, HorizontalAlignment.Left, -1, fontSize, o);
        DrawString(_font, pos + new Vector2(1f, 0f), text, HorizontalAlignment.Left, -1, fontSize, o);
        DrawString(_font, pos + new Vector2(0f, -1f), text, HorizontalAlignment.Left, -1, fontSize, o);
        DrawString(_font, pos + new Vector2(0f, 1.2f), text, HorizontalAlignment.Left, -1, fontSize, o);
        DrawString(_font, pos, text, HorizontalAlignment.Left, -1, fontSize, color);
    }
}
