using Godot;
using S = LvBuBiography.SoldierSettings;

namespace LvBuBiography;

// 共用一个画布绘制士兵血条，不拦截演武场的鼠标攻击。
public partial class SoldierHealthBars : Control
{
    internal SoldierDisplay Soldiers { get; init; }
    internal Camera3D Camera { get; init; }

    // 跟随镜头缩放、马背起伏和受击后的失血进度。
    public override void _Process(double delta) => QueueRedraw();

    // 在存活士卒头顶只绘制血量和近期失血。
    public override void _Draw()
    {
        if (!Soldiers.IsVisibleInTree() || !Camera.Current) return;
        foreach (var unit in Soldiers.Combatants)
        {
            if (unit.IsDefeated || !unit.IsVisibleInTree()) continue;
            var anchor = unit.BarAnchor;
            if (Camera.IsPositionBehind(anchor)) continue;
            var origin = Camera.UnprojectPosition(anchor)
                - new Vector2(S.BarSize.X * S.Half, S.BarSize.Y + S.BarGap);
            var bar = new Rect2(origin.Round(), S.BarSize);
            DrawBar(bar, unit.HealthRatio, unit.LossRatio);
        }
    }

    // 暗底细金边与红色血量，失去的部分先亮起再回落。
    private void DrawBar(Rect2 rect, float health, float loss)
    {
        DrawRect(rect, S.BarOutline);
        DrawRect(rect.Grow(-S.BarBorder), S.BarTrim);
        var inner = rect.Grow(-S.BarInset);
        DrawRect(inner, BattleSettings.HealthBackground);
        float width = Mathf.Round(inner.Size.X * health);
        if (loss > health)
            DrawRect(new Rect2(inner.Position, new Vector2(inner.Size.X * loss, inner.Size.Y)), HitFeedbackSettings.FlashColor);
        DrawRect(new Rect2(inner.Position, new Vector2(width, inner.Size.Y)), S.BarFill);
        DrawRect(new Rect2(inner.Position, new Vector2(width, S.BarBorder)), S.BarLight);
    }
}
