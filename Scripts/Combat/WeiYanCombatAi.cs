using Godot;
using C = LvBuBiography.BattleSettings;
using A = LvBuBiography.WeiYanAiSettings;
using G = LvBuBiography.GeneralAiSettings;
using D = LvBuBiography.CharacterDefaults;
using M = LvBuBiography.MultiGeneralSettings;
using ZU = LvBuBiography.ZhaoYunUltimateSettings;

namespace LvBuBiography;

// 武将通用步战 AI：复用玩家同一套移动、冷却、防御、弹反、闪避与重创规则，支持单挑与多将协同作战。
public sealed class WeiYanCombatAi
{
    public int ActiveGuardCount { get; private set; }
    public int ActiveParryAttemptCount { get; private set; }
    public int ActiveDodgeCount { get; private set; }
    public int CounterAttackCount { get; private set; }
    public int SkillsUsedCount { get; private set; }
    public int UltimatesUsedCount { get; private set; }

    private float _wait = C.InitialDelay;
    private float _ultimateWait = WeiYanUltimateSettings.AiInitialDelay;
    private float _guardCooldown, _guardHold, _dodgeCooldown, _strafeClock;
    private int _defenseCounter, _blockCountAtGuardStart, _parryCountAtGuardStart;
    private bool _rearEpisode, _rearPending, _pendingDodgeCounter;

    // 重置 AI 计时器、背后反击标记、技能统计与主动防反统计。
    public void Reset()
    {
        _wait = C.InitialDelay;
        _ultimateWait = WeiYanUltimateSettings.AiInitialDelay;
        _guardCooldown = _guardHold = _dodgeCooldown = _strafeClock = 0f;
        _defenseCounter = _blockCountAtGuardStart = _parryCountAtGuardStart = 0;
        _rearEpisode = _rearPending = _pendingDodgeCounter = false;
        ActiveGuardCount = ActiveParryAttemptCount = ActiveDodgeCount = CounterAttackCount = 0;
        SkillsUsedCount = UltimatesUsedCount = 0;
    }

