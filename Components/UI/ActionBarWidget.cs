using Godot;
using System.Collections.Generic;
using H = LvBuBiography.CombatHudSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

// 中下方可复用战斗操作台组件：最左侧双龙玄铁圆座（赤焰龙髓炉 + 游动精细五爪金龙按比例黯淡 + 剧情可扩展动态红心刻度珠，无 H 与数字文本）+ 左物品槽 + 中枢同高阵风飘扬「漢」字战旗 + 右可伸缩多技能槽（360° 顺时针无数字冷却遮罩）+ 末尾武神与右月牙戟尖。
public partial class ActionBarWidget : Control
{
    private readonly struct SkillSlotData
    {
        public string SkillId { get; init; }
        public string KeyLabel { get; init; }
        public string ShortNameKey { get; init; }
        public string IconPath { get; init; }
        public bool IsSpecialSlot { get; init; }
    }

    private CombatHudContext _ctx;
    private Font _songtiFont, _numFont;
    private Control _gourdHost;
    private TextureRect _hanBannerRect;
    private ShaderMaterial _hanBannerMat;
    private ShaderMaterial _dragonOrbMat;
    private DragonRingOverlay _dragonOverlay;

    // 方案 3「赤焰龙髓漩涡星核」持续稳健慢旋状态（每秒数度连续顺旋，饮用时略加速激荡）。
    private float _vortexAngleRad;
    private float _vortexSipBoostDeg;
    private float _prevOrbFill = 1.0f;

    private Texture2D _dragonRingTex, _hanBannerTex, _wingRightTex, _slotFrameTex, _railTex;
    private Texture2D _ultimateTex;

    private float _clock;
    private int _layoutItemCount = -1;
    private int _layoutSkillCount = -1;
    private float _cachedViewportWidth = -1f;
    private float _totalWidth;

    private Rect2 _railRect, _rightWingRect, _dragonRingRect, _bannerBounds;
    private Vector2 _orbCenter, _ultCenter;
    private Rect2[] _itemRects = System.Array.Empty<Rect2>();
    private Rect2[] _skillRects = System.Array.Empty<Rect2>();

    // 初始化模块化玄铁雕花贴图、五爪金龙着色器贴图、同高阵风飘扬「漢」字小旗与顶层双龙圆环覆层。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Pass;
        _songtiFont = H.GetSongtiFont();
        _numFont = H.GetSerifNumberFont();

        _dragonRingTex = H.LoadHudTexture(H.TexIronDragonGourdRing);
        _hanBannerTex = H.LoadHudTexture(H.TexIronHanBanner);
        _wingRightTex = H.LoadHudTexture(H.TexIronHalberdWingRight);
        _slotFrameTex = H.LoadHudTexture(H.TexIronSlotFrame);
        _railTex = H.LoadHudTexture(H.TexIronActionBarRail);
        _ultimateTex = H.LoadHudTexture(H.TexUltimateWarGod);

        AnchorLeft = 0.5f;
        AnchorRight = 0.5f;
        AnchorTop = 1f;
        AnchorBottom = 1f;
        OffsetTop = -H.ActionBarBottom - H.ActionBarHeight;
        OffsetBottom = -H.ActionBarBottom;

