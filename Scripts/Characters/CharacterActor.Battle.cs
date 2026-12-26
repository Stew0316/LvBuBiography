using Godot;
using System.Collections.Generic;

namespace LvBuBiography;

public partial class CharacterActor : IAttackTarget
{
    internal ArmyBattle Battle { get; set; }
    public ArmySide Faction { get; set; } = ArmySide.None;
    public float Health { get; private set; }
    public bool IsDefeated => Health <= 0;
    public float HitRadius => IsMounted?Mount.HitRadius:Definition.ColliderRadius;
    internal float ContactHeight => IsMounted ? MountedCombatSettings.ContactHeight :
        Definition.ColliderHeight * HitFeedbackSettings.ContactHeightRatio;
    private readonly Dictionary<string, float> _cooldowns = new();
    private readonly List<string> _cooldownKeysScratch = new();

    // 查询指定招式的剩余冷却时间（秒）。
    public float GetCooldownRemaining(string id) => _cooldowns.GetValueOrDefault(id);

    // 按经过时间推进闪避与全部招式冷却倒计时。
    private void TickCooldowns(float elapsed)
    {
        DodgeCooldownRemaining = Mathf.Max(0, DodgeCooldownRemaining - elapsed);
        if (_cooldowns.Count == 0) return;
        _cooldownKeysScratch.Clear();
        foreach (var key in _cooldowns.Keys) _cooldownKeysScratch.Add(key);
        for (int i = 0; i < _cooldownKeysScratch.Count; i++)
        {
            string id = _cooldownKeysScratch[i];
            float remaining = Mathf.Max(0, _cooldowns[id] - elapsed);
            if (remaining <= 0) _cooldowns.Remove(id);
            else _cooldowns[id] = remaining;
        }
    }

    // 按攻击类型使用默认伤害触发一次无来源受击结算。
    public void ReceiveHit(AttackKind kind)
        => ReceiveHit(kind,kind==AttackKind.BasicAttack?BattleSettings.BasicDamage:BattleSettings.SkillDamage);

    // 按攻击类型与指定伤害构造默认伤害信息并执行受击结算。
    public void ReceiveHit(AttackKind kind,float damage)
        => ReceiveHit(new DamageInfo(null, this, kind, damage,
            CombatOrigin + Vector3.Up * ContactHeight,
            GlobalBasis * Vector3.Forward.Rotated(Vector3.Up, Heading), ImpactWeight.Light));

    // 仅有效受击消耗架势，致命一击优先保留姿态交给倒地流程。
    public bool ReceiveHit(DamageInfo hit)
    {
        if (Battle?.Over == true || (hit.Attacker != null && !ArmyBattle.CanHit(hit.Attacker, this))) return false;
        if (IsDefeated || IsRecoveringFromFall || IsDodgeInvulnerable || hit.Damage<=0) return false;
        if (TryHandleGuard(hit)) return false;
        hit = ReduceGrievousDamage(hit);
        Health = Mathf.Max(0, Health - hit.Damage);
        if (IsDefeated && Definition.HasDefeatEffect && !IsMounted) CaptureDefeatPose();
        ReactToHit(hit);
        if(SupportsUltimate && !IsUltimateSequence)Rage=Mathf.Min(WarGodSettings.MaxRage,Rage+WarGodSettings.HurtRage);
        if (!IsDefeated)
        {
            CheckBerserkActivation();
            LosePosture(hit);
            return true;
        }
        FinalizeDefeat(hit.Attacker as CharacterActor);
        return true;
    }

    // 统一结算战败后的状态清理、倒地衔接与事件派发，避免普攻与格挡致死分支漂移。
    private void FinalizeDefeat(CharacterActor killer)
    {
        ResetBerserk();
        EndKneel();
        BreakRemaining = Posture = 0;
        PostureBrokenActors.Remove(this);
        _hitFeedback?.ClearPostureBreak();
        ResetUltimate();
        InterruptAction();
        _hitStunRemaining = 0;
        _knockRemaining = 0;
        Velocity = Vector3.Zero;
        ActualSpeed = 0;
        if (Definition.HasDefeatEffect && !IsMounted && !IsRecoveringFromFall) BeginGroundDefeat();
        RefreshMountedCombatPose();
        Defeated?.Invoke(killer);
    }

    // 复位战斗数值、受击表现和战败材质。
    private void ResetBattle()
    {
        ResetDefeat();
        ResetGourd();
        ResetDodge();
        ResetHeavyAttack();
        ResetGrievous();
        ResetGuard();
        ResetBerserk();
        ResetArmor();
        ResetSoldierInterference();
        ResetLvBuSkills();
        Health = EffectiveMaxHealth;
        _lastEffectiveMaxHealth = EffectiveMaxHealth;
        _lastEffectiveMaxPosture = EffectiveMaxPosture;
        ResetPosture();
        _cooldowns.Clear();
        ResetUltimate();
        ResetHitFeedback();
    }
}
