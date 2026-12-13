using Godot;
using System.Collections.Generic;
using S = LvBuBiography.SoldierSettings;
using A = LvBuBiography.SoldierAiSettings;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private SoldierDisplay _soldiers;
    private CanvasLayer _arenaHud, _soldierHud;
    private bool _viewSoldiers;
    private Button _soldierAiButton;
    private readonly List<Node3D> _hiddenForSoldiers = new();

    // 绑定当前操控武将，提供独立的士卒进攻开关和近看返回按钮。
    private void BuildSoldierControls(CanvasLayer arena, HBoxContainer buttons)
    {
        foreach (var unit in _soldiers.Combatants) unit.ControlledActor = () => _actor;
        _arenaHud = arena;
        AddButton(buttons, S.Open, ToggleSoldiers);
        _soldierAiButton = AddButton(buttons, A.On, ToggleSoldierAi);
        _soldierHud = new CanvasLayer { Visible = false };
        AddChild(_soldierHud);
        var row = new HBoxContainer { Position = LvBuCourtyard.TitlePosition };
        _soldierHud.AddChild(row);
        AddButton(row, S.Close, ToggleSoldiers);
    }

    // 士卒开关与魏延 AI 分离，双骑对练时保持原设置。
    private void ToggleSoldierAi()
    {
        if (_duel || _viewSoldiers) return;
        _soldiers.ToggleAi();
        _soldierAiButton.Text = _soldiers.AiEnabled ? A.On : A.Off;
    }

    // 纯展示时关闭交互并隐藏武将，返回时恢复演武状态与镜头。
    private void ToggleSoldiers()
    {
        _viewSoldiers = !_viewSoldiers;
        _arenaHud.Visible = !_viewSoldiers;
        _soldierHud.Visible = _viewSoldiers;
        _soldiers.SetFormation(_viewSoldiers);
        if (_viewSoldiers)
        {
            foreach (Node3D node in new Node3D[] { _lvBu, _weiYan, _dummy, _horse, _enemyHorse, _fx, _bladeFx })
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
