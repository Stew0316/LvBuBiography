using Godot;
using System.Collections.Generic;
using C = LvBuBiography.LvBuCourtyard;
using H = LvBuBiography.CombatHudSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private CombatHud _combatHud;
    private PanelContainer _legacyTitlePanel, _legacyBottomPanel;
    private Control _legacyGourdHud;
    private PanelContainer _debugDrawer;
    private Label _debugDrawerTitle;
    private Button _debugDrawerClose;
    private bool _debugDrawerOpen;
    private int _hudComboCount;
    private float _hudComboTimer;

    public CombatHud CombatHud => _combatHud;
    public bool IsArenaDebugDrawerOpen => _debugDrawerOpen;

    // 装配可复用端游战斗 HUD，并将演武场原有调试面板收纳进按 F8 展开的「演武调试台」中。
    private void BuildCombatHud(Control root)
    {
        BuildArenaDebugDrawer(root);

        var packed = GD.Load<PackedScene>(H.HudScenePath);
        _combatHud = packed.Instantiate<CombatHud>();
        root.AddChild(_combatHud);

        var context = new CombatHudContext
        {
            GetActor = () => _actor,
            GetProgression = () => _progression,
            GetEnvironment = () => _environment,
            GetMapRegion = () => H.CourtyardRegion,
            GetEnemyGenerals = EnumerateEnemyGenerals,
            GetSoldiers = () => _soldiers?.Combatants,
            GetComboCount = () => Mathf.Max(SoldierCombo, _hudComboCount),
            GetKillCount = () => SoldierKills,
            GetTotalEnemies = () => _soldiers?.Battle?.Size ?? _soldiers?.Combatants?.Length ?? 0,
            GetDisplayedHealth = () => _gourdShownHealth > 0f ? _gourdShownHealth : (_actor?.Health ?? 0f),
            IsPaused = () => _paused,
            IsDemoOrDuel = () => _demo || _duel,
            IsArenaDebugOpen = () => _debugDrawerOpen,
            GourdButton = _gourdButton,
            ShowArenaDebugOption = true,
            OnUseSkill = UseOrdinarySkill,
            OnUseSpecialSkill = () => { _demo = false; Attack(true); },
            OnUseUltimate = UseUltimate,
            OnUseGourd = UseGourd,
            OnToggleGrowth = ToggleProgressionPanel,
            OnToggleEnvironment = ToggleEnvironmentPanel,
            OnToggleArenaDebug = ToggleArenaDebugDrawer,
            OnResetBattle = () => ResetActor(false),
            OnQuitGame = () => GetTree().Quit()
        };
        _combatHud.Bind(context);

        // 隐藏已被新版端游 HUD 接管的旧版冗余卡片（保留节点与文案更新以确保历史自动化验收 100% 兼容）。
        if (_legacyGourdHud != null) _legacyGourdHud.Visible = false;
        if (_score != null) _score.Visible = false;
        if (_progressionBadge != null) _progressionBadge.Visible = false;

        // 让环境调控弹窗与调试抽屉层级高于基础 HUD，避免点击被遮挡。
        _envPanel?.MoveToFront();
        _debugDrawer?.MoveToFront();
    }

    private readonly System.Collections.Generic.List<CharacterActor> _enemyGeneralsScratch = new(3);

    // 复用列表返回当前场上的敌方武将，避免每帧小地图查询产生迭代器堆分配。
    private System.Collections.Generic.IReadOnlyList<CharacterActor> EnumerateEnemyGenerals()
    {
        _enemyGeneralsScratch.Clear();
        if (_lvBu != null && _lvBu != _actor) _enemyGeneralsScratch.Add(_lvBu);
        if (_weiYan != null && _weiYan != _actor) _enemyGeneralsScratch.Add(_weiYan);
        if (_zhaoYun != null && _zhaoYun != _actor) _enemyGeneralsScratch.Add(_zhaoYun);
        return _enemyGeneralsScratch;
    }

    // 构建默认收起的「演武场调试台（F8）」，完整保留所有原演武场测试按钮与语言下拉框。
    private void BuildArenaDebugDrawer(Control root)
    {
        _debugDrawer = new PanelContainer
        {
            Name = H.DebugDrawerNodeName,
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        root.AddChild(_debugDrawer);
        _debugDrawer.AnchorLeft = 0.03f;
        _debugDrawer.AnchorRight = 0.97f;
        _debugDrawer.AnchorTop = 0.14f;
        _debugDrawer.AnchorBottom = 0.84f;
        _debugDrawer.OffsetLeft = 0f;
        _debugDrawer.OffsetRight = 0f;
        _debugDrawer.OffsetTop = 0f;
        _debugDrawer.OffsetBottom = 0f;
        _debugDrawer.AddThemeStyleboxOverride(C.PanelStyle, new StyleBoxFlat
        {
            BgColor = H.ObsidianDeep,
            BorderColor = H.BronzeBorder,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            ContentMarginLeft = 14,
            ContentMarginRight = 14,
            ContentMarginTop = 12,
            ContentMarginBottom = 12,
            CornerRadiusTopLeft = 3,
            CornerRadiusTopRight = 3,
            CornerRadiusBottomLeft = 3,
            CornerRadiusBottomRight = 3
        });

        var shell = new VBoxContainer();
        shell.AddThemeConstantOverride(C.Separation, 10);
        _debugDrawer.AddChild(shell);

        var header = new HBoxContainer();
        header.AddThemeConstantOverride(C.Separation, 10);
        shell.AddChild(header);

        _debugDrawerTitle = new Label
        {
            Text = Localization.Tr(L.HudDebugDrawerTitle),
            Theme = ChineseTheme(16),
            Modulate = H.BronzeBright,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        header.AddChild(_debugDrawerTitle);

        _debugDrawerClose = AddButton(header, Localization.Tr(L.HudDebugDrawerClose), () => SetArenaDebugDrawerOpen(false));

        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Auto
        };
        shell.AddChild(scroll);

        var body = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        body.AddThemeConstantOverride(C.Separation, 10);
        scroll.AddChild(body);

        if (_legacyTitlePanel != null)
        {
            _legacyTitlePanel.Reparent(body, false);
            _legacyTitlePanel.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            _legacyTitlePanel.Position = Vector2.Zero;
            _legacyTitlePanel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
        if (_legacyBottomPanel != null)
        {
            _legacyBottomPanel.Reparent(body, false);
            _legacyBottomPanel.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            _legacyBottomPanel.OffsetLeft = 0f;
            _legacyBottomPanel.OffsetRight = 0f;
            _legacyBottomPanel.OffsetTop = 0f;
            _legacyBottomPanel.OffsetBottom = 0f;
            _legacyBottomPanel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
    }

    // 切换演武场调试台（F8）的展开与收起状态。
    public void ToggleArenaDebugDrawer() => SetArenaDebugDrawerOpen(!_debugDrawerOpen);

    // 显式设置演武场调试台开关，展开时立即同步一次旧版状态文案。
    public void SetArenaDebugDrawerOpen(bool open)
    {
        if (_debugDrawer == null) return;
        _debugDrawerOpen = open;
        _debugDrawer.Visible = open;
        if (open)
        {
            UpdateStatusAndButtons(forceLegacy: true);
            _debugDrawer.MoveToFront();
        }
    }

    // 记录主控武将命中任意敌方士兵或敌将的连击数，供右上角水墨连击即时展示。
    private void NotifyHudComboHit(DamageInfo hit)
    {
        if (_demo || _duel || hit.Attacker != _actor) return;
        if (hit.Defender is SoldierCombatant or CharacterActor)
        {
            _hudComboCount++;
            _hudComboTimer = SoldierGroupSettings.ComboTime;
        }
    }

    // 推进端游战斗 HUD 动画、冷却、连击超时归零与可见性同步。
    private void AdvanceCombatHud(float elapsed)
    {
        if (_hudComboTimer > 0f)
        {
            _hudComboTimer -= elapsed;
            if (_hudComboTimer <= 0f) _hudComboCount = 0;
        }
        if (_combatHud == null) return;
        _combatHud.Visible = !_viewSoldiers && !_progressionOpen && !BattleEnded;
        if (_combatHud.Visible) _combatHud.Advance(elapsed);
    }

    // 切换语言后同步刷新端游 HUD 与演武场调试台标题。
    private void RefreshLocalizedHud()
    {
        if (_debugDrawerTitle != null) _debugDrawerTitle.Text = Localization.Tr(L.HudDebugDrawerTitle);
        if (_debugDrawerClose != null) _debugDrawerClose.Text = Localization.Tr(L.HudDebugDrawerClose);
        _combatHud?.RefreshLocalized();
    }

    // 复位演武时同步补满快捷消耗品、清零连击并收起弹层。
    private void ResetCombatHud()
    {
        _hudComboCount = 0;
        _hudComboTimer = 0f;
        _combatHud?.ResetQuickItems();
        _combatHud?.ClosePopups();
    }

    // 处理端游战斗 HUD 新增热键（1/2 快捷消耗品、O 行囊、F8 调试台、Esc 菜单切换）。
    private bool HandleCombatHudHotkeys(Key physicalKey)
    {
        if (_combatHud == null) return false;

        if (physicalKey == H.DebugDrawerToggleKey)
        {
            ToggleArenaDebugDrawer();
            return true;
        }
        if (physicalKey == H.ItemsToggleKey)
        {
            _combatHud.ToggleItemsPopup();
            return true;
        }
        for (int i = 0; i < H.QuickItems.Length; i++)
        {
            if (physicalKey == H.QuickItems[i].Hotkey)
            {
                _demo = false;
                _combatHud.TryUseQuickItem(i);
                return true;
            }
        }
        if (physicalKey == H.MenuToggleKey)
        {
            if (_debugDrawerOpen) { SetArenaDebugDrawerOpen(false); return true; }
            if (_envExpanded) { ToggleEnvironmentPanel(); return true; }
            _combatHud.ToggleMenu();
            return true;
        }
        return false;
    }
}
