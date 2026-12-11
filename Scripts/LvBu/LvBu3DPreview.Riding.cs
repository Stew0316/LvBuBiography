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
            _dismountBlocked=!_horse.TryDismount();
            if(!_dismountBlocked)_weiYanAi.Reset();
        }
        else if(_horse.TryMount(_actor))
        {
            _demo=false;_dismountBlocked=false;_weiYanAi.Reset();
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
        _mountButton.Text=_horse.IsTransitioning?_horse.StateLabel:_actor.IsMounted?C.DismountLabel:C.MountLabel;
        _mountButton.Disabled=_paused || _horse.IsTransitioning || _actor.IsActing || (!_actor.IsMounted && !_horse.CanMount(_actor));
        _mountHint.Text=_horse.IsTransitioning?MountTransitionSettings.BusyHint:_actor.IsMountedCasting?MountedSkillSettings.BusyHint:_actor.IsMountedAttacking?MountedAttackSettings.BusyHint:_actor.IsMounted?(_dismountBlocked || _horse.LastExitBlocked?C.Blocked:MountedSkillSettings.ReadyHint):MountTransitionSettings.ApproachHint;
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
        if(_aiButton!=null)
        {
            _aiButton.Disabled=_actor.IsMounted;
            if(_actor.IsMounted)_aiButton.Text=C.MountedAi;
        }
        if(_actor.IsMounted)_helpLabel.Text=C.RidingHelp;
        else if(supported)_helpLabel.Text+=C.GroundHelp;
        if(_actor.IsMounted && _horse.ActualSpeed>C.MovingThreshold)_dismountBlocked=false;
    }
    private void UpdateMountedSkillButton(Button button,string id,string label)
    {
        button.Visible=MountedSkillSettings.ForSkill(_actor.GetSkill(id))!=null;
        float cooldown=_actor.GetCooldownRemaining(id);
        button.Text=cooldown>0?string.Format(BattleSettings.CooldownFormat,label,cooldown):label;
        button.Disabled=_paused || !_actor.CanUseMountedSkill(id);
    }
    partial void SetupRidingValidation();
}
