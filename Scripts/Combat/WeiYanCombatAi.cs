using Godot;
using C = LvBuBiography.BattleSettings;

namespace LvBuBiography;

// Uses the same movement, animation impact and cooldown rules as player input.
public sealed class WeiYanCombatAi
{
    private float _wait = C.InitialDelay;
    public void Reset() => _wait = C.InitialDelay;

    public void Simulate(CharacterActor actor, CharacterActor target, float delta, float rate, bool enabled)
    {
        Vector3 direction = Vector3.Zero;
        bool running = false;
        _wait = Mathf.Max(0, _wait - delta * rate);
        if (enabled && !actor.IsDefeated && !target.IsDefeated && !actor.IsActing)
        {
            Vector3 offset = target.GlobalPosition - actor.GlobalPosition;
            offset.Y = 0;
            float distance = offset.Length();
            float spacing = Mathf.Max(C.MeleeDistance,
                actor.Definition.ColliderRadius + target.Definition.ColliderRadius + C.MeleeBodyGap);
            if (distance > C.ArrivalTolerance && distance <= C.DetectionRange)
            {
                float heading = Mathf.Atan2(offset.X, offset.Z);
                actor.SetHeading(Mathf.LerpAngle(actor.Heading, heading,
                    CharacterDefaults.Unit - Mathf.Exp(-actor.Definition.TurnSpeed * delta * rate)));
                bool facing = Mathf.Abs(Mathf.AngleDifference(actor.Heading, heading)) <= C.FacingTolerance;
                bool canUseWave = distance >= C.SkillMinDistance && distance <= C.SkillMaxDistance &&
                    actor.GetCooldownRemaining(actor.Definition.SpecialSkill) <= 0;
                // Hold position at close range. Contact must not make the AI yield to the player.
                if (_wait <= 0 && facing && canUseWave && actor.TryUseSkill(actor.Definition.SpecialSkill))
                    _wait = actor.GetSkillDuration(actor.Definition.SpecialSkill) + C.ComboRecovery;
                else if (_wait <= 0 && facing && distance <= spacing + C.ArrivalTolerance && actor.TryUseBasicAttack())
                    _wait = actor.GetSkillDuration(actor.ActiveSkill.Id) +
                        (actor.NextComboStep == 0 ? C.ComboRecovery : C.AttackInterval);
                else if (distance > spacing && !actor.IsActing)
                {
                    running = distance > C.RunDistance;
                    float speed = actor.GetMovementSpeed(running);
                    // Stop at melee distance even when movement is fast or the frame is long.
                    direction = offset.Normalized() * Mathf.Min(CharacterDefaults.Unit,
                        (distance - spacing) / (speed * delta * rate));
                }
            }
        }
        actor.Simulate(delta, direction, running, rate);
    }
}