    // 按当前武将性格档案与多将协同职责，推进追击、侧翼游走、掩护友军、主动防反与招式释放。
    public void Simulate(CharacterActor actor, Node3D target, float delta, float rate, bool enabled,
        HorseMount horse = null, HorseMount otherHorse = null, MultiGeneralCoordinator coordinator = null)
    {
        if (delta <= 0 || rate <= 0 || !GodotObject.IsInstanceValid(actor)) return;
        float elapsed = Mathf.Max(0, delta * rate - actor.HitStopRemaining);
        Vector3 direction = Vector3.Zero;
        bool running = false;
        var profile = actor.AiProfile;

        if (!enabled)
        {
            if (actor.IsGuarding) actor.EndGuard();
            actor.Simulate(delta, direction, running, rate);
            return;
        }

        _wait = Mathf.Max(0, _wait - elapsed);
        _ultimateWait = Mathf.Max(0, _ultimateWait - elapsed);
        _guardCooldown = Mathf.Max(0, _guardCooldown - elapsed);
        _dodgeCooldown = Mathf.Max(0, _dodgeCooldown - elapsed);
        _strafeClock += elapsed;

        var opponent = target as CharacterActor;
        bool validTarget = !actor.IsDefeated && actor.Battle?.Over != true &&
            target is IAttackTarget attackTarget && GodotObject.IsInstanceValid(target) &&
            target is not SoldierCombatant { IsDefeated: true } &&
            opponent is not ({ IsDefeated: true } or { IsRecoveringFromFall: true });

        if (!validTarget)
        {
            if (actor.IsGuarding) actor.EndGuard();
            actor.Simulate(delta, direction, running, rate);
            return;
        }

        Vector3 offset = AttackResolver.TargetOrigin(target) - actor.CombatOrigin;
        offset.Y = 0;
        float distance = offset.Length();
        float reach = opponent?.Mount?.BodyReach(-offset) ?? ((IAttackTarget)target).HitRadius;
        float spacing = Mathf.Max(C.MeleeDistance, actor.HitRadius + reach + C.MeleeBodyGap);

        // 闪避尾段缓存反击输入（如赵云主动侧闪后无缝衔接反击）。
        if (actor.IsDodging)
        {
            if (_pendingDodgeCounter && actor.DodgeTime >= DodgeSettings.FollowUpBufferStart)
            {
                bool buffered = opponent is { IsPostureBroken: true }
                    ? actor.BeginHeavyAttack()
                    : actor.TryUseBasicAttack();
                if (buffered)
                {
                    _pendingDodgeCounter = false;
                    CounterAttackCount++;
                }
            }
            actor.Simulate(delta, direction, running, rate);
            return;
        }

        float detectRange = (actor.Battle == null ? C.DetectionRange : ArmySettings.ChaseRange) *
            (EnvironmentDirector.Active?.EnemySightMultiplier(actor.CombatOrigin) ?? D.Unit);
        if (distance <= C.ArrivalTolerance || distance > detectRange)
        {
            if (actor.IsGuarding) actor.EndGuard();
            _rearEpisode = _rearPending = false;
            actor.Simulate(delta, direction, running, rate);
            return;
        }

        float heading = Mathf.Atan2(offset.X, offset.Z);
        float angle = Mathf.AngleDifference(actor.Heading, heading);
        bool rearThreat = Mathf.Abs(angle) >= Mathf.DegToRad(A.RearAngleDegrees);
        if (Mathf.Abs(angle) < Mathf.DegToRad(A.RearRearmAngleDegrees)) _rearEpisode = _rearPending = false;
        else if (rearThreat && !_rearEpisode) { _rearEpisode = true; _rearPending = true; }

        // 防御架势中的维持、弹反反击与格挡反击结算。
        if (actor.IsGuarding)
        {
            Vector3 guardDetour = HorseDetour(actor, target, horse);
            if (guardDetour == Vector3.Zero) guardDetour = HorseDetour(actor, target, otherHorse);
            bool guardClear = guardDetour == Vector3.Zero && HasLineOfSight(actor, target);
            HandleActiveGuard(actor, opponent, profile, elapsed, heading, distance, spacing, guardClear);
            actor.Simulate(delta, direction, running, rate);
            return;
        }

        // 保持已出手的招式与收招完整，不中途取消（提前短路，避免动作期间浪费视线射线检测）。
        if (actor.IsActing || actor.IsCombatLocked) { actor.Simulate(delta, direction, running, rate); return; }

        Vector3 detour = HorseDetour(actor, target, horse);
        if (detour == Vector3.Zero) detour = HorseDetour(actor, target, otherHorse);
        bool clear = detour == Vector3.Zero && HasLineOfSight(actor, target);

        // 背后进入回身斩优先逻辑（仅配置了回身斩的武将触发）。
        bool hasTurnSlash = actor.GetSkill(WeiYanSkillSettings.TurnSlashId) != null;
        bool inCounterRange = !hasTurnSlash || opponent?.IsMounted != true ||
            (actor.GetSkill(WeiYanSkillSettings.TurnSlashId) is { } counter && distance <= counter.HitRange + reach);
        if (hasTurnSlash && _rearPending && rearThreat && clear && inCounterRange && actor.TryUseSkill(WeiYanSkillSettings.TurnSlashId))
        {
            _rearPending = false;
            SkillsUsedCount++;
            _wait = actor.GetSkillDuration(WeiYanSkillSettings.TurnSlashId) + A.TurnSlashRecovery;
            actor.Simulate(delta, direction, running, rate);
            return;
        }

        // 检测敌将正在挥击的正面威胁：按性格档案选择主动闪避或主动防御/完美格挡。
        if (opponent != null && clear && TryReactToThreat(actor, opponent, profile, offset, heading, distance))
        {
            actor.Simulate(delta, direction, running, rate);
            return;
        }

        actor.SetHeading(actor.Heading + Mathf.Clamp(angle, -A.TurnSpeed * elapsed, A.TurnSpeed * elapsed));
        bool facing = Mathf.Abs(Mathf.AngleDifference(actor.Heading, heading)) <= C.FacingTolerance;
        GeneralCombatRole role = coordinator?.GetRole(actor) ?? GeneralCombatRole.Primary;
        float roleScale = role == GeneralCombatRole.Flanker ? M.FlankCadenceScale :
            role == GeneralCombatRole.CoverAlly ? M.CoverEngageBonus : D.Unit;
        float cadence = profile.AttackCadenceScale * roleScale * (actor.IsBerserk ? profile.BerserkCadenceScale : D.Unit);

        // 敌将破防时优先抢占专属重创窗口，不等待普通出招间隔。
        if (opponent is { IsPostureBroken: true } && clear && actor.TryBeginGrievous())
        {
            SkillsUsedCount++;
            _wait = actor.GetSkillDuration(actor.Definition.GrievousSkill) + C.AttackInterval * cadence;
        }
        else if (!TryExecuteGeneralOffense(actor, opponent, profile, coordinator, role, facing, clear, distance, spacing, cadence) && elapsed > 0)
        {
            direction = ComputeLocomotion(actor, opponent, profile, coordinator, role, offset, detour, distance, spacing, elapsed, out running);
        }

        actor.Simulate(delta, direction, running, rate);
    }

