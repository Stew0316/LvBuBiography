using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using P = LvBuBiography.ProgressionSettings;

namespace LvBuBiography;

// 成长系统序列化存档模型，仅保存纯数据字段，便于本地持久化与单元测试校验。
public sealed class ProgressionSaveData
{
    public int Level { get; set; } = P.StartLevel;
    public int Experience { get; set; }
    public int SkillPoints { get; set; }
    public int GeneralsDefeated { get; set; }
    public string EquippedSpecialSkillId { get; set; } = P.SpecialEarthshakerId;
    public Dictionary<string, int> SkillRanks { get; set; } = new();
    public Dictionary<string, string> EquippedItems { get; set; } = new();
    public List<string> UnlockedEquipment { get; set; } = new();
    public Dictionary<string, int> ComprehensionProgress { get; set; } = new();
    public List<string> EquippedComprehensions { get; set; } = new();
}

// 武将成长核心运行时管理器：独立于场景节点，统一管理等级经验、技能树、装备、战前绝技与名将领悟。
public sealed class CharacterProgression
{
    public int Level { get; private set; } = P.StartLevel;
    public int Experience { get; private set; }
    public int SkillPoints { get; private set; }
    public int GeneralsDefeated { get; private set; }
    public string EquippedSpecialSkillId { get; private set; } = P.SpecialEarthshakerId;

    public int XpToNextLevel => P.XpRequiredForLevel(Level);
    public int MaxComprehensionSlots => Level >= P.ExtraComprehensionSlotLevel ? P.HighLevelComprehensionSlots : P.BaseComprehensionSlots;
    public int SpentSkillPoints => _skillRanks.Values.Sum();
    public ProgressionBonus TotalBonus => _cachedBonus;

    public event Action Changed;
    public event Action<int, int> LeveledUp;
    public event Action<GeneralComprehensionSpec> ComprehensionMastered;
    public event Action<EquipmentItemSpec> EquipmentUnlocked;

    private readonly Dictionary<string, int> _skillRanks = new(StringComparer.Ordinal);
    private readonly Dictionary<EquipmentSlot, string> _equippedItems = new();
    private readonly HashSet<string> _unlockedEquipment = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _comprehensionProgress = new(StringComparer.Ordinal);
    private readonly List<string> _equippedComprehensions = new();
    private ProgressionBonus _cachedBonus;
    private int _batchDepth;
    private bool _batchChanged;

    private static readonly Dictionary<string, SkillTreeNodeSpec> SkillNodeMap = BuildSkillNodeMap();
    private static readonly Dictionary<string, EquipmentItemSpec> EquipmentMap = BuildEquipmentMap();
    private static readonly Dictionary<string, GeneralComprehensionSpec> ComprehensionMap = BuildComprehensionMap();

    // 开启批量变更事务，合并多次成长更新为单次 Changed 通知，避免同帧反复落盘和重建 UI。
    public void BeginBatchUpdate() => _batchDepth++;

    // 结束批量变更事务；最外层退出且存在变更时统一派发一次 Changed 事件。
    public void EndBatchUpdate()
    {
        if (_batchDepth <= 0) return;
        _batchDepth--;
        if (_batchDepth == 0 && _batchChanged)
        {
            _batchChanged = false;
            Changed?.Invoke();
        }
    }

    // 在非批处理时立即派发 Changed，批处理中仅标记待派发。
    private void EmitChanged()
    {
        if (_batchDepth > 0) _batchChanged = true;
        else Changed?.Invoke();
    }

    // 构造全新的 1 级初始成长档案（初始装备均已解锁且零加成，保持基线数值一致）。
    public CharacterProgression() => ResetToDefault(notify: false);

    // 将全部成长状态重置为 1 级初始状态，可选择是否触发刷新事件。
    public void ResetToDefault(bool notify = true)
    {
        Level = P.StartLevel;
        Experience = 0;
        SkillPoints = 0;
        GeneralsDefeated = 0;
        EquippedSpecialSkillId = P.SpecialEarthshakerId;
        _skillRanks.Clear();
        _equippedItems.Clear();
        _unlockedEquipment.Clear();
        _comprehensionProgress.Clear();
        _equippedComprehensions.Clear();

        foreach (var pair in P.StarterEquipment)
            _equippedItems[pair.Key] = pair.Value;
        foreach (var item in P.EquipmentCatalog)
            if (item.RequiredLevel <= Level && !item.UnlockOnGeneralDefeat)
                _unlockedEquipment.Add(item.Id);

        RecomputeTotals();
        if (notify) EmitChanged();
    }

