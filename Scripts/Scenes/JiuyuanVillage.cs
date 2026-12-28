using Godot;
using System;
using System.Linq;
using C = LvBuBiography.LvBuCourtyard;
using D = LvBuBiography.CharacterDefaults;
using I = LvBuBiography.LvBuHouseInteriorSettings;
using J = LvBuBiography.JiuyuanSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

// 九原（五原郡九原县）主场景控制器：管理室外村落与纯黑虚空吕布家一/二楼室内切换、前后门交互、爬楼梯上下楼及多语言界面。
public partial class JiuyuanVillage : Node3D
{
    private enum VillageStage
    {
        Exterior,
        LvBuHouse1F,
        LvBuHouse2F
    }

    private JiuyuanVillageBuilder _builder;
    private LvBuHouseInteriorBuilder _interiorBuilder;
    private Node3D _exteriorStage;
    private Node3D _house1FStage;
    private Node3D _house2FStage;
    private VillageStage _activeStage = VillageStage.Exterior;

    private CharacterActor _player;
    private BattleCameraRig _camera;
    private LightningSlash _slashFx;
    private SceneFadeOverlay _fadeOverlay;
    private WorldKeyPromptBadge _doorKeyBadge;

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
    private float _stairCooldown;
    private bool _overviewMode;
    private string _currentZoneKey = L.JiuyuanZoneLvBuFront;
    private Action _activeDoorAction;

    // 自动截图验证状态（仅在命令行携带 --capture-jiuyuan 时启用）
    private bool _captureMode;
    private int _captureFrame;
    private int _captureStep;

    // 初始化本地化、室外九原与吕布家一/二楼室内舞台、农家版吕布、斜俯镜头及交互界面。
    public override void _Ready()
    {
        Localization.EnsureInitialized();
        GetWindow().Title = Localization.Tr(L.JiuyuanWindowTitle);
        GetWindow().ContentScaleSize = J.WindowSize;
        GetWindow().Size = J.WindowSize;
        // 关闭正交俯视角下的自动网格降级（Mesh LOD），防止人物移动时高模屋瓦突然跳变变形。
        GetViewport().MeshLodThreshold = J.ViewportMeshLodThreshold;

        _builder = new JiuyuanVillageBuilder();
        _exteriorStage = _builder.Build();
        AddChild(_exteriorStage);

        _interiorBuilder = new LvBuHouseInteriorBuilder();
        _house1FStage = _interiorBuilder.BuildFirstFloor();
        _house2FStage = _interiorBuilder.BuildSecondFloor();

        BuildPlayer();
        BuildCamera();
        BuildInterface();

        _fadeOverlay = new SceneFadeOverlay { Name = "SceneFadeOverlay" };
        AddChild(_fadeOverlay);

        Localization.LanguageChanged += RefreshLocalizedUi;

        _captureMode = OS.GetCmdlineUserArgs().Contains(J.CaptureArg);
        if (_captureMode) PrepareCaptureStep(0);
    }

    // 场景离树时解除语言切换监听并释放未挂树的缓存室内/室外舞台。
    public override void _ExitTree()
    {
        Localization.LanguageChanged -= RefreshLocalizedUi;
        FreeIfDetached(_exteriorStage);
        FreeIfDetached(_house1FStage);
        FreeIfDetached(_house2FStage);
    }

    // 释放当前未挂载在场景树中的缓存舞台节点，防止场景切换时内存泄漏。
    private static void FreeIfDetached(Node node)
    {
        if (node != null && GodotObject.IsInstanceValid(node) && !node.IsInsideTree())
            node.QueueFree();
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

    // 创建左上角九原名牌、当前区域提示、多语言选择、底部操作条及门前交互提示胶囊。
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

        // 门上就近交互键帽 E（直接投影在可开门体上，靠近显示、远离自动消失）
        _doorKeyBadge = new WorldKeyPromptBadge { Name = "DoorKeyBadge" };
        _doorKeyBadge.BindCamera(_camera);
        root.AddChild(_doorKeyBadge);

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

    // 语言切换后同步刷新窗口标题、面板文案与交互提示条语言。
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
        _doorKeyBadge?.RefreshTheme();
        UpdateZoneLabel(force: true);
        UpdateDoorInteractionPrompt();
    }