        // 1. 最左侧赤焰龙髓漩涡圆球宿主（直接挂载原生回复按钮并切换至 DragonMarrowOrb.gdshader）。
        _gourdHost = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_gourdHost);

        // 2. 中枢同高小巧战火「漢」字战旗（独立阵风飘扬着色器，常态微风、每隔数秒一阵战风吹拂）。
        _hanBannerRect = new TextureRect
        {
            Texture = _hanBannerTex,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        };
        var bannerShader = GD.Load<Shader>(H.ShaderHanBanner);
        if (bannerShader != null)
        {
            _hanBannerMat = new ShaderMaterial { Shader = bannerShader };
            _hanBannerRect.Material = _hanBannerMat;
        }
        AddChild(_hanBannerRect);

        // 3. 顶层双龙玄铁圆环与动态红心刻度珠覆层（盖于液球外沿，不拦截点击）。
        _dragonOverlay = new DragonRingOverlay(this) { MouseFilter = MouseFilterEnum.Ignore };
        _dragonOverlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_dragonOverlay);

        RebuildLayout(H.QuickItems.Length, 3);
    }

    // 按当前物品数与技能数自适应计算最左双龙金龙炉、物品槽、中枢同高「漢」旗、技能槽、武神圆印与右月牙戟尖的位置，且永不触碰左下小地图。
    private void RebuildLayout(int itemCount, int skillCount)
    {
        float viewportW = GetViewportRect().Size.X;
        if (viewportW < 640f) viewportW = 1280f;
        if (itemCount == _layoutItemCount && skillCount == _layoutSkillCount && Mathf.Abs(viewportW - _cachedViewportWidth) < 2f)
            return;

        _layoutItemCount = itemCount;
        _layoutSkillCount = skillCount;
        _cachedViewportWidth = viewportW;

        float railY = H.ActionBarRailY;
        float railH = H.ActionBarRailHeight;
        float railMidY = railY + railH * 0.5f;

        // 1. 最左侧双龙玄铁圆座中心与精确镂空对齐矩形。
        _orbCenter = new Vector2(H.OrbLeftMargin, railMidY - 4f);
        float ringW = H.GourdHoleDiameter / H.DragonRingHoleDiameterU;
        float ringH = ringW / H.DragonRingAspect;
        _dragonRingRect = new Rect2(
            _orbCenter.X - ringW * H.DragonRingHoleCenterU,
            _orbCenter.Y - ringH * H.DragonRingHoleCenterV,
            ringW,
            ringH);

        // 2. 从双龙圆座右肩贯通延伸的一体锻铁底轨：为右侧龙身留出清爽肩距（不遮挡 1 号物品图标），依次排布左物品槽 -> 中枢同高「漢」旗 -> 右多技能槽 -> 末尾武神。
        float railX = _orbCenter.X + H.OrbToRailOverlap;
        float curX = railX + H.OrbRightSlotClearance;

        _itemRects = new Rect2[itemCount];
        float itemY = railY + (railH - H.ItemSlotSize) * 0.5f - 2f;
        for (int i = 0; i < itemCount; i++)
        {
            _itemRects[i] = new Rect2(curX, itemY, H.ItemSlotSize, H.ItemSlotSize);
            curX += H.ItemSlotSize + (i < itemCount - 1 ? H.SlotGap : 0f);
        }

        // 中枢同高战火「漢」字小旗（高度与锻铁底轨完全一致）。
        curX += 10f;
        float bannerX = curX + (H.HanBannerSlotWidth - H.HanBannerWidth) * 0.5f;
        _bannerBounds = new Rect2(bannerX, railY - 2f, H.HanBannerWidth, H.HanBannerHeight);
        if (_hanBannerRect != null)
        {
            _hanBannerRect.Position = _bannerBounds.Position;
            _hanBannerRect.Size = _bannerBounds.Size;
        }
        curX += H.HanBannerSlotWidth + 10f;

        _skillRects = new Rect2[skillCount];
        float skillY = railY + (railH - H.SkillSlotSize) * 0.5f - 2f;
        for (int i = 0; i < skillCount; i++)
        {
            _skillRects[i] = new Rect2(curX, skillY, H.SkillSlotSize, H.SkillSlotSize);
            curX += H.SkillSlotSize + (i < skillCount - 1 ? H.SlotGap : 0f);
        }

        curX += 11f;
        _ultCenter = new Vector2(curX + H.UltimateOrbRadius, railMidY - 4f);
        float railEndX = _ultCenter.X + H.UltimateOrbRadius + H.RailWingPadding;
        _railRect = new Rect2(railX, railY, railEndX - railX, railH);

        _rightWingRect = new Rect2(_railRect.End.X - H.WingBracketOverlap, railMidY - H.WingFinialHeight * 0.5f, H.WingFinialWidth, H.WingFinialHeight);
        _totalWidth = _rightWingRect.End.X;

        // 整体水平居中；并保留与左下角八角小地图的清爽草地间距。
        float centeredLeft = -_totalWidth * 0.5f;
        float minLeftEdge = H.MinimapLeft + H.MinimapSize + H.MinimapSafeGap;
        float actualLeftPx = viewportW * 0.5f + centeredLeft;
        float shiftX = actualLeftPx < minLeftEdge ? (minLeftEdge - actualLeftPx) : 0f;
        OffsetLeft = centeredLeft + shiftX;
        OffsetRight = centeredLeft + _totalWidth + shiftX;

        if (_gourdHost != null)
        {
            float orbDiam = H.GourdHoleDiameter + 2f;
            _gourdHost.Position = _orbCenter - new Vector2(orbDiam * 0.5f, orbDiam * 0.5f);
            _gourdHost.Size = new Vector2(orbDiam, orbDiam);
        }
    }

    // 绑定战斗 HUD 上下文并将回复按钮升级为满圆赤焰五爪金龙龙髓着色器挂入最左侧双龙圆座。
    public void Bind(CombatHudContext context)
    {
        _ctx = context;
        var actor = _ctx?.GetActor?.Invoke();
        int itemCount = _ctx?.QuickItems?.Length ?? H.QuickItems.Length;
        int skillCount = actor != null ? ResolveActiveSkills(actor).Length : 3;
        RebuildLayout(itemCount, skillCount);
        AttachDragonOrbButton(context?.GourdButton);
        QueueRedraw();
        _dragonOverlay?.QueueRedraw();
    }

    // 将原生回复 TextureButton 移入最左侧双龙圆座并原地切换为 DragonMarrowOrb.gdshader（无缝继承 fill_level/wave_time/motion_strength/drink_age）。
    private void AttachDragonOrbButton(TextureButton orbButton)
    {
        if (orbButton == null || _gourdHost == null) return;
        if (orbButton.GetParent() != _gourdHost)
            orbButton.Reparent(_gourdHost, false);
        orbButton.AnchorLeft = 0f;
        orbButton.AnchorTop = 0f;
        orbButton.AnchorRight = 1f;
        orbButton.AnchorBottom = 1f;
        orbButton.OffsetLeft = 0f;
        orbButton.OffsetTop = 0f;
        orbButton.OffsetRight = 0f;
        orbButton.OffsetBottom = 0f;
        orbButton.CustomMinimumSize = new Vector2(H.GourdHoleDiameter, H.GourdHoleDiameter);
        orbButton.TextureNormal = H.GetWhiteSquareTexture();
        orbButton.StretchMode = TextureButton.StretchModeEnum.Scale;
        orbButton.Visible = true;

        var orbShader = GD.Load<Shader>(H.ShaderDragonMarrowOrb);
        if (orbShader != null)
        {
            if (orbButton.Material is not ShaderMaterial mat)
            {
                mat = new ShaderMaterial();
                orbButton.Material = mat;
            }
            mat.Shader = orbShader;
            _dragonOrbMat = mat;
            var vortexTex = H.LoadHudTexture(H.TexOrbVortexScheme3);
            if (vortexTex != null)
                mat.SetShaderParameter("vortex_tex", vortexTex);
            mat.SetShaderParameter("vortex_angle", _vortexAngleRad);
        }
    }

    // 推进方案 3 赤焰龙髓漩涡星核的持续稳健旋转（每秒旋转数度，暂停或空瓶时静止，饮用瞬间短暂加速激荡）。
    private void AdvanceVortexRotation(float delta, CharacterActor actor)
    {
        if (_dragonOrbMat == null) return;
        float fill = actor != null
            ? Mathf.Clamp((float)actor.GourdCharges / Mathf.Max(1, actor.GourdCapacity), 0f, 1f)
            : 1f;
        bool paused = _ctx?.IsPaused?.Invoke() == true;

        if (fill < _prevOrbFill - 0.01f && fill > 0.005f)
            _vortexSipBoostDeg = H.VortexSipSpinBoostDegPerSec;
        _prevOrbFill = fill;

        if (!paused && delta > 0f && fill > 0.005f)
        {
            float degPerSec = H.VortexRotationDegPerSec + _vortexSipBoostDeg;
            _vortexAngleRad = Mathf.PosMod(_vortexAngleRad + Mathf.DegToRad(degPerSec * delta), Mathf.Tau);
            if (_vortexSipBoostDeg > 0.01f)
                _vortexSipBoostDeg = Mathf.Max(0f, _vortexSipBoostDeg - H.VortexSipSpinBoostDegPerSec * H.VortexSipSpinDecayRate * delta);
        }

        _dragonOrbMat.SetShaderParameter("vortex_angle", _vortexAngleRad);
    }

    private CharacterActor _cachedSkillsActor;
    private string _cachedSpecialSkillId;
    private SkillSlotData[] _cachedActiveSkills = System.Array.Empty<SkillSlotData>();
    private readonly List<float> _radialAnglesScratch = new(32);
    private readonly Vector2[][] _radialPolyPool = new Vector2[40][];
    private readonly Dictionary<(Font Font, int Size, string Text), Vector2> _textSizeCache = new(64);
    private string _textSizeLang = string.Empty;
    private bool _lastPausedRedraw;
    private CharacterActor _lastPausedActor;
    private string _lastPausedLang = string.Empty;
    private static readonly float[] RadialCorners = { -Mathf.Pi * 0.25f, Mathf.Pi * 0.25f, Mathf.Pi * 0.75f, Mathf.Pi * 1.25f };

    // 缓存字符串尺寸测量结果，避免每帧 _Draw 重复调用字体塑形与测量接口。
    private Vector2 GetCachedStringSize(Font font, string text, int fontSize)
    {
        string lang = Localization.CurrentLanguage;
        if (lang != _textSizeLang || _textSizeCache.Count > 128)
        {
            _textSizeCache.Clear();
            _textSizeLang = lang;
        }
        var key = (font, fontSize, text);
        if (!_textSizeCache.TryGetValue(key, out Vector2 size))
        {
            size = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize);
            _textSizeCache[key] = size;
        }
        return size;
    }

    // 推进大招发光、战火「漢」旗阵风时钟、赤焰龙髓漩涡微旋脉动、动态槽位数布局与重绘（暂停静止时跳过无效重绘）。
    public void Advance(float delta)
    {
        if (delta > 0f)
        {
            _clock += delta;
            _hanBannerMat?.SetShaderParameter("banner_time", _clock);
        }

        var actor = _ctx?.GetActor?.Invoke();
        AdvanceVortexRotation(delta, actor);
        int prevItems = _layoutItemCount, prevSkills = _layoutSkillCount;
        float prevViewport = _cachedViewportWidth;
        if (actor != null)
            RebuildLayout(_ctx.QuickItems.Length, GetCachedActiveSkills(actor).Length);

        bool paused = _ctx?.IsPaused?.Invoke() == true;
        string lang = Localization.CurrentLanguage;
        bool layoutChanged = prevItems != _layoutItemCount || prevSkills != _layoutSkillCount || !Mathf.IsEqualApprox(prevViewport, _cachedViewportWidth);
        if (paused && delta <= 0f && !layoutChanged && _lastPausedRedraw && _lastPausedActor == actor && _lastPausedLang == lang)
            return;

        _lastPausedRedraw = paused;
        _lastPausedActor = actor;
        _lastPausedLang = lang;
        QueueRedraw();
        _dragonOverlay?.QueueRedraw();
    }

    // 缓存当前武将的主动技能槽数组，避免每帧 Advance/_Draw/_GuiInput 重复分配。
    private SkillSlotData[] GetCachedActiveSkills(CharacterActor actor)
    {
        string specialId = actor.ActiveSpecialSkillId;
        if (_cachedSkillsActor == actor && _cachedSpecialSkillId == specialId && _cachedActiveSkills.Length > 0)
            return _cachedActiveSkills;
        _cachedSkillsActor = actor;
        _cachedSpecialSkillId = specialId;
        _cachedActiveSkills = ResolveActiveSkills(actor);
        return _cachedActiveSkills;
    }

    // 处理物品槽、技能槽与武神圆印的鼠标点击，空白区域透传至 3D 战场（最左金龙球由原生回复按钮直接响应点击）。
    public override void _GuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
            return;
        Vector2 pos = click.Position;
        var actor = _ctx?.GetActor?.Invoke();
        if (actor == null) return;

        for (int i = 0; i < _itemRects.Length; i++)
        {
            if (_itemRects[i].HasPoint(pos))
            {
                if (_ctx.IsPaused?.Invoke() != true && i < _ctx.QuickItems.Length)
                    _ctx.QuickItems[i].TryUse(actor);
                AcceptEvent();
                return;
            }
        }

        var skills = GetCachedActiveSkills(actor);
        for (int i = 0; i < _skillRects.Length && i < skills.Length; i++)
        {
            if (_skillRects[i].HasPoint(pos))
            {
                if (skills[i].IsSpecialSlot) _ctx.OnUseSpecialSkill?.Invoke();
                else if (!string.IsNullOrEmpty(skills[i].SkillId)) _ctx.OnUseSkill?.Invoke(skills[i].SkillId);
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

    // 按当前操控武将返回主动冷却技能列表（支持未来任意武将自由扩展至 4~6+ 个主动技能）。
    private static SkillSlotData[] ResolveActiveSkills(CharacterActor actor)
    {
        if (actor.Definition.HasWarGodUltimate)
        {
            bool isEarthshaker = actor.ActiveSpecialSkillId == LvBuSkillSettings.EarthshakerId;
            return new[]
            {
                new SkillSlotData { SkillId = LvBuSkillSettings.SweepId, KeyLabel = "C", ShortNameKey = L.HudSkillShortSweep, IconPath = H.TexSkillSweep },
                new SkillSlotData { SkillId = LvBuSkillSettings.DashId, KeyLabel = "E", ShortNameKey = L.HudSkillShortDash, IconPath = H.TexSkillDash },
                new SkillSlotData { SkillId = actor.ActiveSpecialSkillId, KeyLabel = "Q", ShortNameKey = isEarthshaker ? L.HudSkillShortEarthshaker : L.HudSkillShortThunder, IconPath = isEarthshaker ? H.TexSkillEarthshaker : H.TexSkillThunder, IsSpecialSlot = true }
            };
        }
        if (actor.Definition.UltimateSkill == WeiYanUltimateSettings.SkillId)
        {
            return new[]
            {
                new SkillSlotData { SkillId = WeiYanSkillSettings.TurnSlashId, KeyLabel = "C", ShortNameKey = L.HudSkillShortTurnSlash, IconPath = H.TexSkillWeiYan },
                new SkillSlotData { SkillId = WeiYanSkillSettings.GroundCleaveId, KeyLabel = "E", ShortNameKey = L.HudSkillShortGroundCleave, IconPath = H.TexSkillEarthshaker },
                new SkillSlotData { SkillId = actor.ActiveSpecialSkillId, KeyLabel = "Q", ShortNameKey = L.HudSkillShortBladeWave, IconPath = H.TexSkillWeiYan, IsSpecialSlot = true }
            };
        }
        return new[]
        {
            new SkillSlotData { SkillId = ZhaoYunUltimateSettings.DragonChargeId, KeyLabel = "C", ShortNameKey = L.HudSkillShortDragon, IconPath = H.TexSkillZhaoYun },
            new SkillSlotData { SkillId = ZhaoYunUltimateSettings.WhirlSweepId, KeyLabel = "E", ShortNameKey = L.HudSkillShortWhirl, IconPath = H.TexSkillZhaoYun },
            new SkillSlotData { SkillId = actor.ActiveSpecialSkillId, KeyLabel = "Q", ShortNameKey = L.HudSkillShortTornado, IconPath = H.TexSkillThunder, IsSpecialSlot = true }
        };
    }

    // 绘制操作台底层：破防重创横幅、贯通锻铁底轨、右月牙戟尖、左翼物品槽、右翼技能槽与末尾武神大圆印。
    public override void _Draw()
    {
        var actor = _ctx?.GetActor?.Invoke();
        if (actor == null || _songtiFont == null) return;
        bool paused = _ctx.IsPaused?.Invoke() == true;

        // 1. 敌将破防可发动专属重创时，于操作台正上方浮现脉冲提示条（先判断暂停与骑乘短路）。
        if (!paused && !actor.IsMounted && actor.FindGrievousTarget() != null)
            DrawGrievousBanner();

        // 2. 底部外投影、右端月牙戟尖护翼与贯通锻铁雕花底轨。
        DrawCircle(_orbCenter + new Vector2(3f, 5f), H.GourdHoleDiameter * 0.5f + 7f, H.DropShadowOuter);
        DrawRect(new Rect2(_railRect.Position + new Vector2(3f, 5f), _railRect.Size), H.DropShadowOuter, true);

        if (_wingRightTex != null)
            DrawTextureRect(_wingRightTex, _rightWingRect, false);

        if (_railTex != null)
            DrawTextureRect(_railTex, _railRect, false);
        else
            DrawRect(_railRect, H.ForgedIronDark, true);
        DrawRect(_railRect, H.BronzeBorder, false, 1.4f);
        DrawLine(_railRect.Position + new Vector2(2f, 1.5f), new Vector2(_railRect.End.X - 2f, _railRect.Position.Y + 1.5f), H.Specular11OClock, 1.2f, true);

        // 3. 左翼可伸缩物品槽（360° 冷却遮罩，按配置 IconPath 动态加载图标以支持 3~4+ 槽位扩展）。
        for (int i = 0; i < _itemRects.Length && i < _ctx.QuickItems.Length; i++)
        {
            var quickItem = _ctx.QuickItems[i];
            Texture2D icon = H.LoadHudTexture(quickItem.Spec.IconPath);
            DrawQuickItemSlot(_itemRects[i], quickItem, icon, actor, paused);
        }

        // 4. 右翼可伸缩主动技能槽（360° 冷却遮罩，无冷却数字）。
        var skills = GetCachedActiveSkills(actor);
        for (int i = 0; i < _skillRects.Length && i < skills.Length; i++)
            DrawSkillSlot(_skillRects[i], skills[i], actor, paused);

        // 5. 右翼最末端：放大破框的烈焰金红「F 武神」大圆印。
        DrawUltimateOrb(actor, paused);
    }

    // 绘制顶层覆于赤焰龙髓球之上的双龙玄铁圆座、饮药进度弧与阵风微火星（已按确认方案移除内圈红珠及 H / 10/10 文本）。
    private void DrawDragonOverlayForeground(Control overlay)
    {
        var actor = _ctx?.GetActor?.Invoke();
        if (actor == null) return;

        // 1. 实绘雕塑级双龙玄铁圆座外框（纯净无内圈红珠，直接衬托赤焰龙髓漩涡与波浪水位）。
        if (_dragonRingTex != null)
            overlay.DrawTextureRect(_dragonRingTex, _dragonRingRect, false);

        // 2. 饮药读条时的金色光弧反馈。
        if (actor.IsDrinking && actor.GourdProgress > 0.01f)
        {
            float start = -Mathf.Pi * 0.5f;
            overlay.DrawArc(_orbCenter, H.GourdHoleDiameter * 0.5f + 2f, start, start + Mathf.Clamp(actor.GourdProgress, 0f, 1f) * Mathf.Tau, 40, H.GoldHighlight, 3.0f, true);
        }

        // 3. 战火「漢」旗阵风飘扬时从焦灼底边飘出的细腻微火星。
        DrawHanBannerEmbers(overlay);
    }

    // 在阵风起风阶段，沿「漢」字战旗焦灼底边绘制 4 颗细腻飘升火星。
    private void DrawHanBannerEmbers(Control overlay)
    {
        float cycle = Mathf.PosMod(_clock * 0.185f, 1f);
        float gust = Mathf.SmoothStep(0.14f, 0.34f, cycle) * (1f - Mathf.SmoothStep(0.52f, 0.78f, cycle));
        if (gust < 0.08f) return;

        for (int i = 0; i < 5; i++)
        {
            float life = Mathf.PosMod(_clock * (0.55f + i * 0.11f) + i * 0.23f, 1f);
            float fade = Mathf.Sin(life * Mathf.Pi) * gust;
            if (fade < 0.05f) continue;
            float sx = _bannerBounds.Position.X + _bannerBounds.Size.X * (0.25f + i * 0.15f) + life * 16f;
            float sy = _bannerBounds.End.Y - 8f - life * 26f + Mathf.Sin(_clock * 6f + i * 2f) * 2.5f;
            float sr = 1.1f + (1f - life) * 0.9f;
            overlay.DrawCircle(new Vector2(sx, sy), sr * 2.1f, new Color(1.0f, 0.42f, 0.10f, 0.36f * fade));
            overlay.DrawCircle(new Vector2(sx, sy), sr, new Color(1.0f, 0.90f, 0.55f, 0.92f * fade));
        }
    }

    // 绘制敌将破防时浮现于操作台正上方的专属重创提示横幅。
    private void DrawGrievousBanner()
    {
        string text = Localization.Tr(L.HudGrievousBanner);
        Vector2 textSize = GetCachedStringSize(_songtiFont, text, H.GrievousPromptFont);
        float w = textSize.X + 36f;
        float h = 26f;
        Rect2 box = new(_totalWidth * 0.5f - w * 0.5f, 2f, w, h);
        float pulse = 0.72f + 0.28f * Mathf.Sin(_clock * 8.5f);
        DrawRect(box, new Color(0.14f, 0.03f, 0.025f, 0.94f), true);
        DrawRect(box, H.CrimsonGlow.Lerp(H.GoldHighlight, pulse), false, 1.6f);
        DrawOutlinedText(this, _songtiFont, text, box.Position + new Vector2((w - textSize.X) * 0.5f, h * 0.72f), H.GrievousPromptFont, H.GoldHighlight);
    }

    // 绘制单个左翼玄铁雕花方槽消耗品（采用 360° 顺时针径向冷却遮罩，无冷却数字，归零自动消失）。
    private void DrawQuickItemSlot(Rect2 rect, QuickItemState item, Texture2D iconTex, CharacterActor actor, bool paused)
    {
        bool usable = !paused && !actor.IsDefeated && item.Charges > 0 && !item.IsOnCooldown;
        float inset = rect.Size.X * H.SlotFrameInnerInsetRatio;
        Rect2 inner = rect.Grow(-inset);

        DrawRect(inner, H.SlotBg, true);
        if (iconTex != null)
        {
            Color tint = usable ? Colors.White : new Color(0.56f, 0.54f, 0.50f, 0.88f);
            DrawTextureRect(iconTex, inner, false, tint);
        }
        if (item.IsOnCooldown)
            DrawRadial360CooldownMask(inner, Mathf.Clamp(item.CooldownRemaining / Mathf.Max(0.1f, item.Spec.Cooldown), 0f, 1f));

        if (_slotFrameTex != null)
            DrawTextureRect(_slotFrameTex, rect, false, usable ? Colors.White : new Color(0.75f, 0.72f, 0.68f, 0.95f));
        else
            DrawRect(rect, H.BronzeBorder, false, 1.8f);

        DrawOutlinedText(this, _numFont, item.Charges.ToString(), inner.Position + new Vector2(3f, 12f), H.SlotKeyFont, item.Charges > 0 ? H.GoldHighlight : H.MutedText);
        DrawKeycapBadge(this, new Vector2(rect.GetCenter().X, rect.End.Y - 1f), item.Spec.KeyLabel, crimson: false);

        string name = Localization.Tr(item.Spec.NameKey);
        Vector2 ns = GetCachedStringSize(_songtiFont, name, H.SlotNameFont);
        DrawOutlinedText(this, _songtiFont, name, new Vector2(rect.GetCenter().X - ns.X * 0.5f, rect.End.Y + 18f), H.SlotNameFont, H.IvoryText);
    }

    // 绘制单个右翼玄铁雕花方槽主动冷却技能（采用 360° 顺时针径向冷却遮罩，无冷却数字，归零自动消失）。
    private void DrawSkillSlot(Rect2 rect, SkillSlotData slot, CharacterActor actor, bool paused)
    {
        var def = string.IsNullOrEmpty(slot.SkillId) ? null : actor.GetSkill(slot.SkillId);
        float cd = string.IsNullOrEmpty(slot.SkillId) ? 0f : actor.GetCooldownRemaining(slot.SkillId);
        float maxCd = def != null && def.CooldownSeconds > 0.1f ? def.CooldownSeconds : 6f;
        bool onCd = cd > 0.01f;
        bool ready = !paused && def != null && !actor.IsDefeated && !actor.IsCombatLocked && !onCd;

        float inset = rect.Size.X * H.SlotFrameInnerInsetRatio;
        Rect2 inner = rect.Grow(-inset);

        DrawRect(inner, H.SlotBg, true);
        var tex = H.LoadHudTexture(slot.IconPath);
        if (tex != null)
        {
            Color tint = ready ? Colors.White : new Color(0.56f, 0.54f, 0.50f, 0.90f);
            DrawTextureRect(tex, inner, false, tint);
        }
        if (onCd)
            DrawRadial360CooldownMask(inner, Mathf.Clamp(cd / maxCd, 0f, 1f));

        if (_slotFrameTex != null)
            DrawTextureRect(_slotFrameTex, rect, false, ready ? Colors.White : new Color(0.76f, 0.72f, 0.68f, 0.95f));
        else
            DrawRect(rect, H.BronzeBorder, false, 1.8f);

        DrawKeycapBadge(this, new Vector2(rect.GetCenter().X, rect.End.Y - 1f), slot.KeyLabel, crimson: true);

        string label = Localization.Tr(slot.ShortNameKey);
        Vector2 ls = GetCachedStringSize(_songtiFont, label, H.SlotNameFont);
        DrawOutlinedText(this, _songtiFont, label, new Vector2(rect.GetCenter().X - ls.X * 0.5f, rect.End.Y + 18f), H.SlotNameFont, ready ? H.IvoryText : H.MutedText);
    }

    // 在方形槽位内精确绘制 360° 顺时针径向倒计时遮罩（无任何数字，ratio 归零即完全移除遮罩）。
    private void DrawRadial360CooldownMask(Rect2 inner, float ratio)
    {
        if (ratio <= 0.005f) return;
        if (ratio >= 0.995f)
        {
            DrawRect(inner, H.CooldownMask, true);
            return;
        }

        Vector2 center = inner.GetCenter();
        float hx = inner.Size.X * 0.5f;
        float hy = inner.Size.Y * 0.5f;

        // 12 点钟方向（-PI/2）起顺时针释放：已转过 (1 - ratio) * 360°，剩余暗遮罩覆盖 [startAngle .. endAngle]。
        float endAngle = -Mathf.Pi * 0.5f + Mathf.Tau;
        float startAngle = endAngle - ratio * Mathf.Tau;

        _radialAnglesScratch.Clear();
        _radialAnglesScratch.Add(startAngle);
        for (int i = 0; i < RadialCorners.Length; i++)
        {
            if (RadialCorners[i] > startAngle + 0.001f && RadialCorners[i] < endAngle - 0.001f)
                _radialAnglesScratch.Add(RadialCorners[i]);
        }
        const int arcSamples = 24;
        for (int i = 1; i < arcSamples; i++)
        {
            float a = Mathf.Lerp(startAngle, endAngle, (float)i / arcSamples);
            _radialAnglesScratch.Add(a);
        }
        _radialAnglesScratch.Add(endAngle);
        _radialAnglesScratch.Sort();

        int count = _radialAnglesScratch.Count + 1;
        Vector2[] poly = count < _radialPolyPool.Length
            ? (_radialPolyPool[count] ??= new Vector2[count])
            : new Vector2[count];
        poly[0] = center;
        for (int i = 0; i < _radialAnglesScratch.Count; i++)
            poly[i + 1] = RayIntersectRectEdge(center, hx, hy, _radialAnglesScratch[i]);

        DrawColoredPolygon(poly, H.CooldownMask);

        // 顺时针推进的细金指针线与 12 点钟锚线，清晰标示当前剩余冷却进度。
        DrawLine(center, poly[1], H.BronzeBright, 1.4f, true);
        DrawLine(center, poly[poly.Length - 1], new Color(0.85f, 0.72f, 0.44f, 0.45f), 1.0f, true);
    }

    // 计算从矩形中心沿指定角度射出的射线与矩形边框的交点坐标。
    private static Vector2 RayIntersectRectEdge(Vector2 center, float hx, float hy, float angle)
    {
        float dx = Mathf.Cos(angle);
        float dy = Mathf.Sin(angle);
        float tx = Mathf.Abs(dx) > 1e-4f ? hx / Mathf.Abs(dx) : float.MaxValue;
        float ty = Mathf.Abs(dy) > 1e-4f ? hy / Mathf.Abs(dy) : float.MaxValue;
        float t = Mathf.Min(tx, ty);
        return center + new Vector2(dx * t, dy * t);
    }

    // 绘制右翼最末端的烈焰金红「F 武神」大圆印。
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
            ? (ready || active ? Colors.White : new Color(0.78f, 0.72f, 0.66f, 0.95f))
            : isWeiYan
                ? (ready || active ? new Color(0.68f, 1.0f, 0.72f, 1f) : new Color(0.52f, 0.68f, 0.55f, 0.92f))
                : (ready || active ? new Color(0.75f, 0.92f, 1f, 1f) : new Color(0.54f, 0.64f, 0.74f, 0.92f));

        DrawCircle(_ultCenter + new Vector2(2f, 4f), r + 3f, H.DropShadowOuter);

        if (ready || active)
        {
            float pulse = 0.65f + 0.35f * Mathf.Sin(_clock * 5.0f);
            Color glowCol = isLvBu ? new Color(1.0f, 0.40f, 0.12f, 0.42f * pulse)
                : isWeiYan ? new Color(0.32f, 0.90f, 0.46f, 0.34f * pulse) : new Color(0.45f, 0.78f, 1.0f, 0.34f * pulse);
            DrawCircle(_ultCenter, r + 7f, glowCol);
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
            Vector2 ds = _numFont.GetStringSize(dur, HorizontalAlignment.Left, -1, H.SlotKeyFont + 3);
            DrawOutlinedText(this, _numFont, dur, _ultCenter + new Vector2(-ds.X * 0.5f, ds.Y * 0.30f), H.SlotKeyFont + 3, H.GoldHighlight);
        }
        else if (!ready && actor.Rage >= 1f)
        {
            string pct = $"{Mathf.FloorToInt(actor.Rage)}%";
            Vector2 ps = _numFont.GetStringSize(pct, HorizontalAlignment.Left, -1, H.SlotKeyFont - 1);
            Rect2 pill = new(_ultCenter.X - ps.X * 0.5f - 5f, _ultCenter.Y - r - 9f, ps.X + 10f, 15f);
            DrawRect(pill, H.ObsidianDeep, true);
            DrawRect(pill, H.BronzeDim, false, 1.0f);
            DrawString(_numFont, pill.Position + new Vector2(5f, 11.5f), pct, HorizontalAlignment.Left, -1, H.SlotKeyFont - 1, H.BronzeBright);
        }

        DrawKeycapBadge(this, _ultCenter + new Vector2(0f, r - 2f), "F", crimson: true);

        string nameKey = isLvBu ? L.HudSkillShortWarGod : isWeiYan ? L.HudSkillShortWolf : L.HudSkillShortPhoenix;
        string ultName = Localization.Tr(nameKey);
        Vector2 us = GetCachedStringSize(_songtiFont, ultName, H.SlotNameFont);
        DrawOutlinedText(this, _songtiFont, ultName, new Vector2(_ultCenter.X - us.X * 0.5f, _ultCenter.Y + r + 18f), H.SlotNameFont, ready || active ? H.GoldHighlight : H.IvoryText);
    }

    // 绘制贴合玄铁槽底沿的切角暗铁/暗朱衬线键帽。
    private void DrawKeycapBadge(Control canvas, Vector2 center, string key, bool crimson)
    {
        Vector2 ks = GetCachedStringSize(_numFont, key, H.SlotKeyFont - 1);
        float w = Mathf.Max(20f, ks.X + 8f);
        float h = 16f;
        Rect2 box = new(center.X - w * 0.5f, center.Y - h * 0.5f, w, h);
        canvas.DrawRect(box, crimson ? new Color(0.50f, 0.12f, 0.09f, 0.98f) : new Color(0.075f, 0.072f, 0.075f, 0.98f), true);
        canvas.DrawRect(box, H.BronzeBorder, false, 1.3f);
        canvas.DrawLine(box.Position + new Vector2(1f, 1f), new Vector2(box.End.X - 1f, box.Position.Y + 1f), H.Specular11OClock, 0.9f, true);
        canvas.DrawString(_numFont, box.Position + new Vector2((w - ks.X) * 0.5f, h * 0.78f), key, HorizontalAlignment.Left, -1, H.SlotKeyFont - 1, H.IvoryText);
    }

    // 绘制带 4 向深黑厚描边的清晰端游文字（委托共享绘制辅助）。
    private static void DrawOutlinedText(Control canvas, Font font, string text, Vector2 pos, int fontSize, Color color)
        => HudDrawHelper.DrawOutlinedText(canvas, font, text, pos, fontSize, color, 1.2f);

    // 置于液球之上的顶层双龙圆环、动态红心刻度珠与阵风火星覆层控件（不拦截鼠标，确保回复球原生点击生效）。
    private sealed partial class DragonRingOverlay : Control
    {
        private readonly ActionBarWidget _owner;

        // 绑定宿主操作台组件。
        public DragonRingOverlay(ActionBarWidget owner) => _owner = owner;

        // 委托宿主绘制覆盖于液球外沿的双龙圆座、动态红心珠与战旗火星。
        public override void _Draw() => _owner.DrawDragonOverlayForeground(this);
    }
}
