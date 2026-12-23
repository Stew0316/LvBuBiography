using Godot;
using H = LvBuBiography.CombatHudSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

// 右上角可复用端游菜单与连击组件（方案 1）：无下拉列表！横排三块方正古铜汉漆匾额（行囊 O / 成长 I / 系统 Esc）+ 屏幕正中 War3 风格「军帐系统」暂停弹窗 + 随身行囊面板 + 水墨飞白连击/击破。
public partial class TopRightMenuWidget : Control
{
    private CombatHudContext _ctx;
    private HBoxContainer _plaqueRow;
    private Button _plaqueItems, _plaqueGrowth, _plaqueSystem;

    private ColorRect _systemModalBackdrop;
    private PanelContainer _systemModalPanel;
    private Label _systemModalTitle;
    private Button _btnResume, _btnEnv, _btnDebug, _btnReset, _btnQuit;

    private PanelContainer _itemsPanel;
    private Label _itemsTitle, _itemsHint;
    private Button _gourdRowBtn;
    private readonly Button[] _itemRowBtns = new Button[2];

    private Control _comboCanvas;
    private Texture2D _comboInkBrushTex;
    private Font _font, _calligraphyFont, _numberFont;

    private int _lastCombo;
    private float _comboPulse;

    public bool IsMenuOpen => _systemModalBackdrop != null && _systemModalBackdrop.Visible;
    public bool IsItemsOpen => _itemsPanel != null && _itemsPanel.Visible;
    public bool IsAnyPopupOpen => IsMenuOpen || IsItemsOpen;

    // 铺满视口（非交互区域透传），右上角挂载横排三匾额与水墨连击，正中央挂载 War3 风格军帐系统弹窗。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _font = Localization.CreateTheme(H.MenuButtonFont).DefaultFont;
        _calligraphyFont = CreateCalligraphyFont(italic: false);
        _numberFont = CreateCalligraphyFont(italic: true);
        _comboInkBrushTex = H.LoadHudTexture(H.TexComboInkBrush);

        // 1. 右上角横排三块古铜汉漆牌匾（行囊 O · 成长 I · 系统 Esc，无任何下拉菜单）。
        _plaqueRow = new HBoxContainer
        {
            AnchorLeft = 1f,
            AnchorRight = 1f,
            AnchorTop = 0f,
            AnchorBottom = 0f,
            OffsetRight = -H.TopRightMargin,
            OffsetLeft = -H.TopRightMargin - (H.PlaqueWidth * 3f + H.PlaqueGap * 2f + 24f),
            OffsetTop = H.MenuBarTop,
            OffsetBottom = H.MenuBarTop + H.PlaqueHeight,
            Alignment = BoxContainer.AlignmentMode.End,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _plaqueRow.AddThemeConstantOverride("separation", Mathf.RoundToInt(H.PlaqueGap));
        AddChild(_plaqueRow);

        _plaqueItems = CreateBronzePlaqueButton(H.MenuButtonFont, H.PlaqueWidth, H.PlaqueHeight, HorizontalAlignment.Center, crimson: false);
        _plaqueItems.Pressed += ToggleItemsPopup;
        _plaqueRow.AddChild(_plaqueItems);

        _plaqueGrowth = CreateBronzePlaqueButton(H.MenuButtonFont, H.PlaqueWidth, H.PlaqueHeight, HorizontalAlignment.Center, crimson: false);
        _plaqueGrowth.Pressed += () => { ClosePopups(); _ctx?.OnToggleGrowth?.Invoke(); };
        _plaqueRow.AddChild(_plaqueGrowth);

        _plaqueSystem = CreateBronzePlaqueButton(H.MenuButtonFont, H.PlaqueWidth + 6f, H.PlaqueHeight, HorizontalAlignment.Center, crimson: true);
        _plaqueSystem.Pressed += ToggleMenu;
        _plaqueRow.AddChild(_plaqueSystem);

        // 2. 右上角牌匾正下方：水墨飞白书法连击（有连击时显示）与描边击破（击破敌人后显示）。
        _comboCanvas = new ComboDisplayCanvas(this)
        {
            AnchorLeft = 1f,
            AnchorRight = 1f,
            AnchorTop = 0f,
            AnchorBottom = 0f,
            OffsetRight = -H.TopRightMargin,
            OffsetLeft = -H.TopRightMargin - 260f,
            OffsetTop = H.MenuBarTop + H.PlaqueHeight + 8f,
            OffsetBottom = H.MenuBarTop + H.PlaqueHeight + 124f,
            MouseFilter = MouseFilterEnum.Ignore
        };
        AddChild(_comboCanvas);

        BuildCenteredSystemModal();
        BuildItemsPanel();
        RefreshLocalized();
    }

