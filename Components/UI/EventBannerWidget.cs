using Godot;
using System;
using C = LvBuBiography.LvBuCourtyard;

namespace LvBuBiography;

// 通用浮层战报与事件提示横幅组件：支持自动淡入淡出、多语言动态重译与自定义边框配色，可用于增援播报、升级悟道提示与城池事件。
[GlobalClass]
public partial class EventBannerWidget : PanelContainer
{
    public Label TitleLabel => _titleLabel;
    public Label SubtitleLabel => _subLabel;
    public bool IsShowing => _remaining > 0f;

    private VBoxContainer _box;
    private Label _titleLabel, _subLabel;
    private Func<(string Title, string Subtitle)> _localizedProvider;
    private float _duration, _remaining, _fadeIn, _fadeOut;

    // 构建居中垂直排列的主副标题标签并默认隐藏。
    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        EnsureLabels();
    }

    // 确保主副标题容器已就绪，支持在 _Ready 前后随时配置样式。
    private void EnsureLabels()
    {
        if (_box != null) return;
        _box = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _box.AddThemeConstantOverride(C.Separation, C.RowGap);
        AddChild(_box);

        _titleLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _subLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _box.AddChild(_titleLabel);
        _box.AddChild(_subLabel);
    }

    // 配置横幅面板背景、主副标题字号与配色。
    public void ConfigureStyle(
        StyleBoxFlat panelStyle,
        int titleFontSize,
        Color titleColor,
        int subFontSize,
        Color subColor,
        int separation = C.RowGap)
    {
        EnsureLabels();
        if (panelStyle != null) AddThemeStyleboxOverride(C.PanelStyle, panelStyle);
        _box.AddThemeConstantOverride(C.Separation, separation);
        _titleLabel.Theme = UiStyleUtils.GetChineseTheme(titleFontSize);
        _titleLabel.Modulate = titleColor;
        _subLabel.Theme = UiStyleUtils.GetChineseTheme(subFontSize);
        _subLabel.Modulate = subColor;
    }

    // 显示带多语言回调的动态战报横幅（切换语言时调用 RefreshLocalized 即可即时重译）。
    public void ShowLocalized(
        Func<(string Title, string Subtitle)> provider,
        float duration,
        float fadeIn = 0.25f,
        float fadeOut = 0.45f)
    {
        EnsureLabels();
        _localizedProvider = provider;
        _duration = Mathf.Max(0.01f, duration);
        _remaining = _duration;
        _fadeIn = fadeIn;
        _fadeOut = fadeOut;
        RefreshLocalized();
        Visible = true;
        Modulate = new Color(Colors.White, _fadeIn > 0f ? 0f : 1f);
    }

    // 切换语言后重新计算当前横幅的主副标题文案。
    public void RefreshLocalized()
    {
        if (_localizedProvider == null || _titleLabel == null || _subLabel == null) return;
        var (title, subtitle) = _localizedProvider();
        _titleLabel.Text = title ?? string.Empty;
        _subLabel.Text = subtitle ?? string.Empty;
    }

    // 推进横幅显示倒计时与淡入淡出透明度，归零后自动隐藏。
    public void Advance(float elapsed)
    {
        if (_remaining <= 0f) return;
        _remaining = Mathf.Max(0f, _remaining - elapsed);
        if (_remaining <= 0f)
        {
            Visible = false;
            return;
        }
        float shown = _duration - _remaining;
        float alpha = _fadeIn > 0f && shown < _fadeIn
            ? shown / _fadeIn
            : _fadeOut > 0f && _remaining < _fadeOut
                ? _remaining / _fadeOut
                : 1f;
        Modulate = new Color(Colors.White, Mathf.Clamp(alpha, 0f, 1f));
    }

    // 立即隐藏横幅并清空剩余倒计时。
    public void HideImmediately()
    {
        _remaining = 0f;
        Visible = false;
    }
}
