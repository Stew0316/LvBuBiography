using Godot;
using System;
using System.Collections.Generic;
using C = LvBuBiography.ArmySettings;

namespace LvBuBiography;

// 每个演武场独立持有一场混战。支持单主将或多主将同场作战，士卒死亡只改变场上兵力。
internal sealed class ArmyBattle
{
    private readonly SoldierCombatant[] _troops;
    private readonly Vector3[] _troopPositions;
    private readonly CharacterActor _red, _blue;
    private readonly List<CharacterActor> _redGenerals = new();
    private readonly List<CharacterActor> _blueGenerals = new();
    private readonly Godot.Collections.Array<Rid> _redBodiesCache = new();
    private readonly Godot.Collections.Array<Rid> _blueBodiesCache = new();
    private bool _bodiesCacheDirty = true;
    private readonly Dictionary<Node3D, int> _pressure = new();
    private readonly float[] _start = new float[System.Enum.GetValues<ArmySide>().Length];
    private readonly float[] _bow = new float[System.Enum.GetValues<ArmySide>().Length];
    private int _cursor;
    private float _nextSearch;

    internal Func<bool> HasPendingBlueReinforcements { get; set; }
    internal IReadOnlyList<CharacterActor> RedGenerals => _redGenerals;
    internal IReadOnlyList<CharacterActor> BlueGenerals => _blueGenerals;
    internal bool Over => AllDefeated(_redGenerals) || (AllDefeated(_blueGenerals) && HasPendingBlueReinforcements?.Invoke() != true);
    internal int Size { get; }
    internal float Damage { get; private set; }

