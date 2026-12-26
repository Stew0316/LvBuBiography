using Godot;
using System.Collections.Generic;
using C=LvBuBiography.MountedImpactSettings;
using R=LvBuBiography.RidingSettings;
using L=LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class HorseMount
{
    private readonly List<(Node3D Target,Vector3 Origin)> _contacts=new();
    private float _impactLabelTime;
    private string _impactLabelKey;

    // 共享武将和士卒的马匹碰撞提示与尘土。
    private void ShowImpact(Vector3 point,Vector3 forward,bool heavy)
    {
        _impactLabelTime=C.LabelDuration;
        _impactLabelKey=heavy?L.MountedImpactImpact:L.MountedImpactPush;
        _impactDust.Emit(point,forward,heavy);
    }

    // 同一趟冲撞对每个独立目标只生效一次，脱离后才可重新触发。
    private void ReleaseSeparatedContacts()
    {
        for(int i=_contacts.Count-1;i>=0;i--)
        {
            var (target,origin)=_contacts[i];
            if(!IsInstanceValid(target) || !target.IsInsideTree() || target is CharacterActor { IsDefeated:true } || target is SoldierCombatant { IsDefeated:true })
            {
                _contacts.RemoveAt(i);
                continue;
            }
            if(origin.DistanceSquaredTo(GlobalPosition)<C.RearmTravel*C.RearmTravel)continue;
            if(DistanceToBody(AttackResolver.TargetOrigin(target))>((IAttackTarget)target).HitRadius+C.RearmGap)_contacts.RemoveAt(i);
        }
    }

    // 只对前方实际碰到的敌军结算冲撞，马身与骑手共用一个目标。
    private void ResolveHorseContacts(Vector3 forward,float speed)
    {
        if(Rider==null || State!=MountState.Seated || Rider.MountedMovementLocked)return;
        ReleaseSeparatedContacts();
        if(speed<R.TrotThreshold)return;
        float frontReach=BodyReach(forward)-R.Epsilon;
        for(int slide=0;slide<GetSlideCollisionCount();slide++)
        {
            var collision=GetSlideCollision(slide);
            for(int i=0;i<collision.GetCollisionCount();i++)
            {
                if(collision.GetCollider(i) is not Node3D body)continue;
                var target=AttackResolver.DamageTarget(body);
                if(target==Rider || !ArmyBattle.CanHit(Rider,target) || target is not (CharacterActor or SoldierCombatant) ||
                    target is CharacterActor { IsDefeated:true } or CharacterActor { IsRecoveringFromFall:true } ||
                    target is SoldierCombatant { IsDefeated:true })continue;
                Vector3 normal=collision.GetNormal(i);
                if(-forward.Dot(normal)<C.MinForwardDot)continue;
                Vector3 offset=AttackResolver.TargetOrigin(target)-GlobalPosition;
                if(offset.Dot(forward)<frontReach)continue;
                ResolveHorseImpact(target,forward,offset,normal,speed);
            }
        }
    }

    // 小跑推挤，疾驰按实际速度结算伤害并向两侧击退。
    private void ResolveHorseImpact(Node3D target,Vector3 forward,Vector3 offset,Vector3 normal,float speed)
    {
        foreach(var pair in _contacts)if(pair.Target==target)return;
        var actor=target as CharacterActor;
        if(!AttackResolver.HasClearPath(Rider,GlobalPosition,target,actor?.ContactHeight??HitFeedbackSettings.DefaultContactHeight))return;
        _contacts.Add((target,GlobalPosition));
        if(actor is { IsDodgeInvulnerable:true } or { IsCapturedByCombo:true })return;

        // Push towards the nearer flank. The contact point still faces the horse.
        Vector3 side=Vector3.Up.Cross(forward);
        if(side.Dot(offset)<0)side=-side;
        var push=(side+forward*C.ForwardWeight).Normalized();
        if(speed<R.GallopThreshold)
        {
            float t=Mathf.InverseLerp(R.TrotThreshold,R.GallopThreshold,speed);
            var delta=push*Mathf.Lerp(C.TrotPushMin,C.TrotPushMax,t);
            bool moved=target is SoldierCombatant unit ? unit.Nudge(Rider,delta) :
                actor is { IsMounted:false } && actor.TryNudge(delta);
            if(moved)ShowImpact(AttackResolver.TargetOrigin(target),forward,false);
            return;
        }

        float power=Mathf.Clamp(Mathf.InverseLerp(R.GallopThreshold,Profile.GallopSpeed,speed),0,1);
        float damage=Mathf.Round(Profile.ImpactPower*Mathf.Lerp(C.MinimumPowerFraction,CharacterDefaults.Unit,power));
        float force=Profile.ImpactPower/C.ReferencePower;
        var knockback=new HitKnockback(push,Mathf.Lerp(C.KnockbackMin,C.KnockbackMax,power)*force,
            C.KnockbackSeconds,Mathf.Lerp(C.StunMin,C.StunMax,power));
        var direction=new Vector3(-normal.X,0,-normal.Z).Normalized();
        if(AttackResolver.ApplyHit(Rider,target,(IAttackTarget)target,AttackKind.HorseImpact,damage,direction,
            ImpactWeight.Heavy,stopAttacker:false,knockback:knockback))
            ShowImpact(AttackResolver.TargetOrigin(target),forward,true);
    }
}
