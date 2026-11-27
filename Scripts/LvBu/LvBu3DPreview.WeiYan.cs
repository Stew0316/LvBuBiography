using Godot;
using C = LvBuBiography.LvBuCourtyard;
using W = LvBuBiography.WeiYanSettings;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private CharacterActor _lvBu, _weiYan;
    private Button _attackButton, _thunderButton;
    private Label _characterSubtitle;
    private readonly WeiYanCombatAi _weiYanAi = new();
    private bool _combatAiEnabled = true;
    private Button _aiButton;

    private void BuildWeiYan()
    {
        if(CharacterOverride!=null)return;
        _lvBu=_actor;
        var definition=(CharacterDefinition)GD.Load<CharacterDefinition>(W.DefinitionPath).Duplicate();
        // Movement follows Lv Bu's current resource, including future tuning.
        definition.WalkSpeed=_lvBu.Definition.WalkSpeed;
        definition.RunMultiplier=_lvBu.Definition.RunMultiplier;
        definition.TurnSpeed=_lvBu.Definition.TurnSpeed;
        definition.Gravity=_lvBu.Definition.Gravity;
        _weiYan=GD.Load<PackedScene>(CharacterDefaults.BaseScene).Instantiate<CharacterActor>();
        _weiYan.Name=W.NodeName;_weiYan.Definition=definition;_weiYan.Position=W.Spawn;
        AddChild(_weiYan);_weiYan.SetHeading(C.Heading);
        _weiYan.TrailSampled+=(inner,tip)=>_bladeFx.AddTrail(inner,tip);
        _weiYan.SkillImpacted+=(skill,point)=>{if(skill.BladeWave)_bladeFx.Launch(_weiYan);};
    }

    private CharacterActor Companion=>_weiYan==null?null:(_actor==_weiYan?_lvBu:_weiYan);

    private void SwitchCharacter()
    {
        if(_weiYan==null || _actor.IsActing)return;
        _actor.Velocity=Vector3.Zero;
        _actor=Companion;
        _demo=false;_demoTime=0;_demoAttack=-1;
        _fx?.Clear();_bladeFx?.Clear();UpdateCamera();UpdateCharacterControls();
    }

    private void SimulateCompanion(float delta,float rate)
    {
        if(Companion==_weiYan && _weiYan!=null)
            _weiYanAi.Simulate(_weiYan,_lvBu,delta,rate,_combatAiEnabled && !_demo);
        else Companion?.Simulate(delta,Vector3.Zero,false,rate);
    }

    private void ResetCompanion()
    {
        if(_weiYan==null)return;
        _weiYanAi.Reset();
        _lvBu.ResetActor(C.Start,C.Heading);_weiYan.ResetActor(W.Spawn,C.Heading);
        UpdateCamera();
    }

    private void UpdateCharacterControls()
    {
        bool isWeiYan=_actor==_weiYan;
        _attackButton.Text=isWeiYan?W.AttackLabel:SlashLabel;_thunderButton.Text=isWeiYan?W.SkillLabel:C.Thunder;
        float cooldown=_actor.GetCooldownRemaining(_actor.Definition.SpecialSkill);
        if(cooldown>0)_thunderButton.Text=string.Format(BattleSettings.CooldownFormat,_thunderButton.Text,cooldown);
        _attackButton.Disabled=_paused || _actor.IsDefeated || _actor.Definition.Skills.Count==0;
        _thunderButton.Disabled=_paused || _actor.IsDefeated || _actor.IsActing || cooldown>0 || _actor.GetSkill(_actor.Definition.SpecialSkill)==null;
        if(_aiButton!=null)_aiButton.Text=_combatAiEnabled?BattleSettings.AiOn:BattleSettings.AiOff;
        _skinButton.Disabled=_actor.Definition.DefaultSkin==null;
        _characterSubtitle.Text=isWeiYan?W.Subtitle:PreviewSubtitle;
        _status.Text+=C.StatusSeparator+string.Format(BattleSettings.HealthFormat,_actor.Definition.DisplayName,_actor.Health,_actor.Definition.MaxHealth);
        if(_actor.IsDefeated)_status.Text+=C.StatusSeparator+BattleSettings.Defeated;
        if(isWeiYan)_status.Text=_status.Text.Replace(CharacterAppearance.BaseLabel,W.Appearance).Replace(WalkingStatus,W.WalkStatus);
    }
}


