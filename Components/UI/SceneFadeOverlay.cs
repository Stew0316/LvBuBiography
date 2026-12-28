using Godot;
using System;

namespace LvBuBiography;

// 通用全屏淡黑切场遮罩组件：支持淡黑、中点切换场景/楼层与淡入恢复。
public partial class SceneFadeOverlay : CanvasLayer
{
    public bool IsTransitioning => _phase != FadePhase.Idle;

    private enum FadePhase
    {
        Idle,
        FadingOut,
        Holding,
        FadingIn
    }

    private ColorRect _curtain;
    private FadePhase _phase = FadePhase.Idle;
    private float _elapsed;
    private float _fadeOutSeconds;
    private float _holdSeconds;
    private float _fadeInSeconds;
    private Action _onMidpoint;

    // 初始化置于顶层的纯黑全屏遮罩矩形，默认完全透明且不阻挡鼠标。
    public override void _Ready()
    {
        Layer = 100;
        _curtain = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        AddChild(_curtain);
        _curtain.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    // 发起一次平滑淡黑切换流程，并在全黑中点执行场景切换回调。
    public bool BeginTransition(Action onMidpoint, float fadeOutSeconds, float holdSeconds, float fadeInSeconds)
    {
        if (IsTransitioning) return false;
        _onMidpoint = onMidpoint;
        _fadeOutSeconds = Mathf.Max(0.01f, fadeOutSeconds);
        _holdSeconds = Mathf.Max(0f, holdSeconds);
        _fadeInSeconds = Mathf.Max(0.01f, fadeInSeconds);
        _elapsed = 0f;
        _phase = FadePhase.FadingOut;
        return true;
    }

    // 逐帧推进淡黑、停顿与淡入不透明度，并在全黑时触发中点回调。
    public override void _Process(double delta)
    {
        if (_phase == FadePhase.Idle || _curtain == null) return;
        _elapsed += (float)delta;

        switch (_phase)
        {
            case FadePhase.FadingOut:
            {
                float t = Mathf.Clamp(_elapsed / _fadeOutSeconds, 0f, 1f);
                SetAlpha(t);
                if (t >= 1f)
                {
                    _onMidpoint?.Invoke();
                    _onMidpoint = null;
                    _elapsed = 0f;
                    _phase = _holdSeconds > 0f ? FadePhase.Holding : FadePhase.FadingIn;
                }
                break;
            }
            case FadePhase.Holding:
            {
                SetAlpha(1f);
                if (_elapsed >= _holdSeconds)
                {
                    _elapsed = 0f;
                    _phase = FadePhase.FadingIn;
                }
                break;
            }
            case FadePhase.FadingIn:
            {
                float t = Mathf.Clamp(_elapsed / _fadeInSeconds, 0f, 1f);
                SetAlpha(1f - t);
                if (t >= 1f)
                {
                    SetAlpha(0f);
                    _phase = FadePhase.Idle;
                }
                break;
            }
        }
    }

    // 立即设置黑幕透明度（用于截图或复位时确保画面无遮挡）。
    public void SetAlpha(float alpha)
    {
        if (_curtain != null)
            _curtain.Color = new Color(0f, 0f, 0f, Mathf.Clamp(alpha, 0f, 1f));
    }
}
