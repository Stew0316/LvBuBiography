using Godot;
using C = LvBuBiography.LvBuCourtyard;
using D = LvBuBiography.CharacterDefaults;
using M = LvBuBiography.MultiGeneralSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private bool _multiGeneralMode;
    private readonly MultiGeneralCoordinator _multiCoordinator = new();
    private readonly ReinforcementDirector _reinforcements = new();
    private readonly WeiYanCombatAi _zhaoYunAi = new();
    private Button _multiGeneralButton;
    private PanelContainer _reinforcementBanner;
    private Label _reinforcementTitle, _reinforcementSub;
    private float _bannerTimer;
    private string _bannerGeneralName = string.Empty;

    public bool MultiGeneralMode => _multiGeneralMode;
    public MultiGeneralCoordinator MultiCoordinator => _multiCoordinator;
    public ReinforcementDirector Reinforcements => _reinforcements;
    public WeiYanCombatAi ZhaoYunAi => _zhaoYunAi;

    // 构建多将增援模式切换按钮与顶中部敌将增援入场横幅。
    private void BuildMultiGeneralHud(Control root, HBoxContainer buttons)
    {
        if (_weiYan == null || _zhaoYun == null) return;
        _multiGeneralButton = AddButton(buttons, Localization.Tr(L.MultiGeneralEnter), ToggleMultiGeneralMode);

        _reinforcementBanner = new PanelContainer
        {
            Name = M.BannerNodeName,
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        root.AddChild(_reinforcementBanner);
        _reinforcementBanner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _reinforcementBanner.OffsetLeft = -M.BannerWidth * D.Half;
        _reinforcementBanner.OffsetRight = M.BannerWidth * D.Half;
        _reinforcementBanner.OffsetTop = M.BannerTopOffset;
        _reinforcementBanner.OffsetBottom = M.BannerTopOffset + M.BannerHeight;
        _reinforcementBanner.AddThemeStyleboxOverride(C.PanelStyle, new StyleBoxFlat
        {
            BgColor = M.BannerBg,
            BorderColor = M.BannerBorderColor,
            BorderWidthTop = M.BannerBorder,
            BorderWidthBottom = M.BannerBorder,
            ContentMarginLeft = M.BannerPadX,
            ContentMarginRight = M.BannerPadX,
            ContentMarginTop = M.BannerPadY,
            ContentMarginBottom = M.BannerPadY,
            CornerRadiusTopLeft = C.Corner,
            CornerRadiusTopRight = C.Corner,
            CornerRadiusBottomLeft = C.Corner,
            CornerRadiusBottomRight = C.Corner
        });

        var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride(C.Separation, C.RowGap);
        _reinforcementBanner.AddChild(box);

        _reinforcementTitle = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Theme = ChineseTheme(M.BannerTitleFont),
            Modulate = M.BannerTitleColor
        };
        _reinforcementSub = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            Theme = ChineseTheme(M.BannerSubFont),
            Modulate = M.BannerSubColor
        };
        box.AddChild(_reinforcementTitle);
        box.AddChild(_reinforcementSub);

        _reinforcements.WaveTriggered += OnReinforcementWaveTriggered;
    }

    // 切换多将增援演武（先由赵云出场单挑，赵云血量降至 60% 时魏延满血增援，平滑转为 1v2 协同战）。
    private void ToggleMultiGeneralMode()
    {
        if (_viewSoldiers || _weiYan == null || _zhaoYun == null) return;
        _duel = false;
        _demo = false;
        _multiGeneralMode = !_multiGeneralMode;
        if (_multiGeneralMode)
        {
            _actor = _lvBu;
            _combatAiEnabled = true;
            _groupOpponent = true;
            _armyOpponent = true;
        }
        ResetActor(false);
    }

    // 复位多将协同器与增援波次：多将模式下武装「赵云首发，赵云≤60%血量→魏延满血入场」增援规则。
    private void SetupMultiGeneralEncounter()
    {
        _multiCoordinator.Reset();
        _reinforcements.Clear();
        _zhaoYunAi.Reset();
        _weiYanAi.Reset();
        _bannerTimer = 0f;
        _bannerGeneralName = string.Empty;
        if (_reinforcementBanner != null) _reinforcementBanner.Visible = false;
        if (_multiGeneralButton != null)
            _multiGeneralButton.Text = Localization.Tr(_multiGeneralMode ? L.MultiGeneralLeave : L.MultiGeneralEnter);
        if (!_multiGeneralMode || _weiYan == null || _zhaoYun == null) return;

        // 赵云作为首发敌将站到正面交锋位，魏延退居场边待命增援。
        _zhaoYun.Visible = true;
        _zhaoYun.ResetActor(CompanionStart, _armyMode ? -Mathf.Pi * C.Half : C.Heading);
        _zhaoYun.FillArenaRage();
        _multiCoordinator.Register(_zhaoYun);

        Vector3 toLvBu = _lvBu.CombatOrigin - M.ReinforcementSpawn;
        toLvBu.Y = 0f;
        float entryHeading = toLvBu.LengthSquared() > M.DirectionEpsilon ? Mathf.Atan2(toLvBu.X, toLvBu.Z) : -Mathf.Pi * D.Half;
        _weiYan.ResetActor(M.ReinforcementSpawn, entryHeading);
        _weiYan.Visible = false;

        _reinforcements.AddWave(new ReinforcementWave(
            general: _weiYan,
            watchGeneral: _zhaoYun,
            triggerKind: ReinforcementTriggerKind.HealthRatio,
            threshold: M.DefaultTriggerHealthRatio,
            spawnPosition: M.ReinforcementSpawn,
            entryPosition: M.ReinforcementEntryPoint,
            spawnHeading: entryHeading));

        if (_soldiers?.Battle != null)
            _soldiers.Battle.HasPendingBlueReinforcements = () => _reinforcements.HasPendingWaves;
    }

    // 增援波次触发时显示多语言战报横幅并触发轻微镜头冲击反馈。
    private void OnReinforcementWaveTriggered(ReinforcementWave wave)
    {
        _bannerGeneralName = wave.General?.Definition?.DisplayName ?? string.Empty;
        _bannerTimer = M.BannerDuration;
        RefreshReinforcementBannerText();
        if (_reinforcementBanner != null)
        {
            _reinforcementBanner.Visible = true;
            _reinforcementBanner.Modulate = new Color(Colors.White, 0f);
        }
        TriggerCombatKick(M.ReinforcementCameraKick);
    }

    // 驱动多将增援模式下的增援奔袭、协同调度与赵云首发/魏延增援双 AI 同步作战。
    private bool SimulateMultiGeneral(float delta, float rate)
    {
        AdvanceReinforcementBanner(delta * rate);
        if (!_multiGeneralMode || _demo || _weiYan == null || _zhaoYun == null) return false;

        bool aiOn = OpponentEnabled;
        if (aiOn)
        {
            _reinforcements.Advance(delta, rate, _lvBu, _multiCoordinator, _soldiers?.Battle);
            _multiCoordinator.Advance(delta * rate, _lvBu);
        }

        Node3D zhaoTarget = _soldiers?.Battle?.GeneralTarget(_zhaoYun) ?? _lvBu;
        _zhaoYunAi.Simulate(_zhaoYun, zhaoTarget, delta, rate, aiOn, _horse, null, _multiCoordinator);

        if (!_reinforcements.IsWaitingOffstage(_weiYan) && !_reinforcements.IsEntering(_weiYan))
        {
            Node3D weiTarget = _soldiers?.Battle?.GeneralTarget(_weiYan) ?? _lvBu;
            _weiYanAi.Simulate(_weiYan, weiTarget, delta, rate, aiOn, _horse, null, _multiCoordinator);
        }
        return true;
    }

    // 推进增援入场横幅的淡入淡出动画，计时归零后自动隐藏。
    private void AdvanceReinforcementBanner(float elapsed)
    {
        if (_reinforcementBanner == null || _bannerTimer <= 0f) return;
        _bannerTimer = Mathf.Max(0f, _bannerTimer - elapsed);
        if (_bannerTimer <= 0f)
        {
            _reinforcementBanner.Visible = false;
            return;
        }
        float age = M.BannerDuration - _bannerTimer;
        float alpha = age < M.BannerFadeIn ? age / M.BannerFadeIn
            : _bannerTimer < M.BannerFadeOut ? _bannerTimer / M.BannerFadeOut
            : D.Unit;
        _reinforcementBanner.Modulate = new Color(Colors.White, Mathf.Clamp(alpha, 0f, D.Unit));
    }

    // 按当前语言刷新增援横幅标题与副标题文案。
    private void RefreshReinforcementBannerText()
    {
        if (_reinforcementTitle == null || _reinforcementSub == null) return;
        string generalName = Localization.TrText(_bannerGeneralName);
        _reinforcementTitle.Text = Localization.Format(L.MultiGeneralReinforceTitle, generalName);
        _reinforcementSub.Text = Localization.Tr(L.MultiGeneralReinforceSub);
    }

    // 切换语言后同步刷新多将增援按钮和正在显示的横幅文本。
    private void RefreshLocalizedMultiGeneral()
    {
        if (_multiGeneralButton != null)
            _multiGeneralButton.Text = Localization.Tr(_multiGeneralMode ? L.MultiGeneralLeave : L.MultiGeneralEnter);
        if (_bannerTimer > 0f)
            RefreshReinforcementBannerText();
    }

    // 计算当前在场敌将的平均位置，供混战或多将模式镜头平滑偏移。
    private Vector3 ActiveEnemyGeneralCentroid()
    {
        if (!_multiGeneralMode) return GodotObject.IsInstanceValid(_weiYan) ? _weiYan.CombatOrigin : _actor.CombatOrigin;
        Vector3 sum = Vector3.Zero;
        int count = 0;
        foreach (var general in _multiCoordinator.ActiveGenerals)
        {
            if (general == null || !GodotObject.IsInstanceValid(general) || general.IsDefeated || !general.Visible) continue;
            sum += general.CombatOrigin;
            count++;
        }
        return count > 0 ? sum / count : (GodotObject.IsInstanceValid(_zhaoYun) ? _zhaoYun.CombatOrigin : _actor.CombatOrigin);
    }
}
