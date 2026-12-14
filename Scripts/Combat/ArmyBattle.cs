using Godot;
using System.Collections.Generic;
using C = LvBuBiography.ArmySettings;

namespace LvBuBiography;

// 每个演武场独立持有一场混战。主将决定胜负，士卒死亡只改变场上兵力。
internal sealed class ArmyBattle
{
    private readonly SoldierCombatant[] _troops;
    private readonly CharacterActor _red, _blue;
    private readonly Dictionary<Node3D, int> _pressure = new();
    private readonly float[] _start = new float[System.Enum.GetValues<ArmySide>().Length];
    private readonly float[] _bow = new float[System.Enum.GetValues<ArmySide>().Length];
    private int _cursor;
    private float _nextSearch;
    internal bool Over => _red.IsDefeated || _blue.IsDefeated;
    internal int Size { get; }
    internal float Damage { get; private set; }

    // 将同兵种的前后两组分给双方，使用镜像站位和相反的朝向。
    internal ArmyBattle(SoldierCombatant[] troops, CharacterActor red, CharacterActor blue)
    {
        _troops = troops;
        _red = red;
        _blue = blue;
        red.Battle = blue.Battle = this;
        var ranks = new int[C.Ranks.Length];
        foreach (var row in C.Ranks) Size += row.Length;
        foreach (var unit in troops)
        {
            int role = (int)unit.Role;
            int rank = ranks[role]++;
            var row = C.Ranks[role];
            bool left = rank < row.Length;
            var post = row[rank % row.Length];
            unit.Join(left ? ArmySide.Red : ArmySide.Blue, post);
        }
    }

    // 离开时清除队伍标记和材质，避免影响原有围攻和双骑对练。
    internal void Leave()
    {
        _red.Battle = _blue.Battle = null;
        foreach (var unit in _troops) unit.Join(ArmySide.None, Vector2.Zero);
    }

    // 统计主将之外仍在场的士卒，骑手和马只算一人。
    internal int Remaining(ArmySide side)
    {
        int alive = 0;
        foreach (var unit in _troops)
            if (unit.Side == side && !unit.IsDefeated) alive++;
        return alive;
    }

    // 根据攻击来源取得当前场次，普通演武没有阵营限制。
    internal static ArmyBattle Of(Node3D node) => node switch
    {
        CharacterActor general => general.Battle,
        SoldierCombatant unit => unit.Battle,
        HorseMount horse => horse.Rider?.Battle,
        _ => null
    };

    // 统一骑手、马身、步卒与武将的阵营归属。
    internal ArmySide SideOf(Node3D node)
    {
        node = AttackResolver.DamageTarget(node);
        if (node == _red) return ArmySide.Red;
        if (node == _blue) return ArmySide.Blue;
        return node is SoldierCombatant soldier ? soldier.Side : ArmySide.None;
    }

    // 混战只允许攻击存活敌军，胜负成立后立即封住同帧剩余伤害。
    internal static bool CanHit(Node3D source, Node3D target)
    {
        var battle = Of(source);
        if (battle == null) return true;
        var side = battle.SideOf(target);
        return !battle.Over && side != ArmySide.None && side != battle.SideOf(source)
            && target is not SoldierCombatant { IsDefeated: true };
    }

    // 投射物忽略发射者一方的碰撞体，但保留敌军与场景的遮挡。
    internal Godot.Collections.Array<Rid> FriendlyBodies(Node3D source)
    {
        var side = SideOf(source);
        var general = side == ArmySide.Red ? _red : _blue;
        var ids = new Godot.Collections.Array<Rid> { general.GetRid() };
        if (general.Mount != null) ids.Add(general.Mount.GetRid());
        foreach (var unit in _troops)
            if (unit.Side == side) ids.Add(unit.GetRid());
        return ids;
    }

    // 放大武将对士卒的伤害，保留主将对决和士卒互斗的原始数值。
    internal static float Scale(Node3D source, Node3D target, float damage)
    {
        if (source is CharacterActor && target is SoldierCombatant) return Mathf.Round(damage * C.GeneralDamage);
        if (source is SoldierCombatant && target is CharacterActor) return Mathf.Round(damage * C.SoldierDamage);
        return damage;
    }

