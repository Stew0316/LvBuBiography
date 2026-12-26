using Godot;
using G = LvBuBiography.GourdSettings;
using L = LvBuBiography.LocalizationKeys;
namespace LvBuBiography;
public partial class LvBu3DPreview
{
    private TextureButton _gourdButton;
    private ShaderMaterial _gourdMaterial;
    private Label _gourdLabel, _gourdCount, _gourdState, _gourdHealth, _gourdPosture, _peerlessLabel;
    private ProgressBar _gourdProgress;
    private CharacterActor _gourdOwner;
    private float _gourdLevel, _gourdWaveTime, _gourdMotion;
    private float _gourdSipTime = G.SipEffectDuration;
    private int _gourdLastCharges;
    private float _gourdShownHealth, _gourdHealStart, _gourdHealElapsed, _gourdHealDuration;
    // 触发当前主控角色饮用葫芦回血并退出演示模式。
    private void UseGourd() { if (_paused) return; _demo = false; _actor.TryDrinkGourd(); }
    // 在葫芦上方并列显示当前主控武将的生命和架势读数。
    private void BuildGourdHud(Control root)
    {
        var hud = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _legacyGourdHud = hud;
        root.AddChild(hud); hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        hud.OffsetLeft=G.Left; hud.OffsetRight=G.Left+G.Width; hud.OffsetTop=-G.Bottom-G.Height; hud.OffsetBottom=-G.Bottom;
        _peerlessLabel=new Label {Theme=ChineseTheme(G.SmallSize),Modulate=LvBuPeerlessSettings.StackColor,Visible=false}; hud.AddChild(_peerlessLabel);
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
    // 随武将切换刷新葫芦状态并同步旧版数值标签。
    private void UpdateGourdHud()
    {
        if (_gourdButton==null) return;
        AdvanceGourdState();
        UpdateLegacyGourdLabels();
    }
    // 推进葫芦液位、回血缓动与龙髓着色器参数，供新版 HUD 与旧版按钮共用。
    private void AdvanceGourdState()
    {
        if (_gourdButton==null) return;
        int cap=Mathf.Max(1,_actor.GourdCapacity);
        float target=(float)_actor.GourdCharges/cap;
        float delta=_paused?0:(float)GetPhysicsProcessDeltaTime()*(_slow?LvBuCourtyard.SlowRate:CharacterDefaults.Unit);
        if (_gourdOwner!=_actor)
        {
            _gourdOwner=_actor;_gourdLevel=target;_gourdMotion=0;_gourdWaveTime=0;
            _gourdLastCharges=_actor.GourdCharges;_gourdSipTime=G.SipEffectDuration;
            _gourdShownHealth=_actor.Health;_gourdHealDuration=_gourdHealElapsed=0f;
        }
        else
        {
            // Charges only decrease after a successful heal, never on input or interruption.
            if (_actor.GourdCharges<_gourdLastCharges)
            {
                _gourdSipTime=0;
                _gourdHealStart=_gourdShownHealth;
                _gourdHealElapsed=0f;
                _gourdHealDuration=G.HealBarDuration;
            }
            if (_actor.GourdCharges>_gourdLastCharges)
            {
                _gourdSipTime=G.SipEffectDuration;
                _gourdShownHealth=_actor.Health;
                _gourdHealDuration=_gourdHealElapsed=0f;
            }
            _gourdLastCharges=_actor.GourdCharges;
            _gourdLevel=Mathf.MoveToward(_gourdLevel,target,G.LevelSpeed*delta);
        }
        if (_gourdHealDuration>0f)
        {
            if (_actor.Health<_gourdShownHealth)
            {
                _gourdShownHealth=_actor.Health;
                _gourdHealDuration=_gourdHealElapsed=0f;
            }
            else
            {
                _gourdHealElapsed=Mathf.Min(_gourdHealDuration,_gourdHealElapsed+delta);
                float t=_gourdHealElapsed/_gourdHealDuration;
                float eased=CharacterDefaults.Unit-(CharacterDefaults.Unit-t)*(CharacterDefaults.Unit-t);
                _gourdShownHealth=Mathf.Lerp(_gourdHealStart,_actor.Health,eased);
                if (_gourdHealElapsed>=_gourdHealDuration)
                {
                    _gourdShownHealth=_actor.Health;
                    _gourdHealDuration=_gourdHealElapsed=0f;
                }
            }
        }
        else _gourdShownHealth=_actor.Health;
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
    }
    // 刷新旧版隐藏葫芦面板的数值与状态文本，仅在调试抽屉或验证模式下调用。
    private void UpdateLegacyGourdLabels()
    {
        if (_gourdButton==null) return;
        int cap=Mathf.Max(1,_actor.GourdCapacity);
        _gourdCount.Text=Localization.Format(L.GourdCount,_actor.GourdCharges,cap);
        _gourdState.Text=Localization.Tr(_actor.IsDrinking?L.GourdDrinking:_actor.GourdCharges<=0?L.GourdEmpty:_actor.Health>=_actor.EffectiveMaxHealth?L.GourdFull:_paused || !_actor.CanDrink?L.GourdBusy:L.GourdReady);
        _gourdHealth.Text=Localization.Format(L.GourdHealth,Mathf.Ceil(_gourdShownHealth),_actor.EffectiveMaxHealth);
        _gourdPosture.Visible=_actor.MaxPosture>0;
        _gourdPosture.Text=Localization.Format(L.PostureMeter,Mathf.Ceil(_actor.Posture),_actor.MaxPosture);
        _gourdPosture.Modulate=_actor.IsPostureBroken?PosturePresentation.Warning:PosturePresentation.Gold;
        if (_peerlessLabel!=null)
        {
            bool showPeerless=_actor.SupportsPeerlessMomentum && _actor.PeerlessStacks>0;
            _peerlessLabel.Visible=showPeerless;
            if (showPeerless)
            {
                _peerlessLabel.Text=Localization.Format(L.LvBuPeerlessMomentum,_actor.PeerlessStacks,_actor.EffectivePeerlessMaxStacks);
                _peerlessLabel.Modulate=_actor.PeerlessStacks>=_actor.EffectivePeerlessMaxStacks?LvBuPeerlessSettings.MaxStackColor:LvBuPeerlessSettings.StackColor;
            }
        }
        _gourdProgress.Value=_actor.GourdProgress;
    }
}
