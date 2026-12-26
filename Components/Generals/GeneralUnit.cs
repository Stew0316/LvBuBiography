using Godot;
using System;
using D = LvBuBiography.CharacterDefaults;
using ZU = LvBuBiography.ZhaoYunUltimateSettings;

namespace LvBuBiography;

// 武将控制模式：玩家操作、通用 AI 托管、或静止待命。
public enum GeneralControlMode
{
    Player = 0,
    Ai = 1,
    Idle = 2
}

// 武将专属武器特效预设（随预制体绑定，免去每个关卡重复接线）。
public enum GeneralFxPreset
{
    None = 0,
    LvBuLightning = 1,
    WeiYanBladeWave = 2,
    ZhaoYunSpear = 3
}

// 可复用的独立武将组件外框：内置 CharacterActor、专属刀光/枪芒/雷电特效与通用多将 AI，一将一 .tscn 拖入任意新关卡即可开战。
[GlobalClass]
public partial class GeneralUnit : Node3D
{
    [Export] public CharacterDefinition Definition { get; set; }
    [Export] public GeneralControlMode ControlMode { get; set; } = GeneralControlMode.Ai;
    [Export] public GeneralFxPreset FxPreset { get; set; } = GeneralFxPreset.None;
    [Export] public float InitialHeading { get; set; }
    [Export] public bool FillRageOnReady { get; set; } = true;
    [Export] public bool CloneDefinitionOnReady { get; set; } = true;

    public CharacterActor Actor { get; private set; }
    public WeiYanCombatAi CombatAi { get; } = new();
    public LightningSlash LightningFx { get; private set; }
    public BladeWave BladeWaveFx { get; private set; }

    public event Action<DamageInfo> HitLanded;
    public event Action<CharacterActor> PostureBroken;
    public event Action<CharacterActor, CharacterActor> GrievousLanded;
    public event Action<float> CameraKickRequested;

    // 自动实例化 CharacterBase、应用武将配置、挂接专属武器特效并转发战斗反馈事件。
    public override void _Ready()
    {
        if (Actor != null) return;
        CharacterDefinition def = Definition;
        if (def != null && CloneDefinitionOnReady)
            def = (CharacterDefinition)def.Duplicate();

        Actor = GD.Load<PackedScene>(D.BaseScene).Instantiate<CharacterActor>();
        Actor.Name = string.IsNullOrEmpty(def?.DisplayName) ? ComponentSettings.ActorNodeName : def.DisplayName;
        Actor.Definition = def;
        AddChild(Actor);
        Actor.SetHeading(InitialHeading);
        if (FillRageOnReady) Actor.FillArenaRage();

        SetupExclusiveFx();
        BindCombatSignals();
    }

    // 按当前控制模式推进武将物理、移动、动作或通用 AI 决策（新场景只需每帧调用一次）。
    public void Simulate(
        float delta,
        float rate,
        Node3D aiTarget = null,
        Vector3 playerMoveDir = default,
        bool playerRun = false,
        HorseMount horse = null,
        HorseMount otherHorse = null,
        MultiGeneralCoordinator coordinator = null)
    {
        if (!GodotObject.IsInstanceValid(Actor) || delta <= 0f || rate <= 0f) return;
        switch (ControlMode)
        {
            case GeneralControlMode.Player:
                Actor.Simulate(delta, playerMoveDir, playerRun, rate);
                break;
            case GeneralControlMode.Ai:
                bool validTarget = GodotObject.IsInstanceValid(aiTarget);
                CombatAi.Simulate(Actor, validTarget ? aiTarget : null, delta, rate, validTarget, horse, otherHorse, coordinator);
                break;
            default:
                if (Actor.IsGuarding) Actor.EndGuard();
                Actor.Simulate(delta, Vector3.Zero, false, rate);
                break;
        }
    }

    // 运行时切换武将为玩家操控、AI 托管或静止待命状态。
    public void SetControlMode(GeneralControlMode mode)
    {
        if (ControlMode == mode) return;
        if (Actor != null && Actor.IsGuarding) Actor.EndGuard();
        ControlMode = mode;
        CombatAi.Reset();
    }

