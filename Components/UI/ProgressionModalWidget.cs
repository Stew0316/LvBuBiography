using Godot;
using System;
using System.Linq;
using C = LvBuBiography.LvBuCourtyard;
using D = LvBuBiography.CharacterDefaults;
using P = LvBuBiography.ProgressionSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

// 可复用的武将成长模态弹窗组件（七维属性总览 + 战前绝技切换 + 技能树/装备/名将领悟三页签 + 升级领悟提示横幅），适用于演武场与任意城池关卡。
[GlobalClass]
public partial class ProgressionModalWidget : CanvasLayer
{
    public bool IsOpen { get; private set; }
    public int ActiveTab { get; private set; }
    public event Action<bool> OpenChanged;

    private CharacterProgression _progression;
    private CharacterActor _actor;
    private bool _allowDebugActions = true;
    private Action _onResetAllRequested;

    private Control _modalRoot;
    private EventBannerWidget _toast;
    private ColorRect _backdrop;
    private PanelContainer _panel;
    private Label _headerTitle, _headerMeta, _xpLabel;
    private ProgressBar _xpBar;
    private Button _trialXpBtn, _respecBtn, _resetAllBtn, _closeBtn;
    private Button _tabSkillBtn, _tabEquipBtn, _tabCompBtn;
    private VBoxContainer _statsBox, _specialBox;
    private VBoxContainer _skillContent, _equipContent, _compContent;
    private ScrollContainer _rightScroll;

    private bool _modalDirty = true;
    private readonly bool[] _tabDirty = { true, true, true };
    private bool _built;

    // 初始化模态层级并构建成长弹窗与顶部成长提示条。
    public override void _Ready()
    {
        Name = P.ModalLayerNodeName;
        Layer = P.ModalCanvasLayer;
        EnsureBuilt();
    }

    // 绑定成长档案与目标武将，按场景需要控制是否展示演武试炼调试按钮。
    public void Bind(
        CharacterProgression progression,
        CharacterActor actor,
        bool allowDebugActions = true,
        Action onResetAllRequested = null)
    {
        EnsureBuilt();
        _progression = progression;
        _actor = actor;
        _allowDebugActions = allowDebugActions;
        _onResetAllRequested = onResetAllRequested;
        if (_trialXpBtn != null) _trialXpBtn.Visible = _allowDebugActions;
        if (_resetAllBtn != null) _resetAllBtn.Visible = _allowDebugActions;
        MarkDirty();
        Refresh();
    }

    // 切换成长面板的显示与隐藏状态。
    public void Toggle() => SetOpen(!IsOpen);

    // 显式设置成长面板的开关状态并按需懒刷新当前页签。
    public void SetOpen(bool visible)
    {
        EnsureBuilt();
        if (_backdrop == null) return;
        IsOpen = visible;
        _backdrop.Visible = visible;
        if (visible)
        {
            _toast?.HideImmediately();
            _backdrop.MoveToFront();
            Refresh();
        }
        OpenChanged?.Invoke(visible);
    }

    // 切换右侧功能页签（0 技能树 / 1 装备 / 2 名将领悟），仅重建脏页签。
    public void SelectTab(int tabIndex)
    {
        EnsureBuilt();
        ActiveTab = Mathf.Clamp(tabIndex, P.TabSkillIndex, P.TabComprehensionIndex);
        RefreshTabVisibility();
        if (IsOpen) RebuildActiveTabIfDirty();
    }

    // 将属性侧栏与全部三个页签标记为脏，待面板展开或切换页签时按需重建。
    public void MarkDirty()
    {
        _modalDirty = true;
        _tabDirty[0] = _tabDirty[1] = _tabDirty[2] = true;
    }

    // 弹出多语言成长祝贺或解锁提示条（复用通用事件横幅组件）。
    public void ShowToast(Func<(string Title, string Subtitle)> localizedProvider)
    {
        EnsureBuilt();
        _toast?.ShowLocalized(localizedProvider, P.ToastDuration, P.ToastFadeIn, P.ToastFadeOut);
    }

    // 推进顶部成长提示条的淡入淡出倒计时。
    public void AdvanceToast(float elapsed) => _toast?.Advance(elapsed);

