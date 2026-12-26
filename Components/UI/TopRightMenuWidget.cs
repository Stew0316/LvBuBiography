using Godot;
using H = LvBuBiography.CombatHudSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

// 右上角可复用端游菜单与连击组件（方案 1 锻铁雕花风格）：无下拉列表！横排三块实绘玄铁雕花牌匾（行囊 O / 成长 I / 系统 Esc）+ 屏幕正中 War3 风格「军帐系统」弹窗 + 随身行囊面板 + 水墨飞白连击/击破。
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
    private readonly System.Collections.Generic.List<Button> _itemRowBtns = new();
    private VBoxContainer _itemsCol;

    private Control _comboCanvas;
    private Texture2D _comboInkBrushTex, _plaqueTex, _plaqueCrimsonTex;
    private Font _songtiFont, _calligraphyFont, _numberFont;

    private int _lastCombo;
    private float _comboPulse;

    public bool IsMenuOpen => _systemModalBackdrop != null && _systemModalBackdrop.Visible;
    public bool IsItemsOpen => _itemsPanel != null && _itemsPanel.Visible;
    public bool IsAnyPopupOpen => IsMenuOpen || IsItemsOpen;

    // 铺满视口（非交互区域透传），右上角挂载横排三块实绘玄铁雕花牌匾与水墨连击，正中央挂载 War3 风格军帐系统弹窗。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _songtiFont = H.GetSongtiFont();
        _calligraphyFont = H.GetCalligraphyFont(italic: false);
        _numberFont = H.GetCalligraphyFont(italic: true);
        _comboInkBrushTex = H.LoadHudTexture(H.TexComboInkBrush);
        _plaqueTex = H.LoadHudTexture(H.TexIronMenuPlaque);
        _plaqueCrimsonTex = H.LoadHudTexture(H.TexIronMenuPlaqueCrimson);

        // 1. 右上角横排三块玄铁雕花牌匾（行囊 O · 成长 I · 系统 Esc，无任何下拉菜单）。
        _plaqueRow = new HBoxContainer
        {
            AnchorLeft = 1f,
            AnchorRight = 1f,
            AnchorTop = 0f,
            AnchorBottom = 0f,
            OffsetRight = -H.TopRightMargin,
            OffsetLeft = -H.TopRightMargin - (H.PlaqueWidth * 3f + H.PlaqueGap * 2f + 26f),
            OffsetTop = H.MenuBarTop,
            OffsetBottom = H.MenuBarTop + H.PlaqueHeight,
            Alignment = BoxContainer.AlignmentMode.End,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _plaqueRow.AddThemeConstantOverride("separation", Mathf.RoundToInt(H.PlaqueGap));
        AddChild(_plaqueRow);

        _plaqueItems = CreateForgedPlaqueButton(H.MenuButtonFont, H.PlaqueWidth, H.PlaqueHeight, HorizontalAlignment.Center, crimson: false);
        _plaqueItems.Pressed += ToggleItemsPopup;
        _plaqueRow.AddChild(_plaqueItems);

        _plaqueGrowth = CreateForgedPlaqueButton(H.MenuButtonFont, H.PlaqueWidth, H.PlaqueHeight, HorizontalAlignment.Center, crimson: false);
        _plaqueGrowth.Pressed += () => { ClosePopups(); _ctx?.OnToggleGrowth?.Invoke(); };
        _plaqueRow.AddChild(_plaqueGrowth);

        _plaqueSystem = CreateForgedPlaqueButton(H.MenuButtonFont, H.PlaqueWidth + 6f, H.PlaqueHeight, HorizontalAlignment.Center, crimson: true);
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

    // 构建屏幕正中央弹出的 War3 风格古风「军帐系统」暂停弹窗（玄铁重框 + 素笺温润底衬）。
    private void BuildCenteredSystemModal()
    {
        _systemModalBackdrop = new ColorRect
        {
            Visible = false,
            Color = new Color(0.02f, 0.02f, 0.025f, 0.58f),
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
            Theme = H.CreateSongtiTheme(19),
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

    // 构建随身行囊紧凑古风面板（按 O 或点击「行囊 O」牌匾弹出，支持任意数量快捷物品动态扩展）。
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

        _itemsCol = new VBoxContainer();
        _itemsCol.AddThemeConstantOverride("separation", 7);
        _itemsPanel.AddChild(_itemsCol);

        _itemsTitle = new Label { Theme = H.CreateSongtiTheme(16), Modulate = H.BronzeBright };
        _itemsCol.AddChild(_itemsTitle);

        _gourdRowBtn = CreateForgedPlaqueButton(13, H.ItemsPopupWidth - 24f, 40f, HorizontalAlignment.Left, crimson: false);
        _gourdRowBtn.Pressed += () => _ctx?.OnUseGourd?.Invoke();
        _itemsCol.AddChild(_gourdRowBtn);

        _itemsHint = new Label
        {
            Theme = H.CreateSongtiTheme(11),
            Modulate = H.MutedText,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _itemsCol.AddChild(_itemsHint);
    }

    // 按当前快捷物品配置数量动态重建随身行囊条目（支持 2/3/4+ 个消耗品无代码改动扩展）。
    private void RebuildItemRows()
    {
        if (_itemsCol == null || _ctx == null) return;
        for (int i = 0; i < _itemRowBtns.Count; i++)
            _itemRowBtns[i].QueueFree();
        _itemRowBtns.Clear();

        for (int i = 0; i < _ctx.QuickItems.Length; i++)
        {
            int idx = i;
            var row = CreateForgedPlaqueButton(12, H.ItemsPopupWidth - 24f, 48f, HorizontalAlignment.Left, crimson: false);
            row.Pressed += () =>
            {
                var actor = _ctx?.GetActor?.Invoke();
                if (_ctx?.IsPaused?.Invoke() != true && actor != null && idx < _ctx.QuickItems.Length)
                    _ctx.QuickItems[idx].TryUse(actor);
            };
            _itemsCol.AddChild(row);
            _itemsCol.MoveChild(row, _itemsCol.GetChildCount() - 2);
            _itemRowBtns.Add(row);
        }
    }

    // 绑定战斗 HUD 上下文并按场景配置控制「演武调试」项可见性与动态物品行。
    public void Bind(CombatHudContext context)
    {
        _ctx = context;
        if (_btnDebug != null)
            _btnDebug.Visible = context?.ShowArenaDebugOption == true;
        RebuildItemRows();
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

    private int _lastDrawnCombo = -1, _lastDrawnKills = -1, _lastDrawnTotal = -1;

    // 推进连击脉冲动画并按需刷新行囊次数与连击画布（空数据时跳过无效重绘）。
    public void Advance(float delta)
    {
        int combo = _ctx?.GetComboCount?.Invoke() ?? 0;
        int kills = _ctx?.GetKillCount?.Invoke() ?? 0;
        int total = _ctx?.GetTotalEnemies?.Invoke() ?? 0;
        if (combo > _lastCombo) _comboPulse = 1f;
        _lastCombo = combo;
        bool pulseActive = _comboPulse > 0f;
        if (pulseActive) _comboPulse = Mathf.Max(0f, _comboPulse - delta * 3.8f);

        UpdateComboVisibility();
        if (IsItemsOpen) RefreshItemsPopoverContent();
        if (pulseActive || combo != _lastDrawnCombo || kills != _lastDrawnKills || total != _lastDrawnTotal)
        {
            _lastDrawnCombo = combo;
            _lastDrawnKills = kills;
            _lastDrawnTotal = total;
            _comboCanvas?.QueueRedraw();
        }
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

    // 刷新随身行囊中葫芦与全部快捷消耗品的实时次数与描述（内容未变时跳过赋值）。
    private void RefreshItemsPopoverContent()
    {
        var actor = _ctx?.GetActor?.Invoke();
        bool paused = _ctx?.IsPaused?.Invoke() == true;
        if (_gourdRowBtn != null && actor != null)
        {
            string gourdText = $"{Localization.Tr(L.GourdLabel)}   [{actor.GourdCharges}/{actor.GourdCapacity}]";
            if (_gourdRowBtn.Text != gourdText) _gourdRowBtn.Text = gourdText;
            _gourdRowBtn.Disabled = paused || !actor.CanDrink;
        }
        if (_ctx == null) return;
        for (int i = 0; i < _itemRowBtns.Count && i < _ctx.QuickItems.Length; i++)
        {
            var item = _ctx.QuickItems[i];
            string cdText = item.IsOnCooldown ? $" ({item.CooldownRemaining:0.0}s)" : "";
            string itemText = $"[{item.Spec.KeyLabel}] {Localization.Tr(item.Spec.NameKey)}  x{item.Charges}{cdText}\n{Localization.Tr(item.Spec.DescKey)}";
            if (_itemRowBtns[i].Text != itemText) _itemRowBtns[i].Text = itemText;
            _itemRowBtns[i].Disabled = paused || actor == null || actor.IsDefeated || item.Charges <= 0 || item.IsOnCooldown;
        }
    }

    // 随身行囊展开时避让下方连击区，演示与双骑模式隐藏连击统计。
    private void UpdateComboVisibility()
    {
        if (_comboCanvas == null) return;
        bool demoOrDuel = _ctx?.IsDemoOrDuel?.Invoke() == true;
        _comboCanvas.Visible = !IsItemsOpen && !demoOrDuel;
    }

    // 绘制水墨飞白笔触 + 大号鎏金斜体数字与霞鹜文楷「连击」（仅 combo>0 显示），以及下方「击破 X/Y」（仅 kills>0 显示）。
    private void DrawComboAndKills(Control canvas)
    {
        if (_songtiFont == null || _ctx == null) return;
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
            Font numF = _numberFont ?? _songtiFont;
            Font sufF = _calligraphyFont ?? _songtiFont;

            float numW = splitMode ? numF.GetStringSize(numPart, HorizontalAlignment.Left, -1, numSize).X : 0f;
            float totalW = splitMode
                ? numW + 6f + sufF.GetStringSize(suffixPart, HorizontalAlignment.Left, -1, sufSize).X
                : sufF.GetStringSize(formatted, HorizontalAlignment.Left, -1, sufSize + 6).X;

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
            Vector2 ks = _songtiFont.GetStringSize(killsText, HorizontalAlignment.Left, -1, kSize);
            Vector2 kpos = new(right - ks.X - 8f, killsY);
            HudDrawHelper.DrawOutlinedText(canvas, _songtiFont, killsText, kpos, kSize, H.IvoryText, 1.2f);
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

    // 向居中系统弹窗添加一条玄铁雕花按钮。
    private Button AddModalButton(VBoxContainer parent, System.Action onPressed, bool crimson = false)
    {
        var btn = CreateForgedPlaqueButton(H.MenuButtonFont, H.SystemModalWidth - 28f, 40f, HorizontalAlignment.Center, crimson);
        btn.Pressed += onPressed;
        parent.AddChild(btn);
        return btn;
    }

    private static readonly StyleBoxEmpty SharedPlaqueStyle = new()
    {
        ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 5, ContentMarginBottom = 5
    };

    // 创建方案 1 实绘玄铁雕花牌匾按钮（底层渲染 Iron_MenuPlaque 贴图，文字统一使用思源宋体）。
    private Button CreateForgedPlaqueButton(int fontSize, float minWidth, float minHeight, HorizontalAlignment align, bool crimson)
    {
        var tex = crimson ? (_plaqueCrimsonTex ?? _plaqueTex) : _plaqueTex;
        var btn = new ForgedPlaqueButton(tex, crimson)
        {
            Theme = H.CreateSongtiTheme(fontSize),
            CustomMinimumSize = new Vector2(minWidth, minHeight),
            Alignment = align,
            FocusMode = FocusModeEnum.None,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
        btn.AddThemeColorOverride("font_color", H.IvoryText);
        btn.AddThemeColorOverride("font_hover_color", H.GoldHighlight);
        btn.AddThemeColorOverride("font_pressed_color", H.BronzeBright);
        btn.AddThemeColorOverride("font_disabled_color", new Color(0.55f, 0.52f, 0.48f, 0.55f));
        btn.AddThemeConstantOverride("outline_size", 3);
        btn.AddThemeColorOverride("font_outline_color", new Color(0.02f, 0.02f, 0.02f, 0.96f));
        btn.AddThemeStyleboxOverride("normal", SharedPlaqueStyle);
        btn.AddThemeStyleboxOverride("hover", SharedPlaqueStyle);
        btn.AddThemeStyleboxOverride("pressed", SharedPlaqueStyle);
        btn.AddThemeStyleboxOverride("disabled", SharedPlaqueStyle);
        return btn;
    }

    // 方案 1 实绘玄铁雕花牌匾按钮（底衬通过 ShowBehindParent 绘制于按钮文字下方，避免遮挡文字）。
    private sealed partial class ForgedPlaqueButton : Button
    {
        private readonly Texture2D _tex;
        private readonly bool _crimson;
        private PlaqueBackdrop _backdrop;

        // 构造绑定对应玄铁或朱铁雕花贴图的按钮。
        public ForgedPlaqueButton(Texture2D tex, bool crimson)
        {
            _tex = tex;
            _crimson = crimson;
        }

        // 挂载位于文字底层的贴图绘制层并响应悬停/按下重绘。
        public override void _Ready()
        {
            _backdrop = new PlaqueBackdrop(this, _tex, _crimson);
            AddChild(_backdrop);
            MouseEntered += () => _backdrop.QueueRedraw();
            MouseExited += () => _backdrop.QueueRedraw();
            ButtonDown += () => _backdrop.QueueRedraw();
            ButtonUp += () => _backdrop.QueueRedraw();
            Resized += () => _backdrop.QueueRedraw();
        }

        // 绘制在 Button 文字之下的实绘玄铁雕花贴图与 11 点钟外投影/悬停辉光。
        private sealed partial class PlaqueBackdrop : Control
        {
            private readonly ForgedPlaqueButton _owner;
            private readonly Texture2D _tex;
            private readonly bool _crimson;

            // 初始化底层绘制控件并铺满父按钮。
            public PlaqueBackdrop(ForgedPlaqueButton owner, Texture2D tex, bool crimson)
            {
                _owner = owner;
                _tex = tex;
                _crimson = crimson;
                ShowBehindParent = true;
                MouseFilter = MouseFilterEnum.Ignore;
                SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            }

            // 绘制实绘玄铁雕花牌匾、外投影与悬停/按下微光反馈。
            public override void _Draw()
            {
                Rect2 r = new(Vector2.Zero, Size);
                bool hovered = _owner.IsHovered();
                bool pressed = _owner.ButtonPressed;
                bool disabled = _owner.Disabled;

                DrawRect(new Rect2(r.Position + new Vector2(2f, 3f), r.Size), H.DropShadowOuter, true);

                Color tint = disabled
                    ? new Color(0.55f, 0.52f, 0.50f, 0.85f)
                    : pressed
                        ? new Color(0.82f, 0.78f, 0.72f, 1f)
                        : hovered
                            ? new Color(1.16f, 1.11f, 1.02f, 1f)
                            : Colors.White;

                if (_tex != null)
                {
                    Rect2 drawRect = pressed ? new Rect2(r.Position + new Vector2(0f, 1f), r.Size) : r;
                    DrawTextureRect(_tex, drawRect, false, tint);
                }
                else
                {
                    DrawRect(r, _crimson ? H.CrimsonDark : H.ForgedIronDark, true);
                    DrawRect(r, H.BronzeBorder, false, 1.6f);
                }
            }
        }
    }

    // 创建居中军帐系统窗与随身行囊窗的古风玄铁重框 + 素笺温润内衬面板样式。
    private static StyleBoxFlat CreatePcPanelStyle() => new()
    {
        BgColor = H.ModalParchmentBg,
        BorderColor = H.BronzeBorder,
        BorderWidthLeft = 3,
        BorderWidthRight = 3,
        BorderWidthTop = 3,
        BorderWidthBottom = 3,
        ContentMarginLeft = 16,
        ContentMarginRight = 16,
        ContentMarginTop = 16,
        ContentMarginBottom = 16,
        CornerRadiusTopLeft = 4,
        CornerRadiusTopRight = 4,
        CornerRadiusBottomLeft = 4,
        CornerRadiusBottomRight = 4,
        ShadowColor = H.DropShadowOuter,
        ShadowSize = 8,
        ShadowOffset = new Vector2(4f, 6f)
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
