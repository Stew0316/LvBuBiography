using Godot;

namespace LvBuBiography;

// 可复用 HUD 绘制与样式辅助工具：统一四向描边文字绘制与共享空样式盒，避免各组件重复定义与分配。
internal static class HudDrawHelper
{
    internal static readonly StyleBoxEmpty EmptyStyle = new();

    // 在指定画布上绘制带四向深色描边的清晰文字，支持自定义描边偏移量。
    internal static void DrawOutlinedText(
        CanvasItem target,
        Font font,
        string text,
        Vector2 pos,
        int size,
        Color color,
        float outlineOffset = 1.2f)
    {
        Color shadow = new(0f, 0f, 0f, 0.85f * color.A);
        target.DrawString(font, pos + new Vector2(-outlineOffset, 0f), text, HorizontalAlignment.Left, -1, size, shadow);
        target.DrawString(font, pos + new Vector2(outlineOffset, 0f), text, HorizontalAlignment.Left, -1, size, shadow);
        target.DrawString(font, pos + new Vector2(0f, -outlineOffset), text, HorizontalAlignment.Left, -1, size, shadow);
        target.DrawString(font, pos + new Vector2(0f, outlineOffset), text, HorizontalAlignment.Left, -1, size, shadow);
        target.DrawString(font, pos, text, HorizontalAlignment.Left, -1, size, color);
    }
}
