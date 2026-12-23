using Godot;
using H = LvBuBiography.CombatHudSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

// 中下方可复用战斗操作台组件（方案 8「汉弓弧形战阵阵盘」）：打破平直底栏，以青铜双弧弓脊串联左侧消耗品圆槽、弧顶三大主动技能圆槽与右侧破框武神大圆印。
public partial class ActionBarWidget : Control
{
    private const int ArcSamples = 36;

    private readonly struct SkillSlotData
    {
        public string SkillId { get; init; }
        public string KeyLabel { get; init; }
        public string ShortNameKey { get; init; }
        public string IconPath { get; init; }
        public bool IsSpecialSlot { get; init; }
    }

    private CombatHudContext _ctx;
    private Font _font;
    private Control _gourdHost;
    private Texture2D _ultimateTex, _tonicRoundTex, _wineRoundTex;
    private float _clock;

    private Vector2 _gourdCenter;
    private readonly Vector2[] _itemCenters = new Vector2[2];
    private readonly Vector2[] _skillCenters = new Vector2[3];
    private readonly float[] _skillRadii = { H.SkillOrbRadius, H.SkillApexOrbRadius, H.SkillOrbRadius };
    private Vector2 _ultCenter;
    private Vector2 _claspCenter;
    private Vector2[] _arcSpinePoints;
    private Vector2[] _arcStringPoints;

    // 初始化中下方汉弓弧形锚点、7 个沿弧分布的圆槽中心坐标与药葫芦宿主容器。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Pass;
        _font = Localization.CreateTheme(H.SlotNameFont).DefaultFont;
        _ultimateTex = H.LoadHudTexture(H.TexUltimateWarGod);
        _tonicRoundTex = H.LoadHudTexture(H.TexItemTonicRound);
        _wineRoundTex = H.LoadHudTexture(H.TexItemWineRound);

        AnchorLeft = 0.5f;
        AnchorRight = 0.5f;
        AnchorTop = 1f;
        AnchorBottom = 1f;
        OffsetLeft = -H.ActionBarWidth * 0.5f;
        OffsetRight = H.ActionBarWidth * 0.5f;
        OffsetTop = -H.ActionBarBottom - H.ActionBarHeight;
        OffsetBottom = -H.ActionBarBottom;

        // 计算 7 个圆槽沿汉弓浅弧的精确中心坐标（3 个主动技坐镇弧顶，左侧消耗品与右侧大招顺弓臂自然轻落）。
        float[] xs = { 74f, 140f, 206f, 294f, 366f, 438f, 526f };
        float[] yOffsets = { 18f, 10f, 4f, -4f, -7f, -4f, 4f };
        _gourdCenter = new Vector2(xs[0], H.BowArcBaseY + yOffsets[0]);
        _itemCenters[0] = new Vector2(xs[1], H.BowArcBaseY + yOffsets[1]);
        _itemCenters[1] = new Vector2(xs[2], H.BowArcBaseY + yOffsets[2]);
        _skillCenters[0] = new Vector2(xs[3], H.BowArcBaseY + yOffsets[3]);
        _skillCenters[1] = new Vector2(xs[4], H.BowArcBaseY + yOffsets[4]);
        _skillCenters[2] = new Vector2(xs[5], H.BowArcBaseY + yOffsets[5]);
        _ultCenter = new Vector2(xs[6], H.BowArcBaseY + yOffsets[6]);
        _claspCenter = new Vector2((xs[2] + xs[3]) * 0.5f, SampleBowY((xs[2] + xs[3]) * 0.5f));

        BuildBowArcGeometry();

        float gourdBox = H.GourdOrbRadius * 1.72f;
        _gourdHost = new Control
        {
            Position = _gourdCenter - new Vector2(gourdBox * 0.5f, gourdBox * 0.5f),
            Size = new Vector2(gourdBox, gourdBox),
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(_gourdHost);
    }

    // 预采样汉弓青铜主脊弧线与下方伴随细金弓弦折线。
    private void BuildBowArcGeometry()
    {
        float xStart = 28f;
        float xEnd = H.ActionBarWidth - 24f;
        _arcSpinePoints = new Vector2[ArcSamples + 1];
        _arcStringPoints = new Vector2[ArcSamples + 1];
        for (int i = 0; i <= ArcSamples; i++)
        {
            float t = (float)i / ArcSamples;
            float x = Mathf.Lerp(xStart, xEnd, t);
            float y = SampleBowY(x);
            _arcSpinePoints[i] = new Vector2(x, y);
            _arcStringPoints[i] = new Vector2(x, y + 9.5f);
        }
    }