    // 统一分发大招、各武将专属主动技、重击与普攻连招，并在多将同场时执行强技错峰防连控。
    private bool TryExecuteGeneralOffense(CharacterActor actor, CharacterActor opponent, GeneralAiProfile profile,
        MultiGeneralCoordinator coordinator, GeneralCombatRole role, bool facing, bool clear, float distance, float spacing, float cadence)
    {
        if (_wait > 0f || !facing || !clear) return false;
        float berserkScale = actor.IsBerserk ? profile.BerserkCadenceScale : D.Unit;

        // 1. 大招释放（兼容魏延狂狼破阵、赵云惊龙坠及后续武将大招），多将时遵循全局错峰冷却。
        if (opponent != null && _ultimateWait <= 0f && actor.NextComboStep == 0 && actor.CanUseUltimate &&
            !string.IsNullOrEmpty(actor.Definition.UltimateSkill))
        {
            string ultId = actor.Definition.UltimateSkill;
            float ultRange = ultId == WeiYanUltimateSettings.SkillId ? WeiYanUltimateSettings.AiRange
                : ultId == ZU.SkySlamId ? M.ZhaoYunUltimateRange
                : M.GenericUltimateRange;
            if (distance <= ultRange && (coordinator == null || coordinator.CanUseHeavySkill(actor, isUltimate: true)) && actor.TryUseUltimate())
            {
                coordinator?.NotifyHeavySkillUsed(actor, isUltimate: true);
                UltimatesUsedCount++;
                SkillsUsedCount++;
                _wait = actor.GetSkillDuration(ultId);
                _ultimateWait = ultId == WeiYanUltimateSettings.SkillId ? WeiYanUltimateSettings.AiInterval
                    : ultId == ZU.SkySlamId ? M.ZhaoYunUltimateInterval
                    : M.GenericUltimateInterval;
                return true;
            }
        }

        // 2. 魏延专属主动技：裂地斩（重技需受多将错峰限制）。
        bool canCleave = actor.GetSkill(WeiYanSkillSettings.GroundCleaveId) != null &&
            distance >= A.CleaveMinDistance && distance <= A.CleaveMaxDistance && actor.NextComboStep == 0;
        if (canCleave && (coordinator == null || coordinator.CanUseHeavySkill(actor, isUltimate: false)) &&
            actor.TryUseSkill(WeiYanSkillSettings.GroundCleaveId))
        {
            coordinator?.NotifyHeavySkillUsed(actor, isUltimate: false);
            SkillsUsedCount++;
            _wait = actor.GetSkillDuration(WeiYanSkillSettings.GroundCleaveId) + A.CleaveRecovery * berserkScale;
            return true;
        }

        // 3. 赵云专属主动技组：银龙破阵（中距突进）、回风扫月（近身横扫）、盘龙卷云（龙卷聚怪）。
        if (TryExecuteZhaoYunSkills(actor, coordinator, distance, berserkScale))
            return true;

        // 4. 关羽性格：保持控距后优先打重击。
        if (profile.Personality == GeneralPersonality.GuanYu &&
            distance <= profile.PreferredDistance + profile.SpacingTolerance &&
            !string.IsNullOrEmpty(actor.Definition.HeavySkill) &&
            (coordinator == null || coordinator.CanUseHeavySkill(actor, isUltimate: false)) &&
            actor.TryUseSkill(actor.Definition.HeavySkill))
        {
            coordinator?.NotifyHeavySkillUsed(actor, isUltimate: false);
            SkillsUsedCount++;
            _wait = actor.GetSkillDuration(actor.Definition.HeavySkill) + C.ComboRecovery * cadence;
            return true;
        }

        // 5. 近身普攻连段。
        if (distance <= spacing + C.ArrivalTolerance && actor.TryUseBasicAttack())
        {
            float baseGap = actor.NextComboStep == 0 ? C.ComboRecovery : C.AttackInterval;
            _wait = actor.GetSkillDuration(actor.ActiveSkill.Id) + Mathf.Max(G.MinAttackInterval, baseGap * cadence);
            return true;
        }

        // 6. 通用远/中距离特殊技（如魏延拖刀斩波等）。
        string specialId = actor.Definition.SpecialSkill;
        bool canUseSpecial = !string.IsNullOrEmpty(specialId) && specialId != ZU.TornadoId &&
            distance >= A.WaveMinDistance && distance <= A.WaveMaxDistance &&
            actor.GetSkill(specialId) != null && actor.GetCooldownRemaining(specialId) <= 0f;
        if (canUseSpecial && (coordinator == null || coordinator.CanUseHeavySkill(actor, isUltimate: false)) &&
            actor.TryUseSkill(specialId))
        {
            coordinator?.NotifyHeavySkillUsed(actor, isUltimate: false);
            SkillsUsedCount++;
            _wait = actor.GetSkillDuration(specialId) + A.WaveRecovery * berserkScale;
            return true;
        }

        return false;
    }