    // 切换语言后标脏全部页签并即时刷新当前打开的弹窗与提示条文案。
    public void RefreshLocalized()
    {
        MarkDirty();
        _toast?.RefreshLocalized();
        Refresh();
    }

    // 按需刷新弹窗头部信息、经验条、属性侧栏与当前激活页签（未打开时直接短路）。
    public void Refresh()
    {
        if (!_built || _progression == null || _actor == null || !IsOpen) return;

        _headerTitle.Text = Localization.Tr(L.GrowthPanelTitle);
        _headerMeta.Text = Localization.Format(L.GrowthHeaderMeta,
            Localization.TrText(_actor.Definition.DisplayName),
            _progression.Level, P.MaxLevel, _progression.SkillPoints,
            _progression.EquippedComprehensions.Count, _progression.MaxComprehensionSlots);

        int req = _progression.XpToNextLevel;
        _xpBar.MaxValue = req > 0 ? req : 1;
        _xpBar.Value = req > 0 ? _progression.Experience : 1;
        _xpLabel.Text = req > 0
            ? Localization.Format(L.GrowthXpFormat, _progression.Experience, req)
            : Localization.Tr(L.GrowthXpMax);

        _trialXpBtn.Visible = _allowDebugActions;
        _trialXpBtn.Text = Localization.Format(L.GrowthTrialXpButton, P.TrialXpGrant);
        _respecBtn.Text = Localization.Tr(L.GrowthRespecButton);
        _respecBtn.Disabled = _progression.SpentSkillPoints <= 0;
        _resetAllBtn.Visible = _allowDebugActions;
        _resetAllBtn.Text = Localization.Tr(L.GrowthResetAllButton);
        _closeBtn.Text = Localization.Tr(L.GrowthCloseButton);

        _tabSkillBtn.Text = Localization.Format(L.GrowthTabSkillTree, _progression.SkillPoints);
        _tabEquipBtn.Text = Localization.Tr(L.GrowthTabEquipment);
        _tabCompBtn.Text = Localization.Format(L.GrowthTabComprehension,
            _progression.EquippedComprehensions.Count, _progression.MaxComprehensionSlots);

        if (_modalDirty)
        {
            RebuildStatsSidebar();
            _modalDirty = false;
        }
        RebuildActiveTabIfDirty();
        RefreshTabVisibility();
    }

    // 构建模态根节点、顶部提示横幅与居中成长弹窗骨架（幂等保护）。
    private void EnsureBuilt()
    {
        if (_built) return;
        _built = true;

        _modalRoot = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_modalRoot);
        _modalRoot.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        // 顶部升级/领悟/装备解锁提示横幅（复用通用 EventBannerWidget）。
        _toast = new EventBannerWidget { Name = P.ToastNodeName };
        _modalRoot.AddChild(_toast);
        _toast.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _toast.OffsetLeft = -P.ToastWidth * D.Half;
        _toast.OffsetRight = P.ToastWidth * D.Half;
        _toast.OffsetTop = P.ToastTopOffset;
        _toast.OffsetBottom = P.ToastTopOffset + P.ToastHeight;
        var toastStyle = UiStyleUtils.CreatePanelBox(P.ToastBg, P.BorderGold, 0, (int)P.PanelPadX, P.ToastPadY, P.CornerRadius);
        toastStyle.BorderWidthTop = P.BorderWidth;
        toastStyle.BorderWidthBottom = P.BorderWidth;
        _toast.ConfigureStyle(toastStyle, P.SectionFontSize, P.AccentGold, P.SmallFontSize, Colors.White, P.TightGap);