    // 按水平像素 X 计算汉弓弧线对应的 Y 坐标（中段弧顶略抬、两端自然垂落）。
    private static float SampleBowY(float x)
    {
        float t = Mathf.Clamp((x - 28f) / (H.ActionBarWidth - 52f), 0f, 1f);
        float d = t - H.BowArcPeakT;
        return (H.BowArcBaseY - 8f) + 4.0f * d * d * H.BowArcDrop;
    }

    // 绑定战斗 HUD 上下文并将演武场实时药液晃动葫芦按钮挂入左侧圆槽。
    public void Bind(CombatHudContext context)
    {
        _ctx = context;
        AttachGourdButton(context?.GourdButton);
        QueueRedraw();
    }

    // 将真实药葫芦 TextureButton（保留 Gourd.gdshader 液面动画与点击事件）移入弧左葫芦圆槽。
    private void AttachGourdButton(TextureButton gourdButton)
    {
        if (gourdButton == null || _gourdHost == null) return;
        if (gourdButton.GetParent() != _gourdHost)
            gourdButton.Reparent(_gourdHost, false);
        gourdButton.AnchorLeft = 0f;
        gourdButton.AnchorTop = 0f;
        gourdButton.AnchorRight = 1f;
        gourdButton.AnchorBottom = 1f;
        gourdButton.OffsetLeft = 0f;
        gourdButton.OffsetTop = 0f;
        gourdButton.OffsetRight = 0f;
        gourdButton.OffsetBottom = 0f;
        gourdButton.CustomMinimumSize = new Vector2(40f, 44f);
        gourdButton.Visible = true;
    }

    // 推进大招发光脉冲与冷却重绘。
    public void Advance(float delta)
    {
        _clock += delta;
        QueueRedraw();
    }

    // 处理各圆形槽位的鼠标点击触发，非槽位空白区域完全透传至 3D 战场。
    public override void _GuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
            return;
        Vector2 pos = click.Position;
        var actor = _ctx?.GetActor?.Invoke();
        if (actor == null) return;

        for (int i = 0; i < _itemCenters.Length; i++)
        {
            if (pos.DistanceTo(_itemCenters[i]) <= H.ItemOrbRadius + 3f)
            {
                if (_ctx.IsPaused?.Invoke() != true && i < _ctx.QuickItems.Length)
                    _ctx.QuickItems[i].TryUse(actor);
                AcceptEvent();
                return;
            }
        }

        var slots = ResolveActiveSkills(actor);
        for (int i = 0; i < _skillCenters.Length; i++)
        {
            if (pos.DistanceTo(_skillCenters[i]) <= _skillRadii[i] + 3f)
            {
                if (slots[i].IsSpecialSlot) _ctx.OnUseSpecialSkill?.Invoke();
                else if (!string.IsNullOrEmpty(slots[i].SkillId)) _ctx.OnUseSkill?.Invoke(slots[i].SkillId);
                AcceptEvent();
                return;
            }
        }