    // 逐物理帧推进吕布移动、风动边旗、厨房炉火微光、楼梯上下楼判定、门前交互提示与相机跟随。
    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _clock += dt;
        if (_stairCooldown > 0f) _stairCooldown = Mathf.Max(0f, _stairCooldown - dt);

        if (_activeStage == VillageStage.Exterior)
        {
            foreach (var flag in _builder.AnimatedFlags)
                flag.SetShaderParameter(J.ParamWindTime, _clock);
        }
        else if (_activeStage == VillageStage.LvBuHouse1F && _interiorBuilder.HearthLight != null)
        {
            float flicker = Mathf.Sin(_clock * I.HearthFlickerSpeed) * 0.6f + Mathf.Sin(_clock * 13.7f) * 0.4f;
            _interiorBuilder.HearthLight.LightEnergy = I.HearthLightBaseEnergy + flicker * I.HearthFlickerAmplitude;
        }

        if (_captureMode)
        {
            AdvanceCaptureSequence();
            return;
        }

        if (_player?.Animator == null) return;

        bool transitioning = _fadeOverlay != null && _fadeOverlay.IsTransitioning;
        Vector2 axes = transitioning ? Vector2.Zero : ReadMoveAxes();
        Vector3 moveDir = _camera != null ? _camera.ProjectMoveDirection(axes) : Vector3.Zero;
        if (axes.LengthSquared() > 0f && _overviewMode)
            SetOverviewMode(false);

        bool sprinting = !transitioning && Input.IsPhysicalKeyPressed(Key.Shift);
        _player.Simulate(dt, moveDir, sprinting, 1f);

        _camera?.AdvanceShake(dt);

        Vector3 desiredFocus = ResolveCameraFocus();
        float lerpWeight = 1f - Mathf.Exp(-J.CameraFollowSharpness * dt);
        _smoothedFocus = _smoothedFocus.Lerp(desiredFocus, lerpWeight);
        ApplyCurrentCamera();

