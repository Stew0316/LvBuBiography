using Godot;
using C = LvBuBiography.BattleSettings;

namespace LvBuBiography;

public partial class CharacterHealthBar : Control
{
    public CharacterActor Actor { get; set; }
    public Camera3D Camera { get; set; }
    private Label _label;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = C.HealthBarSize;
        _label = new Label
        {
            Position = new Vector2(0, -C.LabelHeight),
            Size = new Vector2(C.HealthBarSize.X, C.LabelHeight),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            Theme = new Theme { DefaultFont = new SystemFont { FontNames = LvBuCourtyard.Fonts }, DefaultFontSize = C.HealthFontSize }
        };
        AddChild(_label);
    }

    // 混战时敌将头顶的血量颜色与所属部队一致。
    public override void _Draw()
    {
        if (!IsInstanceValid(Actor)) return;
        DrawRect(new Rect2(Vector2.Zero, C.HealthBarSize), C.HealthBorder);
        Vector2 inset = Vector2.One * C.HealthBarBorder;
        Vector2 inner = C.HealthBarSize - inset / CharacterDefaults.Half;
        DrawRect(new Rect2(inset, inner), C.HealthBackground);
        inner.X *= Mathf.Clamp(Actor.Health / Actor.Definition.MaxHealth, 0, CharacterDefaults.Unit);
        DrawRect(new Rect2(inset, inner), Actor.Battle?.SideOf(Actor) == ArmySide.Blue ? ArmySettings.Blue : C.HealthFill);
    }

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(Actor) || !IsInstanceValid(Camera)) { Hide(); return; }
        Vector3 anchor = Actor.GlobalPosition + C.HealthOffset;
        Visible = !Camera.IsPositionBehind(anchor);
        if (!Visible) return;
        Position = Camera.UnprojectPosition(anchor) - Vector2.Right * C.HealthBarSize.X * CharacterDefaults.Half;
        _label.Text = string.Format(C.HealthFormat, Actor.Definition.DisplayName, Actor.Health, Actor.Definition.MaxHealth);
        QueueRedraw();
    }
}