        if (pos.DistanceTo(_ultCenter) <= H.UltimateOrbRadius + 4f)
        {
            _ctx.OnUseUltimate?.Invoke();
            AcceptEvent();
        }
    }

    // 按当前操控武将与战前 Q 绝技返回 3 个主动冷却技能圆槽的高清圆形贴图配置。
    private static SkillSlotData[] ResolveActiveSkills(CharacterActor actor)
    {
        if (actor.Definition.HasWarGodUltimate)
        {
            bool isEarthshaker = actor.ActiveSpecialSkillId == LvBuSkillSettings.EarthshakerId;
            return new[]
            {
                new SkillSlotData { SkillId = LvBuSkillSettings.SweepId, KeyLabel = "C", ShortNameKey = L.HudSkillShortSweep, IconPath = H.TexSkillSweepRound },
                new SkillSlotData { SkillId = LvBuSkillSettings.DashId, KeyLabel = "E", ShortNameKey = L.HudSkillShortDash, IconPath = H.TexSkillDashRound },
                new SkillSlotData { SkillId = actor.ActiveSpecialSkillId, KeyLabel = "Q", ShortNameKey = isEarthshaker ? L.HudSkillShortEarthshaker : L.HudSkillShortThunder, IconPath = isEarthshaker ? H.TexSkillEarthshakerRound : H.TexSkillThunderRound, IsSpecialSlot = true }
            };
        }
        if (actor.Definition.UltimateSkill == WeiYanUltimateSettings.SkillId)
        {
            return new[]
            {
                new SkillSlotData { SkillId = WeiYanSkillSettings.TurnSlashId, KeyLabel = "C", ShortNameKey = L.HudSkillShortTurnSlash, IconPath = H.TexSkillWeiYanRound },
                new SkillSlotData { SkillId = WeiYanSkillSettings.GroundCleaveId, KeyLabel = "E", ShortNameKey = L.HudSkillShortGroundCleave, IconPath = H.TexSkillEarthshakerRound },
                new SkillSlotData { SkillId = actor.ActiveSpecialSkillId, KeyLabel = "Q", ShortNameKey = L.HudSkillShortBladeWave, IconPath = H.TexSkillWeiYanRound, IsSpecialSlot = true }
            };
        }
        return new[]
        {
            new SkillSlotData { SkillId = ZhaoYunUltimateSettings.DragonChargeId, KeyLabel = "C", ShortNameKey = L.HudSkillShortDragon, IconPath = H.TexSkillZhaoYunRound },
            new SkillSlotData { SkillId = ZhaoYunUltimateSettings.WhirlSweepId, KeyLabel = "E", ShortNameKey = L.HudSkillShortWhirl, IconPath = H.TexSkillZhaoYunRound },
            new SkillSlotData { SkillId = actor.ActiveSpecialSkillId, KeyLabel = "Q", ShortNameKey = L.HudSkillShortTornado, IconPath = H.TexSkillThunderRound, IsSpecialSlot = true }
        };
    }

    // 绘制汉弓青铜双弧轨、动态破防重创横幅、7 个沿弧古铜圆槽与右侧破框武神大圆印。
    public override void _Draw()
    {
        var actor = _ctx?.GetActor?.Invoke();
        if (actor == null || _font == null) return;
        bool paused = _ctx.IsPaused?.Invoke() == true;

        // 1. 仅在敌将破防可发动专属重创时，于汉弓弧顶正上方浮现脉冲提示条。
        if (actor.FindGrievousTarget() != null && !actor.IsMounted && !paused)
            DrawGrievousBanner();

        // 2. 汉弓青铜双弧阵盘脊骨 + 两端青铜弓弭尖饰 + 中央朱漆菱形连扣。
        DrawBowArcBackbone();

        // 3. 左侧药葫芦圆槽（底层玄黑与双层古铜圆环，实时药液按钮挂于 _gourdHost）。
        DrawGourdOrb(actor);

        // 4. 2 个圆形手绘药瓶快捷消耗品槽（1 凝神散 / 2 烈火酒）。
        for (int i = 0; i < _itemCenters.Length && i < _ctx.QuickItems.Length; i++)
            DrawQuickItemOrb(_itemCenters[i], H.ItemOrbRadius, _ctx.QuickItems[i], i == 0 ? _tonicRoundTex : _wineRoundTex, actor, paused);

        // 5. 弧顶 3 个圆形手绘主动冷却技能槽（C / E / Q，中央 E 槽略大居弧顶焦点）。
        var skills = ResolveActiveSkills(actor);
        for (int i = 0; i < skills.Length; i++)
            DrawSkillOrb(_skillCenters[i], _skillRadii[i], skills[i], actor, paused);

        // 6. 右侧 1:1 破框发光金红「武神」大圆印（F）。
        DrawUltimateOrb(actor, paused);
    }

    // 绘制汉弓青铜主弧脊、下方细金伴弧、左右青铜弓弭与朱漆菱形分隔扣。
    private void DrawBowArcBackbone()
    {
        if (_arcSpinePoints == null || _arcSpinePoints.Length < 2) return;
        // 深玄铁主弧影（稳重托起整排圆槽但不遮挡战场）
        DrawPolyline(_arcSpinePoints, new Color(0.06f, 0.05f, 0.045f, 0.86f), 17.5f, true);
        // 主弧古铜亮脊线与细暗金伴弧弓弦
        DrawPolyline(_arcSpinePoints, new Color(0.82f, 0.68f, 0.40f, 0.94f), 2.5f, true);
        DrawPolyline(_arcStringPoints, new Color(0.84f, 0.70f, 0.42f, 0.56f), 1.3f, true);

        // 左右两端青铜弓弭菱形端饰
        DrawBowTipFinial(_arcSpinePoints[0], left: true);
        DrawBowTipFinial(_arcSpinePoints[_arcSpinePoints.Length - 1], left: false);

        // 消耗品与技能之间的朱漆古铜菱形甲扣
        Vector2[] clasp =
        {
            _claspCenter + new Vector2(0f, -9f),
            _claspCenter + new Vector2(9f, 0f),
            _claspCenter + new Vector2(0f, 9f),
            _claspCenter + new Vector2(-9f, 0f)
        };
        DrawColoredPolygon(clasp, new Color(0.54f, 0.13f, 0.10f, 0.96f));
        DrawPolyline(new[] { clasp[0], clasp[1], clasp[2], clasp[3], clasp[0] }, H.BronzeBright, 1.5f, true);
        DrawCircle(_claspCenter, 2.2f, H.GoldHighlight);
    }

    // 绘制汉弓左右两端的古铜菱尖弓弭饰件。
    private void DrawBowTipFinial(Vector2 tip, bool left)
    {
        float dir = left ? -1f : 1f;
        Vector2[] fin =
        {
            tip + new Vector2(dir * 12f, 2f),
            tip + new Vector2(-dir * 2f, -5.5f),
            tip + new Vector2(-dir * 7f, 0f),
            tip + new Vector2(-dir * 2f, 6.5f)
        };
        DrawColoredPolygon(fin, new Color(0.14f, 0.11f, 0.08f, 0.94f));
        DrawPolyline(new[] { fin[0], fin[1], fin[2], fin[3], fin[0] }, H.BronzeBright, 1.5f, true);
    }

    // 绘制敌将破防时浮现的专属重创提示横幅。
    private void DrawGrievousBanner()
    {
        string text = Localization.Tr(L.HudGrievousBanner);
        Vector2 textSize = _font.GetStringSize(text, HorizontalAlignment.Left, -1, H.GrievousPromptFont);
        float w = textSize.X + 36f;
        float h = 26f;
        Rect2 box = new((H.ActionBarWidth - w) * 0.5f, 4f, w, h);
        float pulse = 0.72f + 0.28f * Mathf.Sin(_clock * 8.5f);
        DrawRect(box, new Color(0.14f, 0.03f, 0.025f, 0.92f), true);
        DrawRect(box, H.CrimsonGlow.Lerp(H.GoldHighlight, pulse), false, 1.6f);
        DrawOutlinedText(text, box.Position + new Vector2((w - textSize.X) * 0.5f, h * 0.72f), H.GrievousPromptFont, H.GoldHighlight);
    }

    // 绘制左侧古铜圆环药葫芦槽、饮药进度弧、次数与 H 键帽。
    private void DrawGourdOrb(CharacterActor actor)
    {
        float r = H.GourdOrbRadius;
        DrawBronzeOrbBase(_gourdCenter, r, actor.CanDrink);
        if (actor.IsDrinking && actor.GourdProgress > 0.01f)
        {
            float start = -Mathf.Pi * 0.5f;
            DrawArc(_gourdCenter, r - 1f, start, start + Mathf.Clamp(actor.GourdProgress, 0f, 1f) * Mathf.Tau, 32, H.GoldHighlight, 2.8f, true);
        }
        DrawKeycapBadge(_gourdCenter + new Vector2(0f, r - 1f), "H", crimson: false);

        string countStr = $"{actor.GourdCharges}/{GourdSettings.Capacity}";
        Vector2 cs = _font.GetStringSize(countStr, HorizontalAlignment.Left, -1, H.SlotKeyFont - 1);
        DrawOutlinedText(countStr, new Vector2(_gourdCenter.X - cs.X * 0.5f, _gourdCenter.Y + r + 20f), H.SlotKeyFont - 1, H.IvoryText);
    }

    // 绘制单个圆形古铜快捷消耗品槽（1 凝神散 / 2 烈火酒）。
    private void DrawQuickItemOrb(Vector2 center, float r, QuickItemState item, Texture2D roundTex, CharacterActor actor, bool paused)
    {
        bool usable = !paused && !actor.IsDefeated && item.Charges > 0 && !item.IsOnCooldown;
        DrawBronzeOrbBase(center, r, usable);
        if (roundTex != null)
        {
            Color tint = usable ? Colors.White : new Color(0.56f, 0.54f, 0.50f, 0.85f);
            float inner = r - 2.5f;
            DrawTextureRect(roundTex, new Rect2(center.X - inner, center.Y - inner, inner * 2f, inner * 2f), false, tint);
        }
        if (item.IsOnCooldown)
            DrawCircularCooldownSweep(center, r - 2.5f, Mathf.Clamp(item.CooldownRemaining / Mathf.Max(0.1f, item.Spec.Cooldown), 0f, 1f), item.CooldownRemaining);
        DrawBronzeOrbRim(center, r, usable);

        DrawOutlinedText(item.Charges.ToString(), new Vector2(center.X - r + 4f, center.Y - r + 12f), H.SlotKeyFont, item.Charges > 0 ? H.GoldHighlight : H.MutedText);
        DrawKeycapBadge(center + new Vector2(0f, r - 1f), item.Spec.KeyLabel, crimson: false);

        string name = Localization.Tr(item.Spec.NameKey);
        Vector2 ns = _font.GetStringSize(name, HorizontalAlignment.Left, -1, H.SlotNameFont - 1);
        DrawOutlinedText(name, new Vector2(center.X - ns.X * 0.5f, center.Y + r + 20f), H.SlotNameFont - 1, H.IvoryText);
    }

    // 绘制单个弧顶圆形主动冷却技能槽（C / E / Q，双层古铜圆环 + 圆形扇形冷却 + 朱红键帽）。
    private void DrawSkillOrb(Vector2 center, float r, SkillSlotData slot, CharacterActor actor, bool paused)
    {
        var def = string.IsNullOrEmpty(slot.SkillId) ? null : actor.GetSkill(slot.SkillId);
        float cd = string.IsNullOrEmpty(slot.SkillId) ? 0f : actor.GetCooldownRemaining(slot.SkillId);
        float maxCd = def != null && def.CooldownSeconds > 0.1f ? def.CooldownSeconds : 6f;
        bool onCd = cd > 0.05f;
        bool ready = !paused && def != null && !actor.IsDefeated && !actor.IsCombatLocked && !onCd;

        DrawBronzeOrbBase(center, r, ready);
        var tex = H.LoadHudTexture(slot.IconPath);
        if (tex != null)
        {
            Color tint = ready ? Colors.White : new Color(0.56f, 0.54f, 0.50f, 0.88f);
            float inner = r - 2.5f;
            DrawTextureRect(tex, new Rect2(center.X - inner, center.Y - inner, inner * 2f, inner * 2f), false, tint);
        }
        if (onCd)
            DrawCircularCooldownSweep(center, r - 2.5f, Mathf.Clamp(cd / maxCd, 0f, 1f), cd);
        DrawBronzeOrbRim(center, r, ready);

        DrawKeycapBadge(center + new Vector2(0f, r - 1f), slot.KeyLabel, crimson: true);

        string label = Localization.Tr(slot.ShortNameKey);
        Vector2 ls = _font.GetStringSize(label, HorizontalAlignment.Left, -1, H.SlotNameFont);
        DrawOutlinedText(label, new Vector2(center.X - ls.X * 0.5f, center.Y + r + 21f), H.SlotNameFont, ready ? H.IvoryText : H.MutedText);
    }

    // 绘制右侧 1:1 破框发光金红「武神」大圆印（F）。
    private void DrawUltimateOrb(CharacterActor actor, bool paused)
    {
        if (!actor.SupportsUltimate) return;
        bool isLvBu = actor.Definition.HasWarGodUltimate;
        bool isWeiYan = !isLvBu && actor.Definition.UltimateSkill == WeiYanUltimateSettings.SkillId;
        bool active = actor.IsUltimateActive;
        bool ready = !paused && actor.CanUseUltimate;

        float r = H.UltimateOrbRadius;
        float ratio = active
            ? Mathf.Clamp(actor.UltimateRemaining / Mathf.Max(0.1f, WarGodSettings.Duration), 0f, 1f)
            : Mathf.Clamp(actor.Rage / Mathf.Max(1f, WarGodSettings.MaxRage), 0f, 1f);

        Color tint = isLvBu
            ? (ready || active ? Colors.White : new Color(0.76f, 0.70f, 0.64f, 0.94f))
            : isWeiYan
                ? (ready || active ? new Color(0.68f, 1.0f, 0.72f, 1f) : new Color(0.52f, 0.68f, 0.55f, 0.92f))
                : (ready || active ? new Color(0.75f, 0.92f, 1.0f, 1f) : new Color(0.54f, 0.64f, 0.74f, 0.92f));

        if (ready || active)
        {
            float pulse = 0.65f + 0.35f * Mathf.Sin(_clock * 5.0f);
            Color glowCol = isLvBu ? new Color(1.0f, 0.42f, 0.14f, 0.36f * pulse)
                : isWeiYan ? new Color(0.32f, 0.90f, 0.46f, 0.32f * pulse) : new Color(0.45f, 0.78f, 1.0f, 0.32f * pulse);
            DrawCircle(_ultCenter, r + 6f, glowCol);
        }

        if (_ultimateTex != null)
        {
            float drawHalf = r * 1.24f;
            DrawTextureRect(_ultimateTex, new Rect2(_ultCenter.X - drawHalf, _ultCenter.Y - drawHalf, drawHalf * 2f, drawHalf * 2f), false, tint);
        }

        Color ringCol = isLvBu ? (active ? H.GoldHighlight : H.CrimsonGlow) : isWeiYan ? WeiYanUltimateSettings.RageColor : ZhaoYunUltimateSettings.RageColor;
        if (ratio > 0.01f && (!ready || active))
        {
            float start = -Mathf.Pi * 0.5f;
            DrawArc(_ultCenter, r - 4f, start, start + ratio * Mathf.Tau, 48, ringCol, 3.6f, true);
        }

        if (active)
        {
            string dur = $"{actor.UltimateRemaining:0.0}s";
            Vector2 ds = _font.GetStringSize(dur, HorizontalAlignment.Left, -1, H.SlotKeyFont + 3);
            DrawOutlinedText(dur, _ultCenter + new Vector2(-ds.X * 0.5f, ds.Y * 0.30f), H.SlotKeyFont + 3, H.GoldHighlight);
        }
        else if (!ready && actor.Rage >= 1f)
        {
            string pct = $"{Mathf.FloorToInt(actor.Rage)}%";
            Vector2 ps = _font.GetStringSize(pct, HorizontalAlignment.Left, -1, H.SlotKeyFont - 1);
            Rect2 pill = new(_ultCenter.X - ps.X * 0.5f - 5f, _ultCenter.Y - r - 8f, ps.X + 10f, 15f);
            DrawRect(pill, H.ObsidianDeep, true);
            DrawRect(pill, H.BronzeDim, false, 1.0f);
            DrawString(_font, pill.Position + new Vector2(5f, 11.5f), pct, HorizontalAlignment.Left, -1, H.SlotKeyFont - 1, H.BronzeBright);
        }

        DrawKeycapBadge(_ultCenter + new Vector2(0f, r - 3f), "F", crimson: true);

        string nameKey = isLvBu ? L.HudSkillShortWarGod : isWeiYan ? L.HudSkillShortWolf : L.HudSkillShortPhoenix;
        string ultName = Localization.Tr(nameKey);
        Vector2 us = _font.GetStringSize(ultName, HorizontalAlignment.Left, -1, H.SlotNameFont);
        DrawOutlinedText(ultName, new Vector2(_ultCenter.X - us.X * 0.5f, _ultCenter.Y + r + 18f), H.SlotNameFont, ready || active ? H.GoldHighlight : H.IvoryText);
    }

    // 绘制圆形古铜槽玄黑底盘。
    private void DrawBronzeOrbBase(Vector2 center, float r, bool bright)
    {
        DrawCircle(center + new Vector2(0f, 2f), r + 2.5f, new Color(0.02f, 0.02f, 0.025f, 0.65f));
        DrawCircle(center, r, new Color(0.065f, 0.060f, 0.062f, 0.95f));
        if (!bright)
            DrawArc(center, r, 0f, Mathf.Tau, 36, H.BronzeDim, 2.0f, true);
    }

    // 绘制双层古铜圆槽外框（与左上吕布圆头像及右上古铜匾额材质呼应）。
    private void DrawBronzeOrbRim(Vector2 center, float r, bool bright)
    {
        DrawArc(center, r + 1.0f, 0f, Mathf.Tau, 40, new Color(0.08f, 0.06f, 0.04f, 0.96f), 3.4f, true);
        DrawArc(center, r, 0f, Mathf.Tau, 40, bright ? new Color(0.84f, 0.70f, 0.42f, 0.96f) : H.BronzeDim, 2.1f, true);
        DrawArc(center, r - 2.6f, 0f, Mathf.Tau, 40, new Color(0.98f, 0.90f, 0.68f, bright ? 0.42f : 0.16f), 1.0f, true);
    }

    // 在圆形槽位上绘制顺时针扇形冷却暗影与清晰倒计时秒数。
    private void DrawCircularCooldownSweep(Vector2 center, float radius, float ratio, float remainingSeconds)
    {
        int steps = Mathf.Max(8, Mathf.CeilToInt(ratio * 28f));
        var pts = new Vector2[steps + 2];
        pts[0] = center;
        float start = -Mathf.Pi * 0.5f;
        for (int i = 0; i <= steps; i++)
        {
            float a = start + ratio * Mathf.Tau * ((float)i / steps);
            pts[i + 1] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }
        DrawColoredPolygon(pts, new Color(0.03f, 0.035f, 0.045f, 0.78f));

        string sec = remainingSeconds >= 10f ? $"{Mathf.CeilToInt(remainingSeconds)}" : $"{remainingSeconds:0.0}";
        Vector2 ss = _font.GetStringSize(sec, HorizontalAlignment.Left, -1, H.CooldownFont);
        DrawOutlinedText(sec, center + new Vector2(-ss.X * 0.5f, ss.Y * 0.30f), H.CooldownFont, H.IvoryText);
    }

    // 绘制贴合圆槽底沿的方正古铜/暗朱端游键帽。
    private void DrawKeycapBadge(Vector2 center, string key, bool crimson)
    {
        Vector2 ks = _font.GetStringSize(key, HorizontalAlignment.Left, -1, H.SlotKeyFont - 1);
        float w = Mathf.Max(19f, ks.X + 7f);
        float h = 15.5f;
        Rect2 box = new(center.X - w * 0.5f, center.Y - h * 0.5f, w, h);
        DrawRect(box, crimson ? new Color(0.54f, 0.13f, 0.10f, 0.96f) : new Color(0.07f, 0.065f, 0.068f, 0.96f), true);
        DrawRect(box, new Color(0.84f, 0.70f, 0.42f, 0.95f), false, 1.2f);
        DrawString(_font, box.Position + new Vector2((w - ks.X) * 0.5f, h * 0.79f), key, HorizontalAlignment.Left, -1, H.SlotKeyFont - 1, H.IvoryText);
    }

    // 绘制带 4 向深黑厚描边的清晰文字（草地/雪地/大雾背景皆高对比可读）。
    private void DrawOutlinedText(string text, Vector2 pos, int fontSize, Color color)
    {
        Color o = new(0.02f, 0.02f, 0.025f, 0.94f);
        DrawString(_font, pos + new Vector2(-1.2f, 0f), text, HorizontalAlignment.Left, -1, fontSize, o);
        DrawString(_font, pos + new Vector2(1.2f, 0f), text, HorizontalAlignment.Left, -1, fontSize, o);
        DrawString(_font, pos + new Vector2(0f, -1.2f), text, HorizontalAlignment.Left, -1, fontSize, o);
        DrawString(_font, pos + new Vector2(0f, 1.4f), text, HorizontalAlignment.Left, -1, fontSize, o);
        DrawString(_font, pos, text, HorizontalAlignment.Left, -1, fontSize, color);
    }
}
