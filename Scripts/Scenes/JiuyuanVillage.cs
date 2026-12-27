using Godot;
using System;
using System.Linq;
using C = LvBuBiography.LvBuCourtyard;
using D = LvBuBiography.CharacterDefaults;
using J = LvBuBiography.JiuyuanSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

// 九原（五原郡九原县）主场景控制器：生成农家版吕布、斜俯视角镜头、后院练武交互、多语言轻量界面与演武场跳转入口。
public partial class JiuyuanVillage : Node3D
{
    private JiuyuanVillageBuilder _builder;
    private CharacterActor _player;
    private BattleCameraRig _camera;
    private LightningSlash _slashFx;

    private Label _titleLabel;
    private Label _subtitleLabel;
    private Label _zoneLabel;
    private Label _helpLabel;
    private OptionButton _languagePicker;
    private Button _overviewButton;
    private Button _orbitButton;
    private Button _resetButton;
    private Button _arenaButton;

    private Vector3 _smoothedFocus;
    private float _cameraYaw = J.CameraYaw;
    private float _cameraZoom = J.DefaultZoom;
    private float _clock;
    private bool _overviewMode;
    private string _currentZoneKey = L.JiuyuanZoneLvBuFront;

    // 自动截图验证状态（仅在命令行携带 --capture-jiuyuan 时启用）
    private bool _captureMode;
    private int _captureFrame;
    private int _captureStep;

    // 初始化本地化、九原三维聚落、农家版吕布、斜俯视角镜头及轻量操作界面。
    public override void _Ready()
    {
        Localization.EnsureInitialized();
        GetWindow().Title = Localization.Tr(L.JiuyuanWindowTitle);
        GetWindow().ContentScaleSize = J.WindowSize;
        GetWindow().Size = J.WindowSize;
        // 关闭正交俯视角下的自动网格降级（Mesh LOD），防止人物移动时高模屋瓦突然跳变变形。
        GetViewport().MeshLodThreshold = J.ViewportMeshLodThreshold;

        _builder = new JiuyuanVillageBuilder();
        AddChild(_builder.Build());

        BuildPlayer();
        BuildCamera();
        BuildInterface();

        Localization.LanguageChanged += RefreshLocalizedUi;

        _captureMode = OS.GetCmdlineUserArgs().Contains(J.CaptureArg);
        if (_captureMode) PrepareCaptureStep(0);
    }

    // 场景离树时解除语言切换监听。
    public override void _ExitTree()
    {
        Localization.LanguageChanged -= RefreshLocalizedUi;
    }

    // 生成农家版吕布出生在吕布家门前并挂载刀光雷霆反馈。
    private void BuildPlayer()
    {
        _slashFx = new LightningSlash();
        AddChild(_slashFx);

        _player = GD.Load<PackedScene>(D.BaseScene).Instantiate<CharacterActor>();
        _player.Definition = GD.Load<CharacterDefinition>(J.FarmerCharacterPath);
        _player.Position = J.PlayerSpawn;
        AddChild(_player);
        _player.SetHeading(J.PlayerSpawnHeading);

        _player.TrailSampled += (inner, tip) => _slashFx.AddTrail(inner, tip);
        _player.SkillImpacted += (skill, point) =>
        {
            _slashFx.Strike(point, skill.Lightning, skill.ShowImpactRing);
            if (skill.Lightning) _camera?.TriggerHitShake();
        };
        _player.HitLanded += hit =>
        {
            if (hit.Weight == ImpactWeight.Heavy) _camera?.TriggerHitShake();
        };
    }

    // 创建通用正交斜俯视角摄像机组件并对齐到吕布出生点。
    private void BuildCamera()
    {
        _camera = new BattleCameraRig
        {
            YawDegrees = _cameraYaw,
            PitchDegrees = J.CameraPitch,
            Zoom = _cameraZoom,
            Distance = J.CameraDistance
        };
        AddChild(_camera);
        _camera.Near = J.CameraNear;
        _camera.Far = J.CameraFar;

        _smoothedFocus = J.PlayerSpawn + J.PlayerFocusOffset;
        ApplyCurrentCamera();
    }

