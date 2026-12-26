using Godot;
using System;
using System.Collections.Generic;
using M = LvBuBiography.MultiGeneralSettings;

namespace LvBuBiography;

// 单个敌将增援波次的数据定义与运行时入场状态。
public sealed class ReinforcementWave
{
    public CharacterActor General { get; }
    public CharacterActor WatchGeneral { get; }
    public ReinforcementTriggerKind TriggerKind { get; }
    public float Threshold { get; }
    public Vector3 SpawnPosition { get; }
    public Vector3 EntryPosition { get; }
    public float SpawnHeading { get; }
    public ArmySide Side { get; }
    public bool Triggered { get; internal set; }
    public bool Arrived { get; internal set; }
    internal float EntryElapsed { get; set; }

    // 初始化单次增援波次的敌将、触发条件与入场坐标。
    public ReinforcementWave(
        CharacterActor general,
        CharacterActor watchGeneral,
        ReinforcementTriggerKind triggerKind,
        float threshold,
        Vector3 spawnPosition,
        Vector3 entryPosition,
        float spawnHeading,
        ArmySide side = ArmySide.Blue)
    {
        General = general;
        WatchGeneral = watchGeneral;
        TriggerKind = triggerKind;
        Threshold = threshold;
        SpawnPosition = spawnPosition;
        EntryPosition = entryPosition;
        SpawnHeading = spawnHeading;
        Side = side;
    }
}

// 第六阶段：数据驱动的武将增援导演，支持血量/时间/击杀触发入场，保持原敌将生命不重置。
public sealed class ReinforcementDirector
{
    public event Action<ReinforcementWave> WaveTriggered;
    public event Action<ReinforcementWave> WaveArrived;
    public IReadOnlyList<ReinforcementWave> Waves => _waves;
    public float BattleElapsed { get; private set; }
    public int TriggeredCount { get; private set; }

    private readonly List<ReinforcementWave> _waves = new();

    // 返回是否还有尚未触发的待命增援波次。
    public bool HasPendingWaves
    {
        get
        {
            foreach (var wave in _waves)
                if (!wave.Triggered) return true;
            return false;
        }
    }

    // 清空所有增援波次与计时状态。
    public void Clear()
    {
        _waves.Clear();
        BattleElapsed = 0f;
        TriggeredCount = 0;
    }

    // 添加一条新的敌将增援波次配置。
    public ReinforcementWave AddWave(ReinforcementWave wave)
    {
        if (wave != null) _waves.Add(wave);
        return wave;
    }

    // 判断指定武将是否正处于增援奔袭入场阶段（尚未交由完整 AI 接管）。
    public bool IsEntering(CharacterActor general)
    {
        foreach (var wave in _waves)
            if (wave.General == general && wave.Triggered && !wave.Arrived) return true;
        return false;
    }

    // 判断指定武将是否已作为增援入场且完成就位，可参与多将 AI 作战。
    public bool IsCombatActive(CharacterActor general)
    {
        foreach (var wave in _waves)
            if (wave.General == general) return wave.Triggered && wave.Arrived;
        return true;
    }

    // 判断指定武将是否正处于待命隐藏状态（尚未触发增援）。
    public bool IsWaitingOffstage(CharacterActor general)
    {
        foreach (var wave in _waves)
            if (wave.General == general && !wave.Triggered) return true;
        return false;
    }

    // 按当前战况检查各增援波次触发条件，并驱动正在奔袭入场的增援武将移动就位。
    internal void Advance(float delta, float rate, CharacterActor player, MultiGeneralCoordinator coordinator, ArmyBattle battle)
    {
        if (delta <= 0f || rate <= 0f) return;
        float elapsed = delta * rate;
        BattleElapsed += elapsed;

        foreach (var wave in _waves)
        {
            if (!wave.Triggered && ShouldTrigger(wave))
                TriggerWave(wave, coordinator, battle);

            if (wave.Triggered && !wave.Arrived)
                AdvanceEntry(wave, delta, rate, elapsed, player);
        }
    }

    // 校验单个增援波次的血量阈值、时间或目标战败触发条件。
    private bool ShouldTrigger(ReinforcementWave wave)
    {
        if (wave.General == null || !GodotObject.IsInstanceValid(wave.General)) return false;
        bool validWatch = wave.WatchGeneral != null && GodotObject.IsInstanceValid(wave.WatchGeneral);
        return wave.TriggerKind switch
        {
            ReinforcementTriggerKind.HealthRatio => validWatch &&
                wave.WatchGeneral.EffectiveMaxHealth > 0f &&
                (wave.WatchGeneral.Health / wave.WatchGeneral.EffectiveMaxHealth) <= wave.Threshold,
            ReinforcementTriggerKind.ElapsedSeconds => BattleElapsed >= wave.Threshold,
            ReinforcementTriggerKind.OnDefeat => validWatch && wave.WatchGeneral.IsDefeated,
            _ => false
        };
    }

    // 激活增援武将：满血从场边现身，原敌将保留当前生命继续参战，并同步登记至协同器与阵营混战。
    private void TriggerWave(ReinforcementWave wave, MultiGeneralCoordinator coordinator, ArmyBattle battle)
    {
        wave.Triggered = true;
        wave.Arrived = false;
        wave.EntryElapsed = 0f;
        TriggeredCount++;

        var general = wave.General;
        general.Visible = true;
        general.ResetActor(wave.SpawnPosition, wave.SpawnHeading);
        general.FillArenaRage();

        coordinator?.Register(general);
        battle?.AddGeneral(wave.Side, general);
        WaveTriggered?.Invoke(wave);
    }

    // 驱动增援武将从边线疾奔至目标入场点，到达或超时后无缝移交战斗 AI。
    private void AdvanceEntry(ReinforcementWave wave, float delta, float rate, float elapsed, CharacterActor player)
    {
        var general = wave.General;
        if (!GodotObject.IsInstanceValid(general) || general.IsDefeated)
        {
            wave.Arrived = true;
            return;
        }
        wave.EntryElapsed += elapsed;
        Vector3 toEntry = wave.EntryPosition - general.CombatOrigin;
        toEntry.Y = 0f;
        bool reached = toEntry.Length() <= M.ReinforcementArrivalRadius || wave.EntryElapsed >= M.ReinforcementEntryTimeout;
        if (reached)
        {
            wave.Arrived = true;
            if (GodotObject.IsInstanceValid(player))
            {
                Vector3 toPlayer = player.CombatOrigin - general.CombatOrigin;
                toPlayer.Y = 0f;
                if (toPlayer.LengthSquared() > M.DirectionEpsilon)
                    general.SetHeading(Mathf.Atan2(toPlayer.X, toPlayer.Z));
            }
            general.Simulate(delta, Vector3.Zero, false, rate);
            WaveArrived?.Invoke(wave);
            return;
        }
        general.Simulate(delta, toEntry.Normalized(), true, rate);
    }
}
