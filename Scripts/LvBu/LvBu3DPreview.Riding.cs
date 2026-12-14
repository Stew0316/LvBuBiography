using Godot;
using C = LvBuBiography.RidingSettings;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private Button _mountButton;
    private Label _mountHint;
    private bool _dismountBlocked;

    private void UseMountedStrongAttack()
    {
        if(_paused)return;
        _demo=false;_actor.TryUseMountedStrongAttack();
    }

    private void ToggleMount()
    {
        if(_paused || _horse==null || _horse.IsTransitioning || _actor.IsActing)return;
        if(_actor.IsMounted)
        {
            if(!_actor.CanDismount)return;
            _dismountBlocked=!_horse.TryDismount();
        }
        else if(!_horse.CanMount(_actor))
        {
            if(_horse.TryCall(_actor,_camera))_demo=false;
        }
        else if(_horse.TryMount(_actor))
        {
            _demo=false;_dismountBlocked=false;
            _zoom=Mathf.Min(_zoom,LvBuCourtyard.NearSize);
        }
        UpdateRidingControls();UpdateCamera();
    }
    private void BuildRidingControls(BoxContainer parent)
    {
        if(_horse==null)return;
        _mountButton=AddButton(parent,C.MountLabel,ToggleMount);
        _mountHint=new Label {Theme=ChineseTheme(LvBuCourtyard.HelpSize),Modulate=LvBuCourtyard.HelpColor};parent.AddChild(_mountHint);
    }
    private void UpdateRidingControls()
    {
        if(_mountButton==null)return;
        bool supported=_actor.Definition.UseRightHand;
        _mountButton.Visible=_mountHint.Visible=supported;
        bool nearby=supported && !_horse.IsCalling && _horse.WithinMountRange(_actor);
        _mountButton.Text=_horse.IsTransitioning?_horse.StateLabel:_actor.IsMounted?C.DismountLabel:
            _horse.IsCalling?HorseCallSettings.OnTheWay:nearby?C.MountLabel:HorseCallSettings.Button;
        _mountButton.Disabled=_paused || (_actor.IsMounted?!_actor.CanDismount:!_horse.CanInteract(_actor));
        _mountHint.Text=RidingHint(nearby);
        if(_actor.IsMounted)
        {
            _attackButton.Text=MountedAttackSettings.ButtonLabel;
            _attackButton.Disabled=_paused || !_actor.CanUseMountedBasicAttack;
            _sweepButton.Visible=true;_sweepButton.Text=MountedAttackSettings.StrongLabel;
            _sweepButton.Disabled=_paused || !_actor.CanUseMountedStrongAttack;
            UpdateMountedSkillButton(_dashButton,LvBuSkillSettings.DashId,MountedSkillSettings.DashLabel);
            UpdateMountedSkillButton(_thunderButton,_actor.Definition.SpecialSkill,MountedSkillSettings.ThunderLabel);
            if(_actor.IsMountedAttacking)_status.Text+=LvBuCourtyard.StatusSeparator+
                (_actor.IsMountedCasting?MountedSkillSettings.ForSkill(_actor.ActiveSkill).Label:_actor.ActiveSkill.DisplayName);
        }
        if(_actor.IsMounted)_helpLabel.Text=C.RidingHelp;
        else if(supported)_helpLabel.Text+=C.GroundHelp;
        if(_actor.IsMounted && _horse.ActualSpeed>C.MovingThreshold)_dismountBlocked=false;
    }
    // 根据主控角色当前状态提示骑乘、召马、受击或架势崩溃信息。
    private string RidingHint(bool nearby)
    {
        if(_actor.IsDefeated)return BattleSettings.Defeated;
        if(_actor.IsRecoveringFromFall)return MountedFallSettings.Help;
        if(_actor.IsPostureBroken)return PosturePresentation.Status;
        if(!_actor.IsMounted)return _horse.IsCalling?HorseCallSettings.RunningHint:nearby?MountTransitionSettings.ApproachHint:
            _horse.CallBlocked?HorseCallSettings.BlockedHint:HorseCallSettings.Hint;
        if(_actor.IsCapturedByCombo)return MountedCombatSettings.CapturedHint;
        if(_actor.HitStunRemaining>0)return MountedCombatSettings.StaggerHint;
        if(_horse.IsTransitioning)return MountTransitionSettings.BusyHint;
        if(_actor.IsMountedCasting)return MountedSkillSettings.BusyHint;
        if(_actor.IsMountedAttacking)return MountedAttackSettings.BusyHint;
        return _dismountBlocked || _horse.LastExitBlocked?C.Blocked:MountedSkillSettings.ReadyHint;
    }
    private void UpdateMountedSkillButton(Button button,string id,string label)
    {
        button.Visible=MountedSkillSettings.ForSkill(_actor.GetSkill(id))!=null;
        float cooldown=_actor.GetCooldownRemaining(id);
        button.Text=cooldown>0?string.Format(BattleSettings.CooldownFormat,label,cooldown):label;
        button.Disabled=_paused || !_actor.CanUseMountedSkill(id);
    }
    partial void SetupRidingValidation();
    partial void SetupMountedCombatValidation();
}
