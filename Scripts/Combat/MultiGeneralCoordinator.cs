using Godot;
using System.Collections.Generic;
using D = LvBuBiography.CharacterDefaults;
using M = LvBuBiography.MultiGeneralSettings;

namespace LvBuBiography;

// 第六阶段：多武将协同调度器，负责主攻/侧翼/掩护职责分配、站位防重叠与强力技能错峰防连控。
public sealed class MultiGeneralCoordinator
{
    public int StaggeredHeavyBlocks { get; private set; }
    public int RoleReassignCount { get; private set; }
    public int CoverAssignmentCount { get; private set; }
    public float GlobalHeavyCooldownRemaining => _globalHeavyCooldown;
    public float GlobalUltimateCooldownRemaining => _globalUltimateCooldown;
    public CharacterActor PrimaryAttacker => _primary;
    public IReadOnlyList<CharacterActor> ActiveGenerals => _generals;

    private readonly List<CharacterActor> _generals = new();
    private readonly Dictionary<CharacterActor, GeneralCombatRole> _roles = new();
    private readonly Dictionary<CharacterActor, float> _flankSigns = new();
    private readonly Dictionary<CharacterActor, CharacterActor> _coverTargets = new();
    private CharacterActor _primary;
    private CharacterActor _lastHeavyCaster;
    private float _reassignTimer;
    private float _globalHeavyCooldown;
    private float _globalUltimateCooldown;

    // 清空已登记武将、职责分配、强技错峰冷却与协同统计。
    public void Reset()
    {
        _generals.Clear();
        _roles.Clear();
        _flankSigns.Clear();
        _coverTargets.Clear();
        _primary = null;
        _lastHeavyCaster = null;
        _reassignTimer = 0f;
        _globalHeavyCooldown = 0f;
        _globalUltimateCooldown = 0f;
        StaggeredHeavyBlocks = 0;
        RoleReassignCount = 0;
        CoverAssignmentCount = 0;
    }

    // 登记一名参与多将协同作战的敌将并初始化其侧翼方向。
    public void Register(CharacterActor general)
    {
        if (general == null || _generals.Contains(general)) return;
        _generals.Add(general);
        _roles[general] = _generals.Count == 1 ? GeneralCombatRole.Primary : GeneralCombatRole.Flanker;
        _flankSigns[general] = (_generals.Count % 2 == 0) ? D.Unit : -D.Unit;
        if (_primary == null && !general.IsDefeated) _primary = general;
        _reassignTimer = 0f;
    }

    // 从协同名单中移除指定武将并清理其职责映射。
    public void Unregister(CharacterActor general)
    {
        if (general == null) return;
        _generals.Remove(general);
        _roles.Remove(general);
        _flankSigns.Remove(general);
        _coverTargets.Remove(general);
        if (_primary == general) _primary = null;
        if (_lastHeavyCaster == general) _lastHeavyCaster = null;
        _reassignTimer = 0f;
    }

    // 推进全局强技/大招错峰计时，并按周期根据距离、破防状态与残血友军重新分配各将职责。
    public void Advance(float elapsed, CharacterActor player)
    {
        if (elapsed <= 0f) return;
        PruneInvalidGenerals();
        _globalHeavyCooldown = Mathf.Max(0f, _globalHeavyCooldown - elapsed);
        _globalUltimateCooldown = Mathf.Max(0f, _globalUltimateCooldown - elapsed);
        _reassignTimer -= elapsed;
        if (_reassignTimer > 0f && GodotObject.IsInstanceValid(_primary) && _primary is { IsDefeated: false, IsPostureBroken: false }) return;
        _reassignTimer = M.RoleReassignInterval;
        ReassignRoles(player);
    }

    // 清理已销毁的武将引用，防止协同表残留失效对象。
    private void PruneInvalidGenerals()
    {
        for (int i = _generals.Count - 1; i >= 0; i--)
        {
            var general = _generals[i];
            if (general != null && GodotObject.IsInstanceValid(general)) continue;
            _generals.RemoveAt(i);
            if (general != null)
            {
                _roles.Remove(general);
                _flankSigns.Remove(general);
                _coverTargets.Remove(general);
                if (_primary == general) _primary = null;
                if (_lastHeavyCaster == general) _lastHeavyCaster = null;
            }
        }
        if (_lastHeavyCaster != null && !GodotObject.IsInstanceValid(_lastHeavyCaster)) _lastHeavyCaster = null;
    }

    // 返回当前仍在场的敌将数量。
    public int AliveCount()
    {
        int count = 0;
        foreach (var general in _generals)
            if (general != null && GodotObject.IsInstanceValid(general) && !general.IsDefeated) count++;
        return count;
    }

    // 查询指定武将当前被分配的协同职责（单将时默认为主攻）。
    public GeneralCombatRole GetRole(CharacterActor general)
        => general != null && _roles.TryGetValue(general, out var role) ? role : GeneralCombatRole.Primary;

    // 查询指定侧翼武将的绕行方向符号（+1 或 -1），避免多名侧翼挤在同一侧。
    public float GetFlankSign(CharacterActor general)
        => general != null && _flankSigns.TryGetValue(general, out float sign) ? sign : D.Unit;

