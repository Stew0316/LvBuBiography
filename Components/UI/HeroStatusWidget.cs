using Godot;
using H = LvBuBiography.CombatHudSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 左上角可复用武将状态组件（方案 1 锻铁重甲雕花风格）：破框双雉鸡翎头像 + 玄铁尖尾双层厚框红血条/金架势条 + 11 点钟统一高光 + 链连朱红战意珠 + 思源宋体与衬线数字。
public partial class HeroStatusWidget : Control
{
    private CombatHudContext _ctx;
    private Font _songtiFont, _numFont;
    private Texture2D _lvBuPortraitTex, _railTex;
    private float _clock;

    // 初始化左上角锚点、思源宋体与衬线数字体并加载手绘立绘与锻铁底纹贴图。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _songtiFont = H.GetSongtiFont();
        _numFont = H.GetSerifNumberFont();
        _lvBuPortraitTex = H.LoadHudTexture(H.TexPortraitLvBu);
        _railTex = H.LoadHudTexture(H.TexIronActionBarRail);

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

    private readonly Vector2[] _plateScratch = new Vector2[5];
    private readonly Vector2[] _plateShadowScratch = new Vector2[5];
    private readonly Vector2[] _barOuterScratch = new Vector2[5];
    private readonly Vector2[] _barOuterClosedScratch = new Vector2[6];
    private readonly Vector2[] _barTrackScratch = new Vector2[5];
    private CharacterActor _lastDrawnActor;
    private int _lastShownHp = -1, _lastMaxHp = -1, _lastPosture = -1, _lastMaxPosture = -1, _lastStacks = -1, _lastLevel = -1;
    private string _lastHeroLang = string.Empty;

    // 推进破防闪烁与武神光效时钟，并在状态数值变化或存在脉冲动画时请求重绘。
    public void Advance(float delta)
    {
        _clock += delta;
        var actor = _ctx?.GetActor?.Invoke();
        if (actor == null) return;
        bool animated = actor.IsPostureBroken || actor.IsUltimateActive;
        int shownHp = Mathf.CeilToInt(_ctx.GetDisplayedHealth?.Invoke() ?? actor.Health);
        int maxHp = Mathf.CeilToInt(Mathf.Max(1f, actor.EffectiveMaxHealth));
        int posture = Mathf.CeilToInt(actor.Posture);
        int maxPosture = Mathf.CeilToInt(actor.MaxPosture);
        int stacks = actor.PeerlessStacks;
        int level = actor.Definition.HasWarGodUltimate ? (_ctx.GetProgression?.Invoke()?.Level ?? 1) : 1;
        string lang = Localization.CurrentLanguage;
        if (animated || actor != _lastDrawnActor || shownHp != _lastShownHp || maxHp != _lastMaxHp ||
            posture != _lastPosture || maxPosture != _lastMaxPosture || stacks != _lastStacks ||
            level != _lastLevel || lang != _lastHeroLang)
        {
            _lastDrawnActor = actor;
            _lastShownHp = shownHp;
            _lastMaxHp = maxHp;
            _lastPosture = posture;
            _lastMaxPosture = maxPosture;
            _lastStacks = stacks;
            _lastLevel = level;
            _lastHeroLang = lang;
            QueueRedraw();
        }
    }

