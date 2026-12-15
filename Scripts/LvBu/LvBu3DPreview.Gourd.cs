using Godot;
using G = LvBuBiography.GourdSettings;
using L = LvBuBiography.LocalizationKeys;
namespace LvBuBiography;
public partial class LvBu3DPreview
{
    private TextureButton _gourdButton;
    private ShaderMaterial _gourdMaterial;
    private Label _gourdLabel, _gourdCount, _gourdState, _gourdHealth, _gourdPosture;
    private ProgressBar _gourdProgress;
    private CharacterActor _gourdOwner;
    private float _gourdLevel, _gourdWaveTime, _gourdMotion;
    private float _gourdSipTime = G.SipEffectDuration;
    private int _gourdLastCharges;
    private void UseGourd() { if (_paused) return; _demo = false; _actor.TryDrinkGourd(); }
    // 在葫芦上方并列显示当前主控武将的生命和架势读数。
    private void BuildGourdHud(Control root)
    {
        var hud = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(hud); hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        hud.OffsetLeft=G.Left; hud.OffsetRight=G.Left+G.Width; hud.OffsetTop=-G.Bottom-G.Height; hud.OffsetBottom=-G.Bottom;
        _gourdHealth=new Label {Theme=ChineseTheme(G.SmallSize),Modulate=G.Text}; hud.AddChild(_gourdHealth);
        _gourdPosture=new Label {Theme=ChineseTheme(G.SmallSize),Modulate=PosturePresentation.Gold}; hud.AddChild(_gourdPosture);
        var row=new HBoxContainer(); hud.AddChild(row);
        _gourdMaterial=new ShaderMaterial {Shader=GD.Load<Shader>(G.Shader)};
        _gourdMaterial.SetShaderParameter(G.OutlineParameter,G.OutlineWidth);
        _gourdButton=new TextureButton { TextureNormal=GD.Load<Texture2D>(G.Icon), IgnoreTextureSize=true,
            StretchMode=TextureButton.StretchModeEnum.KeepAspectCentered, CustomMinimumSize=new(G.IconWidth,G.IconHeight),
            FocusMode=Control.FocusModeEnum.None, TooltipText=Localization.Tr(L.GourdTooltip), Material=_gourdMaterial };
        row.AddChild(_gourdButton); _gourdButton.Pressed+=UseGourd;
        var text=new VBoxContainer {SizeFlagsVertical=Control.SizeFlags.ShrinkCenter}; row.AddChild(text);
        _gourdLabel=new Label {Text=Localization.Tr(L.GourdLabel),Theme=ChineseTheme(G.FontSize),Modulate=G.Text};
        text.AddChild(_gourdLabel);
        _gourdCount=new Label {Theme=ChineseTheme(G.FontSize),Modulate=G.Text};text.AddChild(_gourdCount);
        _gourdState=new Label {Theme=ChineseTheme(G.SmallSize),Modulate=G.Text};text.AddChild(_gourdState);
        _gourdProgress=new ProgressBar {MaxValue=CharacterDefaults.Unit,ShowPercentage=false,MouseFilter=Control.MouseFilterEnum.Ignore};hud.AddChild(_gourdProgress);
        _gourdProgress.AddThemeStyleboxOverride(WarGodSettings.FillStyle,new StyleBoxFlat {BgColor=G.Text});
        _gourdProgress.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle,new StyleBoxFlat {BgColor=G.Track});
    }
    // 切换语言后更新葫芦标题与悬浮提示文案。
    private void RefreshLocalizedGourd()
    {
        if (_gourdButton==null) return;
        _gourdButton.TooltipText=Localization.Tr(L.GourdTooltip);
        if (_gourdLabel!=null) _gourdLabel.Text=Localization.Tr(L.GourdLabel);
    }
    // 随武将切换刷新葫芦和两项战斗数值。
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
        _gourdCount.Text=Localization.Format(L.GourdCount,_actor.GourdCharges,G.Capacity);
        _gourdState.Text=Localization.Tr(_actor.IsDrinking?L.GourdDrinking:_actor.GourdCharges<=0?L.GourdEmpty:_actor.Health>=_actor.Definition.MaxHealth?L.GourdFull:_paused || !_actor.CanDrink?L.GourdBusy:L.GourdReady);
        _gourdHealth.Text=Localization.Format(L.GourdHealth,Mathf.Ceil(_actor.Health),_actor.Definition.MaxHealth);
        _gourdPosture.Visible=_actor.MaxPosture>0;
        _gourdPosture.Text=Localization.Format(L.PostureMeter,Mathf.Ceil(_actor.Posture),_actor.MaxPosture);
        _gourdPosture.Modulate=_actor.IsPostureBroken?PosturePresentation.Warning:PosturePresentation.Gold;
        _gourdProgress.Value=_actor.GourdProgress;
    }
}