    // 查询处于掩护职责的武将当前正在掩护的残血友将。
    public CharacterActor GetCoverAlly(CharacterActor general)
        => general != null && _coverTargets.TryGetValue(general, out var ally) && GodotObject.IsInstanceValid(ally) && !ally.IsDefeated ? ally : null;

    // 计算与其他在场友将之间的水平推开分离向量，防止多将站位完全重叠。
    public Vector3 GetSeparation(CharacterActor general)
    {
        if (!GodotObject.IsInstanceValid(general) || _generals.Count <= 1) return Vector3.Zero;
        Vector3 push = Vector3.Zero;
        foreach (var ally in _generals)
        {
            if (!GodotObject.IsInstanceValid(ally) || ally == general || ally.IsDefeated) continue;
            Vector3 diff = general.CombatOrigin - ally.CombatOrigin;
            diff.Y = 0f;
            float dist = diff.Length();
            if (dist >= M.SeparationRadius) continue;
            if (dist <= M.DirectionEpsilon)
                diff = new Vector3(GetFlankSign(general), 0f, 0f);
            else
                diff /= dist;
            float strength = (M.SeparationRadius - dist) / M.SeparationRadius;
            push += diff * strength;
        }
        return push.LengthSquared() > D.Unit ? push.Normalized() : push;
    }

    // 判断当前武将是否获准释放强力技能或大招：多将同场时禁止不同敌将在错峰窗口内连续放强技控死玩家。
    public bool CanUseHeavySkill(CharacterActor general, bool isUltimate)
    {
        if (general == null || AliveCount() <= 1) return true;
        bool blockedByUltimate = isUltimate && _globalUltimateCooldown > 0f && _lastHeavyCaster != null && _lastHeavyCaster != general;
        bool blockedByHeavy = _globalHeavyCooldown > 0f && _lastHeavyCaster != null && _lastHeavyCaster != general;
        if (blockedByUltimate || blockedByHeavy)
        {
            StaggeredHeavyBlocks++;
            return false;
        }
        return true;
    }

    // 在敌将成功释放强力技能或大招后登记全局错峰冷却窗口。
    public void NotifyHeavySkillUsed(CharacterActor general, bool isUltimate)
    {
        if (general == null) return;
        _lastHeavyCaster = general;
        _globalHeavyCooldown = Mathf.Max(_globalHeavyCooldown, M.GlobalHeavySkillCooldown);
        if (isUltimate)
            _globalUltimateCooldown = Mathf.Max(_globalUltimateCooldown, M.GlobalUltimateCooldown);
    }

    // 按与玩家距离、破防惩罚及掩护残血倾向刷新主攻、侧翼和掩护职责。
    private void ReassignRoles(CharacterActor player)
    {
        _coverTargets.Clear();
        _primary = null;
        if (!GodotObject.IsInstanceValid(player) || player.IsDefeated) return;

        float bestScore = float.PositiveInfinity;
        foreach (var general in _generals)
        {
            if (general == null || !GodotObject.IsInstanceValid(general) || general.IsDefeated) continue;
            float dist = general.CombatOrigin.DistanceTo(player.CombatOrigin);
            float score = dist * M.PrimaryDistanceWeight + (general.IsPostureBroken ? M.PrimaryBreakScorePenalty : 0f);
            if (score < bestScore)
            {
                bestScore = score;
                _primary = general;
            }
        }

        int flankIndex = 0;
        foreach (var general in _generals)
        {
            if (general == null || !GodotObject.IsInstanceValid(general) || general.IsDefeated) continue;
            if (general == _primary)
            {
                _roles[general] = GeneralCombatRole.Primary;
                continue;
            }

            CharacterActor woundedAlly = FindAllyToCover(general);
            if (woundedAlly != null)
            {
                _roles[general] = GeneralCombatRole.CoverAlly;
                _coverTargets[general] = woundedAlly;
                CoverAssignmentCount++;
                continue;
            }

            _roles[general] = GeneralCombatRole.Flanker;
            _flankSigns[general] = (flankIndex++ % 2 == 0) ? D.Unit : -D.Unit;
        }

        if (_primary != null) RoleReassignCount++;
    }

    // 为具备掩护友军倾向（如刘备）的武将寻找当前最需要掩护的残血友将。
    private CharacterActor FindAllyToCover(CharacterActor protector)
    {
        float threshold = protector.AiProfile.CoverAllyHealthRatio;
        if (threshold <= 0f) return null;
        CharacterActor mostEndangered = null;
        float lowestRatio = threshold;
        foreach (var ally in _generals)
        {
            if (!GodotObject.IsInstanceValid(ally) || ally == protector || ally.IsDefeated) continue;
            float ratio = ally.EffectiveMaxHealth > 0f ? ally.Health / ally.EffectiveMaxHealth : D.Unit;
            float dist = protector.CombatOrigin.DistanceTo(ally.CombatOrigin);
            if (ratio <= lowestRatio && dist <= M.CoverAllyMaxDistance)
            {
                lowestRatio = ratio;
                mostEndangered = ally;
            }
        }
        return mostEndangered;
    }
}
