using Godot;
using S = LvBuBiography.SoldierSettings;

namespace LvBuBiography;

// 共用一个画布绘制士兵血条，不拦截演武场的鼠标攻击。
public partial class SoldierHealthBars : Control
{
    internal SoldierDisplay Soldiers { get; init; }
    internal Camera3D Camera { get; init; }

    // 跟随镜头缩放、马背起伏和受击后的失血进度。
    public override void _Process(double delta)
    {
        if (!IsInstanceValid(Soldiers) || !Soldiers.IsVisibleInTree() || !IsInstanceValid(Camera) || !Camera.Current) return;
        QueueRedraw();
    }

    // 在存活士卒头顶只绘制血量和近期失血。
    public override void _Draw()
    {
        if (!IsInstanceValid(Soldiers) || !Soldiers.IsVisibleInTree() || !IsInstanceValid(Camera) || !Camera.Current) return;
        var viewport = GetViewportRect().Grow(S.BarSize.X);
        foreach (var unit in Soldiers.Combatants)
        {
            if (!IsInstanceValid(unit) || unit.IsDefeated || unit.VisionHidden || !unit.IsVisibleInTree()) continue;
            var anchor = unit.BarAnchor;
            if (Camera.IsPositionBehind(anchor)) continue;
            var origin = Camera.UnprojectPosition(anchor)
                - new Vector2(S.BarSize.X * S.Half, S.BarSize.Y + S.BarGap);
            var bar = new Rect2(origin.Round(), S.BarSize);
            if (!viewport.Intersects(bar)) continue;
            DrawBar(bar, unit.HealthRatio, unit.LossRatio, unit.Side);
        }
    }

    // 混战以红蓝标记归属，保留近期失血的浅色残影。
    private void DrawBar(Rect2 rect, float health, float loss, ArmySide side)
    {
        var fill = side == ArmySide.Blue ? ArmySettings.Blue : side == ArmySide.Red ? ArmySettings.Red : S.BarFill;
        var rim = side == ArmySide.Blue ? ArmySettings.BlueTrim : side == ArmySide.Red ? ArmySettings.RedTrim : S.BarTrim;
        DrawRect(rect, S.BarOutline);
        DrawRect(rect.Grow(-S.BarBorder), rim);
        var inner = rect.Grow(-S.BarInset);
        DrawRect(inner, BattleSettings.HealthBackground);
        float width = Mathf.Round(inner.Size.X * health);
        if (loss > health)
            DrawRect(new Rect2(inner.Position, new Vector2(inner.Size.X * loss, inner.Size.Y)), HitFeedbackSettings.FlashColor);
        DrawRect(new Rect2(inner.Position, new Vector2(width, inner.Size.Y)), fill);
        DrawRect(new Rect2(inner.Position, new Vector2(width, S.BarBorder)), side == ArmySide.None ? S.BarLight : rim);
    }
}
