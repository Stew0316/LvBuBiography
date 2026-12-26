using Godot;
using System;
using System.Collections.Generic;
using P = LvBuBiography.PostureSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterActor
{
    private static readonly HashSet<CharacterActor> PostureBrokenActors = new();
    public float Posture { get; private set; }
    public float MaxPosture => EffectiveMaxPosture;
    public float BreakRemaining { get; private set; }
    public bool IsPostureBroken => BreakRemaining > 0;
    public float PostureGrace { get; private set; }
    public float PostureRatio => MaxPosture > 0 ? Posture / MaxPosture : 0;
    public float PosturePulse => (D.Unit + Mathf.Sin(_postureClock * P.PulseRate)) * D.Half;
    public event Action PostureBroken;
    private float _postureClock, _disengage, _soldierPressure;

    // 复位时同时清除倒计时和破防保护，未配置架势的旧角色保留原行为。
    private void ResetPosture()
    {
        if (Definition.Might < 0 || Definition.Defense < 0 || MaxPosture < 0 ||
            Definition.Tenacity < 0 || Definition.BreakPower < 0 || Definition.PostureRecovery < 0)
            throw new InvalidOperationException(P.Invalid);
        EndKneel();
        Posture = MaxPosture;
        _postureClock = _disengage = _soldierPressure = BreakRemaining = PostureGrace = 0;
        PostureBrokenActors.Remove(this);
    }

    // 以武力和防御调整最终生命伤害，木桩、旧角色与坐骑碰撞保留原有标定。
    internal static float CombatDamage(PhysicsBody3D source, Node3D target, AttackKind kind, float damage)
    {
        if (kind == AttackKind.HorseImpact) return damage;
        float power = source switch
        {
            CharacterActor { MaxPosture: > 0 } general => general.EffectiveMight,
            SoldierCombatant => P.SoldierMight,
            _ => -1
        };
        float defense = target switch
        {
            CharacterActor { MaxPosture: > 0 } general => general.EffectiveDefense,
            SoldierCombatant => P.SoldierDefense,
            _ => -1
        };
        if (power < 0 || defense < 0 || (source is SoldierCombatant && target is SoldierCombatant)) return damage;
        return damage * ((P.StatOffset + power) / (P.StatOffset + defense));
    }

    // 仅有效命中敌将才回架势，攻击士兵只刷新交战时间，木桩不计入。
    private void RestoreOnContact(DamageInfo hit)
    {
        if (MaxPosture <= 0 || IsDefeated || IsPostureBroken || Battle?.Over == true) return;
        if (hit.Defender is CharacterActor or SoldierCombatant) _disengage = P.Disengage;
        if (hit.Defender is CharacterActor)
            Posture = Mathf.Min(MaxPosture, Posture + (hit.Weight == ImpactWeight.Heavy ? P.HeavyGain : P.LightGain));
    }

    // 区分招式、轻重击和小兵压力。连续到来的小兵伤害共用短暂的架势扣除间隔。
    private void LosePosture(DamageInfo hit)
    {
        if (MaxPosture <= 0 || IsPostureBroken) return;
        _disengage = P.Disengage;
        if (PostureGrace > 0) return;
        float amount;
        if (hit.Attacker is SoldierCombatant)
        {
            if (_soldierPressure > 0) return;
            _soldierPressure = P.SoldierInterval;
            amount = P.Soldier * P.StatOffset / (P.StatOffset + EffectiveTenacity) * SoldierPostureScale();
        }
        else
        {
            bool heavy = hit.Weight == ImpactWeight.Heavy;
            amount = hit.PostureDamage > 0 ? hit.PostureDamage :
                hit.Kind == AttackKind.Skill ? (heavy ? P.HeavySkill : P.Skill) : (heavy ? P.Heavy : P.Light);
            if (hit.Attacker is CharacterActor attacker)
                amount *= (P.StatOffset + attacker.EffectiveBreakPower) / (P.StatOffset + EffectiveTenacity)
                    * attacker.WarGodPostureBreakMultiplier * attacker.PeerlessPostureBreakMultiplier;
            amount *= WarGodPostureResistanceScale();
        }
        // 轻霸体及以上状态硬抗轻击时小幅减免架势损失，叠加典韦领悟减免强化。
        if (hit.Weight == ImpactWeight.Light && CurrentArmorTier >= ArmorTier.LightArmor)
            amount *= EffectiveLightArmorPostureScale;
        // 专属重创期间架势损失同样减免，且不会被打至破防。
        if (IsGrievousStriking) { Posture = Mathf.Max(GrievousSettings.PostureFloor, Posture - amount * GrievousSettings.DamageTakenRatio); return; }
        Posture = Mathf.Max(0, Posture - amount);
        if (Posture > 0) return;
        TriggerPostureBreak(hit.Attacker as CharacterActor);
    }

    // 供普通格挡和完美格挡反破势调用，按破势与韧性折算架势扣除并在归零时触发破防。
    internal void ApplyDirectPostureDamage(float baseAmount, CharacterActor breaker)
    {
        if (MaxPosture <= 0 || IsPostureBroken || baseAmount <= 0) return;
        _disengage = P.Disengage;
        if (PostureGrace > 0) return;
        float amount = baseAmount;
        if (breaker != null && GodotObject.IsInstanceValid(breaker))
            amount *= (P.StatOffset + breaker.EffectiveBreakPower) / (P.StatOffset + EffectiveTenacity)
                * breaker.WarGodPostureBreakMultiplier * breaker.PeerlessPostureBreakMultiplier;
        amount *= WarGodPostureResistanceScale();
        if (IsGrievousStriking) { Posture = Mathf.Max(GrievousSettings.PostureFloor, Posture - amount * GrievousSettings.DamageTakenRatio); return; }
        Posture = Mathf.Max(0, Posture - amount);
        if (Posture <= 0) TriggerPostureBreak(breaker);
    }

    // 立即恢复指定点数的架势值（用于武神降临开启瞬间稳住架势），不超过上限。
    internal void RestorePostureAmount(float amount)
    {
        if (MaxPosture <= 0f || IsDefeated || IsPostureBroken || amount <= 0f) return;
        Posture = Mathf.Min(MaxPosture, Posture + amount);
    }

    // 快捷消耗品（如凝神散）调用：按指定值回复架势，若已满或无法恢复则返回 false。
    public bool TryRestorePosture(float amount)
    {
        if (MaxPosture <= 0f || IsDefeated || IsPostureBroken || amount <= 0f || Posture >= MaxPosture - P.ConsumableFullTolerance)
            return false;
        Posture = Mathf.Min(MaxPosture, Posture + amount);
        return true;
    }

    // 统一结算架势归零后的破防倒计时、打断、跪地表现、碎片特效与破防怒气奖励。
    private void TriggerPostureBreak(CharacterActor breaker)
    {
        BreakRemaining = P.BreakSeconds;
        PostureBrokenActors.Add(this);
        CancelGuard(clearHeld: false);
        InterruptAction();
        _hitStunRemaining = _knockRemaining = 0;
        Velocity = Vector3.Zero;
        ActualSpeed = 0;
        _sprintWind?.Clear();
        Mount?.ReactToRiderHit(true);
        _hitFeedback?.ShowPostureBreak(CombatOrigin + Vector3.Up * ContactHeight);
        if (breaker != null && GodotObject.IsInstanceValid(breaker))
        {
            breaker.GainPostureBreakRage();
            breaker.NotifyWarGodPostureBreak();
        }
        PostureBroken?.Invoke();
    }

    // 根据剩余生命分档、成长恢复与防御状态计算自然架势恢复速度。
    private float NaturalRecovery()
    {
        float health = Health / EffectiveMaxHealth;
        float scale = health >= P.High ? D.Unit : health >= P.Middle ? P.Wounded :
            health >= P.Low ? P.Hurt : P.Critical;
        if (IsGuarding) scale *= GuardSettings.GuardRecoveryScale;
        return EffectivePostureRecovery * EffectivePostureRecoveryMultiplier * (EnvironmentDirector.Active?.PostureRecoveryScale() ?? D.Unit) * scale;
    }

    // 步战和骑乘共用战斗时钟；破防期间不因再次受击延长窗口，起身后短暂免于再次破防。
    private void AdvancePosture(float elapsed)
    {
        if (MaxPosture <= 0 || IsDefeated || Battle?.Over == true) return;
        _postureClock += elapsed;
        _soldierPressure = Mathf.Max(0, _soldierPressure - elapsed);
        if (IsPostureBroken)
        {
            BreakRemaining = Mathf.Max(0, BreakRemaining - elapsed);
            if (!IsPostureBroken)
            {
                PostureBrokenActors.Remove(this);
                EndKneel();
                Posture = MaxPosture * P.StandRatio;
                PostureGrace = P.Protection;
                _staggerGrace = Mathf.Max(_staggerGrace, HitFeedbackSettings.StaggerGrace);
                _disengage = P.Disengage;
            }
            return;
        }
        PostureGrace = Mathf.Max(0, PostureGrace - elapsed);
        float rest = Mathf.Max(0, elapsed - _disengage);
        _disengage = Mathf.Max(0, _disengage - elapsed);
        if (rest > 0 && Posture < MaxPosture && !IsActing && !IsRecoveringFromFall)
            Posture = Mathf.Min(MaxPosture, Posture + NaturalRecovery() * rest);
    }
}
