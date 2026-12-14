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
    private OptionButton _profilePicker,_opponentPicker;
    private HorseProfile[] _opponentProfiles;
    private HorseProfile[] _profiles;
    private ProgressBar _staminaBar;
    private Label _horseStats,_trainingHelp;
    private StyleBoxFlat _staminaFill;

    // 切换骑战模式，入场时读取魏延的坐骑选择并保留专属模型的原色。
    private void ToggleDuel()
    {
        if(_weiYan==null || _horse==null)return;
        bool created=_enemyHorse==null;
        if(created)
        {
            _enemyHorse=GD.Load<PackedScene>(C.HorseScene).Instantiate<HorseMount>();
            _enemyHorse.Name=C.EnemyNode;
            AddChild(_enemyHorse);
        }
        var choice=_opponentProfiles[_opponentPicker.Selected];
        if(!_duel && (created || _enemyHorse.Profile!=choice))
        {
            if(!_enemyHorse.EquipProfile(choice))throw new InvalidOperationException(C.MissingMount);
            if(_enemyHorse.Profile.RidingModel==null)_enemyHorse.ApplyEnemyTack();
        }
        _duel=!_duel;
        _actor=_lvBu;
        ResetActor(false);
    }

    // 双骑和混战都收起木桩，双骑模式还要让两名武将直接上马。
    private void ResetDuel(bool demo)
    {
        if(demo)_duel=false;
        _cavalryAi.Reset();
        _dummy.SetActive(!_duel && !_armyMode);
        _trainingHelp.Text=_armyMode?ArmySettings.Goal:TrainingDummySettings.Help;
        if(!_duel)return;
        var enemy=_enemyHorse.Profile;
        _trainingHelp.Text=string.Format(C.DuelOpponent,_weiYan.Definition.DisplayName,enemy.DisplayName,enemy.ImpactPower,enemy.Stability);
        _horse.BeginDuel(_lvBu,C.PlayerStart,C.PlayerHeading,false);
        _enemyHorse.BeginDuel(_weiYan,C.EnemyStart,C.EnemyHeading,true);
    }

    // 只切换当前模式的魏延 AI，并清除上一轮的出招计时。
    private void ToggleAi()
    {
        if(_armyMode)_armyOpponent=!_armyOpponent;
        else if(_soldiers!=null && !_duel)_groupOpponent=!_groupOpponent;
        else _combatAiEnabled=!_combatAiEnabled;
        _weiYanAi.Reset();_cavalryAi.Reset();
    }

    // 为指定武将生成带姓名的坐骑列表，初始选中该武将当前的坐骑。
    private static OptionButton AddMountPicker(BoxContainer row,CharacterActor rider,HorseProfile[] choices,HorseProfile current,string hint)
    {
        var picker=new OptionButton{Theme=ChineseTheme(LvBuCourtyard.BodySize),
            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,FocusMode=Control.FocusModeEnum.None,TooltipText=hint};
        row.AddChild(picker);
        foreach(var profile in choices)
            picker.AddItem(string.Format(P.SelectorFormat,rider.Definition.DisplayName,profile.DisplayName));
        picker.Select(Array.IndexOf(choices,current));
        return picker;
    }

    // 创建双方坐骑下拉框和玩家耐力条。
    private void BuildHorseStats(BoxContainer parent)
    {
        if(_weiYan==null || _horse==null)return;
        var row=new HBoxContainer();
        parent.AddChild(row);
        _duelButton=AddButton(row,C.StartDuel,ToggleDuel);
        _profiles=P.Choices.Select(path=>GD.Load<HorseProfile>(path)).ToArray();
        _profilePicker=AddMountPicker(row,_lvBu,_profiles,_horse.Profile,P.ChooseHint);
        var standard=_weiYan.Definition.DefaultMount;
        _opponentProfiles=_profiles.Where(p=>p.RidingModel!=null).Prepend(standard).Distinct().ToArray();
        _opponentPicker=AddMountPicker(row,_weiYan,_opponentProfiles,standard,P.OpponentHint);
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

    // 混战和双骑锁定吕布，同时刷新坐骑与耐力面板。
    private void UpdateHorseStats()
    {
        if(_duelButton==null)return;
        _duelButton.Text=_duel?C.LeaveDuel:C.StartDuel;
        _switchButton.Disabled=_duel || _armyMode;
        if(_duel)_aiHelp.Text=C.DuelHelp;
        var profile=_horse.Profile;
        _profilePicker.Visible=_actor==_lvBu;
        _profilePicker.Disabled=_horse.Visible || _paused;
        _opponentPicker.Disabled=_duel || _paused;
        _horseStats.Visible=_actor==_lvBu;
        _staminaBar.Visible=_horseStats.Visible && _horse.Visible;
        _horseStats.Text=(_horse.Visible?string.Format(P.StaminaFormat,profile.DisplayName,_horse.Stamina,profile.MaxStamina):
            string.Format(P.StatsFormat,profile.DisplayName,profile.GallopSpeed,profile.MaxStamina,profile.ImpactPower,profile.Stability))+
            (_horse.Exhausted?P.Exhausted:string.Empty);
        _staminaBar.MaxValue=profile.MaxStamina;
        _staminaBar.Value=_horse.Stamina;
        _staminaFill.BgColor=_horse.Exhausted?P.TiredColor:P.StaminaColor;
    }

    // 在调试构建中按需启动骑兵和坐骑模型检查。
    partial void SetupCavalryValidation();
}