    // 按距离与冷却触发赵云专属主动技（回风扫月/银龙破阵/盘龙卷云），多将同场时纳入错峰节流。
    private bool TryExecuteZhaoYunSkills(CharacterActor actor, MultiGeneralCoordinator coordinator, float distance, float berserkScale)
    {
        if (actor.NextComboStep != 0) return false;

        bool canWhirl = actor.GetSkill(ZU.WhirlSweepId) != null &&
            actor.GetCooldownRemaining(ZU.WhirlSweepId) <= 0f &&
            distance <= M.ZhaoYunWhirlMaxDistance;
        if (canWhirl && (coordinator == null || coordinator.CanUseHeavySkill(actor, isUltimate: false)) &&
            actor.TryUseSkill(ZU.WhirlSweepId))
        {
            coordinator?.NotifyHeavySkillUsed(actor, isUltimate: false);
            SkillsUsedCount++;
            _wait = actor.GetSkillDuration(ZU.WhirlSweepId) + M.ZhaoYunWhirlRecovery * berserkScale;
            return true;
        }

        bool canCharge = actor.GetSkill(ZU.DragonChargeId) != null &&
            actor.GetCooldownRemaining(ZU.DragonChargeId) <= 0f &&
            distance >= M.ZhaoYunChargeMinDistance && distance <= M.ZhaoYunChargeMaxDistance;
        if (canCharge && (coordinator == null || coordinator.CanUseHeavySkill(actor, isUltimate: false)) &&
            actor.TryUseSkill(ZU.DragonChargeId))
        {
            coordinator?.NotifyHeavySkillUsed(actor, isUltimate: false);
            SkillsUsedCount++;
            _wait = actor.GetSkillDuration(ZU.DragonChargeId) + M.ZhaoYunChargeRecovery * berserkScale;
            return true;
        }

        bool canTornado = actor.GetSkill(ZU.TornadoId) != null &&
            actor.GetCooldownRemaining(ZU.TornadoId) <= 0f &&
            distance >= M.ZhaoYunTornadoMinDistance && distance <= M.ZhaoYunTornadoMaxDistance;
        if (canTornado && (coordinator == null || coordinator.CanUseHeavySkill(actor, isUltimate: false)) &&
            actor.TryUseSkill(ZU.TornadoId))
        {
            coordinator?.NotifyHeavySkillUsed(actor, isUltimate: false);
            SkillsUsedCount++;
            _wait = actor.GetSkillDuration(ZU.TornadoId) + M.ZhaoYunTornadoRecovery * berserkScale;
            return true;
        }

        return false;
    }

