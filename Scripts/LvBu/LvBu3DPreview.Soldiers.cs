using Godot;
using G = LvBuBiography.SoldierGroupSettings;
using C = LvBuBiography.LvBuCourtyard;
using System.Collections.Generic;
using S = LvBuBiography.SoldierSettings;
using A = LvBuBiography.SoldierAiSettings;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private SoldierDisplay _soldiers;
    private CanvasLayer _arenaHud, _soldierHud;
    private bool _viewSoldiers;
    private Button _soldierAiButton, _soldierViewButton, _soldierCloseButton;
    private readonly List<Node3D> _hiddenForSoldiers = new();

    private PanelContainer _score;
    private Label _kills, _streak, _best;
    private float _comboTime, _pulse;
    public int SoldierKills { get; private set; }
    public int SoldierCombo { get; private set; }
    public int SoldierRecord { get; private set; }

    // 开启编队时把木桩和待命武将移至场边，保留中央的包围空间。
    private Vector3 CompanionStart => _armyMode ? ArmySettings.OpponentStart : _soldiers?.AiEnabled == true && !_duel ? G.Observer : WeiYanSettings.Spawn;
    private Vector3 DummyStart => _soldiers?.AiEnabled == true ? G.Dummy : TrainingDummySettings.Spawn;

    // 在右上角显示本轮击破、当前连击和最高连击，面板不截获攻击输入。
    private void BuildScore(Control root)
    {
        _score = new PanelContainer { Name = G.Stats, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(_score);
        _score.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _score.OffsetRight = -G.PanelMargin.X;
        _score.OffsetLeft = _score.OffsetRight - G.PanelSize.X;
        _score.OffsetTop = G.PanelMargin.Y;
        _score.OffsetBottom = _score.OffsetTop + G.PanelSize.Y;
        _score.AddThemeStyleboxOverride(C.PanelStyle, new StyleBoxFlat {
            BgColor = G.Panel, BorderWidthLeft = G.Edge, BorderColor = G.Gold,
            ContentMarginLeft = G.Pad, ContentMarginRight = G.Pad,
            ContentMarginTop = C.RowGap, ContentMarginBottom = C.RowGap,
            CornerRadiusBottomRight = C.Corner, CornerRadiusTopRight = C.Corner });
        var rows = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddThemeConstantOverride(C.Separation, 0);
        _score.AddChild(rows);
        _kills = new Label { Theme = ChineseTheme(G.ScoreSize), Modulate = C.TitleColor };
        _streak = new Label { Theme = ChineseTheme(G.StreakSize), Modulate = G.Gold };
        _best = new Label { Theme = ChineseTheme(C.HelpSize), Modulate = C.SubtitleColor };
        rows.AddChild(_kills);
        rows.AddChild(_streak);
        rows.AddChild(_best);
        ResetScore();
    }

    // 只统计玩家实际造成的士卒命中，每击败一名士卒只加一次，并同步发放成长经验。
    private void CountSoldierHit(SoldierCombatant target)
    {
        if (_score == null || _duel || _demo) return;
        SoldierCombo++;
        SoldierRecord = Mathf.Max(SoldierCombo, SoldierRecord);
        if (target.IsDefeated)
        {
            SoldierKills++;
            NotifyProgressionSoldierKill(SoldierCombo);
        }
        _comboTime = G.ComboTime;
        _pulse = G.PulseTime;
        RefreshScore();
    }

    // 切换模式或重开本轮时清零所有统计。
    private void ResetScore()
    {
        if (_score == null) return;
        SoldierKills = SoldierCombo = SoldierRecord = 0;
        _zhangFeiStreakAwarded = false;
        _comboTime = _pulse = 0;
        RefreshScore();
        AdvanceScore(0);
    }

    // 更新战绩栏，混战仅将敌方士卒计入可击破总数。
    private void RefreshScore()
    {
        _kills.Text = Localization.Format(L.SoldierKills, SoldierKills, _soldiers.Battle?.Size ?? _soldiers.Combatants.Length);
        _streak.Text = Localization.Format(L.SoldierStreak, SoldierCombo);
        _best.Text = Localization.Format(L.SoldierBest, SoldierRecord);
    }

    // 连击数字命中时短暂放大，计时与暂停、慢放同步。
    private void AdvanceScore(float dt)
    {
        if (_score == null) return;
        _score.Visible = _combatHud == null && !_duel && !_demo;
        if (_comboTime > 0 && (_comboTime -= dt) <= 0)
        {
            SoldierCombo = 0;
            RefreshScore();
        }
        _pulse = Mathf.Max(0, _pulse - dt);
        float t = _pulse / G.PulseTime;
        _streak.PivotOffset = _streak.Size * S.Half;
        _streak.Scale = Vector2.One * (S.Full + G.PulseScale * Mathf.Sin(t * Mathf.Pi));
        _streak.Modulate = G.Gold.Lerp(G.Bright, t);
    }

    // 绑定当前操控武将，提供独立的士卒进攻开关和近看返回按钮。
    private void BuildSoldierControls(CanvasLayer arena, HBoxContainer buttons)
    {
        _soldiers.PlayerHorse = _horse;
        if (_horse != null) _horse.Formation = _soldiers;
        foreach (var unit in _soldiers.Combatants) unit.ControlledActor = () => _actor;
        _arenaHud = arena;
        _soldierViewButton = AddButton(buttons, Localization.Tr(L.SoldierOpen), ToggleSoldiers);
        _soldierAiButton = AddButton(buttons, Localization.Tr(L.SoldierAiOn), ToggleSoldierAi);
        _soldierHud = new CanvasLayer { Visible = false };
        AddChild(_soldierHud);
        var row = new HBoxContainer { Position = LvBuCourtyard.TitlePosition };
        _soldierHud.AddChild(row);
        _soldierCloseButton = AddButton(row, Localization.Tr(L.SoldierClose), ToggleSoldiers);
    }

    // 切换语言后刷新小兵展示按钮、士兵 AI 按钮及战绩统计。
    private void RefreshLocalizedSoldiers()
    {
        if (_soldiers == null) return;
        if (_soldierViewButton != null) _soldierViewButton.Text = Localization.Tr(L.SoldierOpen);
        if (_soldierCloseButton != null) _soldierCloseButton.Text = Localization.Tr(L.SoldierClose);
        if (_soldierAiButton != null) _soldierAiButton.Text = Localization.Tr(_soldiers.AiEnabled ? L.SoldierAiOn : L.SoldierAiOff);
        if (_score != null) RefreshScore();
    }

    // 士卒开关与魏延 AI 分离，双骑对练时保持原设置。
    private void ToggleSoldierAi()
    {
        if (_duel || _viewSoldiers) return;
        _soldiers.ToggleAi();
        _soldierAiButton.Text = Localization.Tr(_soldiers.AiEnabled ? L.SoldierAiOn : L.SoldierAiOff);
    }

    // 纯展示时隐藏武将和军旗，返回时恢复交战状态与镜头。
    private void ToggleSoldiers()
    {
        if (BattleEnded) return;
        _viewSoldiers = !_viewSoldiers;
        _standards.Visible = _armyMode && !_viewSoldiers;
        _arenaHud.Visible = !_viewSoldiers;
        _soldierHud.Visible = _viewSoldiers;
        _fx.ProcessMode = _bladeFx.ProcessMode = _viewSoldiers || _paused ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
        _soldiers.SetFormation(_viewSoldiers);
        if (_viewSoldiers)
        {
            foreach (Node3D node in new Node3D[] { _lvBu, _weiYan, _zhaoYun, _dummy, _horse, _enemyHorse, _fx, _bladeFx, _zhaoYunFx })
            {
                if (node == null || !node.Visible) continue;
                _hiddenForSoldiers.Add(node);
                node.Hide();
            }
            _camera.Size = S.ViewHeight;
            _camera.Position = S.Focus + S.ViewOffset;
            _camera.LookAt(S.Focus);
            return;
        }
        foreach (var node in _hiddenForSoldiers) node.Show();
        _hiddenForSoldiers.Clear();
        UpdateCamera();
    }
}
