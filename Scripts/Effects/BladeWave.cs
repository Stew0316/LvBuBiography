using Godot;
using System.Collections.Generic;
using C=LvBuBiography.BladeWaveSettings;

namespace LvBuBiography;

// 3D adaptation of effect/src/fx/melee/sword-slash.js: tapered crescent,
// delayed inner echo, white rim and fading sparks. Travels through world space.
// Reference: MIT, Copyright (c) 2026 Patch, Hugo Duprez; see effect/LICENSE.
public partial class BladeWave : Node3D
{
    public float PlaybackRate {get;set;}=C.Unit;
    public int TotalSpawned {get;private set;}
    public int TotalHits {get;private set;}
    public int WaveCount=>_waves.Count;
    private sealed class Wave
    {
        public Godot.Collections.Array<Rid> Allies;
        public CharacterActor Caster;
        public float Damage;
        public ImpactWeight Weight;
        public Vector3 Position,Forward;
        public float Age,Travel,EndedAt;
        public bool Ended,Hit;
    }
    private record Trail(Vector3 Inner,Vector3 Outer,float Born);
    private readonly List<Wave> _waves=new();
    private readonly List<Trail> _trail=new();
    private readonly ImmediateMesh _mesh=new();
    private StandardMaterial3D _material;
    private float _clock;