    // 处理防御架势中的完美格挡反击、普通格挡后反击与威胁解除后的收防时机。
    private void HandleActiveGuard(CharacterActor actor, CharacterActor opponent, GeneralAiProfile profile,
        float elapsed, float heading, float distance, float spacing, bool clear)
    {
        _guardHold = Mathf.Max(0f, _guardHold - elapsed);
        actor.SetHeading(heading);
        float guardCd = profile.GuardCooldown * (actor.IsBerserk ? profile.BerserkGuardCooldownScale : D.Unit);
        float cadence = profile.AttackCadenceScale * (actor.IsBerserk ? profile.BerserkCadenceScale : D.Unit);

        // 1. 完美格挡成功：在反击窗内立即打出高优先反击（敌将破防则直接专属重创）。
        if (actor.PerfectParryCount > _parryCountAtGuardStart || actor.IsParryCounterWindow)
        {
            if (actor.HitStopRemaining > 0f) return;
            _guardCooldown = guardCd;
            TryLaunchCounter(actor, opponent, clear, distance, spacing, cadence);
            actor.EndGuard();
            return;
        }

        // 2. 普通格挡接住攻击后，待敌招越过命中帧立即转入格挡反击。
        bool blockedHit = actor.GuardBlockedCount > _blockCountAtGuardStart;
        bool threatPassed = opponent == null || !opponent.IsActing || opponent.ActiveSkill == null ||
            opponent.ActionPhase >= opponent.ActiveSkill.ImpactPhase + G.GuardReleasePostImpact;
        if (blockedHit && (threatPassed || _guardHold <= G.BlockCounterDelay))
        {
            actor.EndGuard();
            _guardCooldown = guardCd;
            if (profile.CounterAfterBlock)
                TryLaunchCounter(actor, opponent, clear, distance, spacing, cadence);
            return;
        }

        // 3. 敌将取消攻击或防御持续时间耗尽时收防，缩短冷却避免白等。
        if (_guardHold <= 0f || threatPassed)
        {
            actor.EndGuard();
            _guardCooldown = guardCd * D.Half;
        }
    }

    // 防御或完美格挡后发起反击：敌将破防优先重创，其次重击/普攻惩罚对手收招。
    private bool TryLaunchCounter(CharacterActor actor, CharacterActor opponent, bool clear, float distance, float spacing, float cadence)
    {
        if (!clear) return false;
        if (opponent is { IsPostureBroken: true } && actor.TryBeginGrievous())
        {
            CounterAttackCount++;
            _wait = actor.GetSkillDuration(actor.Definition.GrievousSkill) + C.AttackInterval * cadence;
            return true;
        }
        if (distance <= spacing + G.ThreatExtraRange)
        {
            bool started = (!string.IsNullOrEmpty(actor.Definition.HeavySkill) && actor.IsParryCounterWindow && actor.TryUseSkill(actor.Definition.HeavySkill))
                || actor.TryUseBasicAttack();
            if (started && actor.ActiveSkill != null)
            {
                CounterAttackCount++;
                _wait = actor.GetSkillDuration(actor.ActiveSkill.Id) + Mathf.Max(G.MinAttackInterval, C.AttackInterval * cadence);
                return true;
            }
        }
        return false;
    }

