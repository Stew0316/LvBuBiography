using Godot;
using System;
using System.Linq;
using C=LvBuBiography.CavalrySettings;
using P=LvBuBiography.HorseProfileSettings;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private HorseMount _enemyHorse;
    private bool _duel;
    private readonly CavalryAi _cavalryAi=new();
    private Button _duelButton,_switchButton;
    private OptionButton _profilePicker;
    private HorseProfile[] _profiles;
    private ProgressBar _staminaBar;
    private Label _horseStats,_trainingHelp;
    private StyleBoxFlat _staminaFill;

    private void ToggleDuel()
    {
        if(_weiYan==null || _horse==null)return;
        if(_enemyHorse==null)
        {
            _enemyHorse=GD.Load<PackedScene>(C.HorseScene).Instantiate<HorseMount>();
            _enemyHorse.Name=C.EnemyNode;
            AddChild(_enemyHorse);
            if(!_enemyHorse.EquipProfile(_weiYan.Definition.DefaultMount))throw new InvalidOperationException(C.MissingMount);
            if(_enemyHorse.Profile.RidingModel==null)_enemyHorse.ApplyEnemyTack();
        }
        _duel=!_duel;
        _actor=_lvBu;
        ResetActor(false);
    }

    private void ResetDuel(bool demo)
    {
        if(demo)_duel=false;
        _cavalryAi.Reset();
        _dummy.SetActive(!_duel);
        _trainingHelp.Text=TrainingDummySettings.Help;
        if(!_duel)return;
        var enemy=_enemyHorse.Profile;
        _trainingHelp.Text=string.Format(C.DuelOpponent,_weiYan.Definition.DisplayName,enemy.DisplayName,enemy.ImpactPower,enemy.Stability);
        _horse.BeginDuel(_lvBu,C.PlayerStart,C.PlayerHeading,false);
        _enemyHorse.BeginDuel(_weiYan,C.EnemyStart,C.EnemyHeading,true);
    }

    private void ToggleAi()
    {
        _combatAiEnabled=!_combatAiEnabled;
        _weiYanAi.Reset();_cavalryAi.Reset();
    }

    private void BuildHorseStats(BoxContainer parent)
    {
        if(_weiYan==null || _horse==null)return;
        var row=new HBoxContainer();
        parent.AddChild(row);
        _duelButton=AddButton(row,C.StartDuel,ToggleDuel);
        _profiles=P.Choices.Select(path=>GD.Load<HorseProfile>(path)).ToArray();
        _profilePicker=new OptionButton{Theme=ChineseTheme(LvBuCourtyard.BodySize),
            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,FocusMode=Control.FocusModeEnum.None,TooltipText=P.ChooseHint};
        row.AddChild(_profilePicker);
        foreach(var profile in _profiles)_profilePicker.AddItem(profile.DisplayName);
        _profilePicker.Select(Array.IndexOf(_profiles,_horse.Profile));
        _profilePicker.ItemSelected+=index=>{
            if(_horse.Visible || !_horse.EquipProfile(_profiles[index]))
                _profilePicker.Select(Array.IndexOf(_profiles,_horse.Profile));
            UpdateHorseStats();
        };
        _horseStats=new Label{Theme=ChineseTheme(LvBuCourtyard.HelpSize),Modulate=LvBuCourtyard.TitleColor};
        parent.AddChild(_horseStats);
        _staminaBar=new ProgressBar{ShowPercentage=false,CustomMinimumSize=P.BarSize,MouseFilter=Control.MouseFilterEnum.Ignore};
        _staminaFill=new StyleBoxFlat{BgColor=P.StaminaColor};
        _staminaBar.AddThemeStyleboxOverride(WarGodSettings.FillStyle,_staminaFill);
        _staminaBar.AddThemeStyleboxOverride(WarGodSettings.BackgroundStyle,new StyleBoxFlat{BgColor=LvBuCourtyard.Panel});
        parent.AddChild(_staminaBar);
    }

    private void UpdateHorseStats()
    {
        if(_duelButton==null)return;
        _duelButton.Text=_duel?C.LeaveDuel:C.StartDuel;
        _switchButton.Disabled=_duel;
        if(_duel)_aiHelp.Text=C.DuelHelp;
        var profile=_horse.Profile;
        _profilePicker.Visible=_actor==_lvBu;
        _profilePicker.Disabled=_horse.Visible || _paused;
        _horseStats.Visible=_actor==_lvBu;
        _staminaBar.Visible=_horseStats.Visible && _horse.Visible;
        _horseStats.Text=(_horse.Visible?string.Format(P.StaminaFormat,profile.DisplayName,_horse.Stamina,profile.MaxStamina):
            string.Format(P.StatsFormat,profile.DisplayName,profile.GallopSpeed,profile.MaxStamina,profile.ImpactPower,profile.Stability))+
            (_horse.Exhausted?P.Exhausted:string.Empty);
        _staminaBar.MaxValue=profile.MaxStamina;
        _staminaBar.Value=_horse.Stamina;
        _staminaFill.BgColor=_horse.Exhausted?P.TiredColor:P.StaminaColor;
    }

    partial void SetupCavalryValidation();
}