    // 复位武将位置、朝向、状态、AI 计时并清空残留刀光特效。
    public void ResetGeneral(Vector3 worldPos, float heading, bool fillRage = true)
    {
        CombatAi.Reset();
        ClearFx();
        if (Actor == null) return;
        Actor.ResetActor(worldPos, heading);
        if (fillRage) Actor.FillArenaRage();
    }

    // 立即清理当前武将专属的雷电、刀光或刀气残留特效。
    public void ClearFx()
    {
        LightningFx?.Clear();
        BladeWaveFx?.Clear();
    }

    // 根据 FxPreset 自动装配对应武将的专属武器轨迹与打击特效节点（与演武场逻辑保持一致）。
    private void SetupExclusiveFx()
    {
        switch (FxPreset)
        {
            case GeneralFxPreset.LvBuLightning:
                LightningFx = new LightningSlash { Name = ComponentSettings.LvBuLightningFxNodeName };
                AddChild(LightningFx);
                Actor.TrailSampled += (inner, tip) => { if (!Actor.IsUltimateSequence) LightningFx?.AddTrail(inner, tip); };
                Actor.SkillImpacted += (skill, point) =>
                {
                    if (skill.Id == WeiYanUltimateSettings.SkillId) return;
                    bool ultimate = skill.Id == WarGodSettings.AwakenId || skill.Id == WarGodSettings.FinishId;
                    bool earthshaker = skill.Id == LvBuSkillSettings.EarthshakerId;
                    if ((!Actor.IsMounted || Actor.IsMountedCasting) && !ultimate && !earthshaker && (skill.Lightning || !Actor.IsUltimateActive))
                        LightningFx?.Strike(point, skill.Lightning, skill.ShowImpactRing);
                    if (earthshaker) CameraKickRequested?.Invoke(HalberdEarthshakerSettings.CameraKick);
                    if (ultimate) CameraKickRequested?.Invoke(skill.Id == WarGodSettings.FinishId ? WarGodSettings.FinishCameraKick : WarGodSettings.CameraKick);
                };
                break;
            case GeneralFxPreset.WeiYanBladeWave:
                BladeWaveFx = new BladeWave { Name = ComponentSettings.WeiYanBladeFxNodeName };
                AddChild(BladeWaveFx);
                Actor.TrailSampled += (inner, tip) => { if (!Actor.IsWolfUltimate) BladeWaveFx?.AddTrail(inner, tip); };
                Actor.SkillImpacted += (skill, _) => { if (skill.BladeWave) BladeWaveFx?.Launch(Actor); };
                break;
            case GeneralFxPreset.ZhaoYunSpear:
                LightningFx = new LightningSlash { Name = ComponentSettings.ZhaoYunSpearFxNodeName };
                AddChild(LightningFx);
                Actor.TrailSampled += (inner, tip) => { if (!Actor.HasZhaoYunMultiHit) LightningFx?.AddTrail(inner, tip); };
                Actor.SkillImpacted += (skill, point) => { if (!Actor.HasZhaoYunMultiHit) LightningFx?.Strike(point, skill.Lightning, skill.ShowImpactRing); };
                break;
        }
    }

    // 转发命中、破防、专属重创、弹反、拼刀、狂暴与赵云突刺震屏事件，供任意关卡镜头与 HUD 订阅。
    private void BindCombatSignals()
    {
        Actor.HitLanded += info => HitLanded?.Invoke(info);
        Actor.PostureBroken += () => PostureBroken?.Invoke(Actor);
        Actor.GrievousLanded += victim => GrievousLanded?.Invoke(Actor, victim);
        Actor.PerfectParried += _ => CameraKickRequested?.Invoke(GuardSettings.ParryShake);
        Actor.WeaponClashed += _ => CameraKickRequested?.Invoke(GuardSettings.ClashShake);
        Actor.BerserkEntered += () => CameraKickRequested?.Invoke(BerserkFxSettings.TriggerShake);
        Actor.ZhaoYunThrustTriggered += isFinal => CameraKickRequested?.Invoke(isFinal ? ZU.FinalCameraKick : ZU.RegularCameraKick);
    }
}
