using Godot;
using System;
using System.Linq;
using C = LvBuBiography.LvBuCourtyard;
using P = LvBuBiography.ProgressionSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private CharacterProgression _progression;
    private ProgressionModalWidget _progressionModal;
    private bool _progressionAutoSave;
    private bool _progressionCombatHooksEnabled;
    private Button _progressionButton;
    private PanelContainer _progressionBadge;
    private Label _progressionBadgeLabel;
    private ProgressBar _progressionBadgeXp;

    private bool _zhangFeiStreakAwarded;
    private bool _progressionSaveDirty;
    private float _progressionSaveTimer;

    private bool _progressionOpen => _progressionModal?.IsOpen == true;
    public CharacterProgression Progression => _progression;
    public bool IsProgressionOpen => _progressionOpen;
    public int ActiveProgressionTab => _progressionModal?.ActiveTab ?? P.TabSkillIndex;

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

    // 初始化吕布成长档案、绑定战斗事件与通用成长弹窗组件，正常游玩时自动读写本地存档。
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

        _progressionModal = new ProgressionModalWidget();
        AddChild(_progressionModal);
        _progressionModal.Bind(_progression, _lvBu, allowDebugActions: true, onResetAllRequested: () => _zhangFeiStreakAwarded = false);
        _progressionModal.OpenChanged += OnProgressionModalOpenChanged;

        BuildProgressionBadge(root);
        RefreshProgressionUi();
    }

    // 成长弹窗开关切换时同步退出演示模式或在关闭时落盘挂起存档。
    private void OnProgressionModalOpenChanged(bool open)
    {
        if (open) _demo = false;
        else FlushProgressionSave();
    }

    // 节点离树时退订成长档案与实战事件，并立即落盘尚未保存的成长进度。
    private void CleanupProgressionEvents()
    {
        FlushProgressionSave();
        if (_progressionModal != null)
            _progressionModal.OpenChanged -= OnProgressionModalOpenChanged;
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

    // 成长数据变更后标记延迟防抖存档，并按需刷新当前可见 UI。
    private void OnProgressionDataChanged()
    {
        if (_progressionAutoSave)
        {
            _progressionSaveDirty = true;
            _progressionSaveTimer = 1.5f;
        }
        _progressionModal?.MarkDirty();
        RefreshProgressionUi();
        UpdateStatusAndButtons();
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
        _progressionModal?.ShowToast(() => (
            Localization.Format(L.GrowthToastLevelTitle, newLevel),
            Localization.Format(L.GrowthToastLevelSub, gainedPoints)));
    }

    // 名将领悟达成时弹出多语言领悟提示条。
    private void OnComprehensionMastered(GeneralComprehensionSpec spec)
        => _progressionModal?.ShowToast(() => (
            Localization.Format(L.GrowthToastCompTitle, Localization.Tr(spec.NameKey)),
            Localization.Format(L.GrowthToastCompSub, Localization.Tr(spec.SourceKey), P.ComprehensionUnlockSkillPoints)));

    // 装备解锁时弹出多语言装备解锁提示条。
    private void OnEquipmentUnlocked(EquipmentItemSpec spec)
        => _progressionModal?.ShowToast(() => (
            Localization.Format(L.GrowthToastEquipTitle, Localization.Tr(spec.NameKey)),
            Localization.Tr(L.GrowthToastEquipSub)));

    // 打开或关闭武将成长面板，打开时自动暂停演武战斗以安心加点与换装。
    public void ToggleProgressionPanel()
    {
        if (_progressionModal == null || _viewSoldiers || BattleEnded) return;
        _progressionModal.Toggle();
    }

    // 显式设置成长面板的开关状态。
    public void SetProgressionPanelVisible(bool visible) => _progressionModal?.SetOpen(visible);

    // 切换成长面板右侧功能页签（0 技能树 / 1 装备 / 2 名将领悟）。
    public void SelectProgressionTab(int tabIndex) => _progressionModal?.SelectTab(tabIndex);

    // 推进成长提示条淡入淡出计时器以及成长存档防抖落盘计时器。
    private void AdvanceProgressionToast(float elapsed)
    {
        if (_progressionSaveDirty && _progressionAutoSave)
        {
            _progressionSaveTimer -= elapsed;
            if (_progressionSaveTimer <= 0f) FlushProgressionSave();
        }
        _progressionModal?.AdvanceToast(elapsed);
    }

    // 在右上角战绩下方构建紧凑型旧版等级与「成长 I」入口卡片（仅在无端游 HUD 时显示）。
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
        var badgeStyle = UiStyleUtils.CreatePanelBox(SoldierGroupSettings.Panel, P.BorderGold, 0, SoldierGroupSettings.Pad, P.BadgePadY, 0);
        badgeStyle.BorderWidthLeft = SoldierGroupSettings.Edge;
        badgeStyle.CornerRadiusTopRight = C.Corner;
        badgeStyle.CornerRadiusBottomRight = C.Corner;
        _progressionBadge.AddThemeStyleboxOverride(C.PanelStyle, badgeStyle);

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
        _progressionBadgeXp.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle, UiStyleUtils.CreateFlatBox(P.XpBarBg));
        _progressionBadgeXp.AddThemeStyleboxOverride(WarGodSettings.FillStyle, UiStyleUtils.CreateFlatBox(P.XpBarFill));
        box.AddChild(_progressionBadgeXp);

        _progressionButton = UiStyleUtils.AddButton(box, Localization.Tr(L.GrowthOpenButton), ToggleProgressionPanel, P.SmallFontSize);
    }

    // 同步刷新右上角旧版成长徽章以及通用成长弹窗内的全部文案与内容。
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

        _progressionModal?.Refresh();
    }

    // 切换语言后同步刷新旧版徽章及通用成长弹窗全部文案。
    private void RefreshLocalizedProgression()
    {
        _progressionModal?.RefreshLocalized();
        RefreshProgressionUi();
    }
}
