using Godot;
using System.Collections.Generic;
using C = LvBuBiography.LvBuCourtyard;
using D = LvBuBiography.CharacterDefaults;
using E = LvBuBiography.EnvironmentSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private EnvironmentDirector _environment;
    private PanelContainer _envPanel;
    private Label _envSummaryLabel, _envEffectLabel, _envIntensityLabel, _envIntensityValueLabel;
    private Button _envExpandButton, _envFieldButton;
    private VBoxContainer _envControlsBox;
    private HBoxContainer _envIntensityRow;
    private HSlider _envIntensitySlider;
    private OptionButton _envTimePicker, _envBiomePicker, _envWeatherPicker;
    private bool _envExpanded, _syncingEnvIntensity;
    private bool _inTerrainField;

    public EnvironmentDirector Environment => _environment;
    public bool IsInTerrainField => _inTerrainField;

    // 挂载环境总控（东侧山坡山谷地形、昼夜、地表、天气与战争阴影），并构建左下角环境调控条。
    private void BuildEnvironment(Node3D courtyardStage, Control root)
    {
        _environment = new EnvironmentDirector();
        AddChild(_environment);
        _environment.Initialize(courtyardStage, _camera);
        _environment.EnvironmentChanged += RefreshEnvironmentUi;

        _envPanel = new PanelContainer { Name = E.PanelNodeName, Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        root.AddChild(_envPanel);
        _envPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        float panelBottom = CombatHudSettings.MinimapBottom + CombatHudSettings.MinimapSize + CombatHudSettings.MinimapCaptionHeight + 14f;
        _envPanel.OffsetLeft = CombatHudSettings.MinimapLeft;
        _envPanel.OffsetRight = CombatHudSettings.MinimapLeft + E.EnvPanelWidth;
        _envPanel.OffsetBottom = -panelBottom;
        _envPanel.OffsetTop = -panelBottom - 150f;
        _envPanel.AddThemeStyleboxOverride(C.PanelStyle, new StyleBoxFlat
        {
            BgColor = CombatHudSettings.ObsidianDeep,
            BorderColor = CombatHudSettings.BronzeBorder,
            BorderWidthTop = 2,
            BorderWidthBottom = 2,
            BorderWidthLeft = 2,
            BorderWidthRight = 2,
            ContentMarginLeft = E.EnvPanelPadX,
            ContentMarginRight = E.EnvPanelPadX,
            ContentMarginTop = E.EnvPanelPadY,
            ContentMarginBottom = E.EnvPanelPadY,
            CornerRadiusTopLeft = 3,
            CornerRadiusTopRight = 3,
            CornerRadiusBottomLeft = 3,
            CornerRadiusBottomRight = 3
        });
        _envPanel.MinimumSizeChanged += () =>
        {
            float h = Mathf.Max(80f, _envPanel.GetCombinedMinimumSize().Y);
            _envPanel.OffsetTop = _envPanel.OffsetBottom - h;
        };

        var shell = new VBoxContainer();
        shell.AddThemeConstantOverride(C.Separation, E.EnvPanelGap);
        _envPanel.AddChild(shell);

        var topRow = new HBoxContainer();
        topRow.AddThemeConstantOverride(C.Separation, E.EnvPanelGap);
        shell.AddChild(topRow);

        _envSummaryLabel = new Label
        {
            Theme = ChineseTheme(E.EnvTitleFont),
            Modulate = E.EnvAccent,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        topRow.AddChild(_envSummaryLabel);

        _envExpandButton = new Button
        {
            Theme = ChineseTheme(E.EnvBodyFont),
            FocusMode = Control.FocusModeEnum.None
        };
        _envExpandButton.Pressed += ToggleEnvironmentPanel;
        topRow.AddChild(_envExpandButton);

        _envFieldButton = new Button
        {
            Theme = ChineseTheme(E.EnvBodyFont),
            FocusMode = Control.FocusModeEnum.None
        };
        _envFieldButton.Pressed += ToggleTerrainFieldTeleport;
        topRow.AddChild(_envFieldButton);

        _envControlsBox = new VBoxContainer { Visible = false };
        _envControlsBox.AddThemeConstantOverride(C.Separation, E.EnvPanelGap);
        shell.AddChild(_envControlsBox);

        var pickerRow = new HBoxContainer();
        pickerRow.AddThemeConstantOverride(C.Separation, E.EnvPanelGap);
        _envControlsBox.AddChild(pickerRow);

        _envTimePicker = CreateEnvPicker(idx => _environment.SetTimeOfDay((TimeOfDayPreset)idx));
        _envBiomePicker = CreateEnvPicker(idx => _environment.SetBiome((TerrainBiome)idx));
        _envWeatherPicker = CreateEnvPicker(idx => _environment.SetWeather((WeatherType)idx));
        pickerRow.AddChild(_envTimePicker);
        pickerRow.AddChild(_envBiomePicker);
        pickerRow.AddChild(_envWeatherPicker);

        _envIntensityRow = new HBoxContainer { Visible = false };
        _envIntensityRow.AddThemeConstantOverride(C.Separation, E.EnvPanelGap);
        _envControlsBox.AddChild(_envIntensityRow);

        _envIntensityLabel = new Label
        {
            Theme = ChineseTheme(E.EnvBodyFont),
            Modulate = E.EnvAccent
        };
        _envIntensityRow.AddChild(_envIntensityLabel);

        _envIntensitySlider = new HSlider
        {
            MinValue = E.WeatherIntensityMin,
            MaxValue = E.WeatherIntensityMax,
            Step = E.WeatherIntensityStep,
            Value = E.WeatherIntensityDefault,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            FocusMode = Control.FocusModeEnum.None
        };
        _envIntensitySlider.ValueChanged += OnEnvIntensityChanged;
        _envIntensityRow.AddChild(_envIntensitySlider);

        _envIntensityValueLabel = new Label
        {
            Theme = ChineseTheme(E.EnvBodyFont),
            Modulate = E.EnvFlatColor,
            CustomMinimumSize = new Vector2(E.EnvIntensityValueWidth, 0f),
            HorizontalAlignment = HorizontalAlignment.Right
        };
        _envIntensityRow.AddChild(_envIntensityValueLabel);

        _envEffectLabel = new Label
        {
            Theme = ChineseTheme(E.EnvBodyFont),
            Modulate = E.EnvFlatColor,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _envControlsBox.AddChild(_envEffectLabel);

        PopulateEnvPickers();
        RefreshEnvironmentUi();
    }

    // 创建统一样式的环境维度下拉选择框。
    private static OptionButton CreateEnvPicker(System.Action<int> onSelect)
    {
        var picker = new OptionButton
        {
            Theme = ChineseTheme(E.EnvBodyFont),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            FocusMode = Control.FocusModeEnum.None
        };
        picker.ItemSelected += index => onSelect((int)index);
        return picker;
    }

    // 按当前语言填充时段、地表、天气三个下拉框的选项文本并同步选中项。
    private void PopulateEnvPickers()
    {
        if (_envTimePicker == null || _environment == null) return;
        _envTimePicker.Clear();
        foreach (var preset in E.TimePresets) _envTimePicker.AddItem(Localization.Tr(preset.NameKey));
        _envTimePicker.Select((int)_environment.TimeOfDay);

        _envBiomePicker.Clear();
        foreach (var preset in E.BiomePresets) _envBiomePicker.AddItem(Localization.Tr(preset.NameKey));
        _envBiomePicker.Select((int)_environment.Biome);

        _envWeatherPicker.Clear();
        foreach (var preset in E.WeatherPresets) _envWeatherPicker.AddItem(Localization.Tr(preset.NameKey));
        _envWeatherPicker.Select((int)_environment.Weather);
    }

    // 展开或收起左下小地图正上方的环境调控面板（快捷键 U 或点击环境摘要行）。
    public void ToggleEnvironmentPanel()
    {
        if (_envControlsBox == null) return;
        _envExpanded = !_envExpanded;
        _envControlsBox.Visible = _envExpanded;
        if (_envPanel != null)
        {
            _envPanel.Visible = _envExpanded && !_viewSoldiers && !_duel && !_armyMode && !_progressionOpen;
            if (_envPanel.Visible)
            {
                float h = Mathf.Max(80f, _envPanel.GetCombinedMinimumSize().Y);
                _envPanel.OffsetTop = _envPanel.OffsetBottom - h;
                _envPanel.MoveToFront();
            }
        }
        RefreshEnvironmentUi();
    }

    // 在「演武院中心」与「东侧野外山坡山谷地形区」之间一键往返传送（快捷键 F7）。
    public void ToggleTerrainFieldTeleport()
    {
        if (_viewSoldiers || BattleEnded || _duel || _armyMode || _multiGeneralMode || _actor == null) return;
        _demo = false;
        bool currentlyInField = _actor.GlobalPosition.X >= E.FieldMinX - 0.5f;
        _inTerrainField = !currentlyInField;

        if (_actor.IsMounted) _horse?.ResetMount(waitForCall: true);
        if (_inTerrainField)
        {
            Vector3 target = E.FieldSpawnPoint;
            target.Y = E.SampleFieldHeight(target.X, target.Z) + 0.08f;
            _actor.ResetActor(target, E.FieldSpawnHeading);
            if (_weiYan != null && _actor != _weiYan)
            {
                Vector3 wy = E.FieldEnemySpawnA;
                wy.Y = E.SampleFieldHeight(wy.X, wy.Z) + 0.08f;
                _weiYan.ResetActor(wy, -E.FieldSpawnHeading);
            }
        }
        else
        {
            _actor.ResetActor(C.Start, C.Heading);
            if (_weiYan != null && _actor != _weiYan) _weiYan.ResetActor(CompanionStart, C.Heading);
        }
        _environment?.Vision?.ResetExploration();
        UpdateCamera();
        RefreshEnvironmentUi();
    }

    // 同步左下角环境调控面板的显隐状态（暂停或打开成长面板时也即时生效）。
    private void SyncEnvironmentPanelVisibility()
    {
        if (_envPanel != null)
            _envPanel.Visible = _envExpanded && !_viewSoldiers && !_duel && !_armyMode && !_progressionOpen;
    }

    // 推进环境系统时钟、更新方案 A 战争阴影敌军显隐并刷新左下角地貌/视野摘要。
    private void AdvanceEnvironment(float elapsed)
    {
        if (_environment == null) return;
        _environment.Advance(elapsed, _actor);
        _inTerrainField = _actor != null && _actor.GlobalPosition.X >= E.FieldMinX - 0.5f;
        ApplySchemeAEnemyVisibility();

        SyncEnvironmentPanelVisibility();
        if (_envPanel != null && _envPanel.Visible)
            RefreshEnvironmentSummaryText();
    }

    // 方案 A 战争阴影敌军显隐规则：隐藏视野外未交战单位，但正在出招或进入交战/照明圈的敌将始终清晰可见。
    private void ApplySchemeAEnemyVisibility()
    {
        var vision = _environment?.Vision;
        if (vision == null) return;
        bool shadow = vision.IsShadowActive;
        Vector3 viewer = _actor?.GlobalPosition ?? Vector3.Zero;

        if (_soldiers != null)
        {
            foreach (var unit in _soldiers.Combatants)
            {
                if (unit == null || unit.IsDefeated) continue;
                bool hidden = shadow && !unit.Busy &&
                    unit.GlobalPosition.DistanceTo(viewer) > E.EnemyAlertRevealRange &&
                    !vision.IsWorldPointVisible(unit.GlobalPosition);
                unit.SetVisionHidden(hidden);
            }
        }

        UpdateGeneralVisionState(_weiYan, shadow, vision, viewer);
        UpdateGeneralVisionState(_zhaoYun, shadow, vision, viewer);
    }

    // 评估单个敌将的战争阴影显隐状态，确保起手蓄力或破防敌将永不被阴影遮挡。
    private void UpdateGeneralVisionState(CharacterActor general, bool shadow, BattlefieldVision vision, Vector3 viewer)
    {
        if (general == null || general == _actor || general.IsDefeated) return;
        bool telegraphing = general.IsActing || general.IsChargingHeavy || general.IsPostureBroken;
        bool hidden = shadow && !telegraphing &&
            general.GlobalPosition.DistanceTo(viewer) > E.EnemyAlertRevealRange &&
            !vision.IsWorldPointVisible(general.GlobalPosition);
        general.SetVisionHidden(hidden);
    }

    // 复位演武时同时还原火油桶与拒马机关状态。
    private void ResetEnvironmentProps() => _environment?.ResetField(resetEnvironment: false);

    // 拖动天气参数滑块时实时调节当前天气的雨滴密度、雾气浓度或雪花密度。
    private void OnEnvIntensityChanged(double value)
    {
        if (_syncingEnvIntensity || _environment == null) return;
        _environment.SetWeatherIntensity((float)value);
    }

    // 刷新环境调控条按钮文本、下拉项选中状态、天气强度参数栏与激活效果说明。
    private void RefreshEnvironmentUi()
    {
        if (_environment == null || _envPanel == null) return;
        if (_envTimePicker != null && _envTimePicker.Selected != (int)_environment.TimeOfDay)
            _envTimePicker.Select((int)_environment.TimeOfDay);
        if (_envBiomePicker != null && _envBiomePicker.Selected != (int)_environment.Biome)
            _envBiomePicker.Select((int)_environment.Biome);
        if (_envWeatherPicker != null && _envWeatherPicker.Selected != (int)_environment.Weather)
            _envWeatherPicker.Select((int)_environment.Weather);

        if (_envIntensityRow != null)
        {
            var weather = E.GetWeather(_environment.Weather);
            _envIntensityRow.Visible = weather.HasIntensityParam;
            if (weather.HasIntensityParam)
            {
                float intensity = _environment.WeatherIntensity;
                _envIntensityLabel.Text = Localization.Tr(weather.IntensityLabelKey);
                _syncingEnvIntensity = true;
                _envIntensitySlider.SetValueNoSignal(intensity);
                _syncingEnvIntensity = false;
                _envIntensityValueLabel.Text = Localization.Format(L.EnvIntensityPercentFormat, Mathf.RoundToInt(intensity * 100f));
            }
        }

        if (_envExpandButton != null)
            _envExpandButton.Text = Localization.Tr(_envExpanded ? L.EnvCollapseButton : L.EnvExpandButton);
        if (_envFieldButton != null)
            _envFieldButton.Text = Localization.Tr(_inTerrainField ? L.EnvReturnCourtyard : L.EnvGoTerrainField);

        RefreshEnvironmentSummaryText();
    }

    // 刷新左下角单行摘要与详细环境效果提示文字（含高地/谷底高度带与有效视野半径）。
    private void RefreshEnvironmentSummaryText()
    {
        if (_envSummaryLabel == null || _environment == null) return;
        var time = E.GetTime(_environment.TimeOfDay);
        var biome = E.GetBiome(_environment.Biome);
        var weather = E.GetWeather(_environment.Weather);
        ElevationZone elev = _environment.Vision?.ObserverElevation ?? ElevationZone.Flat;
        string elevKey = elev switch
        {
            ElevationZone.Highland => L.EnvElevationHighland,
            ElevationZone.Valley => L.EnvElevationValley,
            _ => L.EnvElevationFlat
        };
        _envSummaryLabel.Text = Localization.Format(L.EnvSummaryFormat,
            Localization.Tr(time.NameKey), Localization.Tr(biome.NameKey),
            Localization.Tr(weather.NameKey), Localization.Tr(elevKey));
        _envSummaryLabel.Modulate = elev switch
        {
            ElevationZone.Highland => E.EnvHighlandColor,
            ElevationZone.Valley => E.EnvValleyColor,
            _ => E.EnvAccent
        };

        if (_envEffectLabel == null || !_envExpanded) return;
        var notes = new List<string>();
        if (_environment.Vision is { IsShadowActive: true } v)
            notes.Add(Localization.Format(L.EnvEffectVision, v.EffectiveVisionRadius));
        else
            notes.Add(Localization.Tr(L.EnvEffectVisionFull));
        if (elev == ElevationZone.Highland) notes.Add(Localization.Tr(L.EnvEffectHighland));
        else if (elev == ElevationZone.Valley) notes.Add(Localization.Tr(L.EnvEffectValley));
        if (_environment.Weather == WeatherType.Rain) notes.Add(Localization.Tr(L.EnvEffectRain));
        else if (_environment.Weather == WeatherType.HeavyFog) notes.Add(Localization.Tr(L.EnvEffectFog));
        else if (_environment.Weather == WeatherType.Snowfall) notes.Add(Localization.Tr(L.EnvEffectSnowfall));
        if (_environment.Biome == TerrainBiome.Desert) notes.Add(Localization.Tr(L.EnvEffectDesert));
        else if (_environment.Biome == TerrainBiome.Snowfield) notes.Add(Localization.Tr(L.EnvEffectSnowfield));
        else if (_environment.Biome == TerrainBiome.Grassland) notes.Add(Localization.Tr(L.EnvEffectGrassland));
        _envEffectLabel.Text = string.Join(Localization.Tr(L.CourtyardStatusSeparator), notes);
    }

    // 切换语言后同步刷新环境调控下拉项、按钮与状态说明。
    private void RefreshLocalizedEnvironment()
    {
        PopulateEnvPickers();
        RefreshEnvironmentUi();
    }
}
