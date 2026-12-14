using Godot;
using C = LvBuBiography.BattleSettings;
using F = LvBuBiography.PosturePresentation;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterHealthBar : Control
{
    public CharacterActor Actor { get; set; }
    public CharacterActor Opponent { get; set; }
    public Camera3D Camera { get; set; }
    public string NameText => _nameLabel?.Text ?? string.Empty;
    public string HealthText => _healthValue?.Text ?? string.Empty;
    public string PostureText => _postureValue?.Text ?? string.Empty;
    public bool SealVisible => _seal?.Visible == true;

    private Label _healthValue, _seal, _nameLabel, _healthTag, _postureTag, _postureValue;
    private Vector2 _sealCenter;

    // 创建武将姓名、生命与架势双行标签、数值读数及头顶破防印记。
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(F.PanelWidth, F.PanelHeight);
        var font = new SystemFont { FontNames = LvBuCourtyard.Fonts };

        // 保持前两个子节点分别为生命数值与「破」字标签，兼容既有自动化检查脚本。
        _healthValue = MakeLabel(font, F.RowFont, new Vector2(F.ValueLeft, 0), new Vector2(F.ValueWidth, F.RowHeight), HorizontalAlignment.Left);
        _seal = MakeLabel(font, F.SealFont,
            new Vector2(F.BarCenterOffset - F.SealSize * D.Half, -C.LabelHeight - F.SealSize - F.SealGap),
            new Vector2(F.SealSize, F.SealSize), HorizontalAlignment.Center);
        _seal.Text = F.Break;
        _seal.Modulate = F.Shine;
        _seal.Hide();
        _sealCenter = _seal.Position + _seal.Size * D.Half;

        _nameLabel = MakeLabel(font, C.HealthFontSize, new Vector2(F.BarLeft, -C.LabelHeight), new Vector2(F.BarWidth, C.LabelHeight), HorizontalAlignment.Center);
        _healthTag = MakeLabel(font, F.RowFont, Vector2.Zero, new Vector2(F.TagWidth, F.RowHeight), HorizontalAlignment.Right);
        _healthTag.Text = F.HealthTag;

        float secondRowY = F.RowHeight + F.RowGap;
        _postureTag = MakeLabel(font, F.RowFont, new Vector2(0, secondRowY), new Vector2(F.TagWidth, F.RowHeight), HorizontalAlignment.Right);
        _postureTag.Text = F.PostureTag;
        _postureTag.Modulate = F.Gold;

        _postureValue = MakeLabel(font, F.RowFont, new Vector2(F.ValueLeft, secondRowY), new Vector2(F.ValueWidth, F.RowHeight), HorizontalAlignment.Left);
        _postureValue.Modulate = F.Gold;
    }

    // 生成带深色描边的文字标签，保证在石砖与沙地背景下均清晰易读。
    private Label MakeLabel(Font font, int size, Vector2 position, Vector2 area, HorizontalAlignment align)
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
                OutlineSize = F.TextOutline,
                OutlineColor = F.Ink
            }
        };
        AddChild(label);
        return label;
    }

    // 绘制单条带边框与底槽的进度条，附带顶部微高光增强层次感。
    private void DrawMeterBar(float top, float ratio, Color fillColor, Color rimColor)
    {
        var outer = new Rect2(F.BarLeft, top, F.BarWidth, F.BarHeight);
        DrawRect(outer, F.Ink);
        var inner = outer.Grow(-F.BarBorder);
        DrawRect(inner, F.Track);
        float clamped = Mathf.Clamp(ratio, 0f, D.Unit);
        if (clamped > 0f)
        {
            float fillWidth = Mathf.Max(F.BarBorder, inner.Size.X * clamped);
            DrawRect(new Rect2(inner.Position, new Vector2(fillWidth, inner.Size.Y)), fillColor);
            DrawRect(new Rect2(inner.Position, new Vector2(fillWidth, Mathf.Min(F.HighlightHeight, inner.Size.Y))),
                new Color(Colors.White, F.HighlightAlpha));
        }
        DrawRect(outer, rimColor, false, F.BarBorder);
    }

    // 绘制红色生命条、金黄色架势条（低比例闪烁）及破防菱形印记。
    public override void _Draw()
    {
        if (!IsInstanceValid(Actor)) return;
        float lifeRatio = Actor.Health / Actor.Definition.MaxHealth;
        DrawMeterBar(F.BarTopOffset, lifeRatio, F.HealthRed, F.Rim);

        if (Actor.MaxPosture > 0)
        {
            bool lowWarning = Actor.Posture > 0 && Actor.PostureRatio <= PostureSettings.WarningRatio;
            Color postureFill = lowWarning ? F.Warning.Lerp(F.Shine, Actor.PosturePulse) : F.Gold;
            Color postureRim = Actor.IsPostureBroken ? F.Warning :
                lowWarning ? F.Rim.Lerp(F.Shine, Actor.PosturePulse) : F.Rim;
            float postureRatio = Actor.Posture > 0 ? Actor.PostureRatio : 0f;
            DrawMeterBar(F.RowHeight + F.RowGap + F.BarTopOffset, postureRatio, postureFill, postureRim);
        }

        if (!Actor.IsPostureBroken) return;
        var x = Vector2.Right * F.SealRadius;
        var y = Vector2.Up * F.SealRadius;
        Vector2[] corners = { _sealCenter + y, _sealCenter + x, _sealCenter - y, _sealCenter - x };
        DrawColoredPolygon(corners, F.Seal);
        DrawPolyline(new[] { corners[0], corners[1], corners[2], corners[3], corners[0] }, F.Gold, F.Outline, true);
    }

    // 计算头顶锚点的三维世界位置，破防单膝跪地时随身体高度平滑下移。
    public static Vector3 BarAnchor(CharacterActor actor) =>
        actor.GlobalPosition + C.HealthOffset - Vector3.Up * (actor.KneelAmount * F.LowerOnBreak);

    // 近身交锋时按完整面板尺寸错开双方悬浮条，并为破防印记留出纵向空间。
    private Vector2 Separate(Vector2 point)
    {
        if (!IsInstanceValid(Opponent) || Opponent.IsDefeated || !Opponent.IsVisibleInTree()) return point;
        Vector3 anchor = BarAnchor(Opponent);
        if (Camera.IsPositionBehind(anchor)) return point;
        var other = Camera.UnprojectPosition(anchor);
        float dx = point.X - other.X, dy = point.Y - other.Y;
        bool above = dy < 0 || (dy == 0 && Actor.GetInstanceId() < Opponent.GetInstanceId());
        float required = Size.Y + C.LabelHeight + F.SealGap;
        if ((above ? Opponent : Actor).IsPostureBroken) required += F.SealSize + F.SealGap;
        float overlap = Size.X + F.SealGap - Mathf.Abs(dx);
        if (overlap <= 0 || Mathf.Abs(dy) >= required) return point;
        if (Mathf.Abs(dx) > Size.X * D.Half)
            point.X += Mathf.Sign(dx) * overlap * D.Half;
        else if (above)
            point.Y = other.Y - required;
        return point;
    }

    // 同步武将姓名、红黄双条读数、低架势闪烁文字颜色及破防「破」字显隐。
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
        Size = new Vector2(F.PanelWidth, hasPosture ? F.PanelHeight : F.RowHeight);
        Position = (Separate(Camera.UnprojectPosition(anchor)) - Vector2.Right * F.BarCenterOffset).Round();

        _nameLabel.Text = Actor.Definition.DisplayName;
        _nameLabel.Modulate = Actor.Battle?.SideOf(Actor) switch
        {
            ArmySide.Blue => ArmySettings.Blue,
            ArmySide.Red => ArmySettings.Red,
            _ => Colors.White
        };
        _healthValue.Text = string.Format(F.ValueFormat, Mathf.Ceil(Actor.Health), Actor.Definition.MaxHealth);

        _postureTag.Visible = _postureValue.Visible = hasPosture;
        if (hasPosture)
        {
            _postureValue.Text = string.Format(F.ValueFormat, Mathf.Ceil(Actor.Posture), Actor.MaxPosture);
            bool lowWarning = Actor.Posture > 0 && Actor.PostureRatio <= PostureSettings.WarningRatio;
            _postureValue.Modulate = Actor.IsPostureBroken ? F.Warning :
                lowWarning ? F.Warning.Lerp(F.Shine, Actor.PosturePulse) : F.Gold;
        }

        _seal.Visible = Actor.IsPostureBroken;
        QueueRedraw();
    }
}
