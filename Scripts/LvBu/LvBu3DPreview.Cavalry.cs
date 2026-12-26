using Godot;
using System;
using System.Linq;
using C=LvBuBiography.CavalrySettings;
using P=LvBuBiography.HorseProfileSettings;
using L=LvBuBiography.LocalizationKeys;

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
        int selectedIndex = Mathf.Clamp(_opponentPicker.Selected, 0, _opponentProfiles.Length - 1);
        var choice=_opponentProfiles[selectedIndex];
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
        RefreshTrainingHelp();
        if(!_duel)return;
        _horse.BeginDuel(_lvBu,C.PlayerStart,C.PlayerHeading,false);
        _enemyHorse.BeginDuel(_weiYan,C.EnemyStart,C.EnemyHeading,true);
    }

    // 依据当前模式刷新训练木桩、两军混战目标或双骑对手信息提示。
    private void RefreshTrainingHelp()
    {
        if(_trainingHelp==null)return;
        if(_duel && _enemyHorse?.Profile!=null)
        {
            var enemy=_enemyHorse.Profile;
            _trainingHelp.Text=Localization.Format(L.CavalryDuelOpponent,
                Localization.TrText(_weiYan.Definition.DisplayName),
                Localization.TrText(enemy.DisplayName),
                enemy.ImpactPower,enemy.Stability);
            return;
        }
        _trainingHelp.Text=Localization.Tr(_armyMode?L.ArmyGoal:L.DummyHelp);
    }

    // 只切换当前模式的敌将 AI，并清除上一轮的出招计时。
    private void ToggleAi()
    {
        if(_armyMode)_armyOpponent=!_armyOpponent;
        else if(_multiGeneralMode)_combatAiEnabled=!_combatAiEnabled;
        else if(_soldiers!=null && !_duel)_groupOpponent=!_groupOpponent;
        else _combatAiEnabled=!_combatAiEnabled;
        _weiYanAi.Reset();_zhaoYunAi.Reset();_cavalryAi.Reset();
    }

    // 为指定武将生成带姓名的坐骑列表，初始选中该武将当前的坐骑。
    private static OptionButton AddMountPicker(BoxContainer row,CharacterActor rider,HorseProfile[] choices,HorseProfile current,string hintKey)
    {
        var picker=new OptionButton{Theme=ChineseTheme(LvBuCourtyard.BodySize),
            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,FocusMode=Control.FocusModeEnum.None,TooltipText=Localization.Tr(hintKey)};
        row.AddChild(picker);
        foreach(var profile in choices)
            picker.AddItem(Localization.Format(L.HorseSelectorFormat,Localization.TrText(rider.Definition.DisplayName),Localization.TrText(profile.DisplayName)));
        picker.Select(Mathf.Max(0, Array.IndexOf(choices,current)));
        return picker;
    }

    // 切换语言后刷新坐骑下拉框的各项文案与悬浮提示。
    private static void RefreshMountPicker(OptionButton picker,CharacterActor rider,HorseProfile[] choices,string hintKey)
    {
        if(picker==null || rider==null || choices==null)return;
        picker.TooltipText=Localization.Tr(hintKey);
        for(int i=0;i<choices.Length && i<picker.ItemCount;i++)
            picker.SetItemText(i,Localization.Format(L.HorseSelectorFormat,Localization.TrText(rider.Definition.DisplayName),Localization.TrText(choices[i].DisplayName)));
    }

    // 切换语言后同步骑兵对练、坐骑选择列表与对手属性提示。
    private void RefreshLocalizedCavalry()
    {
        RefreshTrainingHelp();
        RefreshMountPicker(_profilePicker,_lvBu,_profiles,L.HorseChooseHint);
        RefreshMountPicker(_opponentPicker,_weiYan,_opponentProfiles,L.HorseOpponentHint);
        UpdateHorseStats();
    }

    // 创建双方坐骑下拉框和玩家耐力条。
    private void BuildHorseStats(BoxContainer parent)
    {
        if(_weiYan==null || _horse==null)return;
        var row=new HBoxContainer();
        parent.AddChild(row);
        _duelButton=AddButton(row,Localization.Tr(L.CavalryStartDuel),ToggleDuel);
        _profiles=P.Choices.Select(path=>GD.Load<HorseProfile>(path)).ToArray();
        _profilePicker=AddMountPicker(row,_lvBu,_profiles,_horse.Profile,L.HorseChooseHint);
        var standard=_weiYan.Definition.DefaultMount;
        _opponentProfiles=_profiles.Where(p=>p.RidingModel!=null).Prepend(standard).Distinct().ToArray();
        _opponentPicker=AddMountPicker(row,_weiYan,_opponentProfiles,standard,L.HorseOpponentHint);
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
        _duelButton.Text=Localization.Tr(_duel?L.CavalryLeaveDuel:L.CavalryStartDuel);
        _switchButton.Disabled=_duel || _armyMode || _multiGeneralMode;
        if(_duel)_aiHelp.Text=Localization.Tr(L.CavalryDuelHelp);
        var profile=_horse.Profile;
        _profilePicker.Visible=_actor==_lvBu;
        _profilePicker.Disabled=_horse.Visible || _paused;
        _opponentPicker.Disabled=_duel || _paused;
        _horseStats.Visible=_actor==_lvBu;
        _staminaBar.Visible=_horseStats.Visible && _horse.Visible;
        string horseName=Localization.TrText(profile.DisplayName);
        _horseStats.Text=(_horse.Visible?Localization.Format(L.HorseStaminaFormat,horseName,_horse.Stamina,profile.MaxStamina):
            Localization.Format(L.HorseStatsFormat,horseName,profile.GallopSpeed,profile.MaxStamina,profile.ImpactPower,profile.Stability))+
            (_horse.Exhausted?Localization.Tr(L.HorseExhausted):string.Empty);
        _staminaBar.MaxValue=profile.MaxStamina;
        _staminaBar.Value=_horse.Stamina;
        _staminaFill.BgColor=_horse.Exhausted?P.TiredColor:P.StaminaColor;
    }

    // 在调试构建中按需启动骑兵和坐骑模型检查。
    partial void SetupCavalryValidation();
}
