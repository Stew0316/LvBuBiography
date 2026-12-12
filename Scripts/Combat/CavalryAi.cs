using Godot;
using C=LvBuBiography.CavalrySettings;

namespace LvBuBiography;

public sealed class CavalryAi
{
    private float _wait;
    private int _strikes;
    public void Reset(){_wait=C.Opening;_strikes=0;}

    public void Simulate(HorseMount horse,CharacterActor target,HorseMount playerHorse,float delta,float rate,bool enabled)
    {
        if(delta<=0 || rate<=0)return;
        var rider=horse.Rider;
        var input=Vector3.Zero;
        bool gallop=false;
        if(enabled && !target.IsDefeated && !target.IsRecoveringFromFall &&
            !rider.IsDefeated && !rider.MountedMovementLocked && rider.HitStopRemaining<=0)
        {
            if(!rider.IsActing)_wait=Mathf.Max(0,_wait-delta*rate);
            var offset=target.CombatOrigin-horse.GlobalPosition;offset.Y=0;
            float distance=offset.Length();
            if(distance>RidingSettings.Epsilon && distance<C.PursuitLimit)
            {
                var detour=WeiYanCombatAi.HorseDetour(rider,target,playerHorse);
                if(detour!=Vector3.Zero && !rider.IsActing)
                {
                    horse.Simulate(delta,detour.Normalized(),false,false,rate);
                    return;
                }
                var toward=offset/distance;
                float gap=target.Mount?.DistanceToBody(horse.GlobalPosition)??(distance-target.HitRadius);
                float angle=Mathf.Abs(Mathf.AngleDifference(horse.Heading,Mathf.Atan2(offset.X,offset.Z)));
                bool facing=angle<C.StrikeAngle;
                bool clear=AttackResolver.HasClearPath(rider,horse.GlobalPosition,target,HitFeedbackSettings.DefaultContactHeight);
                // A committed swing keeps its direction. A sidestep can evade the blow.
                if(!rider.IsActing && _wait<=0 && clear && facing &&
                    gap<=C.HitDistance+(horse.ActualSpeed>RidingSettings.GallopThreshold?C.WindupLead:0))
                {
                    bool heavy=(_strikes+1)%C.HeavyInterval==0;
                    if(heavy?rider.TryUseMountedStrongAttack():rider.TryUseBasicAttack())
                    {
                        _wait=heavy?C.HeavyRecover:C.Recover;
                        _strikes++;
                    }
                }
                bool running=horse.ActualSpeed>=RidingSettings.GallopThreshold;
                float reach=horse.BodyReach(toward);
                bool approach=!rider.IsActing && (gap>reach+C.StopGap || angle>C.TurnRange);
                bool followThrough=rider.IsActing && running && facing && gap>reach;
                if(approach || followThrough)
                {
                    input=toward;
                    gallop=facing && (gap>=C.ChargeRange || running);
                }
            }
        }
        horse.Simulate(delta,input,gallop,false,rate);
    }
}
