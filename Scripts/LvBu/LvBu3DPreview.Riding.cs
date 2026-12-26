using Godot;
using C = LvBuBiography.RidingSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private Button _mountButton;
    private Label _mountHint;
    private bool _cachedMountNearby;
    private Vector3 _lastMountCheckActorPos = new(float.NaN, 0f, 0f);
    private Vector3 _lastMountCheckHorsePos = new(float.NaN, 0f, 0f);
    private bool _lastMountCheckHorseVisible;

    // 触发骑乘状态下的重攻击输入。
    private void UseMountedStrongAttack()
    {
        if(_paused)return;
        _demo=false;_actor.TryUseMountedStrongAttack();
    }

    // 处理召马、上马与下马切换，上马时保持当前镜头缩放不变。
    private void ToggleMount()
    {
        if(_paused || _horse==null || _horse.IsTransitioning || _actor.IsActing)return;
        if(_actor.IsMounted)
        {
            if(!_actor.CanDismount)return;
            _horse.TryDismount();
        }
        else if(!_horse.CanMount(_actor))
        {
            if(_horse.TryCall(_actor,_camera))_demo=false;
        }
        else if(_horse.TryMount(_actor))
        {
            _demo=false;
        }
        _lastMountCheckActorPos = new(float.NaN, 0f, 0f);
        UpdateRidingControls();UpdateCamera();
    }
    // 创建上下马交互按钮与骑乘状态提示标签。
    private void BuildRidingControls(BoxContainer parent)
    {
        if(_horse==null)return;
        _mountButton=AddButton(parent,Localization.Tr(L.RidingMountLabel),ToggleMount);
        _mountHint=new Label {Theme=ChineseTheme(LvBuCourtyard.HelpSize),Modulate=LvBuCourtyard.HelpColor};parent.AddChild(_mountHint);
    }
    // 刷新召马、骑乘攻击、马上技能与底部按键提示的多语言文案（位姿未明显移动时复用近马射线缓存）。
    private void UpdateRidingControls()
    {
        if(_mountButton==null)return;
        bool supported=_actor.Definition.UseRightHand;
        _mountButton.Visible=_mountHint.Visible=supported;
        bool nearby = false;
        if (supported && !_horse.IsCalling && !_actor.IsMounted)
        {
            Vector3 aPos = _actor.GlobalPosition, hPos = _horse.GlobalPosition;
            if (_lastMountCheckHorseVisible != _horse.Visible ||
                float.IsNaN(_lastMountCheckActorPos.X) ||
                aPos.DistanceSquaredTo(_lastMountCheckActorPos) > 0.0025f ||
                hPos.DistanceSquaredTo(_lastMountCheckHorsePos) > 0.0025f)
            {
                _cachedMountNearby = _horse.WithinMountRange(_actor);
                _lastMountCheckActorPos = aPos;
                _lastMountCheckHorsePos = hPos;
                _lastMountCheckHorseVisible = _horse.Visible;
            }
            nearby = _cachedMountNearby;
        }
        _mountButton.Text=_horse.IsTransitioning?_horse.StateLabel:_actor.IsMounted?Localization.Tr(L.RidingDismountLabel):
            _horse.IsCalling?Localization.Tr(L.HorseCallOnTheWay):nearby?Localization.Tr(L.RidingMountLabel):Localization.Tr(L.HorseCallButton);
        _mountButton.Disabled=_paused || (_actor.IsMounted?!_actor.CanDismount:!_horse.CanInteract(_actor));
        _mountHint.Text=RidingHint(nearby);
        if(_actor.IsMounted)
        {
            _attackButton.Text=Localization.Tr(L.MountedAttackButton);
            _attackButton.Disabled=_paused || !_actor.CanUseMountedBasicAttack;
            _sweepButton.Visible=true;_sweepButton.Text=Localization.Tr(L.MountedAttackStrong);
            _sweepButton.Disabled=_paused || !_actor.CanUseMountedStrongAttack;
            UpdateMountedSkillButton(_dashButton,LvBuSkillSettings.DashId,Localization.Tr(L.MountedSkillDashButton));
            string mountedQKey=_actor.Definition.SpecialSkill==LvBuSkillSettings.EarthshakerId?L.MountedSkillEarthshakerButton:L.MountedSkillThunderButton;
            UpdateMountedSkillButton(_thunderButton,_actor.Definition.SpecialSkill,Localization.Tr(mountedQKey));
            if(_actor.IsMountedAttacking && _actor.ActiveSkill!=null)_status.Text+=Localization.Tr(L.CourtyardStatusSeparator)+
                Localization.TrText(_actor.IsMountedCasting?(MountedSkillSettings.ForSkill(_actor.ActiveSkill)?.Label??_actor.ActiveSkill.DisplayName):_actor.ActiveSkill.DisplayName);
        }
        if(_actor.IsMounted)_helpLabel.Text=Localization.Tr(L.RidingHelp);
        else if(supported)_helpLabel.Text+=Localization.Tr(L.RidingGroundHelp);
    }
    // 根据主控角色当前状态提示骑乘、召马、受击或架势崩溃信息。
    private string RidingHint(bool nearby)
    {
        if(_actor.IsDefeated)return Localization.Tr(L.BattleDefeated);
        if(_actor.IsRecoveringFromFall)return Localization.Tr(L.MountedFallHelp);
        if(_actor.IsPostureBroken)return Localization.Tr(L.PostureBrokenStatus);
        if(!_actor.IsMounted)return Localization.Tr(_horse.IsCalling?L.HorseCallRunningHint:nearby?L.MountApproachHint:
            _horse.CallBlocked?L.HorseCallBlockedHint:L.HorseCallHint);
        if(_actor.IsCapturedByCombo)return Localization.Tr(L.MountedCombatCapturedHint);
        if(_actor.HitStunRemaining>0)return Localization.Tr(L.MountedCombatStaggerHint);
        if(_horse.IsTransitioning)return Localization.Tr(L.MountBusyHint);
        if(_actor.IsMountedCasting)return Localization.Tr(L.MountedSkillBusyHint);
        if(_actor.IsMountedAttacking)return Localization.Tr(L.MountedAttackBusyHint);
        return Localization.Tr(_horse.LastExitBlocked?L.RidingBlocked:L.MountedSkillReadyHint);
    }
    // 更新单个马上技能按钮的可见性、冷却文本与可点击状态。
    private void UpdateMountedSkillButton(Button button,string id,string label)
    {
        button.Visible=MountedSkillSettings.ForSkill(_actor.GetSkill(id))!=null;
        float cooldown=_actor.GetCooldownRemaining(id);
        button.Text=cooldown>0?Localization.Format(L.BattleCooldownFormat,label,cooldown):label;
        button.Disabled=_paused || !_actor.CanUseMountedSkill(id);
    }
    partial void SetupRidingValidation();
    partial void SetupMountedCombatValidation();
}
