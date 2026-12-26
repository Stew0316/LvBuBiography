using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using C = LvBuBiography.LvBuCourtyard;
using D = LvBuBiography.CharacterDefaults;
using P = LvBuBiography.ProgressionSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private CharacterProgression _progression;
    private bool _progressionOpen;
    private bool _progressionAutoSave;
    private bool _progressionCombatHooksEnabled;
    private int _progressionTab;
    private Button _progressionButton;
    private PanelContainer _progressionBadge;
    private Label _progressionBadgeLabel;
    private ProgressBar _progressionBadgeXp;

    private CanvasLayer _progressionLayer;
    private ColorRect _progressionBackdrop;
    private PanelContainer _progressionPanel;
    private Label _progHeaderTitle, _progHeaderMeta, _progXpLabel;
    private ProgressBar _progXpBar;
    private Button _progTrialXpBtn, _progRespecBtn, _progResetAllBtn, _progCloseBtn;
    private Button _progTabSkillBtn, _progTabEquipBtn, _progTabCompBtn;
    private VBoxContainer _progStatsBox, _progSpecialBox;
    private VBoxContainer _progSkillContent, _progEquipContent, _progCompContent;
    private ScrollContainer _progRightScroll;

    private PanelContainer _progressionToast;
    private Label _progressionToastTitle, _progressionToastSub;
    private float _progressionToastTimer;
    private string _toastTitleKey = string.Empty, _toastSubKey = string.Empty;
    private object[] _toastTitleArgs = Array.Empty<object>(), _toastSubArgs = Array.Empty<object>();

    private sealed record LocalizedToastKey(string Key);

    private bool _zhangFeiStreakAwarded;
    private bool _progressionModalDirty = true;
    private bool _progressionSaveDirty;
    private float _progressionSaveTimer;
    private readonly bool[] _progressionTabDirty = { true, true, true };

    public CharacterProgression Progression => _progression;
    public bool IsProgressionOpen => _progressionOpen;
    public int ActiveProgressionTab => _progressionTab;

    // 检测当前启动参数是否属于自动化验证或截图会话，避免读写用户本地成长存档。
    private static bool IsProgressionValidationSession()
    {
        var args = OS.GetCmdlineUserArgs();
        return args.Any(arg =>
            LocalizationSettings.ValidationArgPrefixes.Any(prefix =>
                arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
    }

    // 检测当前启动参数是否属于第七阶段专属验证或截图会话。
    private static bool IsPhase7ValidationSession()
    {
#if DEBUG
        var args = OS.GetCmdlineUserArgs();
        return args.Contains(Phase7ValidationSettings.ValidateArg) ||
               args.Contains(Phase7ValidationSettings.CaptureArg);
#else
        return false;
#endif
    }

    // 初始化吕布成长档案、绑定战斗事件与成长提示，正常游玩时自动读写本地存档。
    private void BuildProgression(Control root)
    {
        if (_lvBu == null) return;
        _progression = new CharacterProgression();
        bool isValidation = IsProgressionValidationSession();
        _progressionAutoSave = !isValidation;
        _progressionCombatHooksEnabled = !isValidation || IsPhase7ValidationSession();
        if (_progressionAutoSave) _progression.LoadFromFile(P.SavePath, notify: false);

        _lvBu.BindProgression(_progression);
        _progression.Changed += OnProgressionDataChanged;
        _progression.LeveledUp += OnProgressionLeveledUp;
        _progression.ComprehensionMastered += OnComprehensionMastered;
        _progression.EquipmentUnlocked += OnEquipmentUnlocked;

        HookProgressionCombatEvents();

        _progressionLayer = new CanvasLayer { Name = P.ModalLayerNodeName, Layer = P.ModalCanvasLayer };
        AddChild(_progressionLayer);
        var modalRoot = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _progressionLayer.AddChild(modalRoot);
        modalRoot.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        BuildProgressionBadge(root);
        BuildProgressionToast(modalRoot);
        BuildProgressionModal(modalRoot);
        RefreshProgressionUi();
    }

    // 节点离树时退订成长档案与实战事件，并立即落盘尚未保存的成长进度。
    private void CleanupProgressionEvents()
    {
        FlushProgressionSave();
        if (_progression != null)
        {
            _progression.Changed -= OnProgressionDataChanged;
            _progression.LeveledUp -= OnProgressionLeveledUp;
            _progression.ComprehensionMastered -= OnComprehensionMastered;
            _progression.EquipmentUnlocked -= OnEquipmentUnlocked;
        }
        if (GodotObject.IsInstanceValid(_lvBu))
        {
            _lvBu.HitLanded -= OnProgressionHitLanded;
            _lvBu.GrievousLanded -= OnProgressionGrievousLanded;
            _lvBu.GuardBlocked -= OnProgressionGuardBlocked;
            _lvBu.PerfectParried -= OnProgressionPerfectParried;
        }
        if (GodotObject.IsInstanceValid(_weiYan))
        {
            _weiYan.PostureBroken -= OnWeiYanPostureBrokenForProgression;
            _weiYan.Defeated -= OnWeiYanDefeatedForProgression;
        }
        if (GodotObject.IsInstanceValid(_zhaoYun))
        {
            _zhaoYun.PostureBroken -= OnZhaoYunPostureBrokenForProgression;
            _zhaoYun.Defeated -= OnZhaoYunDefeatedForProgression;
        }
    }

    // 订阅吕布与敌将的破防、重创、格挡、战败等实战事件以实时累计经验与名将领悟。
    private void HookProgressionCombatEvents()
    {
        _lvBu.HitLanded += OnProgressionHitLanded;
        _lvBu.GrievousLanded += OnProgressionGrievousLanded;
        _lvBu.GuardBlocked += OnProgressionGuardBlocked;
        _lvBu.PerfectParried += OnProgressionPerfectParried;

        if (_weiYan != null)
        {
            _weiYan.PostureBroken += OnWeiYanPostureBrokenForProgression;
            _weiYan.Defeated += OnWeiYanDefeatedForProgression;
        }
        if (_zhaoYun != null)
        {
            _zhaoYun.PostureBroken += OnZhaoYunPostureBrokenForProgression;
            _zhaoYun.Defeated += OnZhaoYunDefeatedForProgression;
        }
    }

    // 吕布普通格挡成功时触发典韦领悟进度累计。
    private void OnProgressionGuardBlocked(Vector3 _) => OnProgressionGuardTriggered();

    // 吕布完美格挡成功时触发典韦领悟进度累计。
    private void OnProgressionPerfectParried(Vector3 _) => OnProgressionGuardTriggered();

    // 魏延破防时推进其名将领悟进度。
    private void OnWeiYanPostureBrokenForProgression() => OnEnemyGeneralPostureBroken(_weiYan, P.CompWeiYan);

    // 魏延战败时结算名将领悟与高额经验。
    private void OnWeiYanDefeatedForProgression(CharacterActor attacker) => OnEnemyGeneralDefeated(_weiYan, attacker, P.CompWeiYan);

    // 赵云破防时推进其名将领悟进度。
    private void OnZhaoYunPostureBrokenForProgression() => OnEnemyGeneralPostureBroken(_zhaoYun, P.CompZhaoYun);

    // 赵云战败时结算名将领悟与高额经验。
    private void OnZhaoYunDefeatedForProgression(CharacterActor attacker) => OnEnemyGeneralDefeated(_zhaoYun, attacker, P.CompZhaoYun);

    // 吕布重击/蓄力命中敌将时推进关羽领悟「青龙蓄锋」进度。
    private void OnProgressionHitLanded(DamageInfo hit)
    {
        if (_progression == null || !_progressionCombatHooksEnabled || _demo || hit.Attacker != _lvBu) return;
        if (hit.Defender is CharacterActor && hit.Weight == ImpactWeight.Heavy && hit.Kind == AttackKind.BasicAttack)
            _progression.AddComprehensionProgress(P.CompGuanYu, P.GuanYuHeavyHitProgress);
    }

    // 吕布发动专属重创命中敌将时奖励经验并推进该敌将及关羽领悟进度（批处理合并单次刷新）。
    private void OnProgressionGrievousLanded(CharacterActor victim)
    {
        if (_progression == null || !_progressionCombatHooksEnabled || _demo || victim == null) return;
        _progression.BeginBatchUpdate();
        try
        {
            _progression.AddExperience(P.XpPerGrievousStrike);
            if (victim == _weiYan) _progression.AddComprehensionProgress(P.CompWeiYan, P.GeneralGrievousProgress);
            else if (victim == _zhaoYun) _progression.AddComprehensionProgress(P.CompZhaoYun, P.GeneralGrievousProgress);
            _progression.AddComprehensionProgress(P.CompGuanYu, P.GuanYuHeavyHitProgress);
        }
        finally { _progression.EndBatchUpdate(); }
    }

    // 吕布成功普通格挡或完美弹反时推进典韦领悟「恶来铁躯」进度。
    private void OnProgressionGuardTriggered()
    {
        if (_progression == null || !_progressionCombatHooksEnabled || _demo) return;
        _progression.AddComprehensionProgress(P.CompDianWei, P.DianWeiGuardProgress);
    }

    // 敌将架势崩溃时为吕布增加经验并推进对应名将领悟进度。
    private void OnEnemyGeneralPostureBroken(CharacterActor enemy, string compId)
    {
        if (_progression == null || !_progressionCombatHooksEnabled || _demo || _lvBu.IsDefeated) return;
        _progression.BeginBatchUpdate();
        try
        {
            _progression.AddExperience(P.XpPerPostureBreak);
            _progression.AddComprehensionProgress(compId, P.GeneralBreakProgress);
        }
        finally { _progression.EndBatchUpdate(); }
    }

    // 敌将战败时结算高额经验、记录击败名将解锁装备并直接完成该名将领悟（批处理合并单次刷新）。
    private void OnEnemyGeneralDefeated(CharacterActor enemy, CharacterActor attacker, string compId)
    {
        if (_progression == null || !_progressionCombatHooksEnabled || _demo) return;
        if (attacker != null && attacker != _lvBu && _actor != _lvBu) return;
        _progression.BeginBatchUpdate();
        try
        {
            _progression.RecordGeneralDefeat();
            _progression.AddExperience(P.XpPerGeneralDefeat);
            _progression.AddComprehensionProgress(compId, P.GeneralDefeatProgress);
            _progression.AddComprehensionProgress(P.CompZhangFei, P.ZhangFeiGeneralDefeatProgress);
            if (_multiGeneralMode) _progression.AddComprehensionProgress(P.CompLiuBei, P.LiuBeiMultiSurviveProgress);
        }
        finally { _progression.EndBatchUpdate(); }
    }

    // 吕布击破敌方士卒时奖励经验，连击达到门槛时推进张飞领悟「燕人咆哮」。
    private void NotifyProgressionSoldierKill(int currentStreak)
    {
        if (_progression == null || !_progressionCombatHooksEnabled || _demo || _actor != _lvBu) return;
        _progression.BeginBatchUpdate();
        try
        {
            _progression.AddExperience(P.XpPerSoldierKill);
            if (!_zhangFeiStreakAwarded && currentStreak >= P.ZhangFeiStreakThreshold)
            {
                _zhangFeiStreakAwarded = true;
                _progression.AddComprehensionProgress(P.CompZhangFei, P.ComprehensionMaxProgress);
            }
        }
        finally { _progression.EndBatchUpdate(); }
    }

    // 两军混战获胜时奖励额外经验并推进刘备领悟「仁德蓄势」。
    private void NotifyProgressionArmyVictory()
    {
        if (_progression == null || !_progressionCombatHooksEnabled || _demo) return;
        _progression.BeginBatchUpdate();
        try
        {
            _progression.AddExperience(P.XpPerArmyVictory);
            _progression.AddComprehensionProgress(P.CompLiuBei, P.LiuBeiArmyWinProgress);
        }
        finally { _progression.EndBatchUpdate(); }
    }

    // 成长数据变更后标记延迟防抖存档，并按需刷新当前可见 UI（面板隐藏时不重建内部节点）。
    private void OnProgressionDataChanged()
    {
        if (_progressionAutoSave)
        {
            _progressionSaveDirty = true;
            _progressionSaveTimer = 1.5f;
        }
        MarkProgressionTabsDirty();
        RefreshProgressionUi();
        UpdateStatusAndButtons();
    }

    // 将三个成长页签与弹窗主体标记为需要重建。
    private void MarkProgressionTabsDirty()
    {
        _progressionModalDirty = true;
        _progressionTabDirty[0] = _progressionTabDirty[1] = _progressionTabDirty[2] = true;
    }

    // 立即将挂起的成长变更原子写入本地存档。
    private void FlushProgressionSave()
    {
        if (!_progressionSaveDirty || !_progressionAutoSave || _progression == null) return;
        _progressionSaveDirty = false;
        _progressionSaveTimer = 0f;
        _progression.SaveToFile(P.SavePath);
    }

    // 升级时弹出多语言升级祝贺提示条并立即落盘。
    private void OnProgressionLeveledUp(int newLevel, int gainedPoints)
    {
        FlushProgressionSave();
        ShowProgressionToast(L.GrowthToastLevelTitle, new object[] { newLevel }, L.GrowthToastLevelSub, new object[] { gainedPoints });
    }

    // 名将领悟达成时弹出多语言领悟提示条（缓存键名以支持实时切语）。
    private void OnComprehensionMastered(GeneralComprehensionSpec spec)
        => ShowProgressionToast(L.GrowthToastCompTitle, new object[] { new LocalizedToastKey(spec.NameKey) },
            L.GrowthToastCompSub, new object[] { new LocalizedToastKey(spec.SourceKey), P.ComprehensionUnlockSkillPoints });

    // 装备解锁时弹出多语言装备解锁提示条（缓存键名以支持实时切语）。
    private void OnEquipmentUnlocked(EquipmentItemSpec spec)
        => ShowProgressionToast(L.GrowthToastEquipTitle, new object[] { new LocalizedToastKey(spec.NameKey) },
            L.GrowthToastEquipSub, Array.Empty<object>());

    // 打开或关闭武将成长面板，打开时自动暂停演武战斗以安心加点与换装。
    public void ToggleProgressionPanel()
    {
        if (_progressionBackdrop == null || _viewSoldiers || BattleEnded) return;
        SetProgressionPanelVisible(!_progressionOpen);
    }

    // 显式设置成长面板的开关状态并按需懒刷新页签数据，关闭时同步落盘存档。
    public void SetProgressionPanelVisible(bool visible)
    {
        if (_progressionBackdrop == null) return;
        _progressionOpen = visible;
        _progressionBackdrop.Visible = visible;
        if (visible)
        {
            _demo = false;
            _progressionToastTimer = 0f;
            if (_progressionToast != null) _progressionToast.Visible = false;
            _progressionBackdrop.MoveToFront();
            RefreshProgressionUi();
        }
        else
        {
            FlushProgressionSave();
        }
    }

    // 切换成长面板右侧功能页签（0 技能树 / 1 装备 / 2 名将领悟），按需懒重建目标页签。
    public void SelectProgressionTab(int tabIndex)
    {
        _progressionTab = Mathf.Clamp(tabIndex, P.TabSkillIndex, P.TabComprehensionIndex);
        RefreshProgressionTabVisibility();
        if (_progressionOpen) RebuildActiveProgressionTabIfDirty();
    }

    // 在右上角战绩下方构建紧凑型等级、经验与「成长 I」入口卡片，避免挤占底栏按钮空间。
    private void BuildProgressionBadge(Control root)
    {
        _progressionBadge = new PanelContainer
        {
            Name = P.HudBadgeNodeName,
            MouseFilter = Control.MouseFilterEnum.Pass
        };
        root.AddChild(_progressionBadge);
        _progressionBadge.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _progressionBadge.OffsetRight = -SoldierGroupSettings.PanelMargin.X;
        _progressionBadge.OffsetLeft = _progressionBadge.OffsetRight - SoldierGroupSettings.PanelSize.X;
        _progressionBadge.OffsetTop = SoldierGroupSettings.PanelMargin.Y + SoldierGroupSettings.PanelSize.Y + P.CardGap;
        _progressionBadge.OffsetBottom = _progressionBadge.OffsetTop + P.BadgeHeight;
        _progressionBadge.AddThemeStyleboxOverride(C.PanelStyle, new StyleBoxFlat
        {
            BgColor = SoldierGroupSettings.Panel,
            BorderWidthLeft = SoldierGroupSettings.Edge,
            BorderColor = P.BorderGold,
            ContentMarginLeft = SoldierGroupSettings.Pad,
            ContentMarginRight = SoldierGroupSettings.Pad,
            ContentMarginTop = P.BadgePadY,
            ContentMarginBottom = P.BadgePadY,
            CornerRadiusTopRight = C.Corner,
            CornerRadiusBottomRight = C.Corner
        });

        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride(C.Separation, P.BadgeSeparation);
        _progressionBadge.AddChild(box);

        _progressionBadgeLabel = new Label
        {
            Theme = ChineseTheme(P.SmallFontSize),
            Modulate = P.AccentGold,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        box.AddChild(_progressionBadgeLabel);

        _progressionBadgeXp = new ProgressBar
        {
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(P.MiniXpBarWidth, P.MiniXpBarHeight),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _progressionBadgeXp.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle, new StyleBoxFlat { BgColor = P.XpBarBg });
        _progressionBadgeXp.AddThemeStyleboxOverride(WarGodSettings.FillStyle, new StyleBoxFlat { BgColor = P.XpBarFill });
        box.AddChild(_progressionBadgeXp);

        _progressionButton = new Button
        {
            Text = Localization.Tr(L.GrowthOpenButton),
            Theme = ChineseTheme(P.SmallFontSize),
            FocusMode = Control.FocusModeEnum.None
        };
        _progressionButton.Pressed += ToggleProgressionPanel;
        box.AddChild(_progressionButton);
    }

    // 构建顶部升级与领悟达成浮动提示条。
    private void BuildProgressionToast(Control root)
    {
        _progressionToast = new PanelContainer
        {
            Name = P.ToastNodeName,
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        root.AddChild(_progressionToast);
        _progressionToast.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _progressionToast.OffsetLeft = -P.ToastWidth * D.Half;
        _progressionToast.OffsetRight = P.ToastWidth * D.Half;
        _progressionToast.OffsetTop = P.ToastTopOffset;
        _progressionToast.OffsetBottom = P.ToastTopOffset + P.ToastHeight;
        _progressionToast.AddThemeStyleboxOverride(C.PanelStyle, new StyleBoxFlat
        {
            BgColor = P.ToastBg,
            BorderColor = P.BorderGold,
            BorderWidthTop = P.BorderWidth,
            BorderWidthBottom = P.BorderWidth,
            ContentMarginLeft = P.PanelPadX,
            ContentMarginRight = P.PanelPadX,
            ContentMarginTop = P.ToastPadY,
            ContentMarginBottom = P.ToastPadY,
            CornerRadiusTopLeft = P.CornerRadius,
            CornerRadiusTopRight = P.CornerRadius,
            CornerRadiusBottomLeft = P.CornerRadius,
            CornerRadiusBottomRight = P.CornerRadius
        });

        var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride(C.Separation, P.TightGap);
        _progressionToast.AddChild(box);

        _progressionToastTitle = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Theme = ChineseTheme(P.SectionFontSize),
            Modulate = P.AccentGold
        };
        _progressionToastSub = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Theme = ChineseTheme(P.SmallFontSize),
            Modulate = Colors.White
        };
        box.AddChild(_progressionToastTitle);
        box.AddChild(_progressionToastSub);
    }

    // 触发成长提示条淡入显示并缓存多语言键名以便实时切语刷新。
    private void ShowProgressionToast(string titleKey, object[] titleArgs, string subKey, object[] subArgs)
    {
        if (_progressionToast == null) return;
        _toastTitleKey = titleKey;
        _toastTitleArgs = titleArgs ?? Array.Empty<object>();
        _toastSubKey = subKey;
        _toastSubArgs = subArgs ?? Array.Empty<object>();
        _progressionToastTimer = P.ToastDuration;
        RefreshProgressionToastText();
        _progressionToast.Visible = true;
        _progressionToast.Modulate = new Color(Colors.White, 0f);
    }

    // 推进成长提示条淡入淡出计时器以及成长存档防抖落盘计时器。
    private void AdvanceProgressionToast(float elapsed)
    {
        if (_progressionSaveDirty && _progressionAutoSave)
        {
            _progressionSaveTimer -= elapsed;
            if (_progressionSaveTimer <= 0f) FlushProgressionSave();
        }
        if (_progressionToast == null || _progressionToastTimer <= 0f) return;
        _progressionToastTimer = Mathf.Max(0f, _progressionToastTimer - elapsed);
        if (_progressionToastTimer <= 0f)
        {
            _progressionToast.Visible = false;
            return;
        }
        float age = P.ToastDuration - _progressionToastTimer;
        float alpha = age < P.ToastFadeIn ? age / P.ToastFadeIn
            : _progressionToastTimer < P.ToastFadeOut ? _progressionToastTimer / P.ToastFadeOut
            : D.Unit;
        _progressionToast.Modulate = new Color(Colors.White, Mathf.Clamp(alpha, 0f, D.Unit));
    }

    // 解析提示条动态参数中的延迟多语言键，保证切换语言时即时刷新完整文案。
    private static object[] ResolveToastArgs(object[] rawArgs)
    {
        if (rawArgs == null || rawArgs.Length == 0) return Array.Empty<object>();
        var resolved = new object[rawArgs.Length];
        for (int i = 0; i < rawArgs.Length; i++)
            resolved[i] = rawArgs[i] is LocalizedToastKey loc ? Localization.Tr(loc.Key) : rawArgs[i];
        return resolved;
    }

    // 按当前语言刷新提示条标题与副标题内容。
    private void RefreshProgressionToastText()
    {
        if (_progressionToastTitle == null || _progressionToastSub == null) return;
        _progressionToastTitle.Text = _toastTitleArgs.Length > 0
            ? Localization.Format(_toastTitleKey, ResolveToastArgs(_toastTitleArgs))
            : Localization.Tr(_toastTitleKey);
        _progressionToastSub.Text = _toastSubArgs.Length > 0
            ? Localization.Format(_toastSubKey, ResolveToastArgs(_toastSubArgs))
            : Localization.Tr(_toastSubKey);
    }

    // 构建居中武将成长模态面板（左侧七维属性与战前绝技，右侧技能树/装备/名将领悟三页签）。
    private void BuildProgressionModal(Control root)
    {
        _progressionBackdrop = new ColorRect
        {
            Name = P.BackdropNodeName,
            Color = P.BackdropColor,
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        root.AddChild(_progressionBackdrop);
        _progressionBackdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        _progressionPanel = new PanelContainer { Name = P.PanelNodeName };
        _progressionBackdrop.AddChild(_progressionPanel);
        _progressionPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _progressionPanel.OffsetLeft = -P.PanelWidth * D.Half;
        _progressionPanel.OffsetRight = P.PanelWidth * D.Half;
        _progressionPanel.OffsetTop = -P.PanelHeight * D.Half;
        _progressionPanel.OffsetBottom = P.PanelHeight * D.Half;
        _progressionPanel.AddThemeStyleboxOverride(C.PanelStyle, new StyleBoxFlat
        {
            BgColor = P.PanelBg,
            BorderColor = P.BorderGold,
            BorderWidthTop = P.BorderWidth,
            BorderWidthBottom = P.BorderWidth,
            BorderWidthLeft = P.BorderWidth,
            BorderWidthRight = P.BorderWidth,
            ContentMarginLeft = (int)P.PanelPadX,
            ContentMarginRight = (int)P.PanelPadX,
            ContentMarginTop = (int)P.PanelPadY,
            ContentMarginBottom = (int)P.PanelPadY,
            CornerRadiusTopLeft = P.CornerRadius,
            CornerRadiusTopRight = P.CornerRadius,
            CornerRadiusBottomLeft = P.CornerRadius,
            CornerRadiusBottomRight = P.CornerRadius
        });

        var shell = new VBoxContainer();
        shell.AddThemeConstantOverride(C.Separation, P.SectionGap);
        _progressionPanel.AddChild(shell);

        // 顶部栏：标题、等级/技能点摘要、演武试炼经验按钮、洗点与关闭按钮。
        var headerRow = new HBoxContainer();
        headerRow.AddThemeConstantOverride(C.Separation, P.CardGap);
        shell.AddChild(headerRow);

        var titleCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        titleCol.AddThemeConstantOverride(C.Separation, P.TightGap);
        headerRow.AddChild(titleCol);
        _progHeaderTitle = new Label { Theme = ChineseTheme(P.HeaderFontSize), Modulate = P.AccentGold };
        _progHeaderMeta = new Label { Theme = ChineseTheme(P.BodyFontSize), Modulate = Colors.White };
        titleCol.AddChild(_progHeaderTitle);
        titleCol.AddChild(_progHeaderMeta);

        _progTrialXpBtn = AddButton(headerRow, string.Empty, () => _progression.AddExperience(P.TrialXpGrant));
        _progRespecBtn = AddButton(headerRow, string.Empty, () => _progression.ResetSkillTree());
        _progResetAllBtn = AddButton(headerRow, string.Empty, () =>
        {
            _zhangFeiStreakAwarded = false;
            _progression.ResetToDefault();
        });
        _progCloseBtn = AddButton(headerRow, string.Empty, () => SetProgressionPanelVisible(false));

        // 经验进度条行。
        var xpRow = new HBoxContainer();
        xpRow.AddThemeConstantOverride(C.Separation, P.CardGap);
        shell.AddChild(xpRow);
        _progXpBar = new ProgressBar
        {
            ShowPercentage = false,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, P.XpBarHeight)
        };
        _progXpBar.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle, new StyleBoxFlat { BgColor = P.XpBarBg });
        _progXpBar.AddThemeStyleboxOverride(WarGodSettings.FillStyle, new StyleBoxFlat { BgColor = P.XpBarFill });
        _progXpLabel = new Label { Theme = ChineseTheme(P.SmallFontSize), Modulate = P.AccentMuted };
        xpRow.AddChild(_progXpBar);
        xpRow.AddChild(_progXpLabel);

        // 主体双栏区域：左侧属性与战前绝技，右侧三页签。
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

        _progStatsBox = new VBoxContainer();
        _progStatsBox.AddThemeConstantOverride(C.Separation, P.StatRowGap);
        leftCol.AddChild(_progStatsBox);

        _progSpecialBox = new VBoxContainer();
        _progSpecialBox.AddThemeConstantOverride(C.Separation, P.SpecialRowGap);
        leftCol.AddChild(_progSpecialBox);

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
        _progTabSkillBtn = AddButton(tabs, string.Empty, () => SelectProgressionTab(P.TabSkillIndex));
        _progTabEquipBtn = AddButton(tabs, string.Empty, () => SelectProgressionTab(P.TabEquipmentIndex));
        _progTabCompBtn = AddButton(tabs, string.Empty, () => SelectProgressionTab(P.TabComprehensionIndex));

        _progRightScroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        rightCol.AddChild(_progRightScroll);

        var rightHolder = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _progRightScroll.AddChild(rightHolder);

        _progSkillContent = new VBoxContainer { Name = P.TabSkillTreeName, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _progSkillContent.AddThemeConstantOverride(C.Separation, P.CardGap);
        rightHolder.AddChild(_progSkillContent);

        _progEquipContent = new VBoxContainer { Name = P.TabEquipmentName, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _progEquipContent.AddThemeConstantOverride(C.Separation, P.CardGap);
        rightHolder.AddChild(_progEquipContent);

        _progCompContent = new VBoxContainer { Name = P.TabComprehensionName, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _progCompContent.AddThemeConstantOverride(C.Separation, P.CardGap);
        rightHolder.AddChild(_progCompContent);

        RefreshProgressionTabVisibility();
    }

    // 创建统一样式的卡片容器，供属性栏、技能节点、装备与领悟条目共用。
    private static PanelContainer CreateCardContainer(Color bg, Color border)
    {
        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride(C.PanelStyle, new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
            BorderWidthTop = P.CardBorderWidth,
            BorderWidthBottom = P.CardBorderWidth,
            BorderWidthLeft = P.CardBorderWidth,
            BorderWidthRight = P.CardBorderWidth,
            ContentMarginLeft = P.CardPadX,
            ContentMarginRight = P.CardPadX,
            ContentMarginTop = P.CardPadY,
            ContentMarginBottom = P.CardPadY,
            CornerRadiusTopLeft = P.CardCornerRadius,
            CornerRadiusTopRight = P.CardCornerRadius,
            CornerRadiusBottomLeft = P.CardCornerRadius,
            CornerRadiusBottomRight = P.CardCornerRadius
        });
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
    private void RefreshProgressionTabVisibility()
    {
        if (_progSkillContent == null) return;
        _progSkillContent.Visible = _progressionTab == P.TabSkillIndex;
        _progEquipContent.Visible = _progressionTab == P.TabEquipmentIndex;
        _progCompContent.Visible = _progressionTab == P.TabComprehensionIndex;
        if (_progTabSkillBtn != null) _progTabSkillBtn.Modulate = _progressionTab == P.TabSkillIndex ? P.AccentGold : Colors.White;
        if (_progTabEquipBtn != null) _progTabEquipBtn.Modulate = _progressionTab == P.TabEquipmentIndex ? P.AccentGold : Colors.White;
        if (_progTabCompBtn != null) _progTabCompBtn.Modulate = _progressionTab == P.TabComprehensionIndex ? P.AccentGold : Colors.White;
    }

    // 同步刷新右上角成长徽章、按钮文本以及成长面板内的全部属性与页签内容。
    private void RefreshProgressionUi()
    {
        if (_progression == null || _lvBu == null) return;
        if (_progressionButton != null)
            _progressionButton.Text = Localization.Format(L.GrowthOpenButtonFormat, _progression.Level);

        if (_progressionBadgeLabel != null)
        {
            _progressionBadgeLabel.Text = Localization.Format(L.GrowthBadgeFormat, _progression.Level, _progression.SkillPoints);
            int nextXp = _progression.XpToNextLevel;
            _progressionBadgeXp.MaxValue = nextXp > 0 ? nextXp : 1;
            _progressionBadgeXp.Value = nextXp > 0 ? _progression.Experience : 1;
        }
        if (_progressionBadge != null)
            _progressionBadge.Visible = _combatHud == null && !_duel && !_demo;

        if (_progressionToastTimer > 0f) RefreshProgressionToastText();
        if (_progHeaderTitle == null || !_progressionOpen) return;

        _progHeaderTitle.Text = Localization.Tr(L.GrowthPanelTitle);
        _progHeaderMeta.Text = Localization.Format(L.GrowthHeaderMeta,
            Localization.TrText(_lvBu.Definition.DisplayName),
            _progression.Level, P.MaxLevel, _progression.SkillPoints,
            _progression.EquippedComprehensions.Count, _progression.MaxComprehensionSlots);

        int req = _progression.XpToNextLevel;
        _progXpBar.MaxValue = req > 0 ? req : 1;
        _progXpBar.Value = req > 0 ? _progression.Experience : 1;
        _progXpLabel.Text = req > 0
            ? Localization.Format(L.GrowthXpFormat, _progression.Experience, req)
            : Localization.Tr(L.GrowthXpMax);

        _progTrialXpBtn.Text = Localization.Format(L.GrowthTrialXpButton, P.TrialXpGrant);
        _progRespecBtn.Text = Localization.Tr(L.GrowthRespecButton);
        _progRespecBtn.Disabled = _progression.SpentSkillPoints <= 0;
        _progResetAllBtn.Text = Localization.Tr(L.GrowthResetAllButton);
        _progCloseBtn.Text = Localization.Tr(L.GrowthCloseButton);

        _progTabSkillBtn.Text = Localization.Format(L.GrowthTabSkillTree, _progression.SkillPoints);
        _progTabEquipBtn.Text = Localization.Tr(L.GrowthTabEquipment);
        _progTabCompBtn.Text = Localization.Format(L.GrowthTabComprehension,
            _progression.EquippedComprehensions.Count, _progression.MaxComprehensionSlots);

        if (_progressionModalDirty)
        {
            RebuildStatsSidebar();
            _progressionModalDirty = false;
        }
        RebuildActiveProgressionTabIfDirty();
        RefreshProgressionTabVisibility();
    }

    // 仅重建当前打开且标脏的成长页签，避免隐藏页签反复销毁与重建大量控件。
    private void RebuildActiveProgressionTabIfDirty()
    {
        if (!_progressionTabDirty[_progressionTab]) return;
        _progressionTabDirty[_progressionTab] = false;
        if (_progressionTab == P.TabSkillIndex) RebuildSkillTreeTab();
        else if (_progressionTab == P.TabEquipmentIndex) RebuildEquipmentTab();
        else RebuildComprehensionTab();
    }

    // 重建左侧七维核心属性总览、韧性成长阶段标签以及战前 Q 槽位绝技选择区。
    private void RebuildStatsSidebar()
    {
        ClearChildren(_progStatsBox);
        ClearChildren(_progSpecialBox);

        var statsTitle = new Label { Text = Localization.Tr(L.GrowthStatsTitle), Theme = ChineseTheme(P.SectionFontSize), Modulate = P.AccentGold };
        _progStatsBox.AddChild(statsTitle);

        var b = _progression.TotalBonus;
        AddStatRow(L.AttrHealth, _lvBu.EffectiveMaxHealth, b.MaxHealth);
        AddStatRow(L.AttrMight, _lvBu.EffectiveMight, b.Might);
        AddStatRow(L.AttrDefense, _lvBu.EffectiveDefense, b.Defense);
        AddStatRow(L.AttrPosture, _lvBu.EffectiveMaxPosture, b.MaxPosture);
        AddStatRow(L.AttrTenacity, _lvBu.EffectiveTenacity, b.Tenacity);
        AddStatRow(L.AttrBreakPower, _lvBu.EffectiveBreakPower, b.BreakPower);
        AddStatRow(L.AttrRecovery, _lvBu.EffectivePostureRecovery, b.PostureRecovery, decimals: 1);

        // 展示韧性对应的面对士兵抗干扰阶段（前期 / 中期 / 后期）。
        TenacityGrowthStage stage = _lvBu.TenacityStage;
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
        _progStatsBox.AddChild(new Label
        {
            Text = Localization.Format(L.GrowthTenacityStageFormat, Localization.Tr(stageKey)),
            Theme = ChineseTheme(P.SmallFontSize),
            Modulate = stageColor
        });

        // 衍生战斗参数（攻速、移速、冷却缩减）。
        _progStatsBox.AddChild(new Label
        {
            Text = Localization.Format(L.GrowthDerivedStatsFormat,
                _lvBu.EffectiveAttackSpeed * P.PercentScale,
                _lvBu.EffectiveMoveSpeedMultiplier * P.PercentScale,
                (D.Unit - _lvBu.EffectiveCooldownScale) * P.PercentScale),
            Theme = ChineseTheme(P.SmallFontSize),
            Modulate = P.AccentMuted,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        });

        // 战前主动绝技（Q 槽位）切换。
        _progSpecialBox.AddChild(new Label
        {
            Text = Localization.Tr(L.GrowthSpecialTitle),
            Theme = ChineseTheme(P.SectionFontSize),
            Modulate = P.AccentGold
        });
        foreach (var opt in P.SpecialSkillOptions)
        {
            bool selected = _progression.EquippedSpecialSkillId == opt.SkillId;
            var btn = new Button
            {
                Text = Localization.Format(selected ? L.GrowthEquippedTagFormat : L.GrowthSelectTagFormat, Localization.Tr(opt.NameKey)),
                Theme = ChineseTheme(P.SmallFontSize),
                FocusMode = Control.FocusModeEnum.None,
                Disabled = selected,
                TooltipText = Localization.Tr(opt.DescKey),
                Alignment = HorizontalAlignment.Left
            };
            string capturedId = opt.SkillId;
            btn.Pressed += () => _progression.SetEquippedSpecialSkill(capturedId);
            _progSpecialBox.AddChild(btn);
        }
    }

    // 在属性总览中添加单行七维属性读数，突出显示成长额外增益。
    private void AddStatRow(string nameKey, float total, float bonus, int decimals = 0)
    {
        var row = new HBoxContainer();
        _progStatsBox.AddChild(row);
        row.AddChild(new Label
        {
            Text = Localization.Tr(nameKey),
            Theme = ChineseTheme(P.BodyFontSize),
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
            Theme = ChineseTheme(P.BodyFontSize),
            Modulate = bonus > P.BonusDisplayThreshold ? P.AccentBonus : P.AccentMuted,
            HorizontalAlignment = HorizontalAlignment.Right
        });
    }

    // 重建三列技能树页签（戟道·破军 / 霸体·铁壁 / 武神·战意）。
    private void RebuildSkillTreeTab()
    {
        ClearChildren(_progSkillContent);
        var columns = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride(C.Separation, P.CardGap);
        _progSkillContent.AddChild(columns);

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
                Theme = ChineseTheme(P.SectionFontSize),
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
                    Theme = ChineseTheme(P.BodyFontSize),
                    Modulate = prereqMet ? P.AccentGold : P.AccentLocked,
                    SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
                });
                topRow.AddChild(new Label
                {
                    Text = string.Format(P.RatioDisplayFormat, rank, node.MaxRank),
                    Theme = ChineseTheme(P.SmallFontSize),
                    Modulate = maxed ? P.AccentGold : rank > 0 ? P.AccentBonus : P.AccentMuted
                });

                box.AddChild(new Label
                {
                    Text = Localization.Tr(node.DescKey),
                    Theme = ChineseTheme(P.SmallFontSize),
                    Modulate = prereqMet ? Colors.White : P.AccentLocked,
                    AutowrapMode = TextServer.AutowrapMode.WordSmart
                });

                string btnText = maxed ? Localization.Tr(L.GrowthNodeMaxed)
                    : !prereqMet ? Localization.Tr(L.GrowthNodeLocked)
                    : Localization.Tr(L.GrowthNodeUpgrade);
                var btn = new Button
                {
                    Text = btnText,
                    Theme = ChineseTheme(P.SmallFontSize),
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
        ClearChildren(_progEquipContent);
        var slots = new (EquipmentSlot Slot, string TitleKey)[]
        {
            (EquipmentSlot.Weapon, L.GrowthSlotWeapon),
            (EquipmentSlot.Armor, L.GrowthSlotArmor),
            (EquipmentSlot.Headgear, L.GrowthSlotHeadgear),
            (EquipmentSlot.Talisman, L.GrowthSlotTalisman)
        };

        foreach (var (slot, titleKey) in slots)
        {
            _progEquipContent.AddChild(new Label
            {
                Text = Localization.Tr(titleKey),
                Theme = ChineseTheme(P.SectionFontSize),
                Modulate = P.AccentGold
            });

            var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            row.AddThemeConstantOverride(C.Separation, P.CardGap);
            _progEquipContent.AddChild(row);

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
                    Theme = ChineseTheme(P.BodyFontSize),
                    Modulate = unlocked ? rarityColor : P.AccentLocked
                });
                box.AddChild(new Label
                {
                    Text = Localization.Tr(item.DescKey),
                    Theme = ChineseTheme(P.SmallFontSize),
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
                    Theme = ChineseTheme(P.SmallFontSize),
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
        ClearChildren(_progCompContent);
        _progCompContent.AddChild(new Label
        {
            Text = Localization.Format(L.GrowthCompHeaderHint,
                _progression.EquippedComprehensions.Count, _progression.MaxComprehensionSlots, P.ExtraComprehensionSlotLevel),
            Theme = ChineseTheme(P.SmallFontSize),
            Modulate = P.AccentMuted
        });

        var grid = new GridContainer { Columns = P.ComprehensionGridColumns, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride(P.GridHSeparation, P.CardGap);
        grid.AddThemeConstantOverride(P.GridVSeparation, P.CardGap);
        _progCompContent.AddChild(grid);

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
                Theme = ChineseTheme(P.BodyFontSize),
                Modulate = mastered ? P.AccentGold : Colors.White,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            });
            top.AddChild(new Label
            {
                Text = string.Format(P.RatioDisplayFormat, progress, comp.MaxProgress),
                Theme = ChineseTheme(P.SmallFontSize),
                Modulate = mastered ? P.AccentBonus : P.AccentMuted
            });

            var bar = new ProgressBar
            {
                ShowPercentage = false,
                MaxValue = comp.MaxProgress,
                Value = progress,
                CustomMinimumSize = new Vector2(0f, P.MiniXpBarHeight)
            };
            bar.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle, new StyleBoxFlat { BgColor = P.XpBarBg });
            bar.AddThemeStyleboxOverride(WarGodSettings.FillStyle, new StyleBoxFlat { BgColor = mastered ? P.AccentBonus : P.XpBarFill });
            box.AddChild(bar);

            box.AddChild(new Label
            {
                Text = Localization.Tr(comp.DescKey),
                Theme = ChineseTheme(P.SmallFontSize),
                Modulate = mastered ? Colors.White : P.AccentMuted,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            });
            box.AddChild(new Label
            {
                Text = Localization.Tr(comp.ConditionKey),
                Theme = ChineseTheme(P.SmallFontSize),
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
                Theme = ChineseTheme(P.SmallFontSize),
                Disabled = !mastered || slotFull,
                FocusMode = Control.FocusModeEnum.None
            };
            string capturedId = comp.Id;
            btn.Pressed += () => _progression.ToggleComprehensionEquip(capturedId);
            box.AddChild(btn);
        }
    }

    // 切换语言后同步刷新成长按钮、徽章、提示条以及成长面板全部文案。
    private void RefreshLocalizedProgression()
    {
        MarkProgressionTabsDirty();
        RefreshProgressionUi();
    }
}