    // 获得战斗经验并自动结算连续升级、属性成长、技能点与等级装备解锁。
    public bool AddExperience(int amount)
    {
        if (amount <= 0) return false;
        if (Level >= P.MaxLevel)
        {
            Experience = 0;
            return false;
        }
        Experience += amount;
        int startLevel = Level;
        int gainedPoints = 0;
        while (Level < P.MaxLevel)
        {
            int required = P.XpRequiredForLevel(Level);
            if (Experience < required) break;
            Experience -= required;
            Level++;
            SkillPoints += P.SkillPointsPerLevel;
            gainedPoints += P.SkillPointsPerLevel;
        }
        if (Level >= P.MaxLevel) Experience = 0;

        CheckAutoEquipmentUnlocks();
        RecomputeTotals();
        EmitChanged();
        if (Level > startLevel) LeveledUp?.Invoke(Level, gainedPoints);
        return true;
    }

    // 记录击败敌将次数并解锁依赖名将击败条件的神兵装备。
    public void RecordGeneralDefeat()
    {
        GeneralsDefeated++;
        CheckAutoEquipmentUnlocks();
        EmitChanged();
    }

    // 返回指定技能树节点的当前投入等级。
    public int GetSkillRank(string nodeId) => _skillRanks.GetValueOrDefault(nodeId);

    // 检查指定技能节点当前是否满足前置节点、最高等级与可用技能点条件。
    public bool CanUpgradeSkill(string nodeId)
    {
        if (SkillPoints <= 0) return false;
        if (!TryFindSkillNode(nodeId, out var spec)) return false;
        int current = GetSkillRank(nodeId);
        if (current >= spec.MaxRank) return false;
        if (!string.IsNullOrEmpty(spec.PrerequisiteId) && GetSkillRank(spec.PrerequisiteId) < spec.PrerequisiteRank)
            return false;
        return true;
    }

    // 检查指定技能节点的前置依赖是否已经满足（不考虑剩余技能点）。
    public bool IsSkillPrerequisiteMet(string nodeId)
    {
        if (!TryFindSkillNode(nodeId, out var spec)) return false;
        return string.IsNullOrEmpty(spec.PrerequisiteId) || GetSkillRank(spec.PrerequisiteId) >= spec.PrerequisiteRank;
    }

    // 消耗 1 点技能点升级指定技能树节点并刷新总属性。
    public bool TryUpgradeSkill(string nodeId)
    {
        if (!CanUpgradeSkill(nodeId)) return false;
        SkillPoints--;
        _skillRanks[nodeId] = GetSkillRank(nodeId) + 1;
        RecomputeTotals();
        EmitChanged();
        return true;
    }

    // 洗点重置技能树：全额返还已投入的全部技能点并立即重算属性。
    public bool ResetSkillTree()
    {
        int spent = SpentSkillPoints;
        if (spent <= 0) return false;
        SkillPoints += spent;
        _skillRanks.Clear();
        RecomputeTotals();
        EmitChanged();
        return true;
    }

    // 返回指定槽位当前装备的物品 ID。
    public string GetEquippedItemId(EquipmentSlot slot)
        => _equippedItems.TryGetValue(slot, out string id) ? id : P.StarterEquipment[slot];

    // 查询指定装备是否已经解锁。
    public bool IsEquipmentUnlocked(string itemId) => _unlockedEquipment.Contains(itemId);

    // 手动或按剧情事件解锁指定装备。
    public bool UnlockEquipment(string itemId)
    {
        if (!TryFindEquipment(itemId, out var spec)) return false;
        if (!_unlockedEquipment.Add(itemId)) return false;
        EquipmentUnlocked?.Invoke(spec);
        EmitChanged();
        return true;
    }

