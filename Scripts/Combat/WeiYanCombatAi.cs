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

    public void Simulate(CharacterActor actor, CharacterActor target, float delta, float rate, bool enabled)
    {
        if (delta <= 0 || rate <= 0) return;
        float elapsed = Mathf.Max(0, delta * rate - actor.HitStopRemaining);
        Vector3 direction = Vector3.Zero;
        bool running = false;
        // Disabled AI and impact freeze retain recovery.
        if (enabled) { _wait = Mathf.Max(0, _wait - elapsed); _ultimateWait = Mathf.Max(0, _ultimateWait - elapsed); }
        if (enabled && !actor.IsDefeated && !target.IsDefeated)
        {
            Vector3 offset = target.GlobalPosition - actor.GlobalPosition;
            offset.Y = 0;
            float distance = offset.Length();
            float spacing = Mathf.Max(C.MeleeDistance,
                actor.Definition.ColliderRadius + target.Definition.ColliderRadius + C.MeleeBodyGap);
            if (distance > C.ArrivalTolerance && distance <= C.DetectionRange)
            {
                float heading = Mathf.Atan2(offset.X, offset.Z);
                float angle = Mathf.AngleDifference(actor.Heading, heading);
                bool rearThreat = Mathf.Abs(angle) >= Mathf.DegToRad(A.RearAngleDegrees);
                if (Mathf.Abs(angle) < Mathf.DegToRad(A.RearRearmAngleDegrees)) _rearEpisode = _rearPending = false;
                else if (rearThreat && !_rearEpisode) { _rearEpisode = true; _rearPending = true; }
                // Keep every committed attack and its recovery intact, including a missed cleave.
                if (actor.IsActing || actor.IsCombatLocked) { actor.Simulate(delta, direction, running, rate); return; }
                bool clear = HasLineOfSight(actor, target);
                // One counter per rear entry, with no reaction timer, range or cooldown gate.
                if (_rearPending && rearThreat && clear && actor.TryUseSkill(WeiYanSkillSettings.TurnSlashId))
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
                if (_wait <= 0 && _ultimateWait <= 0 && facing && clear && distance <= WeiYanUltimateSettings.AiRange && actor.NextComboStep == 0 && actor.TryUseUltimate())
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
                else if (_wait <= 0 && distance > spacing && elapsed > 0)
                {
                    running = distance > C.RunDistance;
                    float speed = actor.GetMovementSpeed(running);
                    // Stop at melee distance even when movement is fast or the frame is long.
                    direction = offset.Normalized() * Mathf.Min(CharacterDefaults.Unit,
                        (distance - spacing) / (speed * elapsed));
                }
            }
            else _rearEpisode = _rearPending = false;
        }
        actor.Simulate(delta, direction, running, rate);
    }

    private static bool HasLineOfSight(CharacterActor actor, CharacterActor target)
    {
        using var ray = PhysicsRayQueryParameters3D.Create(actor.GlobalPosition + Vector3.Up * A.SightHeight,
            target.GlobalPosition + Vector3.Up * A.SightHeight, CharacterDefaults.GroundLayer);
        ray.Exclude = new Godot.Collections.Array<Rid> { actor.GetRid(), target.GetRid() };
        return actor.GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
    }
}
