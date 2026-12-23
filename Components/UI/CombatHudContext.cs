using Godot;
using System;
using System.Collections.Generic;
using H = LvBuBiography.CombatHudSettings;

namespace LvBuBiography;

// 单个快捷消耗品槽位的运行时剩余数量与冷却状态，供底部快捷栏与随身行囊共用。
public sealed class QuickItemState
{
    public QuickItemSpec Spec { get; }
    public int Charges { get; private set; }
    public float CooldownRemaining { get; private set; }
    public bool IsOnCooldown => CooldownRemaining > 0.01f;

    // 按静态配置初始化消耗品满额数量并清零冷却。
    public QuickItemState(QuickItemSpec spec)
    {
        Spec = spec;
        Charges = spec.MaxCharges;
    }

    // 复位演武或重开关卡时恢复满额补给并清除冷却。
    public void Reset()
    {
        Charges = Spec.MaxCharges;
        CooldownRemaining = 0f;
    }

    // 随战斗时钟推进物品冷却倒计时。
    public void Advance(float delta)
    {
        if (CooldownRemaining > 0f)
            CooldownRemaining = Mathf.Max(0f, CooldownRemaining - delta);
    }

    // 尝试对当前主控武将使用该消耗品，成功生效时扣减次数并进入冷却。
    public bool TryUse(CharacterActor actor)
    {
        if (actor == null || actor.IsDefeated || Charges <= 0 || IsOnCooldown)
            return false;
        bool applied = false;
        if (Spec.RestorePosture > 0f && actor.TryRestorePosture(Spec.RestorePosture))
            applied = true;
        if (Spec.RestoreRage > 0f && actor.TryAddRage(Spec.RestoreRage))
            applied = true;
        if (!applied) return false;
        Charges--;
        CooldownRemaining = Spec.Cooldown;
        return true;
    }
}

// 场景无关的战斗 HUD 数据桥接上下文：任意关卡（演武场/虎牢关/下邳等）只需填入委托即可复用整套 CombatHud。
public sealed class CombatHudContext
{
    public Func<CharacterActor> GetActor { get; init; }
    public Func<CharacterProgression> GetProgression { get; init; }
    public Func<EnvironmentDirector> GetEnvironment { get; init; }
    public Func<MapRegionSpec> GetMapRegion { get; init; }
    public Func<IEnumerable<CharacterActor>> GetEnemyGenerals { get; init; }
    public Func<IEnumerable<SoldierCombatant>> GetSoldiers { get; init; }
    public Func<int> GetComboCount { get; init; }
    public Func<int> GetKillCount { get; init; }
    public Func<int> GetTotalEnemies { get; init; }
    public Func<float> GetDisplayedHealth { get; init; }
    public Func<bool> IsPaused { get; init; }
    public Func<bool> IsDemoOrDuel { get; init; }
    public Func<bool> IsArenaDebugOpen { get; init; }

    public TextureButton GourdButton { get; init; }
    public bool ShowArenaDebugOption { get; init; }

    public Action<string> OnUseSkill { get; init; }
    public Action OnUseSpecialSkill { get; init; }
    public Action OnUseUltimate { get; init; }
    public Action OnUseGourd { get; init; }
    public Action OnToggleGrowth { get; init; }
    public Action OnToggleEnvironment { get; init; }
    public Action OnToggleArenaDebug { get; init; }
    public Action OnResetBattle { get; init; }
    public Action OnQuitGame { get; init; }

    public QuickItemState[] QuickItems { get; }

    // 初始化默认快捷消耗品运行时状态数组。
    public CombatHudContext()
    {
        QuickItems = new QuickItemState[H.QuickItems.Length];
        for (int i = 0; i < H.QuickItems.Length; i++)
            QuickItems[i] = new QuickItemState(H.QuickItems[i]);
    }
}