    // 穿戴已解锁的指定装备到其对应槽位并刷新总属性。
    public bool TryEquipItem(string itemId)
    {
        if (!TryFindEquipment(itemId, out var spec)) return false;
        if (!IsEquipmentUnlocked(itemId)) return false;
        if (_equippedItems.TryGetValue(spec.Slot, out string current) && current == itemId) return false;
        _equippedItems[spec.Slot] = itemId;
        RecomputeTotals();
        EmitChanged();
        return true;
    }

    // 返回指定名将领悟的当前进度值（0～MaxProgress）。
    public int GetComprehensionProgress(string compId) => _comprehensionProgress.GetValueOrDefault(compId);

    // 判断指定名将领悟是否已达到满进度（完全领悟）。
    public bool IsComprehensionMastered(string compId)
        => TryFindComprehension(compId, out var spec) && GetComprehensionProgress(compId) >= spec.MaxProgress;

    // 判断指定名将领悟是否已处于当前激活装备列表中。
    public bool IsComprehensionEquipped(string compId) => _equippedComprehensions.Contains(compId);

    // 返回当前已装备的名将领悟只读清单。
    public IReadOnlyList<string> EquippedComprehensions => _equippedComprehensions;

    // 推进指定名将领悟进度；首次达满时奖励技能点、触发领悟达成事件并在有空位时自动装备。
    public bool AddComprehensionProgress(string compId, int delta)
    {
        if (delta <= 0 || !TryFindComprehension(compId, out var spec)) return false;
        int before = GetComprehensionProgress(compId);
        if (before >= spec.MaxProgress) return false;
        int after = Mathf.Min(spec.MaxProgress, before + delta);
        _comprehensionProgress[compId] = after;
        bool masteredNow = before < spec.MaxProgress && after >= spec.MaxProgress;
        if (masteredNow)
        {
            SkillPoints += P.ComprehensionUnlockSkillPoints;
            if (_equippedComprehensions.Count < MaxComprehensionSlots && !_equippedComprehensions.Contains(compId))
                _equippedComprehensions.Add(compId);
        }
        RecomputeTotals();
        EmitChanged();
        if (masteredNow) ComprehensionMastered?.Invoke(spec);
        return true;
    }

    // 切换已领悟名将心得的装备/卸下状态（受当前等级决定的领悟槽位上限约束）。
    public bool ToggleComprehensionEquip(string compId)
    {
        if (!IsComprehensionMastered(compId)) return false;
        if (_equippedComprehensions.Remove(compId))
        {
            RecomputeTotals();
            EmitChanged();
            return true;
        }
        if (_equippedComprehensions.Count >= MaxComprehensionSlots) return false;
        _equippedComprehensions.Add(compId);
        RecomputeTotals();
        EmitChanged();
        return true;
    }

    // 切换吕布战前装备在 Q 槽位的主动绝技（震天戟 / 雷霆斩）。
    public bool SetEquippedSpecialSkill(string skillId)
    {
        if (string.IsNullOrWhiteSpace(skillId)) return false;
        if (!P.SpecialSkillOptions.Any(opt => opt.SkillId == skillId)) return false;
        if (EquippedSpecialSkillId == skillId) return false;
        EquippedSpecialSkillId = skillId;
        EmitChanged();
        return true;
    }

    // 分别计算来自等级、技能树、装备、名将领悟的加成并汇总缓存。
    private void RecomputeTotals()
    {
        var total = P.PerLevelBonus.Scale(Mathf.Max(0, Level - P.StartLevel));

        foreach (var node in P.SkillTree)
        {
            int rank = GetSkillRank(node.Id);
            if (rank > 0) total += node.PerRank.Scale(rank);
        }

        foreach (var itemId in _equippedItems.Values)
            if (TryFindEquipment(itemId, out var equip))
                total += equip.Bonus;

        foreach (string compId in _equippedComprehensions)
            if (TryFindComprehension(compId, out var comp) && IsComprehensionMastered(compId))
                total += comp.Bonus;

        _cachedBonus = total;
    }

    private static readonly JsonSerializerOptions SaveJsonOptions = new() { WriteIndented = true };

