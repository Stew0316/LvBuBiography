using Godot;
using System;
using C = LvBuBiography.LvBuCourtyard;

namespace LvBuBiography;

// 通用 UI 样式框、字体主题缓存与基础控件构建工具，供演武场与正式城池界面复用。
public static class UiStyleUtils
{
    // 返回与当前本地化字体（中/繁/日/韩/英）同步且已缓存的通用 Theme 实例。
    public static Theme GetChineseTheme(int fontSize) => Localization.CreateTheme(fontSize);

    // 创建带背景色、四周边框、内边距与可选圆角的 StyleBoxFlat 样式框。
    public static StyleBoxFlat CreatePanelBox(
        Color bgColor,
        Color borderColor,
        int borderWidth = 1,
        int padHorizontal = 10,
        int padVertical = 8,
        int cornerRadius = 0)
    {
        return new StyleBoxFlat
        {
            BgColor = bgColor,
            BorderColor = borderColor,
            BorderWidthLeft = borderWidth,
            BorderWidthRight = borderWidth,
            BorderWidthTop = borderWidth,
            BorderWidthBottom = borderWidth,
            ContentMarginLeft = padHorizontal,
            ContentMarginRight = padHorizontal,
            ContentMarginTop = padVertical,
            ContentMarginBottom = padVertical,
            CornerRadiusTopLeft = cornerRadius,
            CornerRadiusTopRight = cornerRadius,
            CornerRadiusBottomLeft = cornerRadius,
            CornerRadiusBottomRight = cornerRadius
        };
    }

    // 创建无边框纯色填充的 StyleBoxFlat 样式框（常用于进度条底槽/前景条）。
    public static StyleBoxFlat CreateFlatBox(Color bgColor, int cornerRadius = 0)
    {
        return new StyleBoxFlat
        {
            BgColor = bgColor,
            CornerRadiusTopLeft = cornerRadius,
            CornerRadiusTopRight = cornerRadius,
            CornerRadiusBottomLeft = cornerRadius,
            CornerRadiusBottomRight = cornerRadius
        };
    }

    // 在指定父容器下创建免焦点标准中文字体按钮并绑定点击回调。
    public static Button AddButton(Node parent, string text, Action onPressed, int fontSize = C.BodySize)
    {
        var button = new Button
        {
            Text = text,
            Theme = GetChineseTheme(fontSize),
            FocusMode = Control.FocusModeEnum.None
        };
        if (onPressed != null) button.Pressed += onPressed;
        parent.AddChild(button);
        return button;
    }
}
