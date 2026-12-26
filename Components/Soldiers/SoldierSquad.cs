using Godot;

namespace LvBuBiography;

// 可复用的兵团组件：封装四兵种原型实例化、活动边界与布阵中心，拖入任意新关卡并设定边界即可直接刷兵参战。
[GlobalClass]
public partial class SoldierSquad : Node3D
{
    [Export] public Vector4 ArenaBounds { get; set; } = ComponentSettings.DefaultSoldierArenaBounds;
    [Export] public bool UseNodePositionAsOrigin { get; set; } = true;
    [Export] public bool StartAiEnabled { get; set; } = true;

    public SoldierDisplay Formation { get; private set; }
    private CharacterActor _target;
    private System.Func<CharacterActor> _targetProvider;

    // 自动实例化底层 SoldierDisplay 并注入当前关卡的布阵中心与走位边界。
    public override void _Ready()
    {
        if (Formation != null) return;
        Formation = GD.Load<PackedScene>(ComponentSettings.SoldierDisplayBaseScene).Instantiate<SoldierDisplay>();
        Formation.Name = ComponentSettings.FormationNodeName;
        AddChild(Formation);

        Vector3 origin = UseNodePositionAsOrigin ? GlobalPosition : LvBuCourtyard.Start;
        Formation.ConfigureArea(origin, ArenaBounds);
        if (Formation.AiEnabled != StartAiEnabled)
            Formation.ToggleAi();
        Formation.ResetPatrol();
    }

    // 运行时更新兵团布阵中心与走位边界（minX, maxX, minZ, maxZ）。
    public void ConfigureArea(Vector3 origin, Vector4 arenaBounds)
    {
        ArenaBounds = arenaBounds;
        Formation?.ConfigureArea(origin, arenaBounds);
    }

    // 绑定兵团当前围攻的目标武将（以及可选的玩家坐骑引用）。
    public void BindTarget(CharacterActor target, HorseMount playerHorse = null)
    {
        _target = target;
        _targetProvider ??= () => _target;
        if (Formation == null) return;
        Formation.PlayerHorse = playerHorse;
        if (Formation.Combatants == null) return;
        foreach (var unit in Formation.Combatants)
            unit.ControlledActor = _targetProvider;
    }

    // 开启或关闭两军混战阵营编组。
    public void SetArmyBattle(CharacterActor redGeneral, CharacterActor blueGeneral, bool enabled)
        => Formation?.SetBattle(redGeneral, blueGeneral, enabled);

    // 复位整支兵团的血量、站位与进攻节奏。
    public void ResetSquad(bool hidden = false) => Formation?.ResetPatrol(hidden);

    // 推进兵团 AI、走位、弓箭射击与骑兵动画。
    public void Advance(float elapsed, bool paused = false)
    {
        if (paused || Formation == null) return;
        CharacterActor target = GodotObject.IsInstanceValid(_target) ? _target : null;
        Formation.Advance(elapsed, false, target);
    }
}
