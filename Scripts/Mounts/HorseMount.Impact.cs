using Godot;
using System.Collections.Generic;
using C=LvBuBiography.MountedImpactSettings;
using R=LvBuBiography.RidingSettings;

namespace LvBuBiography;

public partial class HorseMount
{
    private readonly List<(CharacterActor Target,Vector3 Origin)> _contacts=new();
    private float _impactLabelTime;
    private string _impactLabel;

    private void ShowImpact(Vector3 point,Vector3 forward,bool heavy)
    {
        _impactLabelTime=C.LabelDuration;
        _impactLabel=heavy?C.ImpactLabel:C.PushLabel;
        _impactDust.Emit(point,forward,heavy);
    }

    // Rearm only after both a real gap and additional horse travel. Hit stop,
    // a blocked push, or a change of gait beside the same target are one pass.
    private void ReleaseSeparatedContacts()
    {
        for(int i=_contacts.Count-1;i>=0;i--)
        {
            var (target,origin)=_contacts[i];
            if(!IsInstanceValid(target) || !target.IsInsideTree() || target.IsDefeated)
            {
                _contacts.RemoveAt(i);
                continue;
            }
            if(origin.DistanceSquaredTo(GlobalPosition)<C.RearmTravel*C.RearmTravel)continue;
            if(DistanceToBody(target.CombatOrigin)>target.HitRadius+C.RearmGap)_contacts.RemoveAt(i);
        }
    }

    private void ResolveHorseContacts(Vector3 forward,float speed)
    {
        if(Rider==null || State!=MountState.Seated || Rider.MountedMovementLocked)return;
        ReleaseSeparatedContacts();
        if(speed<R.TrotThreshold)return;
        for(int slide=0;slide<GetSlideCollisionCount();slide++)
        {
            var collision=GetSlideCollision(slide);
            for(int i=0;i<collision.GetCollisionCount();i++)
            {
                if(collision.GetCollider(i) is not Node3D body || AttackResolver.DamageTarget(body) is not CharacterActor target ||
                    target==Rider || target.IsDefeated || target.IsRecoveringFromFall)continue;
                Vector3 normal=collision.GetNormal(i);
                if(-forward.Dot(normal)<C.MinForwardDot)continue;
                Vector3 offset=target.CombatOrigin-GlobalPosition;
                if(offset.Dot(forward)<BodyReach(forward)-R.Epsilon)continue;
                ResolveHorseImpact(target,forward,offset,normal,speed);
            }
        }
    }

    private void ResolveHorseImpact(CharacterActor target,Vector3 forward,Vector3 offset,Vector3 normal,float speed)
    {
        foreach(var pair in _contacts)if(pair.Target==target)return;
        _contacts.Add((target,GlobalPosition));
        if(target.IsDodgeInvulnerable || target.IsCapturedByCombo ||
            !AttackResolver.HasClearPath(Rider,GlobalPosition,target,target.ContactHeight))return;

        // Push towards the nearer flank. The contact point still faces the horse.
        Vector3 side=Vector3.Up.Cross(forward);
        if(side.Dot(offset)<0)side=-side;
        var push=(side+forward*C.ForwardWeight).Normalized();
        if(speed<R.GallopThreshold)
        {
            float t=Mathf.InverseLerp(R.TrotThreshold,R.GallopThreshold,speed);
            if(!target.IsMounted && target.TryNudge(push*Mathf.Lerp(C.TrotPushMin,C.TrotPushMax,t)))
                ShowImpact(target.CombatOrigin,forward,false);
            return;
        }

        float power=Mathf.Clamp(Mathf.InverseLerp(R.GallopThreshold,Profile.GallopSpeed,speed),0,1);
        float damage=Mathf.Round(Profile.ImpactPower*Mathf.Lerp(C.MinimumPowerFraction,CharacterDefaults.Unit,power));
        float force=Profile.ImpactPower/C.ReferencePower;
        var knockback=new HitKnockback(push,Mathf.Lerp(C.KnockbackMin,C.KnockbackMax,power)*force,
            C.KnockbackSeconds,Mathf.Lerp(C.StunMin,C.StunMax,power));
        var direction=new Vector3(-normal.X,0,-normal.Z).Normalized();
        if(AttackResolver.ApplyHit(Rider,target,target,AttackKind.HorseImpact,damage,direction,
            ImpactWeight.Heavy,stopAttacker:false,knockback:knockback))
            ShowImpact(target.CombatOrigin,forward,true);
    }
}