    // 结算只计吕布实际扣除的生命，排除溢出伤害和友军战果。
    internal void Record(Node3D source, float damage, float previousHealth)
    {
        if (source == _red) Damage += Mathf.Min(previousHealth, damage);
    }

    // 距离、敌方承受的压力和当前仇恨共同决定下一个目标。
    private float Cost(SoldierCombatant seeker, Node3D target)
    {
        int pressure = _pressure.GetValueOrDefault(target);
        float cost = seeker.GlobalPosition.DistanceTo(AttackResolver.TargetOrigin(target)) + pressure * C.FocusCost;
        if (target is CharacterActor) cost += C.GeneralCost;
        if (seeker.Enemy == target) cost -= C.KeepTarget;
        return cost;
    }

    // 近战优先接敌，弓手分散射击。已经起手的招式不在中途换目标。
    private Node3D Choose(SoldierCombatant seeker)
    {
        var general = seeker.Side == ArmySide.Red ? _blue : _red;
        Node3D best = general.IsRecoveringFromFall ? null : general;
        float score = best == null ? float.PositiveInfinity : Cost(seeker, general);
        foreach (var enemy in _troops)
        {
            if (enemy.Side == seeker.Side || enemy.IsDefeated) continue;
            float next = Cost(seeker, enemy);
            if (next >= score) continue;
            score = next;
            best = enemy;
        }
        return best;
    }

    // 分批重选敌人，先保留已经承诺的交锋，再让空闲单位补位。
    internal void Plan(float dt)
    {
        for (int i = 0; i < _start.Length; i++) { _start[i] -= dt; _bow[i] -= dt; }
        _nextSearch -= dt;
        if (_nextSearch > 0 || Over) return;
        _nextSearch = C.AiStep;
        _pressure.Clear();
        foreach (var unit in _troops)
            if (!unit.IsDefeated && unit.Busy && unit.Enemy != null)
                _pressure[unit.Enemy] = _pressure.GetValueOrDefault(unit.Enemy) + 1;
        for (int n = 0; n < _troops.Length; n++)
        {
            var unit = _troops[(_cursor + n) % _troops.Length];
            if (unit.IsDefeated || unit.Busy) continue;
            unit.Enemy = Choose(unit);
            if (unit.Enemy != null) _pressure[unit.Enemy] = _pressure.GetValueOrDefault(unit.Enemy) + 1;
        }
        _cursor = (_cursor + 1) % _troops.Length;
    }

    // 各军独立安排出招，同一主将身边仍然限制同时进攻的近战人数。
    internal bool TryBegin(SoldierCombatant unit, HashSet<SoldierCombatant> engaged)
    {
        int side = (int)unit.Side;
        if (Over || _start[side] > 0 || (unit.Ranged && _bow[side] > 0)) return false;
        int count = 0, same = 0;
        foreach (var other in engaged)
        {
            if (other.Side != unit.Side || other.Ranged != unit.Ranged) continue;
            count++;
            if (other.Enemy == unit.Enemy) same++;
        }
        if (count >= (unit.Ranged ? C.BowLimit : C.MeleeLimit) || same >= C.HeroLimit) return false;
        _start[side] = C.SideDelay;
        if (unit.Ranged) _bow[side] = C.BowDelay;
        engaged.Add(unit);
        return true;
    }

    // 魏延以吕布为主目标，沿途会直接对付近身的红方士卒。
    internal Node3D WeiTarget()
    {
        float range = _blue.CombatOrigin.DistanceTo(_red.CombatOrigin);
        Node3D best = _red;
        if (range <= C.WeiPriority) return best;
        float closest = Mathf.Min(C.WeiIntervene, range - BattleSettings.MeleeBodyGap);
        foreach (var unit in _troops)
        {
            if (unit.Side != ArmySide.Red || unit.IsDefeated || unit.Down) continue;
            float distance = unit.GlobalPosition.DistanceTo(_blue.CombatOrigin);
            if (distance >= closest) continue;
            closest = distance;
            best = unit;
        }
        return best;
    }
}