        _backdrop = new ColorRect
        {
            Name = P.BackdropNodeName,
            Color = P.BackdropColor,
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        _modalRoot.AddChild(_backdrop);
        _backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        _panel = new PanelContainer { Name = P.PanelNodeName };
        _backdrop.AddChild(_panel);
        _panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _panel.OffsetLeft = -P.PanelWidth * D.Half;
        _panel.OffsetRight = P.PanelWidth * D.Half;
        _panel.OffsetTop = -P.PanelHeight * D.Half;
        _panel.OffsetBottom = P.PanelHeight * D.Half;
        _panel.AddThemeStyleboxOverride(C.PanelStyle,
            UiStyleUtils.CreatePanelBox(P.PanelBg, P.BorderGold, P.BorderWidth, (int)P.PanelPadX, (int)P.PanelPadY, P.CornerRadius));

        var shell = new VBoxContainer();
        shell.AddThemeConstantOverride(C.Separation, P.SectionGap);
        _panel.AddChild(shell);

        var headerRow = new HBoxContainer();
        headerRow.AddThemeConstantOverride(C.Separation, P.CardGap);
        shell.AddChild(headerRow);

        var titleCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        titleCol.AddThemeConstantOverride(C.Separation, P.TightGap);
        headerRow.AddChild(titleCol);
        _headerTitle = new Label { Theme = UiStyleUtils.GetChineseTheme(P.HeaderFontSize), Modulate = P.AccentGold };
        _headerMeta = new Label { Theme = UiStyleUtils.GetChineseTheme(P.BodyFontSize), Modulate = Colors.White };
        titleCol.AddChild(_headerTitle);
        titleCol.AddChild(_headerMeta);

        _trialXpBtn = UiStyleUtils.AddButton(headerRow, string.Empty, () => _progression?.AddExperience(P.TrialXpGrant));
        _respecBtn = UiStyleUtils.AddButton(headerRow, string.Empty, () => _progression?.ResetSkillTree());
        _resetAllBtn = UiStyleUtils.AddButton(headerRow, string.Empty, () =>
        {
            _onResetAllRequested?.Invoke();
            _progression?.ResetToDefault();
        });
        _closeBtn = UiStyleUtils.AddButton(headerRow, string.Empty, () => SetOpen(false));

        var xpRow = new HBoxContainer();
        xpRow.AddThemeConstantOverride(C.Separation, P.CardGap);
        shell.AddChild(xpRow);
        _xpBar = new ProgressBar
        {
            ShowPercentage = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, P.XpBarHeight)
        };
        _xpBar.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle, UiStyleUtils.CreateFlatBox(P.XpBarBg));
        _xpBar.AddThemeStyleboxOverride(WarGodSettings.FillStyle, UiStyleUtils.CreateFlatBox(P.XpBarFill));
        _xpLabel = new Label { Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize), Modulate = P.AccentMuted };
        xpRow.AddChild(_xpBar);
        xpRow.AddChild(_xpLabel);

        var bodyRow = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        bodyRow.AddThemeConstantOverride(C.Separation, P.SectionGap);
        shell.AddChild(bodyRow);

        var leftPanel = CreateCardContainer(P.CardBg, P.BorderSubtle);
        leftPanel.CustomMinimumSize = new Vector2(P.LeftColumnWidth, 0f);
        leftPanel.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        bodyRow.AddChild(leftPanel);

        var leftScroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        leftPanel.AddChild(leftScroll);
        var leftCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        leftCol.AddThemeConstantOverride(C.Separation, P.SectionGap);
        leftScroll.AddChild(leftCol);

        _statsBox = new VBoxContainer();
        _statsBox.AddThemeConstantOverride(C.Separation, P.StatRowGap);
        leftCol.AddChild(_statsBox);

        _specialBox = new VBoxContainer();
        _specialBox.AddThemeConstantOverride(C.Separation, P.SpecialRowGap);
        leftCol.AddChild(_specialBox);

        var rightCol = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        rightCol.AddThemeConstantOverride(C.Separation, P.CardGap);
        bodyRow.AddChild(rightCol);

        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride(C.Separation, P.CardGap);
        rightCol.AddChild(tabs);
        _tabSkillBtn = UiStyleUtils.AddButton(tabs, string.Empty, () => SelectTab(P.TabSkillIndex));
        _tabEquipBtn = UiStyleUtils.AddButton(tabs, string.Empty, () => SelectTab(P.TabEquipmentIndex));
        _tabCompBtn = UiStyleUtils.AddButton(tabs, string.Empty, () => SelectTab(P.TabComprehensionIndex));

        _rightScroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        rightCol.AddChild(_rightScroll);

        var rightHolder = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _rightScroll.AddChild(rightHolder);

        _skillContent = new VBoxContainer { Name = P.TabSkillTreeName, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _skillContent.AddThemeConstantOverride(C.Separation, P.CardGap);
        rightHolder.AddChild(_skillContent);

        _equipContent = new VBoxContainer { Name = P.TabEquipmentName, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _equipContent.AddThemeConstantOverride(C.Separation, P.CardGap);
        rightHolder.AddChild(_equipContent);

        _compContent = new VBoxContainer { Name = P.TabComprehensionName, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _compContent.AddThemeConstantOverride(C.Separation, P.CardGap);
        rightHolder.AddChild(_compContent);

        RefreshTabVisibility();
    }

    // 创建统一样式的卡片容器，供属性栏、技能节点、装备与领悟条目共用。
    private static PanelContainer CreateCardContainer(Color bg, Color border)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride(C.PanelStyle,
            UiStyleUtils.CreatePanelBox(bg, border, P.CardBorderWidth, P.CardPadX, P.CardPadY, P.CardCornerRadius));
        return panel;
    }

    // 清空容器内全部动态子节点，以便按最新成长状态或语言重建卡片。
    private static void ClearChildren(Node container)
    {
        if (container == null) return;
        foreach (Node child in container.GetChildren())
            child.QueueFree();
    }

    // 刷新三个页签的可见状态与高亮状态。
    private void RefreshTabVisibility()
    {
        if (_skillContent == null) return;
        _skillContent.Visible = ActiveTab == P.TabSkillIndex;
        _equipContent.Visible = ActiveTab == P.TabEquipmentIndex;
        _compContent.Visible = ActiveTab == P.TabComprehensionIndex;
        if (_tabSkillBtn != null) _tabSkillBtn.Modulate = ActiveTab == P.TabSkillIndex ? P.AccentGold : Colors.White;
        if (_tabEquipBtn != null) _tabEquipBtn.Modulate = ActiveTab == P.TabEquipmentIndex ? P.AccentGold : Colors.White;
        if (_tabCompBtn != null) _tabCompBtn.Modulate = ActiveTab == P.TabComprehensionIndex ? P.AccentGold : Colors.White;
    }

    // 仅重建当前打开且标脏的成长页签，避免隐藏页签反复销毁与重建大量控件。
    private void RebuildActiveTabIfDirty()
    {
        if (!_tabDirty[ActiveTab]) return;
        _tabDirty[ActiveTab] = false;
        if (ActiveTab == P.TabSkillIndex) RebuildSkillTreeTab();
        else if (ActiveTab == P.TabEquipmentIndex) RebuildEquipmentTab();
        else RebuildComprehensionTab();
    }

    // 重建左侧七维核心属性总览、韧性成长阶段标签以及战前 Q 槽位绝技选择区。
    private void RebuildStatsSidebar()
    {
        ClearChildren(_statsBox);
        ClearChildren(_specialBox);

        _statsBox.AddChild(new Label
        {
            Text = Localization.Tr(L.GrowthStatsTitle),
            Theme = UiStyleUtils.GetChineseTheme(P.SectionFontSize),
            Modulate = P.AccentGold
        });

        var b = _progression.TotalBonus;
        AddStatRow(L.AttrHealth, _actor.EffectiveMaxHealth, b.MaxHealth);
        AddStatRow(L.AttrMight, _actor.EffectiveMight, b.Might);
        AddStatRow(L.AttrDefense, _actor.EffectiveDefense, b.Defense);
        AddStatRow(L.AttrPosture, _actor.EffectiveMaxPosture, b.MaxPosture);
        AddStatRow(L.AttrTenacity, _actor.EffectiveTenacity, b.Tenacity);
        AddStatRow(L.AttrBreakPower, _actor.EffectiveBreakPower, b.BreakPower);
        AddStatRow(L.AttrRecovery, _actor.EffectivePostureRecovery, b.PostureRecovery, decimals: 1);

        TenacityGrowthStage stage = _actor.TenacityStage;
        string stageKey = stage switch
        {
            TenacityGrowthStage.Late => L.GrowthTenacityLate,
            TenacityGrowthStage.Mid => L.GrowthTenacityMid,
            _ => L.GrowthTenacityEarly
        };
        Color stageColor = stage switch
        {
            TenacityGrowthStage.Late => P.StageLateColor,
            TenacityGrowthStage.Mid => P.StageMidColor,
            _ => P.StageEarlyColor
        };
        _statsBox.AddChild(new Label
        {
            Text = Localization.Format(L.GrowthTenacityStageFormat, Localization.Tr(stageKey)),
            Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
            Modulate = stageColor
        });

        _statsBox.AddChild(new Label
        {
            Text = Localization.Format(L.GrowthDerivedStatsFormat,
                _actor.EffectiveAttackSpeed * P.PercentScale,
                _actor.EffectiveMoveSpeedMultiplier * P.PercentScale,
                (D.Unit - _actor.EffectiveCooldownScale) * P.PercentScale),
            Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
            Modulate = P.AccentMuted,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        });

        _specialBox.AddChild(new Label
        {
            Text = Localization.Tr(L.GrowthSpecialTitle),
            Theme = UiStyleUtils.GetChineseTheme(P.SectionFontSize),
            Modulate = P.AccentGold
        });
        foreach (var opt in P.SpecialSkillOptions)
        {
            bool selected = _progression.EquippedSpecialSkillId == opt.SkillId;
            var btn = new Button
            {
                Text = Localization.Format(selected ? L.GrowthEquippedTagFormat : L.GrowthSelectTagFormat, Localization.Tr(opt.NameKey)),
                Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
                FocusMode = Control.FocusModeEnum.None,
                Disabled = selected,
                TooltipText = Localization.Tr(opt.DescKey),
                Alignment = HorizontalAlignment.Left
            };
            string capturedId = opt.SkillId;
            btn.Pressed += () => _progression.SetEquippedSpecialSkill(capturedId);
            _specialBox.AddChild(btn);
        }
    }

    // 在属性总览中添加单行七维属性读数，突出显示成长额外增益。
    private void AddStatRow(string nameKey, float total, float bonus, int decimals = 0)
    {
        var row = new HBoxContainer();
        _statsBox.AddChild(row);
        row.AddChild(new Label
        {
            Text = Localization.Tr(nameKey),
            Theme = UiStyleUtils.GetChineseTheme(P.BodyFontSize),
            Modulate = Colors.White,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        });
        string fmt = decimals > 0 ? P.DecimalFormat : P.IntFormat;
        string valText = bonus > P.BonusDisplayThreshold
            ? string.Format(P.BonusDisplayFormat, total.ToString(fmt), bonus.ToString(fmt))
            : total.ToString(fmt);
        row.AddChild(new Label
        {
            Text = valText,
            Theme = UiStyleUtils.GetChineseTheme(P.BodyFontSize),
            Modulate = bonus > P.BonusDisplayThreshold ? P.AccentBonus : P.AccentMuted,
            HorizontalAlignment = HorizontalAlignment.Right
        });
    }

    // 重建三列技能树页签（戟道·破军 / 霸体·铁壁 / 武神·战意）。
    private void RebuildSkillTreeTab()
    {
        ClearChildren(_skillContent);
        var columns = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride(C.Separation, P.CardGap);
        _skillContent.AddChild(columns);

        var branches = new (SkillBranch Branch, string TitleKey)[]
        {
            (SkillBranch.Halberd, L.GrowthBranchHalberd),
            (SkillBranch.Fortitude, L.GrowthBranchFortitude),
            (SkillBranch.WarGod, L.GrowthBranchWarGod)
        };

        foreach (var (branch, titleKey) in branches)
        {
            var col = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            col.AddThemeConstantOverride(C.Separation, P.CardGap);
            columns.AddChild(col);

            col.AddChild(new Label
            {
                Text = Localization.Tr(titleKey),
                Theme = UiStyleUtils.GetChineseTheme(P.SectionFontSize),
                Modulate = P.AccentGold,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            foreach (var node in P.SkillTree.Where(n => n.Branch == branch).OrderBy(n => n.Tier))
            {
                int rank = _progression.GetSkillRank(node.Id);
                bool prereqMet = _progression.IsSkillPrerequisiteMet(node.Id);
                bool canUpgrade = _progression.CanUpgradeSkill(node.Id);
                bool maxed = rank >= node.MaxRank;

                Color bg = rank > 0 ? P.CardActiveBg : prereqMet ? P.CardBg : P.CardLockedBg;
                Color border = maxed ? P.BorderGold : rank > 0 ? P.AccentBonus : P.BorderSubtle;
                var card = CreateCardContainer(bg, border);
                card.CustomMinimumSize = new Vector2(0f, P.CardMinHeight);
                col.AddChild(card);

                var box = new VBoxContainer();
                box.AddThemeConstantOverride(C.Separation, P.StatRowGap);
                card.AddChild(box);

                var topRow = new HBoxContainer();
                box.AddChild(topRow);
                topRow.AddChild(new Label
                {
                    Text = Localization.Tr(node.NameKey),
                    Theme = UiStyleUtils.GetChineseTheme(P.BodyFontSize),
                    Modulate = prereqMet ? P.AccentGold : P.AccentLocked,
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
                });
                topRow.AddChild(new Label
                {
                    Text = string.Format(P.RatioDisplayFormat, rank, node.MaxRank),
                    Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
                    Modulate = maxed ? P.AccentGold : rank > 0 ? P.AccentBonus : P.AccentMuted
                });

                box.AddChild(new Label
                {
                    Text = Localization.Tr(node.DescKey),
                    Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
                    Modulate = prereqMet ? Colors.White : P.AccentLocked,
                    AutowrapMode = TextServer.AutowrapMode.WordSmart
                });

                string btnText = maxed ? Localization.Tr(L.GrowthNodeMaxed)
                    : !prereqMet ? Localization.Tr(L.GrowthNodeLocked)
                    : Localization.Tr(L.GrowthNodeUpgrade);
                var btn = new Button
                {
                    Text = btnText,
                    Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
                    Disabled = !canUpgrade,
                    FocusMode = Control.FocusModeEnum.None
                };
                string capturedId = node.Id;
                btn.Pressed += () => _progression.TryUpgradeSkill(capturedId);
                box.AddChild(btn);
            }
        }
    }

    // 重建四大槽位装备页签（兵器 / 战甲 / 头冠 / 兵符）。
    private void RebuildEquipmentTab()
    {
        ClearChildren(_equipContent);
        var slots = new (EquipmentSlot Slot, string TitleKey)[]
        {
            (EquipmentSlot.Weapon, L.GrowthSlotWeapon),
            (EquipmentSlot.Armor, L.GrowthSlotArmor),
            (EquipmentSlot.Headgear, L.GrowthSlotHeadgear),
            (EquipmentSlot.Talisman, L.GrowthSlotTalisman)
        };

        foreach (var (slot, titleKey) in slots)
        {
            _equipContent.AddChild(new Label
            {
                Text = Localization.Tr(titleKey),
                Theme = UiStyleUtils.GetChineseTheme(P.SectionFontSize),
                Modulate = P.AccentGold
            });

            var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            row.AddThemeConstantOverride(C.Separation, P.CardGap);
            _equipContent.AddChild(row);

            string equippedId = _progression.GetEquippedItemId(slot);
            foreach (var item in P.EquipmentCatalog.Where(e => e.Slot == slot))
            {
                bool equipped = equippedId == item.Id;
                bool unlocked = _progression.IsEquipmentUnlocked(item.Id);
                Color rarityColor = P.RarityColor(item.Rarity);
                var card = CreateCardContainer(equipped ? P.CardActiveBg : unlocked ? P.CardBg : P.CardLockedBg,
                    equipped ? P.BorderGold : unlocked ? rarityColor : P.BorderSubtle);
                card.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                row.AddChild(card);

                var box = new VBoxContainer();
                box.AddThemeConstantOverride(C.Separation, P.StatRowGap);
                card.AddChild(box);

                box.AddChild(new Label
                {
                    Text = Localization.Tr(item.NameKey),
                    Theme = UiStyleUtils.GetChineseTheme(P.BodyFontSize),
                    Modulate = unlocked ? rarityColor : P.AccentLocked
                });
                box.AddChild(new Label
                {
                    Text = Localization.Tr(item.DescKey),
                    Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
                    Modulate = unlocked ? Colors.White : P.AccentLocked,
                    AutowrapMode = TextServer.AutowrapMode.WordSmart
                });

                string actionText = equipped ? Localization.Tr(L.GrowthEquipped)
                    : unlocked ? Localization.Tr(L.GrowthEquipAction)
                    : item.UnlockOnGeneralDefeat
                        ? Localization.Format(L.GrowthEquipUnlockBossOrLv, item.RequiredLevel)
                        : Localization.Format(L.GrowthEquipUnlockLv, item.RequiredLevel);
                var btn = new Button
                {
                    Text = actionText,
                    Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
                    Disabled = equipped || !unlocked,
                    FocusMode = Control.FocusModeEnum.None
                };
                string capturedId = item.Id;
                btn.Pressed += () => _progression.TryEquipItem(capturedId);
                box.AddChild(btn);
            }
        }
    }

    // 重建六大名将领悟页签（展示领悟进度条、领悟条件、被动效果与激活装备开关）。
    private void RebuildComprehensionTab()
    {
        ClearChildren(_compContent);
        _compContent.AddChild(new Label
        {
            Text = Localization.Format(L.GrowthCompHeaderHint,
                _progression.EquippedComprehensions.Count, _progression.MaxComprehensionSlots, P.ExtraComprehensionSlotLevel),
            Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
            Modulate = P.AccentMuted
        });

        var grid = new GridContainer { Columns = P.ComprehensionGridColumns, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride(P.GridHSeparation, P.CardGap);
        grid.AddThemeConstantOverride(P.GridVSeparation, P.CardGap);
        _compContent.AddChild(grid);

        foreach (var comp in P.Comprehensions)
        {
            int progress = _progression.GetComprehensionProgress(comp.Id);
            bool mastered = _progression.IsComprehensionMastered(comp.Id);
            bool equipped = _progression.IsComprehensionEquipped(comp.Id);
            bool slotFull = !equipped && _progression.EquippedComprehensions.Count >= _progression.MaxComprehensionSlots;

            var card = CreateCardContainer(equipped ? P.CardActiveBg : mastered ? P.CardBg : P.CardLockedBg,
                equipped ? P.BorderGold : mastered ? P.AccentBonus : P.BorderSubtle);
            card.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            grid.AddChild(card);

            var box = new VBoxContainer();
            box.AddThemeConstantOverride(C.Separation, P.StatRowGap);
            card.AddChild(box);

            var top = new HBoxContainer();
            box.AddChild(top);
            top.AddChild(new Label
            {
                Text = Localization.Format(L.GrowthCompTitleFormat, Localization.Tr(comp.NameKey), Localization.Tr(comp.SourceKey)),
                Theme = UiStyleUtils.GetChineseTheme(P.BodyFontSize),
                Modulate = mastered ? P.AccentGold : Colors.White,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            });
            top.AddChild(new Label
            {
                Text = string.Format(P.RatioDisplayFormat, progress, comp.MaxProgress),
                Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
                Modulate = mastered ? P.AccentBonus : P.AccentMuted
            });

            var bar = new ProgressBar
            {
                ShowPercentage = false,
                MaxValue = comp.MaxProgress,
                Value = progress,
                CustomMinimumSize = new Vector2(0f, P.MiniXpBarHeight)
            };
            bar.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle, UiStyleUtils.CreateFlatBox(P.XpBarBg));
            bar.AddThemeStyleboxOverride(WarGodSettings.FillStyle, UiStyleUtils.CreateFlatBox(mastered ? P.AccentBonus : P.XpBarFill));
            box.AddChild(bar);

            box.AddChild(new Label
            {
                Text = Localization.Tr(comp.DescKey),
                Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
                Modulate = mastered ? Colors.White : P.AccentMuted,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            });
            box.AddChild(new Label
            {
                Text = Localization.Tr(comp.ConditionKey),
                Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
                Modulate = P.AccentLocked,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            });

            string btnText = !mastered ? Localization.Tr(L.GrowthCompUnmastered)
                : equipped ? Localization.Tr(L.GrowthCompUnequip)
                : slotFull ? Localization.Tr(L.GrowthCompSlotsFull)
                : Localization.Tr(L.GrowthCompEquip);
            var btn = new Button
            {
                Text = btnText,
                Theme = UiStyleUtils.GetChineseTheme(P.SmallFontSize),
                Disabled = !mastered || slotFull,
                FocusMode = Control.FocusModeEnum.None
            };
            string capturedId = comp.Id;
            btn.Pressed += () => _progression.ToggleComprehensionEquip(capturedId);
            box.AddChild(btn);
        }
    }
}