    // 评估敌将正在进行的近战挥击威胁，按性格档案选择主动侧闪或主动格挡/定时完美格挡。
    private bool TryReactToThreat(CharacterActor actor, CharacterActor opponent, GeneralAiProfile profile,
        Vector3 offset, float heading, float distance)
    {
        if (!opponent.IsActing || opponent.ActiveSkill == null || !opponent.ActiveSkill.DealsDamage) return false;
        var skill = opponent.ActiveSkill;
        if (opponent.ActionPhase < profile.GuardReactMinPhase || opponent.ActionPhase >= skill.ImpactPhase) return false;

        float threatRange = opponent.SkillRange(skill) + actor.HitRadius + G.ThreatExtraRange;
        if (distance > threatRange) return false;

        Vector3 oppForward = opponent.GlobalBasis * Vector3.Back.Rotated(Vector3.Up, opponent.Heading);
        oppForward.Y = 0f;
        Vector3 toSelf = -offset;
        if (skill.HitArcDegrees < G.WideArcDegrees && oppForward.LengthSquared() > DodgeSettings.DirectionEpsilon && toSelf.LengthSquared() > DodgeSettings.DirectionEpsilon)
        {
            if (oppForward.Normalized().AngleTo(toSelf.Normalized()) > Mathf.DegToRad(G.ThreatFacingDegrees))
                return false;
        }

        float skillDuration = opponent.GetSkillDuration(skill.Id);
        float timeToImpact = Mathf.Max(0f, (skill.ImpactPhase - opponent.ActionPhase) * skillDuration);
        bool lowPostureHeavyThreat = skill.ImpactWeight == ImpactWeight.Heavy && actor.PostureRatio < profile.MinPostureRatioToGuard;

        // 优先闪避型性格（如赵云）或架势危急面对重击时，在无敌帧覆盖命中帧的最佳窗口主动侧闪并预置反击。
        if ((profile.PreferDodge || lowPostureHeavyThreat) && _dodgeCooldown <= 0f && actor.CanDodge)
        {
            actor.SetHeading(heading);
            if (timeToImpact > DodgeSettings.InvulnerableDuration * G.DodgeInvulnLeadRatio) return true;
            Vector3 forward = offset.Normalized();
            float sideSign = (_defenseCounter % 2 == 0) ? D.Unit : -D.Unit;
            Vector3 lateral = new Vector3(-forward.Z, 0f, forward.X) * sideSign;
            if (actor.TryDodge(lateral))
            {
                _dodgeCooldown = profile.DodgeCooldown;
                _pendingDodgeCounter = true;
                ActiveDodgeCount++;
                _defenseCounter++;
                return true;
            }
        }

        // 主动防御 / 定时完美格挡：按周期交替使用提前普通格挡与命中瞬间弹反，兼具压迫感与可读性。
        if (_guardCooldown > 0f || actor.MaxPosture <= 0f || actor.PostureRatio < profile.MinPostureRatioToGuard) return false;

        bool parryTurn = profile.ParryCycleInterval > 0 && (_defenseCounter % profile.ParryCycleInterval == profile.ParryCycleInterval - 1);
        if (parryTurn)
        {
            actor.SetHeading(heading);
            if (timeToImpact > profile.ParryLeadSeconds) return true;
            if (timeToImpact < G.ParryMinImpactLead) return false;
            if (!actor.BeginGuard()) return false;
            _guardHold = profile.GuardHoldDuration;
            _blockCountAtGuardStart = actor.GuardBlockedCount;
            _parryCountAtGuardStart = actor.PerfectParryCount;
            ActiveGuardCount++;
            ActiveParryAttemptCount++;
            _defenseCounter++;
            return true;
        }

        actor.SetHeading(heading);
        if (!actor.BeginGuard(allowParry: false)) return false;
        _guardHold = Mathf.Max(profile.GuardHoldDuration, timeToImpact + G.BlockCounterDelay);
        _blockCountAtGuardStart = actor.GuardBlockedCount;
        _parryCountAtGuardStart = actor.PerfectParryCount;
        ActiveGuardCount++;
        _defenseCounter++;
        return true;
    }

