using Godot;
using System.Linq;
using C=LvBuBiography.DefeatSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    private DefeatDissolve _dissolve;
    private float _defeatTime;

    // 保留步战致命一击发生时的姿势，避免打断招式时先跳回待机。
    private void CaptureDefeatPose()
    {
        _fallTakeoff=Enumerable.Range(0,Skeleton.GetBoneCount()).Select(Skeleton.GetBonePose).ToArray();
        _fallStart=Skeleton.GlobalTransform*Skeleton.GetBoneGlobalPose(Skeleton.FindBone(RidingSettings.Pelvis)).Origin;
        _takeoffBasis=Visual.GlobalBasis.Orthonormalized();
    }

    // 借用倒地骨架与支撑点，步战角色从脚下直接倒地。
    private void BeginGroundDefeat()
    {
        PrepareRiderRig();
        BindFallBones();
        _fallHorse=null;
        _floorFrame=new Basis(Vector3.Up,Heading);
        _fallSide=C.RollBias;
        for(int i=0;i<_standingSoles.Length;i++)_standingSoles[i]=RidingSoleWorld(i);
        // 倒地支撑点和落马共用同一套地面间隙。
        GlobalPosition+=Vector3.Up*RidingSettings.DismountClearance;
        _fallTime=0;
        FallPhase=MountFallPhase.Collapsing;
        CollisionLayer&=~AttackSettings.TargetLayer;
        _sprintWind?.Clear();
        PoseMountedFall();
    }

    // 倒地后按武将配置播放燃尽或冰雪消融，余烬和冰晶沿用游戏时钟。
    private void AdvanceDefeat(float elapsed)
    {
        if(IsRecoveringFromFall)AdvanceMountedFall(elapsed);
        if(_defeatTime>=C.End)return;
        _defeatTime+=elapsed;
        if(_defeatTime<C.Start)return;
        _dissolve??=new DefeatDissolve(this);
        _dissolve.Advance(_defeatTime-C.Start);
        if(_defeatTime>=C.Start+C.Duration && Visual.Visible)
        {
            Visual.Hide();
            Mount?.ReleaseDefeatedRider();
            CollisionLayer=CollisionMask=0;
        }
        if(_defeatTime>=C.End)
        {
            _dissolve.Clear();
            _dissolve=null;
        }
    }

    // 还原角色材质、可见性和碰撞，清除残留的粒子和火光。
    private void ResetDefeat()
    {
        if(_defeatTime<=0 && _dissolve==null)return;
        _dissolve?.Clear();
        _dissolve=null;
        _defeatTime=0;
        Visual.Show();
        CollisionLayer=DefaultCollisionLayer;
        CollisionMask=DefaultCollisionMask;
    }
}
