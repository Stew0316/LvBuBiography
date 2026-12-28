using Godot;
using C = LvBuBiography.LvBuCourtyard;
using I = LvBuBiography.LvBuHouseInteriorSettings;

namespace LvBuBiography;

// 通用世界挂点交互键帽组件：将按键标识（如门上的 E）直接投影显示在可交互物件上，靠近淡入、远离自动消失。
public partial class WorldKeyPromptBadge : Control
{
    private PanelContainer _keycapPanel;
    private Label _keyLabel;
    private float _visibilityAlpha;
    private Vector3 _targetWorldPos;
    private bool _hasTarget;
    private Camera3D _camera;

    // 构建古铜暗金描边键帽样式，默认完全透明隐藏。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = I.KeyBadgeSize;
        PivotOffset = I.KeyBadgeSize * 0.5f;

        _keycapPanel = new PanelContainer
        {
            MouseFilter = MouseFilterEnum.Ignore,
            CustomMinimumSize = I.KeyBadgeSize
        };
        _keycapPanel.AddThemeStyleboxOverride(C.PanelStyle, new StyleBoxFlat
        {
            BgColor = I.PromptBgColor,
            BorderColor = I.PromptBorderColor,
            BorderWidthLeft = 2,
            BorderWidthTop = 2,
            BorderWidthRight = 2,
            BorderWidthBottom = 3,
            CornerRadiusTopLeft = 7,
            CornerRadiusTopRight = 7,
            CornerRadiusBottomLeft = 7,
            CornerRadiusBottomRight = 7,
            ShadowColor = new Color(0f, 0f, 0f, 0.55f),
            ShadowSize = 6
        });
        AddChild(_keycapPanel);

        _keyLabel = new Label
        {
            Text = I.InteractKeyLabel,
            Theme = Localization.CreateTheme(I.KeyBadgeFontSize),
            Modulate = I.PromptTextColor,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        _keycapPanel.AddChild(_keyLabel);

        Visible = false;
        Modulate = new Color(1f, 1f, 1f, 0f);
    }

    // 绑定用于将三维门体位置投影至屏幕坐标的活动摄像机。
    public void BindCamera(Camera3D camera)
    {
        _camera = camera;
    }

    // 设置当前靠近的可交互门体世界坐标与按键字样；传入空值时淡出隐藏。
    public void SetWorldTarget(Vector3? worldPos, string keyText = null, bool immediate = false)
    {
        _hasTarget = worldPos.HasValue;
        if (worldPos.HasValue)
        {
            _targetWorldPos = worldPos.Value;
            if (!string.IsNullOrEmpty(keyText) && _keyLabel != null)
                _keyLabel.Text = keyText;
        }
        if (immediate)
        {
            _visibilityAlpha = _hasTarget ? 1f : 0f;
            UpdateScreenProjection();
        }
    }

    // 逐帧平滑插值淡入/淡出透明度，并将键帽精确贴附到门体投影位置。
    public override void _Process(double delta)
    {
        float dt = (float)delta;
        float target = _hasTarget ? 1f : 0f;
        _visibilityAlpha = Mathf.MoveToward(_visibilityAlpha, target, dt * I.KeyBadgeFadeSpeed);
        UpdateScreenProjection();
    }

    // 根据当前三维世界挂点刷新键帽屏幕坐标、微缩放弹动与可见性。
    private void UpdateScreenProjection()
    {
        if (_visibilityAlpha <= 0.005f || _camera == null || !GodotObject.IsInstanceValid(_camera))
        {
            Visible = false;
            return;
        }
        if (_camera.IsPositionBehind(_targetWorldPos))
        {
            Visible = false;
            return;
        }

        Vector2 screenPos = _camera.UnprojectPosition(_targetWorldPos);
        Position = screenPos - I.KeyBadgeSize * 0.5f;
        float popScale = Mathf.Lerp(0.84f, 1.0f, _visibilityAlpha);
        Scale = new Vector2(popScale, popScale);
        Modulate = new Color(1f, 1f, 1f, _visibilityAlpha);
        Visible = true;
    }

    // 语言切换后刷新键帽字体主题。
    public void RefreshTheme()
    {
        if (_keyLabel != null)
            _keyLabel.Theme = Localization.CreateTheme(I.KeyBadgeFontSize);
    }
}