    // 将同兵种的前后两组分给双方，使用镜像站位和相反的朝向，并登记初始双方主将。
    internal ArmyBattle(SoldierCombatant[] troops, CharacterActor red, CharacterActor blue)
    {
        _troops = troops;
        _troopPositions = new Vector3[troops.Length];
        _red = red;
        _blue = blue;
        AddGeneral(ArmySide.Red, red);
        AddGeneral(ArmySide.Blue, blue);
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

    // 动态向指定阵营添加参战或增援武将，使其纳入敌我判定与士兵索敌。
    internal void AddGeneral(ArmySide side, CharacterActor general)
    {
        if (general == null) return;
        var list = side == ArmySide.Red ? _redGenerals : side == ArmySide.Blue ? _blueGenerals : null;
        if (list == null) return;
        if (!list.Contains(general))
        {
            list.Add(general);
            _bodiesCacheDirty = true;
        }
        general.Battle = this;
    }

    // 判断指定阵营的所有已入场主将是否全部战败。
    private static bool AllDefeated(List<CharacterActor> generals)
    {
        if (generals.Count == 0) return true;
        foreach (var general in generals)
            if (general != null && GodotObject.IsInstanceValid(general) && !general.IsDefeated) return false;
        return true;
    }

    // 计算指定阵营所有已入场武将的当前总生命值与生命上限之和。
    internal (float Health, float MaxHealth) SideHealth(ArmySide side)
    {
        var list = side == ArmySide.Red ? _redGenerals : _blueGenerals;
        float hp = 0f, maxHp = 0f;
        foreach (var general in list)
        {
            if (general == null || !GodotObject.IsInstanceValid(general)) continue;
            hp += general.Health;
            maxHp += general.EffectiveMaxHealth;
        }
        return (hp, maxHp);
    }

    // 离开时清除全部主将与士兵的队伍标记和材质，避免影响原有围攻和双骑对练。
    internal void Leave()
    {
        foreach (var general in _redGenerals) if (general != null && GodotObject.IsInstanceValid(general)) general.Battle = null;
        foreach (var general in _blueGenerals) if (general != null && GodotObject.IsInstanceValid(general)) general.Battle = null;
        foreach (var unit in _troops) unit.Join(ArmySide.None, Vector2.Zero);
        _redBodiesCache.Clear();
        _blueBodiesCache.Clear();
        _bodiesCacheDirty = true;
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

    // 统一骑手、马身、步卒与多名武将的阵营归属。
    internal ArmySide SideOf(Node3D node)
    {
        node = AttackResolver.DamageTarget(node);
        if (node is CharacterActor actor)
        {
            if (_redGenerals.Contains(actor)) return ArmySide.Red;
            if (_blueGenerals.Contains(actor)) return ArmySide.Blue;
            return ArmySide.None;
        }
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

    // 投射物忽略发射者一方全部武将与士兵的碰撞体，复用按阵营缓存的 RID 列表避免每次射箭分配。
    internal Godot.Collections.Array<Rid> FriendlyBodies(Node3D source)
    {
        var side = SideOf(source);
        if (_bodiesCacheDirty) RebuildFriendlyBodiesCache();
        var cache = side == ArmySide.Red ? _redBodiesCache : _blueBodiesCache;
        var generals = side == ArmySide.Red ? _redGenerals : _blueGenerals;
        // 坐骑在上下马时动态变化，若存在在场坐骑则构造含坐骑的临时列表，否则直接返回缓存。
        bool anyMounted = false;
        for (int i = 0; i < generals.Count; i++)
            if (GodotObject.IsInstanceValid(generals[i]) && generals[i].IsMounted) { anyMounted = true; break; }
        if (!anyMounted) return cache;
        var ids = new Godot.Collections.Array<Rid>(cache);
        for (int i = 0; i < generals.Count; i++)
            if (GodotObject.IsInstanceValid(generals[i]) && generals[i].IsMounted) ids.Add(generals[i].Mount.GetRid());
        return ids;
    }

    // 重建红蓝双方的静态友军碰撞体 RID 缓存。
    private void RebuildFriendlyBodiesCache()
    {
        _redBodiesCache.Clear();
        _blueBodiesCache.Clear();
        for (int i = 0; i < _redGenerals.Count; i++)
            if (GodotObject.IsInstanceValid(_redGenerals[i])) _redBodiesCache.Add(_redGenerals[i].GetRid());
        for (int i = 0; i < _blueGenerals.Count; i++)
            if (GodotObject.IsInstanceValid(_blueGenerals[i])) _blueBodiesCache.Add(_blueGenerals[i].GetRid());
        for (int i = 0; i < _troops.Length; i++)
        {
            var unit = _troops[i];
            if (unit.Side == ArmySide.Red) _redBodiesCache.Add(unit.GetRid());
            else if (unit.Side == ArmySide.Blue) _blueBodiesCache.Add(unit.GetRid());
        }
        _bodiesCacheDirty = false;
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

    // 距离、敌方承受的压力和当前仇恨共同决定下一个目标（复用预缓存位置避免 O(N^2) 原生属性读取）。
    private float Cost(SoldierCombatant seeker, Vector3 seekerPos, Node3D target, Vector3 targetPos)
    {
        int pressure = _pressure.GetValueOrDefault(target);
        float cost = seekerPos.DistanceTo(targetPos) + pressure * C.FocusCost;
        if (target is CharacterActor) cost += C.GeneralCost;
        if (seeker.Enemy == target) cost -= C.KeepTarget;
        return cost;
    }

    // 近战优先接敌，弓手分散射击；敌方有多名主将时自动择优切敌。
    private Node3D Choose(SoldierCombatant seeker, Vector3 seekerPos)
    {
        var enemyGenerals = seeker.Side == ArmySide.Red ? _blueGenerals : _redGenerals;
        Node3D best = null;
        float score = float.PositiveInfinity;
        for (int i = 0; i < enemyGenerals.Count; i++)
        {
            var general = enemyGenerals[i];
            if (general == null || !GodotObject.IsInstanceValid(general) || general.IsDefeated || general.IsRecoveringFromFall) continue;
            float next = Cost(seeker, seekerPos, general, AttackResolver.TargetOrigin(general));
            if (next >= score) continue;
            score = next;
            best = general;
        }
        for (int i = 0; i < _troops.Length; i++)
        {
            var enemy = _troops[i];
            if (enemy.Side == seeker.Side || enemy.IsDefeated) continue;
            float next = Cost(seeker, seekerPos, enemy, _troopPositions[i]);
            if (next >= score) continue;
            score = next;
            best = enemy;
        }
        return best;
    }

    // 按时间片分批重选敌人（单次上限 MaxPlanBatch），大兵团下平滑摊平索敌耗时并预缓存坐标。
    internal void Plan(float dt)
    {
        for (int i = 0; i < _start.Length; i++) { _start[i] -= dt; _bow[i] -= dt; }
        _nextSearch -= dt;
        if (_nextSearch > 0 || Over || _troops.Length == 0) return;
        _nextSearch = C.AiStep;
        int total = _troops.Length;
        int batchCount = Mathf.Min(total, C.MaxPlanBatch);
        _pressure.Clear();
        for (int i = 0; i < total; i++)
        {
            var unit = _troops[i];
            if (unit.IsDefeated) continue;
            _troopPositions[i] = unit.GlobalPosition;
            int offsetFromCursor = (i - _cursor + total) % total;
            bool inThisBatch = offsetFromCursor < batchCount;
            if ((unit.Busy || !inThisBatch) && unit.Enemy != null)
                _pressure[unit.Enemy] = _pressure.GetValueOrDefault(unit.Enemy) + 1;
        }
        for (int n = 0; n < batchCount; n++)
        {
            int idx = (_cursor + n) % total;
            var unit = _troops[idx];
            if (unit.IsDefeated || unit.Busy) continue;
            unit.Enemy = Choose(unit, _troopPositions[idx]);
            if (unit.Enemy != null) _pressure[unit.Enemy] = _pressure.GetValueOrDefault(unit.Enemy) + 1;
        }
        _cursor = (total <= C.MaxPlanBatch ? _cursor + 1 : _cursor + batchCount) % total;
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

    // 保留旧入口：魏延以吕布为主目标，沿途直接对付近身红方士卒。
    internal Node3D WeiTarget() => GeneralTarget(_blue);

    // 为任意参战武将选择敌对目标：按阵营优先锁定最近敌方主将，距离较远时顺手清扫拦路敌兵。
    internal Node3D GeneralTarget(CharacterActor general)
    {
        if (!GodotObject.IsInstanceValid(general)) return GodotObject.IsInstanceValid(_red) ? _red : null;
        ArmySide mySide = SideOf(general);
        ArmySide enemySide = mySide == ArmySide.Red ? ArmySide.Blue : ArmySide.Red;
        var enemyGenerals = enemySide == ArmySide.Red ? _redGenerals : _blueGenerals;
        CharacterActor primaryEnemy = null;
        float bestDist = float.PositiveInfinity;
        foreach (var candidate in enemyGenerals)
        {
            if (!GodotObject.IsInstanceValid(candidate) || candidate.IsDefeated) continue;
            float d = general.CombatOrigin.DistanceTo(candidate.CombatOrigin);
            if (d < bestDist) { bestDist = d; primaryEnemy = candidate; }
        }
        if (primaryEnemy == null)
        {
            primaryEnemy = enemySide == ArmySide.Red ? _red : _blue;
            bestDist = GodotObject.IsInstanceValid(primaryEnemy) ? general.CombatOrigin.DistanceTo(primaryEnemy.CombatOrigin) : float.PositiveInfinity;
        }
        Node3D best = primaryEnemy;
        if (bestDist <= C.WeiPriority) return best;
        float closest = Mathf.Min(C.WeiIntervene, bestDist - BattleSettings.MeleeBodyGap);
        float closestSq = closest * closest;
        foreach (var unit in _troops)
        {
            if (unit.Side != enemySide || unit.IsDefeated || unit.Down) continue;
            float distSq = unit.GlobalPosition.DistanceSquaredTo(general.CombatOrigin);
            if (distSq >= closestSq) continue;
            closestSq = distSq;
            best = unit;
        }
        return best;
    }
}
