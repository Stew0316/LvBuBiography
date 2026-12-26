using Godot;
using System.Linq;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class HorseRunPreview : Node3D
{
    private AnimationPlayer _player;
    private Label3D _label;
    private int _gait;
    private double _elapsed;
    public float PlaybackRate { get; set; } = HorseRunSettings.NormalRate;

    // 查找马匹步态动画播放器、设置循环模式并创建头顶步态标签。
    public override void _Ready()
    {
        _player = FindChildren(HorseRunSettings.DescendantPattern, nameof(AnimationPlayer), true, false)
            .OfType<AnimationPlayer>().FirstOrDefault();
        if (_player == null || HorseRunSettings.Gaits.Any(name => !_player.HasAnimation(name)))
        {
            GD.PushError(HorseRunSettings.MissingAnimationMessage);
            SetPhysicsProcess(false);
            return;
        }
        foreach (var name in HorseRunSettings.Gaits)
            _player.GetAnimation(name).LoopMode = Animation.LoopModeEnum.Linear;
        _player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        _label = new Label3D
        {
            Position = HorseRunSettings.LabelPosition,
            Font = Localization.UiFont,
            FontSize = HorseRunSettings.LabelFontSize,
            OutlineSize = HorseRunSettings.LabelOutlineSize,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled
        };
        AddChild(_label);
        Localization.LanguageChanged += RefreshLocalizedLabel;
        PlayGait(false);
        _player.Advance(0);
    }

    // 节点离树时取消语言切换事件监听。
    public override void _ExitTree() => Localization.LanguageChanged -= RefreshLocalizedLabel;

    // 切换语言后刷新当前步态的 3D 标签文字。
    private void RefreshLocalizedLabel()
    {
        if (_label != null) _label.Text = Localization.Tr(L.HorseRunGaits[_gait]);
    }

    // 切换并播放当前步态动画，同时更新头顶标签。
    private void PlayGait(bool blend)
    {
        _label.Text = Localization.Tr(L.HorseRunGaits[_gait]);
        _player.Play(HorseRunSettings.Gaits[_gait], blend ? HorseRunSettings.BlendSeconds : 0);
    }

    // 在物理帧中推进马匹步态预览时钟与动画。
    public override void _PhysicsProcess(double delta) => AdvancePreview(delta);

    // One clock controls both the clip and the three-second presentation slots.
    public void AdvancePreview(double delta)
    {
        if (_player == null || PlaybackRate <= 0) return;
        double remaining = delta * PlaybackRate;
        while (remaining > 0)
        {
            double step = System.Math.Min(remaining, HorseRunSettings.GaitSeconds - _elapsed);
            _player.Advance(step);
            remaining -= step;
            _elapsed += step;
            if (_elapsed >= HorseRunSettings.GaitSeconds - HorseRunSettings.ClockEpsilon)
            {
                _elapsed = 0;
                _gait = (_gait + 1) % HorseRunSettings.Gaits.Length;
                PlayGait(true);
            }
        }
    }
}