        UpdateZoneLabel(force: false);
        UpdateDoorInteractionPrompt();
        CheckStairTransitions();
    }

    // 根据当前处于室外还是室内计算平滑镜头目标焦点。
    private Vector3 ResolveCameraFocus()
    {
        if (_activeStage != VillageStage.Exterior)
            return I.IndoorCenterFocus.Lerp(_player.Position + J.PlayerFocusOffset, I.IndoorCameraFollowWeight);
        return _overviewMode ? J.OverviewFocus : _player.Position + J.PlayerFocusOffset;
    }

    // 检测玩家靠近吕布家室外或室内前后门时，直接在对应门体位置淡入显示 E 键帽，远离后自动消失。
    private void UpdateDoorInteractionPrompt()
    {
        _activeDoorAction = null;
        Vector3? badgeWorldPos = null;

        if (_captureMode || _player == null || (_fadeOverlay != null && _fadeOverlay.IsTransitioning))
        {
            _doorKeyBadge?.SetWorldTarget(null);
            return;
        }

        Vector2 p = new(_player.Position.X, _player.Position.Z);
        if (_activeStage == VillageStage.Exterior)
        {
            if (IsNearXZ(p, I.ExteriorFrontInteractPos, I.DoorInteractRadius))
            {
                badgeWorldPos = I.ExteriorFrontBadgePos;
                _activeDoorAction = () => RequestStageTransition(VillageStage.LvBuHouse1F, I.Floor1FrontSpawn, I.Floor1FrontSpawnHeading);
            }
            else if (IsNearXZ(p, I.ExteriorBackInteractPos, I.DoorInteractRadius))
            {
                badgeWorldPos = I.ExteriorBackBadgePos;
                _activeDoorAction = () => RequestStageTransition(VillageStage.LvBuHouse1F, I.Floor1BackSpawn, I.Floor1BackSpawnHeading);
            }
        }
        else if (_activeStage == VillageStage.LvBuHouse1F && _player.Position.Y < 0.7f)
        {
            if (IsNearXZ(p, I.Floor1FrontInteractPos, I.DoorInteractRadius))
            {
                badgeWorldPos = I.Floor1FrontBadgePos;
                _activeDoorAction = () => RequestStageTransition(VillageStage.Exterior, I.ExteriorFrontExitSpawn, I.ExteriorFrontExitHeading);
            }
            else if (IsNearXZ(p, I.Floor1BackInteractPos, I.DoorInteractRadius))
            {
                badgeWorldPos = I.Floor1BackBadgePos;
                _activeDoorAction = () => RequestStageTransition(VillageStage.Exterior, I.ExteriorBackExitSpawn, I.ExteriorBackExitHeading);
            }
        }

        _doorKeyBadge?.SetWorldTarget(badgeWorldPos, I.InteractKeyLabel);
    }

    // 检测吕布沿木楼梯走至一楼顶端或二楼下行楼梯井时自动淡黑切换上下楼。
    private void CheckStairTransitions()
    {
        if (_stairCooldown > 0f || _player == null || (_fadeOverlay != null && _fadeOverlay.IsTransitioning))
            return;

        Vector2 p = new(_player.Position.X, _player.Position.Z);
        if (_activeStage == VillageStage.LvBuHouse1F
            && _player.Position.Y >= I.Floor1StairUpMinY
            && I.Floor1StairUpTriggerXZ.HasPoint(p))
        {
            RequestStageTransition(VillageStage.LvBuHouse2F, I.Floor2ArriveSpawn, I.Floor2ArriveHeading);
        }
        else if (_activeStage == VillageStage.LvBuHouse2F
            && _player.Position.Y <= I.Floor2StairDownMaxY
            && I.Floor2StairDownTriggerXZ.HasPoint(p))
        {
            RequestStageTransition(VillageStage.LvBuHouse1F, I.Floor1StairReturnSpawn, I.Floor1StairReturnHeading);
        }
    }

    // 发起带平滑纯黑渐变遮罩的室外/一楼/二楼舞台切换。
    private void RequestStageTransition(VillageStage targetStage, Vector3 spawnPos, float heading)
    {
        if (_fadeOverlay == null)
        {
            SwitchStageImmediate(targetStage, spawnPos, heading);
            return;
        }
        _doorKeyBadge?.SetWorldTarget(null, immediate: true);
        _fadeOverlay.BeginTransition(
            () => SwitchStageImmediate(targetStage, spawnPos, heading),
            I.FadeOutSeconds, I.FadeHoldSeconds, I.FadeInSeconds);
    }

    // 立即卸载原舞台并挂载目标舞台（室外或纯黑虚空一/二楼），同步重置吕布位置与镜头参数。
    private void SwitchStageImmediate(VillageStage targetStage, Vector3 spawnPos, float heading)
    {
        Node3D currentNode = GetStageNode(_activeStage);
        Node3D targetNode = GetStageNode(targetStage);
        if (currentNode != targetNode)
        {
            if (currentNode != null && currentNode.IsInsideTree())
                RemoveChild(currentNode);
            if (targetNode != null && !targetNode.IsInsideTree())
                AddChild(targetNode);
        }

        _activeStage = targetStage;
        _stairCooldown = I.StairTriggerCooldownSeconds;

        bool indoors = targetStage != VillageStage.Exterior;
        if (indoors)
        {
            _overviewMode = false;
            _cameraYaw = I.IndoorCameraYaw;
            _cameraZoom = I.IndoorDefaultZoom;
            if (_overviewButton != null)
                _overviewButton.Text = Localization.Tr(L.JiuyuanBtnOverview);
        }
        else
        {
            _cameraYaw = J.CameraYaw;
            _cameraZoom = J.DefaultZoom;
        }

        _player?.ResetActor(spawnPos, heading);
        _smoothedFocus = ResolveCameraFocus();
        ApplyCurrentCamera();
        UpdateZoneLabel(force: true);
        UpdateDoorInteractionPrompt();
    }

    // 返回对应场景阶段的根舞台节点。
    private Node3D GetStageNode(VillageStage stage) => stage switch
    {
        VillageStage.LvBuHouse1F => _house1FStage,
        VillageStage.LvBuHouse2F => _house2FStage,
        _ => _exteriorStage
    };

    // 判断二维水平位置是否位于目标交互点半径内。
    private static bool IsNearXZ(Vector2 posXZ, Vector3 target, float radius)
    {
        return posXZ.DistanceTo(new Vector2(target.X, target.Z)) <= radius;
    }

    // 处理按键与鼠标滚轮缩放、门交互 E、攻击、闪避、全景俯瞰、旋转及演武场切换。
    public override void _UnhandledInput(InputEvent input)
    {
        if (_captureMode || (_fadeOverlay != null && _fadeOverlay.IsTransitioning)) return;

        bool indoors = _activeStage != VillageStage.Exterior;
        float minZoom = indoors ? I.IndoorMinZoom : J.MinZoom;
        float maxZoom = indoors ? I.IndoorMaxZoom : J.MaxZoom;

        if (input is InputEventMouseButton mouse && mouse.Pressed)
        {
            if (mouse.ButtonIndex == MouseButton.WheelUp)
            {
                _cameraZoom = Mathf.Clamp(_cameraZoom - J.ZoomStep, minZoom, maxZoom);
                if (_overviewMode && _cameraZoom < J.OverviewZoom - 2f) SetOverviewMode(false);
                ApplyCurrentCamera();
                return;
            }
            if (mouse.ButtonIndex == MouseButton.WheelDown)
            {
                _cameraZoom = Mathf.Clamp(_cameraZoom + J.ZoomStep, minZoom, maxZoom);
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
            if (key.PhysicalKeycode == I.InteractKey && _activeDoorAction != null) { _activeDoorAction.Invoke(); return; }
            if (key.PhysicalKeycode == J.BasicAttackKey) { TriggerBasicSlash(); return; }
            if (key.PhysicalKeycode == J.ThunderSkillKey) { TriggerThunderSlash(); return; }
            if (key.PhysicalKeycode == J.DodgeKey) { TriggerDodge(); return; }
            if (key.PhysicalKeycode == J.OverviewToggleKey && !indoors) { ToggleOverviewMode(); return; }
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

    // 切换跟随吕布视角与九原全景俯瞰视角（仅在室外村落生效）。
    private void ToggleOverviewMode()
    {
        if (_activeStage != VillageStage.Exterior) return;
        SetOverviewMode(!_overviewMode);
    }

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

    // 将斜俯视角镜头顺时针旋转九十度以便多角度观察村落或室内布局。
    private void OrbitCameraQuarterTurn()
    {
        _cameraYaw = (_cameraYaw + J.CameraQuarterTurn) % 360f;
        ApplyCurrentCamera();
    }

    // 将吕布复位回室外吕布家大门前并恢复默认跟随镜头（室内按下亦可一键回到室外家门口）。
    private void ResetPlayerHome()
    {
        if (_activeStage != VillageStage.Exterior)
        {
            RequestStageTransition(VillageStage.Exterior, J.PlayerSpawn, J.PlayerSpawnHeading);
            return;
        }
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
        _camera.PitchDegrees = _activeStage != VillageStage.Exterior
            ? I.IndoorCameraPitch
            : (_overviewMode ? J.OverviewPitch : J.CameraPitch);
        _camera.Zoom = _cameraZoom;
        _camera.ApplyFocus(_smoothedFocus);
    }

    // 根据吕布当前所处室外/一楼/二楼坐标判断分区并刷新左上角位置提示。
    private void UpdateZoneLabel(bool force)
    {
        if (_player == null || _zoneLabel == null) return;
        Vector2 p = new(_player.Position.X, _player.Position.Z);
        string nextKey;

        if (_activeStage == VillageStage.LvBuHouse1F)
        {
            if (I.Floor1ZoneStorage.HasPoint(p)) nextKey = L.JiuyuanZoneLvBu1FStorage;
            else if (I.Floor1ZoneKitchen.HasPoint(p)) nextKey = L.JiuyuanZoneLvBu1FKitchen;
            else nextKey = L.JiuyuanZoneLvBu1F;
        }
        else if (_activeStage == VillageStage.LvBuHouse2F)
        {
            if (I.Floor2ZoneLvBuRoom.HasPoint(p)) nextKey = L.JiuyuanZoneLvBu2FLvBuRoom;
            else if (I.Floor2ZoneParentsRoom.HasPoint(p)) nextKey = L.JiuyuanZoneLvBu2FParentsRoom;
            else if (I.Floor2ZoneLadyRoom.HasPoint(p)) nextKey = L.JiuyuanZoneLvBu2FLadyRoom;
            else nextKey = L.JiuyuanZoneLvBu2FHall;
        }
        else
        {
            nextKey = L.JiuyuanZoneVillage;
            if (J.ZoneLvBuBackyard.HasPoint(p)) nextKey = L.JiuyuanZoneLvBuBackyard;
            else if (J.ZoneLvBuFront.HasPoint(p)) nextKey = L.JiuyuanZoneLvBuFront;
            else if (J.ZoneGaoShun.HasPoint(p)) nextKey = L.JiuyuanZoneGaoShun;
            else if (J.ZoneDiaochan.HasPoint(p)) nextKey = L.JiuyuanZoneDiaochan;
            else if (J.ZoneOutpost.HasPoint(p)) nextKey = L.JiuyuanZoneOutpost;
            else if (J.ZoneCentralWell.HasPoint(p)) nextKey = L.JiuyuanZoneWell;
        }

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

    // 配置自动视觉验证的 7 组机位（含室外吕布家前后门、纯黑虚空一楼、纯黑虚空二楼），供 --capture-jiuyuan 输出至 Build/Jiuyuan。
    private void PrepareCaptureStep(int step)
    {
        _captureStep = step;
        _captureFrame = 0;
        _fadeOverlay?.SetAlpha(0f);

        switch (step)
        {
            case 0: // 全景对照概念图视角
                SwitchStageImmediate(VillageStage.Exterior, J.PlayerSpawn, J.PlayerSpawnHeading);
                _overviewMode = true;
                _cameraYaw = J.OverviewYaw;
                _cameraZoom = J.CaptureOverviewZoom;
                _smoothedFocus = J.CaptureOverviewFocus;
                break;
            case 1: // 吕布家门前与宽敞前院/大樟树近景
                _overviewMode = false;
                _cameraYaw = J.CameraYaw;
                _cameraZoom = J.CaptureLvBuHomeZoom;
                _smoothedFocus = J.CaptureLvBuHomeFocus;
                break;
            case 2: // 吕布家翻倍宽敞后院
                _overviewMode = false;
                _cameraYaw = J.CameraYaw;
                _cameraZoom = J.CaptureBackyardZoom;
                _smoothedFocus = J.CaptureBackyardFocus;
                break;
            case 3: // 貂蝉家正南大门、三棵不同古桃树与东南哨口
                _overviewMode = false;
                _cameraYaw = J.CameraYaw;
                _cameraZoom = J.CaptureDiaochanZoom;
                _smoothedFocus = J.CaptureDiaochanFocus;
                break;
            case 4: // 吕布家室外前门与后门特写（验证接近门时 E 键帽直接显示在门体正中）
                _player?.ResetActor(I.ExteriorFrontExitSpawn, Mathf.Pi);
                _overviewMode = false;
                _cameraYaw = J.CameraYaw;
                _cameraZoom = I.CaptureDoorsZoom;
                _smoothedFocus = I.CaptureDoorsFocus;
                ApplyCurrentCamera();
                _doorKeyBadge?.SetWorldTarget(I.ExteriorFrontBadgePos, I.InteractKeyLabel, immediate: true);
                return;
            case 5: // 纯黑虚空 · 吕布家一楼（远离门时 E 键自动隐藏，展示完整 1:1 概念图布局）
                SwitchStageImmediate(VillageStage.LvBuHouse1F, new Vector3(-0.35f, 0.04f, 1.85f), Mathf.Pi * 0.85f);
                _cameraYaw = I.IndoorCameraYaw;
                _cameraZoom = I.CaptureFloor1Zoom;
                _smoothedFocus = I.CaptureFloor1Focus;
                _doorKeyBadge?.SetWorldTarget(null, immediate: true);
                break;
            case 6: // 纯黑虚空 · 吕布家二楼（三间卧室、南廊木护墙与细木格窗、左下下楼楼梯井）
                SwitchStageImmediate(VillageStage.LvBuHouse2F, new Vector3(-2.45f, 0.04f, 2.65f), Mathf.Pi * 0.72f);
                _cameraYaw = I.IndoorCameraYaw;
                _cameraZoom = I.CaptureFloor2Zoom;
                _smoothedFocus = I.CaptureFloor2Focus;
                _doorKeyBadge?.SetWorldTarget(null, immediate: true);
                break;
        }
        ApplyCurrentCamera();
    }

    // 等待渲染帧稳定后保存验证截图并在七张机位拍完后自动退出。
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
            3 => J.CaptureDiaochanGateFile,
            4 => I.CaptureDoorsFile,
            5 => I.CaptureFloor1File,
            _ => I.CaptureFloor2File
        };
        string path = System.IO.Path.Combine(dir, file);
        GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print(J.CaptureLogPrefix + path);

        if (_captureStep < 6) PrepareCaptureStep(_captureStep + 1);
        else GetTree().Quit();
    }
}