    // 结合性格档案、多将协同职责（主攻/侧翼夹击/掩护残血友军）与友将防重叠分离计算本帧移动方向。
    private Vector3 ComputeLocomotion(CharacterActor actor, CharacterActor opponent, GeneralAiProfile profile,
        MultiGeneralCoordinator coordinator, GeneralCombatRole role, Vector3 offset, Vector3 detour,
        float distance, float spacing, float elapsed, out bool running)
    {
        running = false;
        Vector3 separation = coordinator?.GetSeparation(actor) ?? Vector3.Zero;
        float preferred = Mathf.Max(spacing, profile.PreferredDistance);

        if (detour != Vector3.Zero)
        {
            if (_wait > 0f) return Vector3.Zero;
            running = distance > profile.ChaseRunDistance;
            float speed = actor.GetMovementSpeed(running);
            return detour.Normalized() * Mathf.Min(D.Unit, detour.Length() / (speed * elapsed));
        }

        // 掩护职责（如刘备）：切入玩家与残血友将之间的拦截点，挡住对手追击并主动施压。
        if (role == GeneralCombatRole.CoverAlly && opponent != null && coordinator?.GetCoverAlly(actor) is { } ally)
        {
            Vector3 allyToPlayer = opponent.CombatOrigin - ally.CombatOrigin;
            allyToPlayer.Y = 0f;
            Vector3 intercept = allyToPlayer.LengthSquared() > M.DirectionEpsilon
                ? ally.CombatOrigin + allyToPlayer.Normalized() * Mathf.Min(M.CoverInterceptDistance, allyToPlayer.Length() * D.Half)
                : opponent.CombatOrigin;
            Vector3 toIntercept = intercept - actor.CombatOrigin;
            toIntercept.Y = 0f;
            if (toIntercept.Length() > C.ArrivalTolerance)
            {
                running = toIntercept.Length() > profile.ChaseRunDistance * D.Half;
                return BlendSeparation(toIntercept.Normalized(), separation);
            }
        }

        // 侧翼职责：以主攻武将的连线为基准绕向侧后方夹击，保持一定距并伺机切入，不与主攻挤成一团。
        if (role == GeneralCombatRole.Flanker && opponent != null && coordinator?.PrimaryAttacker is { } primary && primary != actor)
        {
            Vector3 primaryAxis = primary.CombatOrigin - opponent.CombatOrigin;
            primaryAxis.Y = 0f;
            Vector3 baseAxis = primaryAxis.LengthSquared() > M.DirectionEpsilon ? primaryAxis.Normalized() : -offset.Normalized();
            float sign = coordinator.GetFlankSign(actor);
            Vector3 desiredOffset = baseAxis.Rotated(Vector3.Up, sign * M.FlankOrbitRadians) * Mathf.Max(M.FlankDistance, preferred);
            Vector3 desiredPoint = opponent.CombatOrigin + desiredOffset;
            Vector3 toFlank = desiredPoint - actor.CombatOrigin;
            toFlank.Y = 0f;
            if (_wait <= 0f && distance > spacing && toFlank.Length() <= profile.SpacingTolerance / D.Half)
            {
                running = distance > profile.ChaseRunDistance;
                return BlendSeparation(offset.Normalized(), separation);
            }
            if (toFlank.Length() > profile.SpacingTolerance)
            {
                running = toFlank.Length() > profile.ChaseRunDistance;
                return BlendSeparation(toFlank.Normalized(), separation);
            }
            Vector3 radial = offset.Normalized();
            Vector3 lateral = new Vector3(-radial.Z, 0f, radial.X) * sign;
            return BlendSeparation(lateral * Mathf.Max(profile.StrafeWeight, M.FlankStrafeWeight), separation);
        }

        // 游走/控距型性格（如关羽、赵云、刘备）在攻击间隔中拉扯距离或侧向游走。
        if (profile.StrafeWeight > 0f)
        {
            Vector3 radial = offset.Normalized();
            Vector3 lateral = new Vector3(-radial.Z, 0f, radial.X) * (Mathf.Sin(_strafeClock * G.DodgeLateralSignSwitch) >= 0f ? D.Unit : -D.Unit);
            if (distance < preferred - profile.SpacingTolerance && _wait > 0f)
                return BlendSeparation((-radial * D.Half + lateral * profile.StrafeWeight).Normalized(), separation);
            if (_wait > 0f && distance <= preferred + profile.SpacingTolerance)
                return BlendSeparation(lateral * profile.StrafeWeight, separation);
        }

        if (_wait <= 0f && distance > spacing)
        {
            running = distance > profile.ChaseRunDistance;
            float speed = actor.GetMovementSpeed(running);
            Vector3 chase = offset.Normalized() * Mathf.Min(D.Unit, (distance - spacing) / (speed * elapsed));
            return BlendSeparation(chase, separation);
        }
        return separation.LengthSquared() > M.DirectionEpsilon ? separation * M.SeparationWeight : Vector3.Zero;
    }