    // 绘制方案 1 锻铁雕花风格的武将状态区（尖尾重铁血条架势条 + 链连战意红珠 + 破框立绘头像 + 玄铁盾形等级徽章）。
    public override void _Draw()
    {
        var actor = _ctx?.GetActor?.Invoke();
        if (actor == null || _songtiFont == null) return;

        bool isLvBu = actor.Definition.HasWarGodUltimate;
        bool isWeiYan = !isLvBu && actor.Definition.UltimateSkill == WeiYanUltimateSettings.SkillId;
        bool isZhaoYun = !isLvBu && !isWeiYan;

        Vector2 center = new(H.PortraitCenterX, H.PortraitCenterY);
        float barX = H.BarStartX;
        float barW = H.BarWidth;

        // 1. 右侧暗铁雕花承托背板（三层厚度：外投影 + 锻铁底纹 + 11 点钟暖金高光细线）。
        DrawForgedBackingPlate(center, barX, barW);

        // 2. 武将姓名（思源宋体 + 卷云金属饰线）。
        string name = Localization.TrText(actor.Definition.DisplayName);
        Color nameColor = actor.IsUltimateActive ? H.GoldHighlight : H.IvoryText;
        DrawOutlinedText(_songtiFont, name, new Vector2(barX + 6f, 47f), H.HeroNameFont, nameColor);

        // 3. 生命条（玄铁重框 + 尖尾戟首收束 + 深槽矿彩朱红填充 + 11 点钟内阴与细高光）。
        float maxHp = Mathf.Max(1f, actor.EffectiveMaxHealth);
        float shownHp = Mathf.Clamp(_ctx.GetDisplayedHealth?.Invoke() ?? actor.Health, 0f, maxHp);
        float hpRatio = shownHp / maxHp;
        Rect2 hpRect = new(barX + 2f, 54f, barW, H.HpBarHeight);
        DrawForgedPointedBar(hpRect, hpRatio, H.CrimsonDark, H.CrimsonFill,
            new Color(0.98f, 0.56f, 0.42f, 0.45f),
            actor.IsUltimateActive ? H.GoldHighlight : H.BronzeBorder);
        string hpText = $"{Mathf.CeilToInt(shownHp)} / {Mathf.CeilToInt(maxHp)}";
        Vector2 hpSize = _numFont.GetStringSize(hpText, HorizontalAlignment.Left, -1, H.HeroNumFont);
        DrawOutlinedText(_numFont, hpText, new Vector2(hpRect.Position.X + (hpRect.Size.X - hpSize.X) * 0.46f, hpRect.Position.Y + 13.8f), H.HeroNumFont, H.IvoryText);

        // 4. 架势条（略短尖尾玄铁重框 + 沉稳鎏金填槽，破防时脉冲告警）。
        if (actor.MaxPosture > 0f)
        {
            float postureRatio = Mathf.Clamp(actor.Posture / actor.MaxPosture, 0f, D.Unit);
            Rect2 poRect = new(barX + 2f, 78f, barW - 24f, H.PostureBarHeight);
            Color poBot = actor.IsPostureBroken
                ? H.CrimsonFill.Lerp(H.GoldPostureDark, 0.5f + 0.5f * Mathf.Sin(_clock * 11f))
                : H.GoldPostureDark;
            Color poTop = actor.IsPostureBroken ? H.CrimsonGlow : H.GoldPosture;
            DrawForgedPointedBar(poRect, postureRatio, poBot, poTop, new Color(1f, 0.94f, 0.72f, 0.42f), H.BronzeBorder);
            string poText = $"{Mathf.CeilToInt(actor.Posture)} / {Mathf.CeilToInt(actor.MaxPosture)}";
            Vector2 poSize = _numFont.GetStringSize(poText, HorizontalAlignment.Left, -1, H.HeroLevelFont - 1);
            DrawOutlinedText(_numFont, poText, new Vector2(poRect.Position.X + (poRect.Size.X - poSize.X) * 0.46f, poRect.Position.Y + 11.4f), H.HeroLevelFont - 1, H.IvoryText);
        }

        // 5. 暗铜铁链串联的立体朱红战意珠（呼应定稿图血条下方的四颗镶铜战意珠）。
        if (actor.SupportsPeerlessMomentum)
        {
            int maxPips = Mathf.Clamp(actor.EffectivePeerlessMaxStacks, 1, 6);
            int filled = Mathf.Clamp(actor.PeerlessStacks, 0, maxPips);
            float pipY = 104f;
            float firstX = barX + 12f;
            if (maxPips > 1)
            {
                float lastX = firstX + (maxPips - 1) * H.PipGap;
                DrawLine(new Vector2(firstX, pipY), new Vector2(lastX, pipY), new Color(0.14f, 0.12f, 0.10f, 0.95f), 4.0f, true);
                DrawLine(new Vector2(firstX, pipY - 0.5f), new Vector2(lastX, pipY - 0.5f), H.BronzeBorder, 1.4f, true);
            }
            for (int i = 0; i < maxPips; i++)
                DrawRubyOrbPip(new Vector2(firstX + i * H.PipGap, pipY), H.PipSize * 0.52f, i < filled, filled >= maxPips);
        }

        // 6. 左侧破框玄铁古铜圆头像（外投影 + 11 点钟金属环高光 + 四向古铜菱钉 + 吕布破框双红翎）。
        DrawCircle(center + new Vector2(3f, 4f), H.PortraitRadius + 5f, H.DropShadowOuter);
        if (isLvBu && _lvBuPortraitTex != null)
        {
            if (actor.IsUltimateActive)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(_clock * 6f);
                DrawCircle(center, H.PortraitRadius + 7f, new Color(1.0f, 0.42f, 0.14f, 0.34f * pulse));
            }
            // 11 点钟左上锐利金属外环高光丝
            DrawArc(center, H.PortraitRadius + 2.2f, -Mathf.Pi * 0.95f, -Mathf.Pi * 0.25f, 24, H.Specular11OClock, 1.8f, true);
            Rect2 dst = new(center.X - 74f, center.Y - 75f, 124f, 124f);
            DrawTextureRect(_lvBuPortraitTex, dst, false);
        }
        else
        {
            DrawSecondaryGeneralPortrait(center, H.PortraitRadius, isWeiYan, isZhaoYun, actor.IsUltimateActive);
        }

