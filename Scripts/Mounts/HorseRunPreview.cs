using Godot;
using System.Linq;

namespace LvBuBiography;

public partial class HorseRunPreview : Node3D
{
    private AnimationPlayer _player;
    private Label3D _label;
    private int _gait;
    private double _elapsed;
    public float PlaybackRate { get; set; } = HorseRunSettings.NormalRate;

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
            FontSize = HorseRunSettings.LabelFontSize,
            OutlineSize = HorseRunSettings.LabelOutlineSize,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled
        };
        AddChild(_label);
        PlayGait(false);
        _player.Advance(0);
    }

    private void PlayGait(bool blend)
    {
        _label.Text = HorseRunSettings.Labels[_gait];
        _player.Play(HorseRunSettings.Gaits[_gait], blend ? HorseRunSettings.BlendSeconds : 0);
    }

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
