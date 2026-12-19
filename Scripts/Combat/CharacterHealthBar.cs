using Godot;
using C = LvBuBiography.BattleSettings;
using F = LvBuBiography.PosturePresentation;
using D = LvBuBiography.CharacterDefaults;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class CharacterHealthBar : Control
{
    public CharacterActor Actor { get; set; }
    public Camera3D Camera { get; set; }
    public string NameText => _nameLabel?.Text ?? string.Empty;
    public string HealthText => _healthValue?.Text ?? string.Empty;
    public string PostureText => _postureValue?.Text ?? string.Empty;
    public bool SealVisible => _seal?.Visible == true;

    private Label _healthValue, _seal, _nameLabel, _postureValue;
    private Vector2 _sealCenter;

    // 创建武将姓名、右侧数值读数与头顶破防印记，不显示“生命/架势”文字标签。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(F.PanelWidth, F.PanelHeight);
        var font = Localization.UiFont;

        // 保持前两个子节点分别为生命数值与「破」字标签，兼容既有自动化检查脚本。
        _healthValue = MakeLabel(font, F.ValueFont, F.ValueOutline,
            new Vector2(F.ValueLeft, F.HealthValueY), new Vector2(F.ValueWidth, F.ValueRowHeight), HorizontalAlignment.Left);
        _seal = MakeLabel(font, Localization.CurrentSpec.BreakSealFontSize, F.TextOutline,
            new Vector2(F.BarCenterOffset - F.SealSize * D.Half, -C.LabelHeight - F.SealSize - F.SealGap),
            new Vector2(F.SealSize, F.SealSize), HorizontalAlignment.Center);
        _seal.Text = Localization.Tr(L.PostureBreakSeal);
        _seal.Modulate = F.Shine;
        _seal.Hide();
        _sealCenter = _seal.Position + _seal.Size * D.Half;

        _nameLabel = MakeLabel(font, C.HealthFontSize, F.TextOutline,
            new Vector2(0f, -C.LabelHeight), new Vector2(F.BarWidth, C.LabelHeight), HorizontalAlignment.Center);
        _postureValue = MakeLabel(font, F.ValueFont, F.ValueOutline,
            new Vector2(F.ValueLeft, F.PostureValueY), new Vector2(F.ValueWidth, F.ValueRowHeight), HorizontalAlignment.Left);
        _postureValue.Modulate = F.Gold;
        Localization.LanguageChanged += RefreshLocalizedLabels;
    }

    // 节点离树时取消语言切换事件监听。
    public override void _ExitTree() => Localization.LanguageChanged -= RefreshLocalizedLabels;

    // 切换语言后即时更新破防印记文案与字号。
    private void RefreshLocalizedLabels()
    {
        if (_seal == null) return;
        _seal.Text = Localization.Tr(L.PostureBreakSeal);
        if (_seal.LabelSettings != null) _seal.LabelSettings.FontSize = Localization.CurrentSpec.BreakSealFontSize;
    }

    // 生成带深色描边的文字标签，确保在明亮石砖与沙地背景下清晰可读。
    private Label MakeLabel(Font font, int size, int outline, Vector2 position, Vector2 area, HorizontalAlignment align)
    {
        var label = new Label
        {
            Position = position,
            Size = area,
            HorizontalAlignment = align,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            LabelSettings = new LabelSettings
            {
                Font = font,
                FontSize = size,
                OutlineSize = outline,
                OutlineColor = F.Ink
            }
        };
        AddChild(label);
        return label;
    }

    // 在统一外框内绘制无缝紧贴的红色生命条与金黄色架势条（低架势闪烁）及破防印记。
    public override void _Draw()
    {
        if (!IsInstanceValid(Actor)) return;
        bool hasPosture = Actor.MaxPosture > 0;
        float totalHeight = hasPosture ? F.PanelHeight : F.SingleBarHeight;
        var frame = new Rect2(0f, 0f, F.BarWidth, totalHeight);
        DrawRect(frame, F.Ink);

        float innerWidth = F.BarWidth - F.BarBorder * 2f;
        var healthTrack = new Rect2(F.BarBorder, F.BarBorder, innerWidth, F.HealthHeight);
        DrawRect(healthTrack, F.Track);

        float lifeRatio = Mathf.Clamp(Actor.Health / Actor.Definition.MaxHealth, 0f, D.Unit);
        if (lifeRatio > 0f)
        {
            float fillWidth = Mathf.Max(F.BarBorder, innerWidth * lifeRatio);
            DrawRect(new Rect2(healthTrack.Position, new Vector2(fillWidth, F.HealthHeight)), F.HealthRed);
            DrawRect(new Rect2(healthTrack.Position, new Vector2(fillWidth, F.HighlightHeight)),
                new Color(Colors.White, F.HighlightAlpha));
        }

        Color rimColor = F.Rim;
        if (hasPosture)
        {
            bool lowWarning = Actor.Posture > 0 && Actor.PostureRatio <= PostureSettings.WarningRatio;
            Color postureFill = lowWarning ? F.Warning.Lerp(F.Shine, Actor.PosturePulse) : F.Gold;
            if (Actor.IsPostureBroken) rimColor = F.Warning;
            else if (lowWarning) rimColor = F.Rim.Lerp(F.Shine, Actor.PosturePulse);

            // 架势条直接紧贴生命条下沿，中间零空隙。
            float postureTop = F.BarBorder + F.HealthHeight;
            var postureTrack = new Rect2(F.BarBorder, postureTop, innerWidth, F.PostureHeight);
            DrawRect(postureTrack, F.Track);

            float postureRatio = Actor.Posture > 0 ? Mathf.Clamp(Actor.PostureRatio, 0f, D.Unit) : 0f;
            if (postureRatio > 0f)
            {
                float fillWidth = Mathf.Max(F.BarBorder, innerWidth * postureRatio);
                DrawRect(new Rect2(postureTrack.Position, new Vector2(fillWidth, F.PostureHeight)), postureFill);
                DrawRect(new Rect2(postureTrack.Position, new Vector2(fillWidth, F.BarBorder)),
                    new Color(Colors.White, F.HighlightAlpha));
            }
        }

        DrawRect(frame, rimColor, false, F.BarBorder);

        if (!Actor.IsPostureBroken) return;
        var x = Vector2.Right * F.SealRadius;
        var y = Vector2.Up * F.SealRadius;
        Vector2[] corners = { _sealCenter + y, _sealCenter + x, _sealCenter - y, _sealCenter - x };
        DrawColoredPolygon(corners, F.Seal);
        DrawPolyline(new[] { corners[0], corners[1], corners[2], corners[3], corners[0] }, F.Gold.Lerp(F.Shine, Actor.PosturePulse), F.Outline, true);
    }

    // 计算头顶锚点的三维世界位置，破防单膝跪地时随身体高度平滑下移。
    public static Vector3 BarAnchor(CharacterActor actor) =>
        actor.GlobalPosition + C.HealthOffset - Vector3.Up * (actor.KneelAmount * F.LowerOnBreak);

    // 严格跟随自身头顶三维投影，按镜头深度排序层叠，近身移动不偏移跳动。
    public override void _Process(double delta)
    {
        if (!IsInstanceValid(Actor) || Actor.IsDefeated || !Actor.IsVisibleInTree() || !IsInstanceValid(Camera))
        {
            Hide();
            return;
        }
        Vector3 anchor = BarAnchor(Actor);
        Visible = !Camera.IsPositionBehind(anchor);
        if (!Visible) return;

        bool hasPosture = Actor.MaxPosture > 0;
        Size = new Vector2(F.PanelWidth, hasPosture ? F.PanelHeight : F.SingleBarHeight);
        Position = (Camera.UnprojectPosition(anchor) - Vector2.Right * F.BarCenterOffset).Round();

        float depth = (anchor - Camera.GlobalPosition).Dot(-Camera.GlobalBasis.Z);
        int baseOrder = Mathf.Clamp(F.MaxBarZIndex - Mathf.RoundToInt(depth * F.DepthZScale), 0, F.MaxBarZIndex);
        ZIndex = baseOrder + (Actor.IsPostureBroken ? F.BreakZBoost : 0);

        string displayName = Localization.TrText(Actor.Definition.DisplayName);
        _nameLabel.Text = Actor.IsBerserk
            ? Localization.Format(L.BerserkNameFormat, displayName, Localization.Tr(L.BerserkBadge))
            : displayName;
        _nameLabel.Modulate = Actor.IsBerserk
            ? BerserkFxSettings.BadgeColor
            : Actor.Battle?.SideOf(Actor) switch
            {
                ArmySide.Blue => ArmySettings.Blue,
                ArmySide.Red => ArmySettings.Red,
                _ => Colors.White
            };
        _healthValue.Text = Localization.Format(L.PostureValueFormat, Mathf.Ceil(Actor.Health), Actor.Definition.MaxHealth);

        _postureValue.Visible = hasPosture;
        if (hasPosture)
        {
            _postureValue.Text = Localization.Format(L.PostureValueFormat, Mathf.Ceil(Actor.Posture), Actor.MaxPosture);
            bool lowWarning = Actor.Posture > 0 && Actor.PostureRatio <= PostureSettings.WarningRatio;
            _postureValue.Modulate = Actor.IsPostureBroken ? F.Warning :
                lowWarning ? F.Warning.Lerp(F.Shine, Actor.PosturePulse) : F.Gold;
        }

        _seal.Visible = Actor.IsPostureBroken;
        QueueRedraw();
    }
}
