using Godot;
using System;
using D=LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class HorseMount
{
    // Called only when setting up a new mounted sparring round.
    internal void BeginDuel(CharacterActor actor,Vector3 start,float heading,bool enemy)
    {
        if(actor.IsMounted || actor.Definition.DefaultMount==null || IsCalling || Rider!=null)
            throw new InvalidOperationException(CavalrySettings.MissingMount);
        ResetMount();
        _label.Visible=!enemy;
        GlobalPosition=start;
        Rotation=Vector3.Up*(heading-Mathf.Atan2(RidingSettings.SourceForward.X,RidingSettings.SourceForward.Z));
        ResetPhysicsInterpolation();
        Rider=actor;State=MountState.Seated;
        CollisionLayer=D.ActorLayer|AttackSettings.TargetLayer;
        actor.BeginRiding(this);
        actor.UpdateRidingPose(0);
        actor.ResetPhysicsInterpolation();
    }

    private bool _enemyTackApplied;

    // 为敌方坐骑应用暗色鞍具与马身色调，重复调用时保持幂等不叠加变暗。
    internal void ApplyEnemyTack()
    {
        if(_enemyTackApplied)return;
        foreach(var node in FindChildren(HorseRunSettings.DescendantPattern,nameof(MeshInstance3D),true,false))
        {
            if(node is not MeshInstance3D mesh || mesh.Mesh==null)continue;
            for(int surface=0;surface<mesh.Mesh.GetSurfaceCount();surface++)
            {
                var baseMat=mesh.Mesh.SurfaceGetMaterial(surface)??mesh.GetActiveMaterial(surface);
                if(baseMat is not BaseMaterial3D material)continue;
                var copy=(BaseMaterial3D)material.Duplicate();
                copy.AlbedoColor*=CavalrySettings.EnemyHorseTint;
                mesh.SetSurfaceOverrideMaterial(surface,copy);
            }
        }
        _enemyTackApplied=true;
    }
}
