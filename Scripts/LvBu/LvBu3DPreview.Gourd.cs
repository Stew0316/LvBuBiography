using Godot;
using G = LvBuBiography.GourdSettings;
namespace LvBuBiography;
public partial class LvBu3DPreview
{
    private TextureButton _gourdButton;
    private ShaderMaterial _gourdMaterial;
    private Label _gourdCount, _gourdState, _gourdHealth;
    private ProgressBar _gourdProgress;
    private CharacterActor _gourdOwner;
    private float _gourdLevel, _gourdWaveTime, _gourdMotion;
    private float _gourdSipTime = G.SipEffectDuration;
    private int _gourdLastCharges;
    private void UseGourd() { if (_paused) return; _demo = false; _actor.TryDrinkGourd(); }
    private void BuildGourdHud(Control root)
    {
        var hud = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(hud); hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        hud.OffsetLeft=G.Left; hud.OffsetRight=G.Left+G.Width; hud.OffsetTop=-G.Bottom-G.Height; hud.OffsetBottom=-G.Bottom;
        _gourdHealth=new Label {Theme=ChineseTheme(G.SmallSize),Modulate=G.Text}; hud.AddChild(_gourdHealth);
        var row=new HBoxContainer(); hud.AddChild(row);
        _gourdMaterial=new ShaderMaterial {Shader=GD.Load<Shader>(G.Shader)};
        _gourdMaterial.SetShaderParameter(G.OutlineParameter,G.OutlineWidth);
        _gourdButton=new TextureButton { TextureNormal=GD.Load<Texture2D>(G.Icon), IgnoreTextureSize=true,
            StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered, CustomMinimumSize=new(G.IconWidth,G.IconHeight),
            FocusMode=Control.FocusModeEnum.None, TooltipText=G.Tooltip, Material=_gourdMaterial };
        row.AddChild(_gourdButton); _gourdButton.Pressed+=UseGourd;
        var text=new VBoxContainer {SizeFlagsVertical=Control.SizeFlags.ShrinkCenter}; row.AddChild(text);
        text.AddChild(new Label {Text=G.Label,Theme=ChineseTheme(G.FontSize),Modulate=G.Text});
        _gourdCount=new Label {Theme=ChineseTheme(G.FontSize),Modulate=G.Text};text.AddChild(_gourdCount);
        _gourdState=new Label {Theme=ChineseTheme(G.SmallSize),Modulate=G.Text};text.AddChild(_gourdState);
        _gourdProgress=new ProgressBar {MaxValue=CharacterDefaults.Unit,ShowPercentage=false,MouseFilter=Control.MouseFilterEnum.Ignore};hud.AddChild(_gourdProgress);
        _gourdProgress.AddThemeStyleboxOverride(WarGodSettings.FillStyle,new StyleBoxFlat {BgColor=G.Text});
        _gourdProgress.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle,new StyleBoxFlat {BgColor=G.Track});
    }
    private void UpdateGourdHud()
    {
        if (_gourdButton==null) return;
        float target=(float)_actor.GourdCharges/G.Capacity;
        float delta=_paused?0:(float)GetPhysicsProcessDeltaTime()*(_slow?LvBuCourtyard.SlowRate:CharacterDefaults.Unit);
        if (_gourdOwner!=_actor)
        {
            _gourdOwner=_actor;_gourdLevel=target;_gourdMotion=0;_gourdWaveTime=0;
            _gourdLastCharges=_actor.GourdCharges;_gourdSipTime=G.SipEffectDuration;
        }
        else
        {
            // Charges only decrease after a successful heal, never on input or interruption.
            if (_actor.GourdCharges<_gourdLastCharges) _gourdSipTime=0;
            if (_actor.GourdCharges>_gourdLastCharges) _gourdSipTime=G.SipEffectDuration;
            _gourdLastCharges=_actor.GourdCharges;
            _gourdLevel=Mathf.MoveToward(_gourdLevel,target,G.LevelSpeed*delta);
        }
        _gourdSipTime=Mathf.Min(G.SipEffectDuration,_gourdSipTime+delta);
        if (delta>0 && _gourdLevel>0)
        {
            _gourdWaveTime+=delta;
            float movement=Mathf.Clamp(_actor.ActualSpeed/_actor.GetMovementSpeed(false),0,CharacterDefaults.Unit);
            _gourdMotion=Mathf.Lerp(_gourdMotion,movement,CharacterDefaults.Unit-Mathf.Exp(-G.MotionResponse*delta));
        }
        if (_gourdLevel<=0) _gourdMotion=0;
        _gourdMaterial.SetShaderParameter(G.DrinkAgeParameter,_gourdSipTime);
        _gourdMaterial.SetShaderParameter(G.WaveTimeParameter,_gourdWaveTime);
        _gourdMaterial.SetShaderParameter(G.MotionParameter,_gourdMotion);
        _gourdMaterial.SetShaderParameter(G.LevelParameter,_gourdLevel);
        _gourdButton.Disabled=_paused || !_actor.CanDrink;
        _gourdCount.Text=string.Format(G.Count,_actor.GourdCharges,G.Capacity);
        _gourdState.Text=_actor.IsDrinking?G.Drinking:_actor.GourdCharges<=0?G.Empty:_actor.Health>=_actor.Definition.MaxHealth?G.Full:_paused || !_actor.CanDrink?G.Busy:G.Ready;
        _gourdHealth.Text=string.Format(G.Health,_actor.Health,_actor.Definition.MaxHealth);
        _gourdProgress.Value=_actor.GourdProgress;
    }
}
