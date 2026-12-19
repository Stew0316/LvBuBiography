using Godot;
using C = LvBuBiography.LvBuCourtyard;
using A = LvBuBiography.ArmySettings;
using S = LvBuBiography.SoldierAiSettings;
using Y = LvBuBiography.CourtyardBuildSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private bool _armyMode, _armyOpponent, _previousAi;
    private Button _armyButton, _optionsButton, _resultRestartButton, _resultLeaveButton;
    private Label _arenaTitle, _redNameLabel, _blueNameLabel;
    private Label3D _redBannerLabel, _blueBannerLabel;
    private VBoxContainer _optionsPanel;
    private PanelContainer _armyHud, _result;
    private ColorRect _screen;
    private Label _redCount, _blueCount, _outcome, _reason, _totals;
    private ProgressBar _redLife, _blueLife;
    private Node3D _standards;
    private float _resultAge;
    private int _redShown, _blueShown;
    public bool ArmyMode => _armyMode;
    public bool BattleEnded => _armyMode && _soldiers.Battle?.Over == true;
    public int RedRemaining => _soldiers?.Battle?.Remaining(ArmySide.Red) ?? 0;
    public int BlueRemaining => _soldiers?.Battle?.Remaining(ArmySide.Blue) ?? 0;
    public float ArmyDamage => _soldiers?.Battle?.Damage ?? 0;

    // 切换到吕布视角，开启双方士卒和魏延的自主作战。
    private void ToggleArmies()
    {
        if (_viewSoldiers || _weiYan == null || _soldiers == null) return;
        _duel = false;
        _actor = _lvBu;
        if (_armyMode) LeaveArmies();
        else
        {
            _previousAi = _soldiers.AiEnabled;
            if (!_previousAi) _soldiers.ToggleAi();
            _armyMode = _armyOpponent = true;
        }
        ResetActor(false);
    }

    // 返回围攻、双骑或演示时恢复之前的士卒 AI 开关。
    private void LeaveArmies()
    {
        if (!_armyMode) return;
        _armyMode = false;
        if (_soldiers.AiEnabled != _previousAi) _soldiers.ToggleAi();
    }

    // 阵营旗沿用演武院的风动材质，文字贴近旗面，预览时收起。
    private void AddStandard(bool red)
    {
        var root = new Node3D { Position = new Vector3(red ? -A.Standard.X : A.Standard.X, 0, A.Standard.Z) };
        _standards.AddChild(root);
        var wood = new StandardMaterial3D { AlbedoColor = new Color(Y.FlagPoleColor) };
        root.AddChild(new MeshInstance3D {
            Mesh = new CylinderMesh { TopRadius = A.PoleRadius, BottomRadius = A.PoleRadius, Height = A.PoleHeight },
            MaterialOverride = wood, Position = Vector3.Up * (A.PoleHeight * C.Half) });
        root.AddChild(new MeshInstance3D {
            Mesh = new BoxMesh { Size = Y.FlagCrossbarSize }, MaterialOverride = wood, Position = Vector3.Up * A.FlagTop });
        var fabric = new ShaderMaterial { Shader = GD.Load<Shader>(Y.CourtyardFlagShader) };
        fabric.SetShaderParameter(A.FlagDye, (red ? A.RedCloth : A.BlueCloth).SrgbToLinear());
        _flags.Add(fabric);
        var middle = Vector3.Up * (A.FlagTop - A.ClothSize.Y * C.Half) + Vector3.Back * A.PoleClearance;
        root.AddChild(new MeshInstance3D {
            Mesh = new QuadMesh { Size = new Vector2(A.ClothSize.X,A.ClothSize.Y),
                SubdivideWidth = Y.FlagSubdivideWidth, SubdivideDepth = Y.FlagSubdivideDepth },
            MaterialOverride = fabric, Position = middle });
        var banner = new Label3D { Text = Localization.Tr(red ? L.ArmyRedBanner : L.ArmyBlueBanner), Position = middle + Vector3.Back * A.BannerDepth,
            Font = Localization.UiFont, FontSize = Localization.CurrentSpec.BannerFontSize, PixelSize = A.FlagTextSize,
            Modulate = A.Text, OutlineSize = A.Border };
        root.AddChild(banner);
        if (red) _redBannerLabel = banner;
        else _blueBannerLabel = banner;
    }

    // 使用与演武院一致的深色底板和细金边。
    private static StyleBoxFlat ArmyPanel() => new()
    {
        BgColor = A.Ink, BorderColor = A.Gold, BorderWidthTop = A.Border, BorderWidthBottom = A.Border,
        ContentMarginLeft = A.Pad, ContentMarginRight = A.Pad, ContentMarginTop = C.RowGap, ContentMarginBottom = C.RowGap,
        CornerRadiusTopLeft = C.Corner, CornerRadiusTopRight = C.Corner,
        CornerRadiusBottomLeft = C.Corner, CornerRadiusBottomRight = C.Corner
    };

    // 每侧显示主将血量和存活兵力，双方死亡只影响本方计数。
    private static void AddArmySide(HBoxContainer panel, bool red, out Label nameLabel, out Label count, out ProgressBar meter)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddChild(column);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(row);
        nameLabel = new Label { Text = Localization.Tr(red ? L.ArmyRedName : L.ArmyBlueName), Theme = ChineseTheme(A.TitleFont),
            Modulate = red ? A.RedTrim : A.BlueTrim };
        row.AddChild(nameLabel);
        count = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, HorizontalAlignment = HorizontalAlignment.Right,
            Theme = ChineseTheme(C.BodySize), Modulate = A.Text };
        row.AddChild(count);
        meter = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0,A.Meter),
            MouseFilter = Control.MouseFilterEnum.Ignore };
        meter.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle,new StyleBoxFlat { BgColor = C.BorderColor });
        meter.AddThemeStyleboxOverride(WarGodSettings.FillStyle,new StyleBoxFlat { BgColor = red ? A.Red : A.Blue });
        column.AddChild(meter);
    }

    // 创建混战开关、兵力和主将生命面板，并准备两面阵营旗。
    private void BuildArmyHud(Control root, HBoxContainer buttons)
    {
        _armyButton = AddButton(buttons, Localization.Tr(L.ArmyEnter), ToggleArmies);
        _standards = new Node3D { Visible = false };
        AddChild(_standards);
        AddStandard(true);
        AddStandard(false);
        _armyHud = new PanelContainer { Name = A.ScoreName, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(_armyHud);
        _armyHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _armyHud.OffsetLeft = -A.ScoreSize.X * C.Half;
        _armyHud.OffsetRight = A.ScoreSize.X * C.Half;
        _armyHud.OffsetTop = C.TitlePosition.Y;
        _armyHud.OffsetBottom = C.TitlePosition.Y + A.ScoreSize.Y;
        _armyHud.AddThemeStyleboxOverride(C.PanelStyle,ArmyPanel());
        var bands = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        bands.AddThemeConstantOverride(C.Separation, A.Pad);
        _armyHud.AddChild(bands);
        AddArmySide(bands,true,out _redNameLabel,out _redCount,out _redLife);
        AddArmySide(bands,false,out _blueNameLabel,out _blueCount,out _blueLife);
        BuildResult(root);
    }

    // 创建居中结算弹层，遮罩拦截底层演武面板的点击。
    private void BuildResult(Control root)
    {
        _screen = new ColorRect { Color = A.Backdrop, Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        root.AddChild(_screen);
        _screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _result = new PanelContainer { Name = A.ResultName };
        _screen.AddChild(_result);
        _result.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _result.Size = A.ResultSize;
        _result.AddThemeStyleboxOverride(C.PanelStyle,ArmyPanel());
        var rows = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        rows.AddThemeConstantOverride(C.Separation, A.Space);
        _result.AddChild(rows);
        _outcome = new Label { HorizontalAlignment = HorizontalAlignment.Center, Theme = ChineseTheme(A.ResultFont) };
        _reason = new Label { HorizontalAlignment = HorizontalAlignment.Center, Theme = ChineseTheme(A.TitleFont), Modulate = A.Text };
        _totals = new Label { HorizontalAlignment = HorizontalAlignment.Center, Theme = ChineseTheme(C.BodySize), Modulate = C.SubtitleColor };
        rows.AddChild(_outcome);
        rows.AddChild(_reason);
        rows.AddChild(_totals);
        var actions = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        actions.AddThemeConstantOverride(C.Separation,A.Pad);
        rows.AddChild(actions);
        _resultRestartButton = AddButton(actions,Localization.Tr(L.ArmyRestart),()=>ResetActor(false));
        _resultLeaveButton = AddButton(actions,Localization.Tr(L.ArmyLeave),ToggleArmies);
    }

    // 在混战中收起演武参数，给左后排弓手和军旗留出视野。
    private void ToggleArmyOptions()
    {
        _optionsPanel.Visible = !_optionsPanel.Visible;
        _optionsButton.Text = Localization.Tr(_optionsPanel.Visible ? L.ArmyCollapse : L.ArmyExpand);
    }

    // 同步重开和模式切换后的血量、旗帜、战绩与输入提示。
    private void ResetArmyHud()
    {
        if (_armyHud == null) return;
        _resultAge = 0;
        _screen.Hide();
        _armyHud.Visible = _standards.Visible = _armyMode;
        _armyButton.Text = Localization.Tr(_armyMode ? L.ArmyLeave : L.ArmyEnter);
        _arenaTitle.Text = Localization.Tr(_armyMode ? L.ArmyTitle : L.CourtyardTitle);
        _optionsButton.Visible = _armyMode;
        _optionsButton.Text = Localization.Tr(L.ArmyExpand);
        _characterSubtitle.Visible = _optionsPanel.Visible = !_armyMode;
        _soldierAiButton.Text = Localization.Tr(_soldiers.AiEnabled ? L.SoldierAiOn : L.SoldierAiOff);
        _redShown = _blueShown = -1;
        if (_armyMode) RefreshArmies();
    }

    // 按红蓝双方在场主将总生命显示血量，士卒存活数独立统计。
    private void RefreshArmies()
    {
        var (redHp, redMax) = _soldiers.Battle.SideHealth(ArmySide.Red);
        var (blueHp, blueMax) = _soldiers.Battle.SideHealth(ArmySide.Blue);
        _redLife.MaxValue = redMax;
        _blueLife.MaxValue = blueMax;
        _redLife.Value = redHp;
        _blueLife.Value = blueHp;
        int red = RedRemaining, blue = BlueRemaining;
        if (_redShown != red) _redCount.Text = Localization.Format(L.ArmyUnits, red, _soldiers.Battle.Size);
        if (_blueShown != blue) _blueCount.Text = Localization.Format(L.ArmyUnits, blue, _soldiers.Battle.Size);
        _redShown = red;
        _blueShown = blue;
    }

    // 切换语言后刷新两军混战的军旗、阵营名称、兵力计数与结算文案。
    private void RefreshLocalizedArmies()
    {
        if (_armyHud == null) return;
        if (_redBannerLabel != null)
        {
            _redBannerLabel.Text = Localization.Tr(L.ArmyRedBanner);
            _redBannerLabel.FontSize = Localization.CurrentSpec.BannerFontSize;
        }
        if (_blueBannerLabel != null)
        {
            _blueBannerLabel.Text = Localization.Tr(L.ArmyBlueBanner);
            _blueBannerLabel.FontSize = Localization.CurrentSpec.BannerFontSize;
        }
        if (_redNameLabel != null) _redNameLabel.Text = Localization.Tr(L.ArmyRedName);
        if (_blueNameLabel != null) _blueNameLabel.Text = Localization.Tr(L.ArmyBlueName);
        if (_armyButton != null) _armyButton.Text = Localization.Tr(_armyMode ? L.ArmyLeave : L.ArmyEnter);
        if (_optionsButton != null) _optionsButton.Text = Localization.Tr(_optionsPanel.Visible ? L.ArmyCollapse : L.ArmyExpand);
        if (_resultRestartButton != null) _resultRestartButton.Text = Localization.Tr(L.ArmyRestart);
        if (_resultLeaveButton != null) _resultLeaveButton.Text = Localization.Tr(L.ArmyLeave);
        _redShown = _blueShown = -1;
        if (_armyMode) RefreshArmies();
        if (BattleEnded) RefreshArmyResultText();
    }

    // 按当前语言填充两军混战结算弹层的胜负、原因和战绩汇总。
    private void RefreshArmyResultText()
    {
        bool won = !_lvBu.IsDefeated;
        _outcome.Text = Localization.Tr(won ? L.ArmyWin : L.ArmyLoss);
        _outcome.Modulate = won ? A.Gold : A.RedTrim;
        _reason.Text = Localization.Tr(won ? L.ArmyWinCause : L.ArmyLossCause);
        int size = _soldiers.Battle.Size;
        _totals.Text = Localization.Format(L.ArmySummary, SoldierKills, ArmyDamage, SoldierRecord, size - RedRemaining, size - BlueRemaining);
    }

    // 主将战败后立即停止攻击，保留倒地和消融，再淡入本轮统计。
    private void AdvanceResult(float dt)
    {
        if (_resultAge == 0)
        {
            foreach (var unit in _soldiers.Combatants) unit.StopFighting();
            _bladeFx.Clear();
            _zhaoYunFx?.Clear();
            if (!_lvBu.IsDefeated) NotifyProgressionArmyVictory();
            _screen.MoveToFront();
            _screen.Show();
            RefreshArmies();
            RefreshArmyResultText();
        }
        _resultAge += dt;
        _soldiers.Advance(dt,false);
        _horse?.Simulate(dt,Vector3.Zero,false,false,CharacterDefaults.Unit);
        _lvBu.Simulate(dt,Vector3.Zero,false,CharacterDefaults.Unit);
        _weiYan.Simulate(dt,Vector3.Zero,false,CharacterDefaults.Unit);
        if (_zhaoYun != null && _zhaoYun.Visible) _zhaoYun.Simulate(dt,Vector3.Zero,false,CharacterDefaults.Unit);
        float progress = Mathf.SmoothStep(A.ResultDelay, A.ResultDelay + A.EnterTime, _resultAge);
        _screen.Modulate = new Color(Colors.White,progress);
        _result.Position = (_screen.Size - _result.Size) * C.Half + Vector2.Down * (CharacterDefaults.Unit - progress) * A.Rise;
    }
}
