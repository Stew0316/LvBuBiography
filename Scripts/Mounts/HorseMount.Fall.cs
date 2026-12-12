using Godot;
using System.Linq;
using F=LvBuBiography.MountedFallSettings;
using D=LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class HorseMount
{
    internal void TryUnseat(Vector3 direction)
    {
        if(Rider==null || State!=MountState.Seated)return;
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
        // In a sealed corner keep the original hit and stagger, never teleport through an obstacle.
    }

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

    internal void ShowLandingDust(Vector3 floor,Vector3 direction)=>_impactDust.Emit(floor,direction,true);
}