    // 构建屏幕正中央弹出的 War3 风格古风「军帐系统」暂停弹窗（非下拉列表）。
    private void BuildCenteredSystemModal()
    {
        _systemModalBackdrop = new ColorRect
        {
            Visible = false,
            Color = new Color(0.02f, 0.02f, 0.025f, 0.56f),
            MouseFilter = MouseFilterEnum.Stop
        };
        _systemModalBackdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_systemModalBackdrop);

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _systemModalBackdrop.AddChild(center);

        _systemModalPanel = new PanelContainer
        {
            CustomMinimumSize = new Vector2(H.SystemModalWidth, 0f),
            MouseFilter = MouseFilterEnum.Stop
        };
        _systemModalPanel.AddThemeStyleboxOverride("panel", CreatePcPanelStyle());
        center.AddChild(_systemModalPanel);

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 8);
        _systemModalPanel.AddChild(col);

        _systemModalTitle = new Label
        {
            Theme = Localization.CreateTheme(18),
            Modulate = H.BronzeBright,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        col.AddChild(_systemModalTitle);

        col.AddChild(new ColorRect { CustomMinimumSize = new Vector2(0f, 1.5f), Color = H.BronzeDim });

        _btnResume = AddModalButton(col, () => ClosePopups(), crimson: true);
        _btnEnv = AddModalButton(col, () => { ClosePopups(); _ctx?.OnToggleEnvironment?.Invoke(); });
        _btnDebug = AddModalButton(col, () => { ClosePopups(); _ctx?.OnToggleArenaDebug?.Invoke(); });
        col.AddChild(new ColorRect { CustomMinimumSize = new Vector2(0f, 1f), Color = H.BronzeDim });
        _btnReset = AddModalButton(col, () => { ClosePopups(); _ctx?.OnResetBattle?.Invoke(); });
        _btnQuit = AddModalButton(col, () => { ClosePopups(); _ctx?.OnQuitGame?.Invoke(); });
    }

    // 构建随身行囊紧凑古风面板（按 O 或点击「行囊 O」牌匾弹出）。
    private void BuildItemsPanel()
    {
        _itemsPanel = new PanelContainer
        {
            Visible = false,
            AnchorLeft = 1f,
            AnchorRight = 1f,
            AnchorTop = 0f,
            AnchorBottom = 0f,
            OffsetRight = -H.TopRightMargin,
            OffsetLeft = -H.TopRightMargin - H.ItemsPopupWidth,
            OffsetTop = H.MenuBarTop + H.PlaqueHeight + 8f,
            MouseFilter = MouseFilterEnum.Stop
        };
        _itemsPanel.AddThemeStyleboxOverride("panel", CreatePcPanelStyle());
        _itemsPanel.MinimumSizeChanged += _itemsPanel.ResetSize;
        AddChild(_itemsPanel);

        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 7);
        _itemsPanel.AddChild(col);

        _itemsTitle = new Label { Theme = Localization.CreateTheme(15), Modulate = H.BronzeBright };
        col.AddChild(_itemsTitle);

        _gourdRowBtn = CreateBronzePlaqueButton(13, H.ItemsPopupWidth - 22f, 38f, HorizontalAlignment.Left, crimson: false);
        _gourdRowBtn.Pressed += () => _ctx?.OnUseGourd?.Invoke();
        col.AddChild(_gourdRowBtn);

        for (int i = 0; i < _itemRowBtns.Length; i++)
        {
            int idx = i;
            _itemRowBtns[i] = CreateBronzePlaqueButton(13, H.ItemsPopupWidth - 22f, 46f, HorizontalAlignment.Left, crimson: false);
            _itemRowBtns[i].Pressed += () =>
            {
                var actor = _ctx?.GetActor?.Invoke();
                if (_ctx?.IsPaused?.Invoke() != true && actor != null && idx < _ctx.QuickItems.Length)
                    _ctx.QuickItems[idx].TryUse(actor);
            };
            col.AddChild(_itemRowBtns[i]);
        }

        _itemsHint = new Label
        {
            Theme = Localization.CreateTheme(11),
            Modulate = H.MutedText,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        col.AddChild(_itemsHint);
    }

    // 绑定战斗 HUD 上下文并按场景配置控制「演武调试」项可见性。
    public void Bind(CombatHudContext context)
    {
        _ctx = context;
        if (_btnDebug != null)
            _btnDebug.Visible = context?.ShowArenaDebugOption == true;
        RefreshLocalized();
    }

    // 切换屏幕正中央 War3 风格「军帐系统」弹窗。
    public void ToggleMenu() => SetMenuOpen(!IsMenuOpen);

    // 切换随身行囊面板。
    public void ToggleItemsPopup() => SetItemsOpen(!IsItemsOpen);

    // 显式设置居中系统弹窗开关状态。
    public void SetMenuOpen(bool open)
    {
        if (_systemModalBackdrop == null) return;
        _systemModalBackdrop.Visible = open;
        if (open && _itemsPanel != null) _itemsPanel.Visible = false;
        UpdateComboVisibility();
    }

    // 显式设置随身行囊面板开关状态。
    public void SetItemsOpen(bool open)
    {
        if (_itemsPanel == null) return;
        _itemsPanel.Visible = open;
        if (open && _systemModalBackdrop != null) _systemModalBackdrop.Visible = false;
        if (open) RefreshItemsPopoverContent();
        UpdateComboVisibility();
    }

    // 收起居中系统弹窗与随身行囊面板。
    public void ClosePopups()
    {
        if (_systemModalBackdrop != null) _systemModalBackdrop.Visible = false;
        if (_itemsPanel != null) _itemsPanel.Visible = false;
        UpdateComboVisibility();
    }

    // 推进连击脉冲动画并实时刷新行囊次数与冷却。
    public void Advance(float delta)
    {
        int combo = _ctx?.GetComboCount?.Invoke() ?? 0;
        if (combo > _lastCombo) _comboPulse = 1f;
        _lastCombo = combo;
        if (_comboPulse > 0f) _comboPulse = Mathf.Max(0f, _comboPulse - delta * 3.8f);

        UpdateComboVisibility();
        if (IsItemsOpen) RefreshItemsPopoverContent();
        _comboCanvas?.QueueRedraw();
    }

    // 切换语言后即时刷新右上三匾额、居中系统窗与行囊全部文案。
    public void RefreshLocalized()
    {
        if (_plaqueItems == null) return;
        _plaqueItems.Text = Localization.Tr(L.HudPlaqueItems);
        _plaqueGrowth.Text = Localization.Tr(L.HudPlaqueGrowth);
        _plaqueSystem.Text = Localization.Tr(L.HudPlaqueSystem);
        _systemModalTitle.Text = Localization.Tr(L.HudSystemModalTitle);
        _btnResume.Text = Localization.Tr(L.HudMenuResume);
        _btnEnv.Text = Localization.Tr(L.HudMenuEnvironment);
        _btnDebug.Text = Localization.Tr(L.HudMenuArenaDebug);
        _btnReset.Text = Localization.Tr(L.HudMenuReset);
        _btnQuit.Text = Localization.Tr(L.HudMenuQuit);
        _itemsTitle.Text = Localization.Tr(L.HudItemsTitle);
        _itemsHint.Text = Localization.Tr(L.HudItemsHint);
        RefreshItemsPopoverContent();
        _comboCanvas?.QueueRedraw();
    }

    // 刷新随身行囊中葫芦与 2 个快捷消耗品的实时次数与描述。
    private void RefreshItemsPopoverContent()
    {
        var actor = _ctx?.GetActor?.Invoke();
        if (_gourdRowBtn != null && actor != null)
        {
            _gourdRowBtn.Text = $"{Localization.Tr(L.GourdLabel)}   [{actor.GourdCharges}/{GourdSettings.Capacity}]";
            _gourdRowBtn.Disabled = _ctx?.IsPaused?.Invoke() == true || !actor.CanDrink;
        }
        if (_ctx == null) return;
        for (int i = 0; i < _itemRowBtns.Length && i < _ctx.QuickItems.Length; i++)
        {
            var item = _ctx.QuickItems[i];
            string cdText = item.IsOnCooldown ? $" ({item.CooldownRemaining:0.0}s)" : "";
            _itemRowBtns[i].Text = $"[{item.Spec.KeyLabel}] {Localization.Tr(item.Spec.NameKey)}  x{item.Charges}{cdText}\n{Localization.Tr(item.Spec.DescKey)}";
            _itemRowBtns[i].Disabled = _ctx.IsPaused?.Invoke() == true || actor == null || actor.IsDefeated || item.Charges <= 0 || item.IsOnCooldown;
        }
    }

    // 随身行囊展开时避让下方连击区，演示与双骑模式隐藏连击统计。
    private void UpdateComboVisibility()
    {
        if (_comboCanvas == null) return;
        bool demoOrDuel = _ctx?.IsDemoOrDuel?.Invoke() == true;
        _comboCanvas.Visible = !IsItemsOpen && !demoOrDuel;
    }

    // 绘制 1:1 概念图风格水墨飞白笔触 + 大号鎏金斜体数字与楷书「连击」（仅 combo>0 显示），以及下方「击破 X/Y」（仅 kills>0 显示）。
    private void DrawComboAndKills(Control canvas)
    {
        if (_font == null || _ctx == null) return;
        int combo = _ctx.GetComboCount?.Invoke() ?? 0;
        int kills = _ctx.GetKillCount?.Invoke() ?? 0;
        int total = _ctx.GetTotalEnemies?.Invoke() ?? 0;
        if (combo <= 0 && kills <= 0) return;

        float right = canvas.Size.X;
        float killsY = 24f;

        if (combo > 0)
        {
            string formatted = Localization.Format(L.HudComboFormat, combo);
            string numPart = combo.ToString();
            string suffixPart = formatted.StartsWith(numPart) ? formatted[numPart.Length..].TrimStart() : formatted;
            bool splitMode = formatted.StartsWith(numPart) && !string.IsNullOrEmpty(suffixPart);

            float scale = 1f + _comboPulse * 0.14f;
            int numSize = Mathf.RoundToInt(42f * scale);
            int sufSize = Mathf.RoundToInt(24f * scale);
            Font numF = _numberFont ?? _font;
            Font sufF = _calligraphyFont ?? _font;

            float totalW = splitMode
                ? numF.GetStringSize(numPart, HorizontalAlignment.Left, -1, numSize).X + 6f + sufF.GetStringSize(suffixPart, HorizontalAlignment.Left, -1, sufSize).X
                : sufF.GetStringSize(formatted, HorizontalAlignment.Left, -1, sufSize + 6).X;

            // 1:1 概念图深炭黑水墨飞白斜扫底衬。
            if (_comboInkBrushTex != null)
            {
                float bw = Mathf.Max(188f, totalW + 64f);
                Rect2 brushRect = new(right - bw + 12f, 12f, bw, 56f);
                canvas.DrawTextureRect(_comboInkBrushTex, brushRect, false, new Color(0.95f, 0.94f, 0.90f, 0.94f));
            }

            Color goldTop = new Color(1.0f, 0.90f, 0.56f, 1f).Lerp(H.CrimsonGlow, _comboPulse * 0.45f);
            Color goldBase = new Color(0.86f, 0.66f, 0.28f, 1f).Lerp(H.CrimsonGlow, _comboPulse * 0.45f);
            float startX = right - totalW - 8f;
            float baseY = 48f;

            if (splitMode)
            {
                DrawCalligraphyGoldText(canvas, numF, numPart, new Vector2(startX, baseY + 2f), numSize, goldBase, goldTop);
                float numW = numF.GetStringSize(numPart, HorizontalAlignment.Left, -1, numSize).X;
                DrawCalligraphyGoldText(canvas, sufF, suffixPart, new Vector2(startX + numW + 6f, baseY - 2f), sufSize, goldBase, goldTop);
            }
            else
            {
                DrawCalligraphyGoldText(canvas, sufF, formatted, new Vector2(startX, baseY), sufSize + 6, goldBase, goldTop);
            }
            killsY = 74f;
        }

        if (kills > 0 && total > 0)
        {
            string killsText = Localization.Format(L.HudKillsCompact, kills, total);
            int kSize = H.KillsFont + 1;
            Vector2 ks = _font.GetStringSize(killsText, HorizontalAlignment.Left, -1, kSize);
            Vector2 kpos = new(right - ks.X - 8f, killsY);
            Color outline = new(0.02f, 0.025f, 0.03f, 0.95f);
            canvas.DrawString(_font, kpos + new Vector2(-1.2f, 0f), killsText, HorizontalAlignment.Left, -1, kSize, outline);
            canvas.DrawString(_font, kpos + new Vector2(1.2f, 0f), killsText, HorizontalAlignment.Left, -1, kSize, outline);
            canvas.DrawString(_font, kpos + new Vector2(0f, -1.2f), killsText, HorizontalAlignment.Left, -1, kSize, outline);
            canvas.DrawString(_font, kpos + new Vector2(0f, 1.4f), killsText, HorizontalAlignment.Left, -1, kSize, outline);
            canvas.DrawString(_font, kpos, killsText, HorizontalAlignment.Left, -1, kSize, new Color(0.95f, 0.93f, 0.87f, 1f));
        }
    }

    // 绘制带深褐厚描边与双层鎏金高光层次的书法连击大字。
    private static void DrawCalligraphyGoldText(Control canvas, Font font, string text, Vector2 pos, int size, Color baseGold, Color brightGold)
    {
        Color dark = new(0.08f, 0.04f, 0.02f, 0.96f);
        canvas.DrawString(font, pos + new Vector2(-1.8f, 0f), text, HorizontalAlignment.Left, -1, size, dark);
        canvas.DrawString(font, pos + new Vector2(1.8f, 0f), text, HorizontalAlignment.Left, -1, size, dark);
        canvas.DrawString(font, pos + new Vector2(0f, -1.8f), text, HorizontalAlignment.Left, -1, size, dark);
        canvas.DrawString(font, pos + new Vector2(2.0f, 2.4f), text, HorizontalAlignment.Left, -1, size, dark);
        canvas.DrawString(font, pos + new Vector2(0f, 0.9f), text, HorizontalAlignment.Left, -1, size, baseGold);
        canvas.DrawString(font, pos, text, HorizontalAlignment.Left, -1, size, brightGold);
    }

    // 加载楷书/宋体书法字体（带回退链，确保中文/日文/韩文/英文皆清晰美观）。
    private Font CreateCalligraphyFont(bool italic)
    {
        var sys = new SystemFont
        {
            FontNames = new[] { "KaiTi", "STKaiti", "DFKai-SB", "Noto Serif SC", "SimSun", "Georgia" },
            FontWeight = 700,
            FontItalic = italic
        };
        if (_font != null)
            sys.Fallbacks = new Godot.Collections.Array<Font> { _font };
        return sys;
    }

    // 向居中系统弹窗添加一条方正汉漆古铜按钮。
    private Button AddModalButton(VBoxContainer parent, System.Action onPressed, bool crimson = false)
    {
        var btn = CreateBronzePlaqueButton(H.MenuButtonFont, H.SystemModalWidth - 28f, 38f, HorizontalAlignment.Center, crimson);
        btn.Pressed += onPressed;
        parent.AddChild(btn);
        return btn;
    }

    // 创建 1:1 概念图质感汉漆古铜牌匾按钮（双层古铜框 + 四角铜铆钉 + 汉漆渐变底）。
    private static Button CreateBronzePlaqueButton(int fontSize, float minWidth, float minHeight, HorizontalAlignment align, bool crimson)
    {
        var btn = new BronzePlaqueButton(crimson)
        {
            Theme = Localization.CreateTheme(fontSize),
            CustomMinimumSize = new Vector2(minWidth, minHeight),
            Alignment = align,
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        var empty = new StyleBoxEmpty { ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 5, ContentMarginBottom = 5 };
        btn.AddThemeColorOverride("font_color", new Color(0.96f, 0.93f, 0.85f, 1f));
        btn.AddThemeColorOverride("font_hover_color", H.GoldHighlight);
        btn.AddThemeColorOverride("font_pressed_color", H.BronzeBright);
        btn.AddThemeColorOverride("font_disabled_color", new Color(0.55f, 0.52f, 0.48f, 0.55f));
        btn.AddThemeConstantOverride("outline_size", 2);
        btn.AddThemeColorOverride("font_outline_color", new Color(0.03f, 0.02f, 0.02f, 0.92f));
        btn.AddThemeStyleboxOverride("normal", empty);
        btn.AddThemeStyleboxOverride("hover", empty);
        btn.AddThemeStyleboxOverride("pressed", empty);
        btn.AddThemeStyleboxOverride("disabled", empty);
        return btn;
    }

    // 1:1 概念图古铜双框 + 四角铆钉牌匾按钮（底衬通过 ShowBehindParent 绘制于按钮文字下方，避免覆盖文字）。
    private sealed partial class BronzePlaqueButton : Button
    {
        private readonly bool _crimson;
        private PlaqueBackdrop _backdrop;

        // 构造汉漆黑底或暗朱漆底牌匾按钮。
        public BronzePlaqueButton(bool crimson) => _crimson = crimson;

        // 挂载位于文字底层的自定义牌匾绘制层并响应悬停/按下重绘。
        public override void _Ready()
        {
            _backdrop = new PlaqueBackdrop(this, _crimson);
            AddChild(_backdrop);
            MouseEntered += () => _backdrop.QueueRedraw();
            MouseExited += () => _backdrop.QueueRedraw();
            ButtonDown += () => _backdrop.QueueRedraw();
            ButtonUp += () => _backdrop.QueueRedraw();
            Resized += () => _backdrop.QueueRedraw();
        }

        // 绘制在 Button 文字之下的古铜双线框与四角铆钉底衬。
        private sealed partial class PlaqueBackdrop : Control
        {
            private readonly BronzePlaqueButton _owner;
            private readonly bool _crimson;

            // 初始化底层绘制控件并铺满父按钮。
            public PlaqueBackdrop(BronzePlaqueButton owner, bool crimson)
            {
                _owner = owner;
                _crimson = crimson;
                ShowBehindParent = true;
                MouseFilter = MouseFilterEnum.Ignore;
                SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            }

            // 绘制带上下明暗层次、双层古铜框与四角铜铆钉的立体牌匾底衬。
            public override void _Draw()
            {
                Rect2 r = new(Vector2.Zero, Size);
                bool hovered = _owner.IsHovered();
                bool pressed = _owner.ButtonPressed;

                Color topCol = _crimson
                    ? (pressed ? new Color(0.20f, 0.06f, 0.05f, 0.96f) : hovered ? new Color(0.38f, 0.12f, 0.09f, 0.96f) : new Color(0.28f, 0.085f, 0.07f, 0.94f))
                    : (pressed ? new Color(0.08f, 0.07f, 0.06f, 0.96f) : hovered ? new Color(0.19f, 0.16f, 0.12f, 0.95f) : new Color(0.13f, 0.115f, 0.098f, 0.93f));
                Color botCol = _crimson
                    ? new Color(0.12f, 0.045f, 0.04f, 0.96f)
                    : new Color(0.06f, 0.058f, 0.062f, 0.96f);

                DrawRect(new Rect2(0f, 0f, r.Size.X, r.Size.Y * 0.52f), topCol, true);
                DrawRect(new Rect2(0f, r.Size.Y * 0.52f, r.Size.X, r.Size.Y * 0.48f), botCol, true);

                Color outerBorder = hovered || pressed ? H.BronzeBright : new Color(0.81f, 0.67f, 0.40f, 0.95f);
                Color innerBorder = new(0.96f, 0.88f, 0.64f, hovered ? 0.58f : 0.36f);
                DrawRect(r, outerBorder, false, 1.8f);
                DrawRect(r.Grow(-3f), innerBorder, false, 1.0f);

                Color rivet = hovered ? H.GoldHighlight : new Color(0.88f, 0.74f, 0.46f, 0.90f);
                float pad = 5f;
                float sz = 2.6f;
                DrawRect(new Rect2(pad, pad, sz, sz), rivet, true);
                DrawRect(new Rect2(r.Size.X - pad - sz, pad, sz, sz), rivet, true);
                DrawRect(new Rect2(pad, r.Size.Y - pad - sz, sz, sz), rivet, true);
                DrawRect(new Rect2(r.Size.X - pad - sz, r.Size.Y - pad - sz, sz, sz), rivet, true);
            }
        }
    }

    // 创建居中军帐系统窗与行囊窗的古风玄黑暗金面板样式。
    private static StyleBoxFlat CreatePcPanelStyle() => new()
    {
        BgColor = new Color(0.055f, 0.050f, 0.048f, 0.95f),
        BorderColor = H.BronzeBorder,
        BorderWidthLeft = 2,
        BorderWidthRight = 2,
        BorderWidthTop = 2,
        BorderWidthBottom = 2,
        ContentMarginLeft = 14,
        ContentMarginRight = 14,
        ContentMarginTop = 14,
        ContentMarginBottom = 14,
        CornerRadiusTopLeft = 2,
        CornerRadiusTopRight = 2,
        CornerRadiusBottomLeft = 2,
        CornerRadiusBottomRight = 2
    };

    // 内部无框水墨连击与击破绘制子控件。
    private sealed partial class ComboDisplayCanvas : Control
    {
        private readonly TopRightMenuWidget _owner;

        // 绑定宿主右上角菜单组件。
        public ComboDisplayCanvas(TopRightMenuWidget owner) => _owner = owner;

        // 委托宿主绘制水墨飞白连击与击破数字。
        public override void _Draw() => _owner.DrawComboAndKills(this);
    }
}
