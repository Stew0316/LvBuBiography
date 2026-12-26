using Godot;
using System.Linq;
using F=LvBuBiography.MountedFallSettings;
using D=LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class HorseMount
{
    // 按来袭方向寻找安全落点，致命受击也能中断上下马。
    internal void TryUnseat(Vector3 direction)
    {
        if(Rider==null || !IsInstanceValid(Rider))return;
        bool fatal=Rider.IsDefeated;
        if(State!=MountState.Seated && !fatal)return;
        var frame=new Basis(Vector3.Up,Heading);
        var local=frame.Inverse()*direction;
        foreach(var offset in F.LandingOffsets.OrderByDescending(p=>p.Normalized().Dot(local)))
        {
            if(!ResolveGround(Rider,GlobalPosition+frame*offset,out var floor))continue;
            // Lie parallel to the horse at its flanks, across the horse at either end.
            float heading=Heading+(offset.X==0?Mathf.Sign(offset.Z)*Mathf.Pi*D.Half:0);
            if(!FallSpaceClear(floor,heading))continue;
            ReleaseRider(floor,heading);
            return;
        }
        // 狭窄处先用已验证的下马点。完全封闭时留在鞍上，避免穿墙。
        if(!fatal)return;
        if(FindDismountPosition(out var ground))
        {
            ReleaseRider(ground,Heading);
            return;
        }
        // 中止未完成的翻身，否则返回原上马点的动作会阻塞战败计时；无消融特效时立即脱鞍释放。
        if(!Rider.Definition.HasDefeatEffect){ReleaseRider(GlobalPosition);return;}
        State=MountState.Seated;
        _transitionTime=0;
    }

    // 四周完全封闭时让战败者留在鞍上播放战败效果，结束后归还空马。
    internal void ReleaseDefeatedRider()
    {
        if(Rider?.IsDefeated==true)ReleaseRider(GlobalPosition);
    }

    // 同时检查腾空弧线和落地后所需的空间。
    private bool FallSpaceClear(Vector3 floor,float heading)
    {
        var space=GetWorld3D().DirectSpaceState;
        // A low partition can fit under the flight arc but must still separate the two sides.
        using var ray=PhysicsRayQueryParameters3D.Create(GlobalPosition+Vector3.Up*F.PathLift,
            floor+Vector3.Up*F.PathLift,D.GroundLayer);
        if(space.IntersectRay(ray).Count>0)return false;
        using var box=new BoxShape3D {Size=F.LandingSize};
        var frame=new Basis(Vector3.Up,heading);
        var center=floor+Vector3.Up*box.Size.Y*D.Half-frame.Z*F.BackClearance;
        using var query=new PhysicsShapeQueryParameters3D {
            Shape=box,CollisionMask=D.GroundLayer|D.ActorLayer,Margin=RidingSettings.QueryMargin,
            Exclude=new Godot.Collections.Array<Rid>{Rider.GetRid()},
            Transform=new Transform3D(frame,center)};
        if(space.IntersectShape(query,1).Count>0)return false;
        using var sphere=new SphereShape3D {Radius=F.PathRadius};
        query.Shape=sphere;
        query.Exclude=new Godot.Collections.Array<Rid>{Rider.GetRid(),GetRid()};
        var start=Rider.SeatedPelvis;
        for(int i=0;i<=F.PathSteps;i++)
        {
            var point=CharacterActor.FallPath(start,floor,(float)i/F.PathSteps);
            query.Transform=new Transform3D(Basis.Identity,point+Vector3.Up*F.PathLift);
            if(space.IntersectShape(query,1).Count>0)return false;
        }
        return true;
    }

    // 根据落地点和朝向扬起灰尘。
    internal void ShowLandingDust(Vector3 floor,Vector3 direction)=>_impactDust.Emit(floor,direction,true);
}