    // 按当前等级与击败敌将数自动解锁符合条件的装备，并在新解锁时按需发出通知。
    private void CheckAutoEquipmentUnlocks(bool notify = true)
    {
        foreach (var item in P.EquipmentCatalog)
        {
            if (_unlockedEquipment.Contains(item.Id)) continue;
            bool unlocked = Level >= item.RequiredLevel || (item.UnlockOnGeneralDefeat && GeneralsDefeated > 0);
            if (!unlocked) continue;
            _unlockedEquipment.Add(item.Id);
            if (notify) EquipmentUnlocked?.Invoke(item);
        }
    }

    // 导出当前成长档案的 JSON 字符串用于持久化保存或验收校验。
    public string ToJson()
    {
        var data = new ProgressionSaveData
        {
            Level = Level,
            Experience = Experience,
            SkillPoints = SkillPoints,
            GeneralsDefeated = GeneralsDefeated,
            EquippedSpecialSkillId = EquippedSpecialSkillId,
            SkillRanks = new Dictionary<string, int>(_skillRanks),
            EquippedItems = _equippedItems.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value),
            UnlockedEquipment = _unlockedEquipment.OrderBy(id => id, StringComparer.Ordinal).ToList(),
            ComprehensionProgress = new Dictionary<string, int>(_comprehensionProgress),
            EquippedComprehensions = new List<string>(_equippedComprehensions)
        };
        return JsonSerializer.Serialize(data, SaveJsonOptions);
    }

    // 从 JSON 字符串恢复成长档案，过滤非法键、校验技能前置并重算有效属性。
    public bool LoadFromJson(string json, bool notify = true)
    {
        if (string.IsNullOrWhiteSpace(json)) return false;
        ProgressionSaveData data;
        try { data = JsonSerializer.Deserialize<ProgressionSaveData>(json); }
        catch (Exception ex)
        {
            GD.PushWarning($"CharacterProgression.LoadFromJson failed: {ex.Message}");
            return false;
        }
        if (data == null) return false;

        ResetToDefault(notify: false);
        Level = Mathf.Clamp(data.Level, P.StartLevel, P.MaxLevel);
        int capXp = XpToNextLevel;
        Experience = Level >= P.MaxLevel ? 0 : Mathf.Clamp(data.Experience, 0, Math.Max(0, capXp - 1));
        SkillPoints = Mathf.Max(0, data.SkillPoints);
        GeneralsDefeated = Mathf.Max(0, data.GeneralsDefeated);
        if (P.SpecialSkillOptions.Any(opt => opt.SkillId == data.EquippedSpecialSkillId))
            EquippedSpecialSkillId = data.EquippedSpecialSkillId;

        if (data.SkillRanks != null)
        {
            foreach (var pair in data.SkillRanks)
                if (TryFindSkillNode(pair.Key, out var node) && pair.Value > 0)
                    _skillRanks[pair.Key] = Mathf.Clamp(pair.Value, 0, node.MaxRank);
            // 校验技能树前置依赖，移除前置未满足的孤立节点等级。
            bool pruned;
            do
            {
                pruned = false;
                foreach (var node in P.SkillTree)
                {
                    if (GetSkillRank(node.Id) <= 0 || string.IsNullOrEmpty(node.PrerequisiteId)) continue;
                    if (GetSkillRank(node.PrerequisiteId) < node.PrerequisiteRank)
                    {
                        _skillRanks.Remove(node.Id);
                        pruned = true;
                    }
                }
            } while (pruned);
        }

        if (data.UnlockedEquipment != null)
            foreach (string id in data.UnlockedEquipment)
                if (TryFindEquipment(id, out _)) _unlockedEquipment.Add(id);
        CheckAutoEquipmentUnlocks(notify);

        if (data.EquippedItems != null)
        {
            foreach (var pair in data.EquippedItems)
            {
                if (!Enum.TryParse<EquipmentSlot>(pair.Key, out var slot)) continue;
                if (TryFindEquipment(pair.Value, out var spec) && spec.Slot == slot && _unlockedEquipment.Contains(pair.Value))
                    _equippedItems[slot] = pair.Value;
            }
        }

        if (data.ComprehensionProgress != null)
        {
            foreach (var pair in data.ComprehensionProgress)
                if (TryFindComprehension(pair.Key, out var spec) && pair.Value > 0)
                    _comprehensionProgress[pair.Key] = Mathf.Clamp(pair.Value, 0, spec.MaxProgress);
        }

        if (data.EquippedComprehensions != null)
        {
            foreach (string id in data.EquippedComprehensions)
            {
                if (_equippedComprehensions.Count >= MaxComprehensionSlots) break;
                if (IsComprehensionMastered(id) && !_equippedComprehensions.Contains(id))
                    _equippedComprehensions.Add(id);
            }
        }

        RecomputeTotals();
        if (notify) Changed?.Invoke();
        return true;
    }

    // 将成长档案原子保存到指定 Godot 路径（先写临时文件再替换，避免中断损坏存档）。
    public bool SaveToFile(string path = P.SavePath)
    {
        string tempPath = path + ".tmp";
        string json = ToJson();
        using (var file = FileAccess.Open(tempPath, FileAccess.ModeFlags.Write))
        {
            if (file == null) return false;
            file.StoreString(json);
            if (file.GetError() != Error.Ok) return false;
        }
        string globalTemp = ProjectSettings.GlobalizePath(tempPath);
        string globalDest = ProjectSettings.GlobalizePath(path);
        Error renameErr = DirAccess.RenameAbsolute(globalTemp, globalDest);
        if (renameErr == Error.Ok) return true;
        // 若目标平台不允许覆盖重命名，则退回直接写入。
        using var fallback = FileAccess.Open(path, FileAccess.ModeFlags.Write);
        if (fallback == null) return false;
        fallback.StoreString(json);
        return fallback.GetError() == Error.Ok;
    }

    // 从指定 Godot 路径读取成长档案（文件不存在时返回 false）。
    public bool LoadFromFile(string path = P.SavePath, bool notify = true)
    {
        if (!FileAccess.FileExists(path)) return false;
        using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        if (file == null) return false;
        return LoadFromJson(file.GetAsText(), notify);
    }

    // 构建技能树 O(1) 静态查找表。
    private static Dictionary<string, SkillTreeNodeSpec> BuildSkillNodeMap()
    {
        var map = new Dictionary<string, SkillTreeNodeSpec>(P.SkillTree.Length, StringComparer.Ordinal);
        foreach (var node in P.SkillTree) map[node.Id] = node;
        return map;
    }

    // 构建装备 O(1) 静态查找表。
    private static Dictionary<string, EquipmentItemSpec> BuildEquipmentMap()
    {
        var map = new Dictionary<string, EquipmentItemSpec>(P.EquipmentCatalog.Length, StringComparer.Ordinal);
        foreach (var item in P.EquipmentCatalog) map[item.Id] = item;
        return map;
    }

    // 构建名将领悟 O(1) 静态查找表。
    private static Dictionary<string, GeneralComprehensionSpec> BuildComprehensionMap()
    {
        var map = new Dictionary<string, GeneralComprehensionSpec>(P.Comprehensions.Length, StringComparer.Ordinal);
        foreach (var comp in P.Comprehensions) map[comp.Id] = comp;
        return map;
    }

    // 按 ID 查找技能树节点静态定义。
    public static bool TryFindSkillNode(string id, out SkillTreeNodeSpec spec)
    {
        if (string.IsNullOrEmpty(id)) { spec = default; return false; }
        return SkillNodeMap.TryGetValue(id, out spec);
    }

    // 按 ID 查找装备静态定义。
    public static bool TryFindEquipment(string id, out EquipmentItemSpec spec)
    {
        if (string.IsNullOrEmpty(id)) { spec = default; return false; }
        return EquipmentMap.TryGetValue(id, out spec);
    }

    // 按 ID 查找名将领悟静态定义。
    public static bool TryFindComprehension(string id, out GeneralComprehensionSpec spec)
    {
        if (string.IsNullOrEmpty(id)) { spec = default; return false; }
        return ComprehensionMap.TryGetValue(id, out spec);
    }
}