        // 7. 左下角玄铁双框盾形等级徽章（实时动态 Lv.x，衬线数字体）。
        int level = isLvBu ? (_ctx.GetProgression?.Invoke()?.Level ?? 1) : 1;
        DrawLevelShieldBadge(new Vector2(center.X - 33f, center.Y + 21f), $"Lv.{level}");
    }

    // 绘制带外投影、锻铁底纹与左上卷云金属高光的武将信息承托背板（复用顶点数组避免每帧分配）。
    private void DrawForgedBackingPlate(Vector2 center, float barX, float barW)
    {
        _plateScratch[0] = new(center.X + 18f, 30f);
        _plateScratch[1] = new(barX + barW + 10f, 30f);
        _plateScratch[2] = new(barX + barW + 18f, 40f);
        _plateScratch[3] = new(barX + barW - 14f, 114f);
        _plateScratch[4] = new(center.X + 18f, 114f);
        for (int i = 0; i < 5; i++) _plateShadowScratch[i] = _plateScratch[i] + new Vector2(3f, 4f);
        DrawColoredPolygon(_plateShadowScratch, H.DropShadowOuter);
        DrawColoredPolygon(_plateScratch, new Color(0.055f, 0.054f, 0.058f, 0.88f));

        if (_railTex != null)
        {
            Rect2 texRect = new(center.X + 22f, 33f, barW + 14f, 76f);
            DrawTextureRect(_railTex, texRect, false, new Color(0.68f, 0.65f, 0.60f, 0.28f));
        }

        DrawPolyline(_plateScratch, new Color(0.16f, 0.14f, 0.11f, 0.96f), 3.0f, true);
        DrawPolyline(_plateScratch, H.BronzeBorder, 1.4f, true);
        // 11 点钟左上锐利暖金斜光
        DrawLine(_plateScratch[0] + new Vector2(2f, 1.5f), _plateScratch[1] + new Vector2(-2f, 1.5f), H.Specular11OClock, 1.3f, true);
    }

    // 绘制方案 1 尖尾锻铁双层重框状态条（深槽内阴 + 矿彩渐变 + 11 点钟细高光 + 右端菱尖铁饰）。
    private void DrawForgedPointedBar(Rect2 rect, float ratio, Color botColor, Color topColor, Color sheenColor, Color borderColor)
    {
        float tip = rect.Size.Y * 0.56f;
        float x0 = rect.Position.X;
        float y0 = rect.Position.Y;
        float x1 = x0 + rect.Size.X;
        float y1 = y0 + rect.Size.Y;
        float ym = (y0 + y1) * 0.5f;

        var outer = _barOuterScratch;
        outer[0] = new(x0 - 2f, y0 - 2.5f);
        outer[1] = new(x1 + 3f, y0 - 2.5f);
        outer[2] = new(x1 + tip + 3.5f, ym);
        outer[3] = new(x1 + 3f, y1 + 2.5f);
        outer[4] = new(x0 - 2f, y1 + 2.5f);
        var outerClosed = _barOuterClosedScratch;
        outerClosed[0] = outer[0]; outerClosed[1] = outer[1]; outerClosed[2] = outer[2];
        outerClosed[3] = outer[3]; outerClosed[4] = outer[4]; outerClosed[5] = outer[0];
        DrawColoredPolygon(outer, new Color(0.08f, 0.075f, 0.070f, 0.98f));

        var track = _barTrackScratch;
        track[0] = new(x0, y0);
        track[1] = new(x1, y0);
        track[2] = new(x1 + tip - 1.5f, ym);
        track[3] = new(x1, y1);
        track[4] = new(x0, y1);
        DrawColoredPolygon(track, new Color(0.035f, 0.032f, 0.035f, 0.96f));

        float fw = Mathf.Clamp(ratio, 0f, 1f) * rect.Size.X;
        if (fw > 2f)
        {
            float tipReach = ratio > 0.96f ? (tip - 2f) : 0f;
            // 上半矿彩主面
            DrawColoredPolygon(new Vector2[]
            {
                new(x0 + 1f, y0 + 1.5f),
                new(x0 + fw, y0 + 1.5f),
                new(x0 + fw + tipReach, ym),
                new(x0 + 1f, ym)
            }, topColor);
            // 下半沉稳暗部
            DrawColoredPolygon(new Vector2[]
            {
                new(x0 + 1f, ym),
                new(x0 + fw + tipReach, ym),
                new(x0 + fw, y1 - 1.5f),
                new(x0 + 1f, y1 - 1.5f)
            }, botColor);
            // 11 点钟顶部细高光与凹槽上沿内阴影
            DrawLine(new Vector2(x0 + 2f, y0 + 1.2f), new Vector2(x0 + Mathf.Max(2f, fw - 2f), y0 + 1.2f), H.InnerShadow11OClock, 1.5f, true);
            DrawLine(new Vector2(x0 + 2f, y0 + 3.2f), new Vector2(x0 + Mathf.Max(2f, fw - 3f), y0 + 3.2f), sheenColor, 1.1f, true);
        }

        // 玄铁暗厚外边 + 古铜明线 + 11 点钟左上锐高光
        DrawPolyline(outerClosed, new Color(0.18f, 0.15f, 0.11f, 0.98f), 2.8f, true);
        DrawPolyline(outerClosed, borderColor, 1.4f, true);
        DrawLine(outer[0] + new Vector2(2f, 0.5f), outer[1] + new Vector2(-1f, 0.5f), H.Specular11OClock, 1.1f, true);
    }

    // 绘制锻铁嵌框立体朱红战意圆珠（点亮时呈朱砂玉柔光，未点亮为玄铁深槽）。
    private void DrawRubyOrbPip(Vector2 center, float r, bool lit, bool maxed)
    {
        DrawCircle(center + new Vector2(1.2f, 1.6f), r + 2.0f, H.DropShadowOuter);
        DrawCircle(center, r + 1.8f, new Color(0.08f, 0.075f, 0.07f, 0.98f));
        if (lit)
        {
            Color glow = maxed ? new Color(1.0f, 0.72f, 0.22f, 0.44f) : new Color(0.96f, 0.24f, 0.16f, 0.36f);
            DrawCircle(center, r + 3.4f, glow);
            DrawCircle(center, r, maxed ? new Color(0.95f, 0.62f, 0.16f, 1f) : new Color(0.78f, 0.16f, 0.12f, 1f));
            DrawCircle(center + new Vector2(-r * 0.28f, -r * 0.28f), r * 0.36f, new Color(1f, 0.90f, 0.80f, 0.82f));
            DrawArc(center, r + 1.2f, 0f, Mathf.Tau, 20, H.BronzeBright, 1.3f, true);
        }
        else
        {
            DrawCircle(center, r, new Color(0.16f, 0.07f, 0.065f, 0.94f));
            DrawArc(center, r + 1.2f, 0f, Mathf.Tau, 18, H.BronzeDim, 1.1f, true);
        }
    }

    // 绘制方案 1 玄铁双框尖底盾形 Lv.x 等级徽章。
    private void DrawLevelShieldBadge(Vector2 c, string text)
    {
        float w = 22f;
        float h = 20f;
        Vector2[] shield =
        {
            c + new Vector2(0f, -h),
            c + new Vector2(w * 0.88f, -h * 0.44f),
            c + new Vector2(w * 0.94f, h * 0.28f),
            c + new Vector2(0f, h),
            c + new Vector2(-w * 0.94f, h * 0.28f),
            c + new Vector2(-w * 0.88f, -h * 0.44f)
        };
        var shadow = new Vector2[shield.Length];
        for (int i = 0; i < shield.Length; i++) shadow[i] = shield[i] + new Vector2(2f, 2.5f);
        Vector2[] closed = { shield[0], shield[1], shield[2], shield[3], shield[4], shield[5], shield[0] };
        DrawColoredPolygon(shadow, H.DropShadowOuter);
        DrawColoredPolygon(shield, H.ForgedIronDark);
        DrawPolyline(closed, new Color(0.18f, 0.15f, 0.11f, 1f), 3.6f, true);
        DrawPolyline(closed, H.BronzeBorder, 1.7f, true);
        DrawLine(shield[5], shield[0], H.Specular11OClock, 1.1f, true);

        Vector2 ts = _numFont.GetStringSize(text, HorizontalAlignment.Left, -1, H.HeroLevelFont);
        DrawOutlinedText(_numFont, text, c + new Vector2(-ts.X * 0.5f, ts.Y * 0.30f), H.HeroLevelFont, H.IvoryText);
    }

    // 切换魏延/赵云时绘制同风格锻铁古铜双环武将头像徽章。
    private void DrawSecondaryGeneralPortrait(Vector2 c, float r, bool isWeiYan, bool isZhaoYun, bool ultimateActive)
    {
        Color bg = isWeiYan ? new Color(0.07f, 0.16f, 0.11f, 1f) : new Color(0.08f, 0.14f, 0.22f, 1f);
        Color accent = isWeiYan ? new Color(0.45f, 0.78f, 0.50f, 1f) : new Color(0.76f, 0.88f, 1.0f, 1f);
        DrawCircle(c, r + 3f, H.ForgedIronDark);
        DrawCircle(c, r - 2f, bg);
        string initial = Localization.Tr(isWeiYan
            ? LocalizationKeys.HudPortraitInitialWeiYan
            : isZhaoYun ? LocalizationKeys.HudPortraitInitialZhaoYun : LocalizationKeys.HudPortraitInitialDefault);
        Vector2 s = _songtiFont.GetStringSize(initial, HorizontalAlignment.Left, -1, 30);
        DrawOutlinedText(_songtiFont, initial, c + new Vector2(-s.X * 0.5f, s.Y * 0.32f), 30, ultimateActive ? H.GoldHighlight : accent);
        DrawArc(c, r + 1.0f, 0f, Mathf.Tau, 48, H.BronzeBorder, 3.2f, true);
        DrawArc(c, r + 1.5f, -Mathf.Pi * 0.95f, -Mathf.Pi * 0.25f, 24, H.Specular11OClock, 1.5f, true);
    }

    // 绘制带 4 向深黑描边的清晰端游文字（委托共享绘制辅助）。
    private void DrawOutlinedText(Font font, string text, Vector2 pos, int fontSize, Color color)
        => HudDrawHelper.DrawOutlinedText(this, font, text, pos, fontSize, color, 1.1f);
}
