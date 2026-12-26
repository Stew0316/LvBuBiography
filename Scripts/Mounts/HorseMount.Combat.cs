using Godot;
using C=LvBuBiography.MountedCombatSettings;
using L=LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

// While occupied, the horse is the pair's single hittable collider. Damage and
// kill/impact events resolve to the rider; the horse has no second health pool.
public partial class HorseMount : IAttackTarget
{
    private Vector3 _bodyHalfSize, _bodyCenter;
    internal Aabb LocalBody=>new(_bodyCenter-_bodyHalfSize,_bodyHalfSize*2);
    private int _neck;
    private string RiderStateLabel=>Rider==null?GaitLabel:
        Rider.IsDefeated?Localization.Tr(L.MountedCombatDefeated):Rider.IsCapturedByCombo?Localization.Tr(L.MountedCombatCaptured):
        Rider.HitStunRemaining>0 || Rider.MountedRecoil>0?Localization.Tr(L.MountedCombatHit):
        _impactLabelTime>0?Localization.Tr(_impactLabelKey):GaitLabel;
    public float HitRadius=>_bodyHalfSize.Z;
    // 将按攻击类型触发的受击事件转发给当前骑手。
    public void ReceiveHit(AttackKind kind)=>Rider?.ReceiveHit(kind);
    // 将带伤害值的受击事件转发给当前骑手。
    public void ReceiveHit(AttackKind kind,float damage)=>Rider?.ReceiveHit(kind,damage);
    // 将完整伤害信息改写受击方后转发给当前骑手结算。
    public bool ReceiveHit(DamageInfo hit)=>Rider!=null && Rider.ReceiveHit(hit with {Defender=Rider});

    // 缓存马颈骨骼索引与坐骑主碰撞盒的半尺寸及中心偏移。
    private void ConfigureCombatBody()
    {
        _neck=Skeleton.FindBone(C.NeckBone);
        foreach(Node child in GetChildren())
            if(child is CollisionShape3D collider && collider.Shape is BoxShape3D box)
            {
                _bodyHalfSize=box.Size*CharacterDefaults.Half;
                _bodyCenter=collider.Position;
                break;
            }
    }

    // All gaits key the neck. Add one lift to the fresh pose each frame
    // without moving the saddle or changing the collision shape.
    private void ApplyRiderRecoil()
    {
        if(_neck<0 || Rider==null || Rider.IsDefeated)return;
        float lift=Rider.MountedRecoil*C.NeckLiftRatio;
        if(lift<=0)return;
        var pose=Skeleton.GetBoneGlobalPose(_neck);
        pose.Basis=new Basis(RidingSettings.SourceForward.Cross(Vector3.Up),lift)*pose.Basis;
        Skeleton.SetBoneGlobalPose(_neck,pose);
    }

    // At an oblique approach the closest corner can be in reach while the
    // center-to-center ray still misses most of the horse's long flank.
    internal float DistanceToBody(Vector3 point)
    {
        var local=ToLocal(point)-_bodyCenter;
        return new Vector2(Mathf.Max(0,Mathf.Abs(local.X)-_bodyHalfSize.X),
            Mathf.Max(0,Mathf.Abs(local.Z)-_bodyHalfSize.Z)).Length();
    }
    // The riding collider is a local, off-centre box. Measure from the saddle
    // axis to the face on the attacker's side, including the longer front.
    internal float BodyReach(Vector3 toward)
    {
        toward.Y=0;
        if(toward.LengthSquared()<=RidingSettings.Epsilon)return HitRadius;
        Vector3 local=GlobalBasis.Inverse()*toward.Normalized();
        float Face(float component,float center,float halfSize)=>Mathf.Abs(component)<=RidingSettings.Epsilon?
            float.PositiveInfinity:(halfSize+Mathf.Sign(component)*center)/Mathf.Abs(component);
        return Mathf.Min(Face(local.X,_bodyCenter.X,_bodyHalfSize.X),Face(local.Z,_bodyCenter.Z,_bodyHalfSize.Z));
    }
    // 响应骑手受击，按轻重击减速或制动并刷新坐骑状态标签。
    internal void ReactToRiderHit(bool stop)
    {
        if(stop){_speed=ActualSpeed=0;Velocity=Vector3.Zero;}
        else _speed*=C.LightSpeedRetention;
        if(stop && State==MountState.Stopping)State=MountState.Seated;
        if(State==MountState.Seated)_label.Text=Localization.Tr(L.RidingStatusPrefix)+(stop?RiderStateLabel:Localization.Tr(L.MountedCombatHit));
    }
}