    // 创建左上角九原名牌、当前区域提示、多语言选择与底部简洁操控条。
    private void BuildInterface()
    {
        var canvas = new CanvasLayer { Name = "JiuyuanHud" };
        AddChild(canvas);

        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        canvas.AddChild(root);
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        // 左上角标题与位置牌
        var topPanel = new PanelContainer
        {
            Position = J.TitlePanelPos,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        topPanel.AddThemeStyleboxOverride(C.PanelStyle, CreatePanelStyle());
        root.AddChild(topPanel);

        var topCol = new VBoxContainer();
        topCol.AddThemeConstantOverride(C.Separation, J.RowGap);
        topPanel.AddChild(topCol);

        var headerRow = new HBoxContainer();
        headerRow.AddThemeConstantOverride(C.Separation, J.ButtonGap);
        topCol.AddChild(headerRow);

        _titleLabel = new Label
        {
            Text = Localization.Tr(L.JiuyuanTitle),
            Theme = Localization.CreateTheme(J.TitleFontSize),
            Modulate = J.HudTitleColor,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        headerRow.AddChild(_titleLabel);

        _languagePicker = Localization.CreateLanguagePicker(J.HelpFontSize);
        headerRow.AddChild(_languagePicker);

        _subtitleLabel = new Label
        {
            Text = Localization.Tr(L.JiuyuanSubtitle),
            Theme = Localization.CreateTheme(J.BodyFontSize),
            Modulate = J.HudSubColor
        };
        topCol.AddChild(_subtitleLabel);

        _zoneLabel = new Label
        {
            Theme = Localization.CreateTheme(J.BodyFontSize),
            Modulate = J.HudZoneColor
        };
        topCol.AddChild(_zoneLabel);

        // 底部简洁按钮与按键提示栏
        var bottomPanel = new PanelContainer();
        bottomPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        bottomPanel.OffsetLeft = J.SideMargin;
        bottomPanel.OffsetRight = -J.SideMargin;
        bottomPanel.OffsetTop = -84f;
        bottomPanel.OffsetBottom = -J.BottomMargin;
        bottomPanel.AddThemeStyleboxOverride(C.PanelStyle, CreatePanelStyle());
        root.AddChild(bottomPanel);

        var bottomCol = new VBoxContainer();
        bottomCol.AddThemeConstantOverride(C.Separation, J.RowGap);
        bottomPanel.AddChild(bottomCol);

        var btnRow = new HBoxContainer();
        btnRow.AddThemeConstantOverride(C.Separation, J.ButtonGap);
        bottomCol.AddChild(btnRow);

        _overviewButton = AddHudButton(btnRow, Localization.Tr(L.JiuyuanBtnOverview), ToggleOverviewMode);
        _orbitButton = AddHudButton(btnRow, Localization.Tr(L.JiuyuanBtnOrbit), OrbitCameraQuarterTurn);
        _resetButton = AddHudButton(btnRow, Localization.Tr(L.JiuyuanBtnReset), ResetPlayerHome);
        _arenaButton = AddHudButton(btnRow, Localization.Tr(L.JiuyuanBtnArena), SwitchToArenaScene);

        _helpLabel = new Label
        {
            Text = Localization.Tr(L.JiuyuanHelp),
            Theme = Localization.CreateTheme(J.HelpFontSize),
            Modulate = J.HudHelpColor
        };
        bottomCol.AddChild(_helpLabel);

        UpdateZoneLabel(force: true);
    }

    // 创建统一样式的古卷暗金风格面板边框样式盒。
    private static StyleBoxFlat CreatePanelStyle() => new()
    {
        BgColor = J.HudPanelBg,
        BorderColor = J.HudBorderColor,
        BorderWidthLeft = 1,
        BorderWidthTop = 1,
        BorderWidthRight = 1,
        BorderWidthBottom = 1,
        CornerRadiusTopLeft = J.CornerRadius,
        CornerRadiusTopRight = J.CornerRadius,
        CornerRadiusBottomLeft = J.CornerRadius,
        CornerRadiusBottomRight = J.CornerRadius,
        ContentMarginLeft = J.PanelPadX,
        ContentMarginRight = J.PanelPadX,
        ContentMarginTop = J.PanelPadY,
        ContentMarginBottom = J.PanelPadY
    };

    // 在按钮栏中创建统一样式按钮并绑定点击回调。
    private static Button AddHudButton(BoxContainer row, string text, Action callback)
    {
        var button = new Button
        {
            Text = text,
            Theme = Localization.CreateTheme(J.BodyFontSize),
            CustomMinimumSize = J.ButtonMinSize,
            FocusMode = Control.FocusModeEnum.None
        };
        button.Pressed += callback;
        row.AddChild(button);
        return button;
    }

    // 语言切换后同步刷新窗口标题与界面面板文案。
    private void RefreshLocalizedUi()
    {
        GetWindow().Title = Localization.Tr(L.JiuyuanWindowTitle);
        Localization.SyncLanguagePicker(_languagePicker);
        _titleLabel.Text = Localization.Tr(L.JiuyuanTitle);
        _subtitleLabel.Text = Localization.Tr(L.JiuyuanSubtitle);
        _overviewButton.Text = Localization.Tr(_overviewMode ? L.JiuyuanBtnFollow : L.JiuyuanBtnOverview);
        _orbitButton.Text = Localization.Tr(L.JiuyuanBtnOrbit);
        _resetButton.Text = Localization.Tr(L.JiuyuanBtnReset);
        _arenaButton.Text = Localization.Tr(L.JiuyuanBtnArena);
        _helpLabel.Text = Localization.Tr(L.JiuyuanHelp);
        UpdateZoneLabel(force: true);
    }

    // 逐物理帧推进吕布移动、风动边旗、震屏、平滑相机跟随与当前区域提示。
    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _clock += dt;
        foreach (var flag in _builder.AnimatedFlags)
            flag.SetShaderParameter(J.ParamWindTime, _clock);

        if (_captureMode)
        {
            AdvanceCaptureSequence();
            return;
        }

        if (_player?.Animator == null) return;

        Vector2 axes = ReadMoveAxes();
        Vector3 moveDir = _camera != null ? _camera.ProjectMoveDirection(axes) : Vector3.Zero;
        if (axes.LengthSquared() > 0f && _overviewMode)
            SetOverviewMode(false);

        bool sprinting = Input.IsPhysicalKeyPressed(Key.Shift);
        _player.Simulate(dt, moveDir, sprinting, 1f);

        _camera?.AdvanceShake(dt);

        Vector3 desiredFocus = _overviewMode
            ? J.OverviewFocus
            : _player.Position + J.PlayerFocusOffset;
        float lerpWeight = 1f - Mathf.Exp(-J.CameraFollowSharpness * dt);
        _smoothedFocus = _smoothedFocus.Lerp(desiredFocus, lerpWeight);
        ApplyCurrentCamera();

        UpdateZoneLabel(force: false);
    }

    // 处理按键与鼠标滚轮缩放、攻击、闪避、全景俯瞰、旋转及演武场切换。
    public override void _UnhandledInput(InputEvent input)
    {
        if (_captureMode) return;

        if (input is InputEventMouseButton mouse && mouse.Pressed)
        {
            if (mouse.ButtonIndex == MouseButton.WheelUp)
            {
                _cameraZoom = Mathf.Clamp(_cameraZoom - J.ZoomStep, J.MinZoom, J.MaxZoom);
                if (_overviewMode && _cameraZoom < J.OverviewZoom - 2f) SetOverviewMode(false);
                ApplyCurrentCamera();
                return;
            }
            if (mouse.ButtonIndex == MouseButton.WheelDown)
            {
                _cameraZoom = Mathf.Clamp(_cameraZoom + J.ZoomStep, J.MinZoom, J.MaxZoom);
                ApplyCurrentCamera();
                return;
            }
            if (mouse.ButtonIndex == MouseButton.Left)
            {
                TriggerBasicSlash();
                return;
            }
        }

        if (input is InputEventKey key && key.Pressed && !key.Echo)
        {
            if (key.PhysicalKeycode == J.BasicAttackKey) { TriggerBasicSlash(); return; }
            if (key.PhysicalKeycode == J.ThunderSkillKey) { TriggerThunderSlash(); return; }
            if (key.PhysicalKeycode == J.DodgeKey) { TriggerDodge(); return; }
            if (key.PhysicalKeycode == J.OverviewToggleKey) { ToggleOverviewMode(); return; }
            if (key.PhysicalKeycode == J.OrbitCameraKey) { OrbitCameraQuarterTurn(); return; }
            if (key.PhysicalKeycode == J.ResetPositionKey) { ResetPlayerHome(); return; }
            if (key.PhysicalKeycode == J.SkinToggleKey) { ToggleFarmerOutfit(); return; }
            if (key.PhysicalKeycode == J.ArenaSwitchKey) { SwitchToArenaScene(); return; }
            if (key.PhysicalKeycode == Key.Escape) GetTree().Quit();
        }
    }

    // 触发农家版吕布朴刀普攻，方便在后院直接劈砍练武木桩。
    private void TriggerBasicSlash()
    {
        if (_player == null) return;
        if (_player.Definition.BasicCombo.Count > 0) _player.TryUseBasicAttack();
        else if (_player.Definition.Skills.Count > 0) _player.TryUseSkill(_player.Definition.Skills[0].Id);
    }

    // 触发农家版吕布雷霆斩技能。
    private void TriggerThunderSlash()
    {
        if (_player == null) return;
        if (!string.IsNullOrEmpty(_player.ActiveSpecialSkillId))
            _player.TryUseSkill(_player.ActiveSpecialSkillId);
        else if (_player.Definition.Skills.Count > 1)
            _player.TryUseSkill(_player.Definition.Skills[1].Id);
    }

    // 朝当前输入方向触发闪避步法。
    private void TriggerDodge()
    {
        if (_player == null || _camera == null) return;
        _player.TryDodge(_camera.ProjectMoveDirection(ReadMoveAxes()));
    }

    // 切换跟随吕布视角与九原全景俯瞰视角。
    private void ToggleOverviewMode() => SetOverviewMode(!_overviewMode);

    // 设置全景俯瞰或跟随模式并同步按钮文字与焦距。
    private void SetOverviewMode(bool enabled)
    {
        _overviewMode = enabled;
        _cameraZoom = enabled ? J.OverviewZoom : J.DefaultZoom;
        if (enabled) _cameraYaw = J.OverviewYaw;
        if (_overviewButton != null)
            _overviewButton.Text = Localization.Tr(_overviewMode ? L.JiuyuanBtnFollow : L.JiuyuanBtnOverview);
        ApplyCurrentCamera();
    }

    // 将斜俯视角镜头顺时针旋转九十度以便多角度观察村落。
    private void OrbitCameraQuarterTurn()
    {
        _cameraYaw = (_cameraYaw + J.CameraQuarterTurn) % 360f;
        ApplyCurrentCamera();
    }

    // 将吕布复位回吕布家大门前并恢复默认跟随镜头。
    private void ResetPlayerHome()
    {
        _player?.ResetActor(J.PlayerSpawn, J.PlayerSpawnHeading);
        _cameraYaw = J.CameraYaw;
        SetOverviewMode(false);
        _smoothedFocus = J.PlayerSpawn + J.PlayerFocusOffset;
        ApplyCurrentCamera();
        UpdateZoneLabel(force: true);
    }

    // 切换吕布农家装与底模展示状态。
    private void ToggleFarmerOutfit()
    {
        if (_player?.Definition?.DefaultSkin == null) return;
        _player.EquipSkin(_player.EquippedSkin == null ? _player.Definition.DefaultSkin : null);
    }

    // 保留并随时跳转至原有三维演武场场景。
    private void SwitchToArenaScene()
    {
        GetTree().ChangeSceneToFile(J.ArenaScenePath);
    }

    // 应用当前偏航角、俯角、缩放与焦点到正交摄像机组件。
    private void ApplyCurrentCamera()
    {
        if (_camera == null) return;
        _camera.YawDegrees = _cameraYaw;
        _camera.PitchDegrees = _overviewMode ? J.OverviewPitch : J.CameraPitch;
        _camera.Zoom = _cameraZoom;
        _camera.ApplyFocus(_smoothedFocus);
    }

    // 根据吕布当前坐标判断所处九原分区并刷新左上角位置提示。
    private void UpdateZoneLabel(bool force)
    {
        if (_player == null || _zoneLabel == null) return;
        Vector2 p = new(_player.Position.X, _player.Position.Z);
        string nextKey = L.JiuyuanZoneVillage;
        if (J.ZoneLvBuBackyard.HasPoint(p)) nextKey = L.JiuyuanZoneLvBuBackyard;
        else if (J.ZoneLvBuFront.HasPoint(p)) nextKey = L.JiuyuanZoneLvBuFront;
        else if (J.ZoneGaoShun.HasPoint(p)) nextKey = L.JiuyuanZoneGaoShun;
        else if (J.ZoneDiaochan.HasPoint(p)) nextKey = L.JiuyuanZoneDiaochan;
        else if (J.ZoneOutpost.HasPoint(p)) nextKey = L.JiuyuanZoneOutpost;
        else if (J.ZoneCentralWell.HasPoint(p)) nextKey = L.JiuyuanZoneWell;

        if (!force && nextKey == _currentZoneKey) return;
        _currentZoneKey = nextKey;
        _zoneLabel.Text = Localization.Format(L.JiuyuanZoneFormat, Localization.Tr(nextKey));
    }

    // 读取 WASD 与方向键组成二维水平移动轴。
    private static Vector2 ReadMoveAxes()
    {
        bool right = Input.IsPhysicalKeyPressed(Key.D) || Input.IsPhysicalKeyPressed(Key.Right);
        bool left = Input.IsPhysicalKeyPressed(Key.A) || Input.IsPhysicalKeyPressed(Key.Left);
        bool down = Input.IsPhysicalKeyPressed(Key.S) || Input.IsPhysicalKeyPressed(Key.Down);
        bool up = Input.IsPhysicalKeyPressed(Key.W) || Input.IsPhysicalKeyPressed(Key.Up);
        return new Vector2((right ? 1 : 0) - (left ? 1 : 0), (down ? 1 : 0) - (up ? 1 : 0));
    }

    // 配置自动视觉验证的各机位角度，供 --capture-jiuyuan 依次输出截图至 Build/Jiuyuan。
    private void PrepareCaptureStep(int step)
    {
        _captureStep = step;
        _captureFrame = 0;
        switch (step)
        {
            case 0: // 全景对照概念图视角（L 形吕布大院 + 貂蝉正南大门 + 古樟树/古桃树）
                _overviewMode = true;
                _cameraYaw = J.OverviewYaw;
                _cameraZoom = 55.0f;
                _smoothedFocus = new Vector3(1.5f, 0.6f, 2.0f);
                break;
            case 1: // 吕布家门前与宽敞前院/大樟树近景
                _overviewMode = false;
                _cameraYaw = J.CameraYaw;
                _cameraZoom = 22.0f;
                _smoothedFocus = new Vector3(-11.0f, 1.3f, 2.8f);
                break;
            case 2: // 吕布家宽敞后院（马棚贴北墙、枣红马踏干土、池塘居东角、木桩与兵器架居中）
                _overviewMode = false;
                _cameraYaw = J.CameraYaw;
                _cameraZoom = 25.0f;
                _smoothedFocus = new Vector3(1.8f, 0.9f, -10.0f);
                break;
            case 3: // 貂蝉家正南大门、三棵真实古桃树与村心古樟树/东南哨口
                _overviewMode = false;
                _cameraYaw = J.CameraYaw;
                _cameraZoom = 28.0f;
                _smoothedFocus = new Vector3(21.5f, 0.8f, 4.5f);
                break;
        }
        ApplyCurrentCamera();
    }

    // 等待渲染帧稳定后保存验证截图并在四张机位拍完后自动退出。
    private void AdvanceCaptureSequence()
    {
        _captureFrame++;
        if (_captureFrame < J.CaptureWarmupFrames) return;

        string dir = ProjectSettings.GlobalizePath(J.CaptureOutputDir);
        System.IO.Directory.CreateDirectory(dir);
        string file = _captureStep switch
        {
            0 => J.CaptureOverviewFile,
            1 => J.CaptureLvBuHomeFile,
            2 => J.CaptureBackyardFile,
            _ => J.CaptureDiaochanGateFile
        };
        string path = System.IO.Path.Combine(dir, file);
        GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print(J.CaptureLogPrefix + path);

        if (_captureStep < 3) PrepareCaptureStep(_captureStep + 1);
        else GetTree().Quit();
    }
}
