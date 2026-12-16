using Godot;
using C = LvBuBiography.BattleSettings;
using A = LvBuBiography.WeiYanAiSettings;

namespace LvBuBiography;

// Uses the same movement, animation impact and cooldown rules as player input.
public sealed class WeiYanCombatAi
{
    private float _wait = C.InitialDelay;
    private float _ultimateWait = WeiYanUltimateSettings.AiInitialDelay;
    private bool _rearEpisode, _rearPending;
    public void Reset() { _wait = C.InitialDelay; _ultimateWait = WeiYanUltimateSettings.AiInitialDelay; _rearEpisode = _rearPending = false; }

    // 混战以吕布为主要目标，也可转向近身士卒，原有招式仍遵循武将的冷却和动作。
    public void Simulate(CharacterActor actor, Node3D target, float delta, float rate, bool enabled, HorseMount horse=null, HorseMount otherHorse=null)
    {
        if (delta <= 0 || rate <= 0) return;
        float elapsed = Mathf.Max(0, delta * rate - actor.HitStopRemaining);
        Vector3 direction = Vector3.Zero;
        bool running = false;
        // Disabled AI and impact freeze retain recovery.
        if (enabled) { _wait = Mathf.Max(0, _wait - elapsed); _ultimateWait = Mathf.Max(0, _ultimateWait - elapsed); }
        var opponent = target as CharacterActor;
        if (enabled && !actor.IsDefeated && actor.Battle?.Over != true &&
            target is not SoldierCombatant { IsDefeated:true } && opponent is not ({ IsDefeated:true } or { IsRecoveringFromFall:true }))
        {
            Vector3 offset = AttackResolver.TargetOrigin(target) - actor.CombatOrigin;
            offset.Y = 0;
            float distance = offset.Length();
            float reach = opponent?.Mount?.BodyReach(-offset) ?? ((IAttackTarget)target).HitRadius;
            float spacing = Mathf.Max(C.MeleeDistance, actor.HitRadius + reach + C.MeleeBodyGap);
            if (distance > C.ArrivalTolerance && distance <= (actor.Battle == null ? C.DetectionRange : ArmySettings.ChaseRange))
            {
                float heading = Mathf.Atan2(offset.X, offset.Z);
                float angle = Mathf.AngleDifference(actor.Heading, heading);
                bool rearThreat = Mathf.Abs(angle) >= Mathf.DegToRad(A.RearAngleDegrees);
                if (Mathf.Abs(angle) < Mathf.DegToRad(A.RearRearmAngleDegrees)) _rearEpisode = _rearPending = false;
                else if (rearThreat && !_rearEpisode) { _rearEpisode = true; _rearPending = true; }
                // Keep every committed attack and its recovery intact, including a missed cleave.
                if (actor.IsActing || actor.IsCombatLocked) { actor.Simulate(delta, direction, running, rate); return; }
                Vector3 detour = HorseDetour(actor,target,horse);
                if(detour==Vector3.Zero)detour=HorseDetour(actor,target,otherHorse);
                bool clear = detour == Vector3.Zero && HasLineOfSight(actor, target);
                // A passing rider may already be well beyond the counter's reach.
                bool inCounterRange = opponent?.IsMounted != true ||
                    (actor.GetSkill(WeiYanSkillSettings.TurnSlashId) is { } counter && distance <= counter.HitRange + reach);
                if (_rearPending && rearThreat && clear && inCounterRange && actor.TryUseSkill(WeiYanSkillSettings.TurnSlashId))
                {
                    _rearPending = false;
                    _wait = actor.GetSkillDuration(WeiYanSkillSettings.TurnSlashId) + A.TurnSlashRecovery;
                    actor.Simulate(delta, direction, running, rate); return;
                }
                actor.SetHeading(actor.Heading + Mathf.Clamp(angle, -A.TurnSpeed * elapsed, A.TurnSpeed * elapsed));
                bool facing = Mathf.Abs(Mathf.AngleDifference(actor.Heading, heading)) <= C.FacingTolerance;
                bool canUseWave = distance >= A.WaveMinDistance && distance <= A.WaveMaxDistance &&
                    actor.GetSkill(actor.Definition.SpecialSkill) != null && actor.GetCooldownRemaining(actor.Definition.SpecialSkill) <= 0;
                bool canCleave = distance >= A.CleaveMinDistance && distance <= A.CleaveMaxDistance && actor.NextComboStep == 0;
                // Hold position at close range. Contact must not make the AI yield to the player.
                // 吕布破防时优先抢占专属重创窗口，不等待普通出招间隔。
                if (opponent is { IsPostureBroken: true } && clear && actor.TryBeginGrievous())
                    _wait = actor.GetSkillDuration(actor.Definition.GrievousSkill) + C.AttackInterval;
                else if (opponent != null && _wait <= 0 && _ultimateWait <= 0 && facing && clear && distance <= WeiYanUltimateSettings.AiRange && actor.NextComboStep == 0 && actor.TryUseUltimate())
                {
                    _wait = actor.GetSkillDuration(WeiYanUltimateSettings.SkillId);
                    _ultimateWait = WeiYanUltimateSettings.AiInterval;
                }
                else if (_wait <= 0 && facing && clear && canCleave && actor.TryUseSkill(WeiYanSkillSettings.GroundCleaveId))
                {
                    _wait = actor.GetSkillDuration(WeiYanSkillSettings.GroundCleaveId) + A.CleaveRecovery;
                }
                else if (_wait <= 0 && facing && clear && distance <= spacing + C.ArrivalTolerance && actor.TryUseBasicAttack())
                    _wait = actor.GetSkillDuration(actor.ActiveSkill.Id) +
                        (actor.NextComboStep == 0 ? C.ComboRecovery : C.AttackInterval);
                else if (_wait <= 0 && facing && clear && canUseWave && actor.TryUseSkill(actor.Definition.SpecialSkill))
                    _wait = actor.GetSkillDuration(actor.Definition.SpecialSkill) + A.WaveRecovery;
                else if (_wait <= 0 && (distance > spacing || detour != Vector3.Zero) && elapsed > 0)
                {
                    running = distance > C.RunDistance;
                    float speed = actor.GetMovementSpeed(running);
                    // Stop at melee distance even when movement is fast or the frame is long.
                    if(detour != Vector3.Zero){offset=detour;distance=offset.Length();spacing=0;}
                    direction = offset.Normalized() * Mathf.Min(CharacterDefaults.Unit,
                        (distance - spacing) / (speed * elapsed));
                }
            }
            else _rearEpisode = _rearPending = false;
        }
        actor.Simulate(delta, direction, running, rate);
    }

    // After an ejection the empty horse may stand between the two fighters.
    // Follow the shortest visible route around its oriented body until the path clears.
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