    // 将期望移动方向与友将防重叠推开向量混合并归一化，避免多将重叠卡死。
    private static Vector3 BlendSeparation(Vector3 desired, Vector3 separation)
    {
        if (separation.LengthSquared() <= M.DirectionEpsilon) return desired;
        Vector3 combined = desired + separation * M.SeparationWeight;
        return combined.LengthSquared() > D.Unit ? combined.Normalized() : combined;
    }

    // 落马后若空马挡在双方之间，沿马身外扩包围盒角点选择最短可见绕行路线。
    internal static Vector3 HorseDetour(CharacterActor actor, Node3D target, HorseMount horse)
    {
        if (horse == null || !horse.Visible || horse.Rider != null) return Vector3.Zero;
        var clearance = actor.Mount?.HitRadius ?? actor.Definition.ColliderRadius;
        var bounds = horse.LocalBody.Grow(clearance - C.ArrivalTolerance);
        var start = horse.ToLocal(actor.CombatOrigin);
        var end = horse.ToLocal(AttackResolver.TargetOrigin(target));
        start.Y = end.Y = bounds.GetCenter().Y;
        if (!bounds.IntersectsSegment(start, end)) return Vector3.Zero;
        var route = bounds.Grow(actor.IsMounted ? CavalrySettings.TurnClearance : A.HorseCornerClearance);
        var low = route.Position;
        var high = route.End;
        System.Span<Vector3> corners = stackalloc Vector3[] {
            new(low.X,start.Y,low.Z), new(low.X,start.Y,high.Z),
            new(high.X,start.Y,low.Z), new(high.X,start.Y,high.Z) };
        float best = float.PositiveInfinity;
        var step = Vector3.Zero;
        foreach (var first in corners)
        {
            if (bounds.IntersectsSegment(start, first) || start.DistanceTo(first) <= C.ArrivalTolerance) continue;
            foreach (var last in corners)
            {
                if (bounds.IntersectsSegment(first, last) || bounds.IntersectsSegment(last, end)) continue;
                float cost = start.DistanceTo(first) + first.DistanceTo(last) + last.DistanceTo(end);
                if (cost >= best) continue;
                best = cost;
                step = first - start;
            }
        }
        return horse.GlobalBasis * step;
    }

    // 对武将和士卒使用同样的地形视线判定。
    private static bool HasLineOfSight(CharacterActor actor, Node3D target)
        => AttackResolver.HasClearPath(actor, actor.CombatOrigin, target, A.SightHeight);
}