    public override void _Ready()
    {
        _material=new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo=true,Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode=BaseMaterial3D.BlendModeEnum.Add,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
            EmissionEnabled=true,EmissionOperator=BaseMaterial3D.EmissionOperatorEnum.Multiply,Emission=C.EmissionTint,EmissionEnergyMultiplier=C.Emission};
        AddChild(new MeshInstance3D {Mesh=_mesh,MaterialOverride=_material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
    public void AddTrail(Vector3 inner,Vector3 outer)
    {
        _trail.Add(new(inner,outer,_clock));if(_trail.Count>C.TrailMax)_trail.RemoveAt(0);
    }
    // 发射时记录友军碰撞体，使刀气只被敌军和场景截停。
    public void Launch(CharacterActor actor)
    {
        var forward=actor.GlobalBasis*Vector3.Back.Rotated(Vector3.Up,actor.Heading);forward.Y=0;forward=forward.Normalized();
        var skill=actor.ActiveSkill??actor.GetSkill(actor.Definition.SpecialSkill);
        _waves.Add(new Wave {Allies=actor.Battle?.FriendlyBodies(actor)??new Godot.Collections.Array<Rid>{actor.GetRid()},Caster=actor,Damage=actor.SkillDamage(skill),Weight=skill.ImpactWeight,
            Position=actor.GlobalPosition+Vector3.Up*C.Height+forward*C.SpawnForward,Forward=forward});
        TotalSpawned++;
    }
    public void Clear(){_waves.Clear();_trail.Clear();_mesh.ClearSurfaces();}
    // 沿刀气飞行路径扫掠，按本次发射的阵营排除友军。
    public override void _PhysicsProcess(double delta)
    {
        float dt=(float)delta*PlaybackRate;_clock+=dt;
        _trail.RemoveAll(point=>_clock-point.Born>C.TrailLife);
        foreach(var wave in _waves)
        {
            wave.Age+=dt;
            if(wave.Ended)continue;
            float step=Mathf.Min(C.Speed*dt,C.Range-wave.Travel);
            // Cast a finite volume to the first obstacle, including overlaps at spawn.
            using var shape=new BoxShape3D {Size=new Vector3(C.Width,C.HitHeight,C.Depth)};
            var basis=Basis.Identity.Rotated(Vector3.Up,Mathf.Atan2(wave.Forward.X,wave.Forward.Z));
            using var query=new PhysicsShapeQueryParameters3D {Shape=shape,
                Exclude=wave.Allies,
                Transform=new Transform3D(basis,wave.Position),
                CollisionMask=AttackSettings.TargetLayer|CharacterDefaults.GroundLayer,CollideWithBodies=true,CollideWithAreas=false};
            var space=GetWorld3D().DirectSpaceState;
            var results=space.IntersectShape(query,AttackSettings.MaxTargets);
            bool blocked=results.Count>0;
            float travel=0;
            if(!blocked)
            {
                query.Motion=wave.Forward*step;
                var fractions=space.CastMotion(query);
                blocked=fractions.Length>0&&fractions[0]<C.Unit;
                travel=blocked?step*fractions[0]:step;
                if(blocked)
                {
                    query.Transform=new Transform3D(basis,wave.Position+wave.Forward*(step*fractions[1]+C.HitEpsilon));
                    query.Motion=Vector3.Zero;
                    results=space.IntersectShape(query,AttackSettings.MaxTargets);
                }
            }
            // A solid wall at the same contact takes priority over targets behind it.
            bool wall=false;
            foreach(var hit in results)
                if(hit[AttackSettings.ColliderKey].AsGodotObject() is not IAttackTarget)wall=true;
            if(!wall)
                foreach(var hit in results)
                    if(hit[AttackSettings.ColliderKey].AsGodotObject() is Node3D node && node is IAttackTarget target &&
                        AttackResolver.ApplyHit(wave.Caster,node,target,AttackKind.Skill,wave.Damage,wave.Forward,wave.Weight,false))
                    {TotalHits++;wave.Hit=true;}
            wave.Position+=wave.Forward*travel;wave.Travel+=travel;
            if(blocked||wave.Travel>=C.Range-C.HitEpsilon){wave.Ended=true;wave.EndedAt=wave.Age;}
        }
        _waves.RemoveAll(wave=>wave.Ended&&wave.Age-wave.EndedAt>=C.FadeLife);
        Draw();
    }
    private void Draw()
    {
        _mesh.ClearSurfaces();if(_waves.Count==0&&_trail.Count<2)return;
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,_material);
        for(int i=1;i<_trail.Count;i++)
        {
            var a=_trail[i-1];var b=_trail[i];float fade=C.Unit-(_clock-a.Born)/C.TrailLife;
            Quad(a.Inner,a.Outer,b.Outer,b.Inner,new Color(C.Body,fade*C.TrailOpacity));
        }
        foreach(var wave in _waves)
        {
            float fade=wave.Ended?C.Unit-(wave.Age-wave.EndedAt)/C.FadeLife:C.Unit;
            float size=Mathf.Lerp(C.EchoScale,C.Unit,Mathf.Clamp(wave.Age/C.GrowTime,0,C.Unit));
            var right=Vector3.Up.Cross(wave.Forward).Normalized();
            var across=(right+Vector3.Up*C.Tilt).Normalized();
            // The convex edge leads the flight; both tips trail toward the caster.
            // Keep the crescent's bend aligned with its launch direction at every heading.
            var bend=wave.Forward;
            Arc(wave.Position-wave.Forward*C.EchoOffset,bend,across,C.Radius*size*C.EchoScale,C.BodyWidth,new Color(C.Halo,fade*C.EchoOpacity));
            Arc(wave.Position,bend,across,C.Radius*size,C.GlowWidth,new Color(C.Body,fade*C.GlowOpacity));
            Arc(wave.Position,bend,across,C.Radius*size,C.BodyWidth,new Color(C.Body,fade));
            Arc(wave.Position,bend,across,C.Radius*size,C.CoreWidth,new Color(C.Edge,fade));
            if(wave.Hit)
            {
                float age=wave.Age-wave.EndedAt;
                for(int i=0;i<C.SparkCount;i++)
                {
                    float angle=Mathf.Tau*i/C.SparkCount;
                    var direction=right*Mathf.Cos(angle)+Vector3.Up*Mathf.Sin(angle);
                    var p=wave.Position+direction*age*C.SparkSpeed;
                    Quad(p,p+direction*C.SparkLength,p+direction*C.SparkLength+direction.Cross(wave.Forward)*C.SparkWidth,p+direction.Cross(wave.Forward)*C.SparkWidth,new Color(C.Core,fade));
                }
            }
        }
        _mesh.SurfaceEnd();
    }
    private Vector3 Point(Vector3 center,Vector3 bend,Vector3 across,float radius,float angle)=>center+across*Mathf.Sin(angle)*radius+bend*Mathf.Cos(angle)*radius*C.ArcDepth;
    private void Arc(Vector3 center,Vector3 bend,Vector3 across,float radius,float width,Color color)
    {
        for(int i=0;i<C.Segments;i++)
        {
            float u=(float)i/C.Segments,v=(float)(i+1)/C.Segments;
            float a=Mathf.Lerp(-Mathf.Pi*C.Half,Mathf.Pi*C.Half,u),b=Mathf.Lerp(-Mathf.Pi*C.Half,Mathf.Pi*C.Half,v);
            float wa=width*Mathf.Pow(Mathf.Sin(Mathf.Pi*u),C.TaperPower),wb=width*Mathf.Pow(Mathf.Sin(Mathf.Pi*v),C.TaperPower);
            Quad(Point(center,bend,across,radius,a),Point(center,bend,across,radius,b),Point(center,bend,across,radius-wb,b),Point(center,bend,across,radius-wa,a),color);
        }
    }
    private void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {
        _mesh.SurfaceSetColor(color);_mesh.SurfaceAddVertex(a);_mesh.SurfaceAddVertex(b);_mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(a);_mesh.SurfaceAddVertex(c);_mesh.SurfaceAddVertex(d);
    }
}
