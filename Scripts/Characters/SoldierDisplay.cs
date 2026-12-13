using Godot;
using System.Collections.Generic;
using System.Linq;
using S = LvBuBiography.SoldierSettings;
using A = LvBuBiography.SoldierAiSettings;

namespace LvBuBiography;

// 管理三个站姿士卒与巡场骑兵的演武、受击和列队展示。
public partial class SoldierDisplay : Node3D
{
    private Node3D _mounted, _horse, _rider;
    private Skeleton3D _skeleton;
    private AnimationPlayer _player;
    private MeshInstance3D[] _units;
    internal SoldierCombatant[] Combatants { get; private set; }
    public bool AiEnabled { get; private set; } = true;
    private bool _duel, _engaged;
    private float _gait;
    private int[] _breaths;
    private int _body, _neck;
    private float _phase, _angle = S.StartAngle;
    private Transform3D _seatOffset, _formation;

    // 按导入节点层级枚举部件，不保留引擎的临时查询数组。
    internal static IEnumerable<T> Parts<T>(Node root) where T : Node
    {
        for (int i = 0; i < root.GetChildCount(); i++)
        {
            var child = root.GetChild(i);
            if (child is T part) yield return part;
            foreach (var item in Parts<T>(child)) yield return item;
        }
    }

    // 连接模型、马背骨骼和每个单位的兵种行为。
    public override void _Ready()
    {
        _units = S.Units.Select(path => GetNode<MeshInstance3D>(path)).ToArray();
        _breaths = _units.Select(mesh => mesh.FindBlendShapeByName(S.Breath)).ToArray();
        _units[^1].SetBlendShapeValue(_units[^1].FindBlendShapeByName(S.Ride), S.Full);
        _mounted = GetNode<Node3D>(S.Mounted);
        _formation = _mounted.Transform;
        _rider = GetNode<Node3D>(S.Rider);
        _horse = GetNode<Node3D>(S.Horse);
        _skeleton = Parts<Skeleton3D>(_horse).Single();
        _body = _skeleton.FindBone(RidingSettings.BodyBone);
        _neck = _skeleton.FindBone(RidingSettings.IdleBones[0]);
        _seatOffset = _skeleton.GetBoneGlobalRest(_body).AffineInverse()
            * new Transform3D(Basis.Identity, RidingSettings.SeatModelPosition);
        _player = Parts<AnimationPlayer>(_horse).Single();
        _player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        _player.GetAnimation(S.Trot).LoopMode = Animation.LoopModeEnum.Linear;
        Combatants = new SoldierCombatant[_units.Length];
        for (int i = 0; i < _units.Length; i++)
        {
            bool mounted = i == _units.Length - 1;
            Node3D root = mounted ? _mounted : _units[i].GetParent<Node3D>();
            var body = new SoldierCombatant { Name = S.BodyName };
            root.AddChild(body);
            body.Bind(_units[i], S.Health[i], A.Profiles[i]);
            Combatants[i] = body;
        }
        ResetPatrol();
    }

    // 恢复四名士卒与巡场起点，双骑对练时同时关闭显示和碰撞。
    public void ResetPatrol(bool duel = false)
    {
        _duel = duel;
        _engaged = false;
        _gait = 0;
        Visible = !duel;
        foreach (var unit in Combatants) unit.ResetUnit(!duel);
        _player.Stop();
        _angle = S.StartAngle;
        Advance(0, false);
    }

    // 独立切换士卒进攻，停战保留当前血量与位置，复位后可继续巡场。
    public void ToggleAi()
    {
        AiEnabled = !AiEnabled;
        foreach (var unit in Combatants) unit.StopFighting();
    }

    // 列队近看时关闭交互，离开时恢复之前的生命、路线和步态。
    public void SetFormation(bool inspect)
    {
        Visible = inspect || !_duel;
        foreach (var unit in Combatants) unit.Inspect(inspect, _duel);
        if (!inspect)
        {
            _player.Play();
            if (_engaged)
            {
                AdvanceHorse(0, 0);
                FollowSaddle();
            }
            else Advance(0, false);
            return;
        }
        _player.Pause();
        _skeleton.ResetBonePoses();
        _mounted.Transform = _formation;
        FollowSaddle();
    }

    // 让骑手以鞍面为支点跟随马身，避免缩放骑手或积累帧间偏移。
    private void FollowSaddle()
    {
        var saddle = _skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(_body) * _seatOffset;
        var forward = saddle.Basis.Orthonormalized() * _horse.Basis.Orthonormalized().Inverse();
        _rider.GlobalTransform = new Transform3D(forward, saddle.Origin - forward.Y * S.SeatHeight);
    }

    // 同步呼吸、受击与士卒进攻，关闭 AI 后保留复位时的巡场模式。
    public void Advance(float dt, bool formation, CharacterActor target = null)
    {
        _phase = Mathf.PosMod(_phase + dt * S.BreathSpeed, Mathf.Tau);
        for (int i = 0; i < _units.Length; ++i)
            _units[i].SetBlendShapeValue(_breaths[i], S.Half + S.Half * Mathf.Sin(_phase + i * S.PhaseDelay));
        if (formation)
        {
            float nod = Mathf.Sin(_phase) * S.LookAmount;
            _skeleton.SetBonePoseRotation(_neck, _skeleton.GetBoneRest(_neck).Basis.GetRotationQuaternion()
                * new Quaternion(Vector3.Back, nod));
        }
        else
        {
            foreach (var unit in Combatants) unit.AdvanceReaction(dt);
            if (AiEnabled && target != null && !_duel)
            {
                _engaged = true;
                for (int i = 0; i < Combatants.Length - 1; i++) Combatants[i].Fight(dt, target);
                AdvanceHorse(Combatants[^1].Fight(dt, target), dt);
                FollowSaddle();
                return;
            }
            if (_engaged)
            {
                AdvanceHorse(0, dt);
                FollowSaddle();
                return;
            }
            if (dt > 0 && Combatants[^1].IsDefeated) return;
            if (!_player.IsPlaying()) _player.Play(S.Trot);
            float travel = dt * S.TrotSpeed;
            float next = Mathf.PosMod(_angle - travel / S.CircuitRadius, Mathf.Tau);
            var position = S.CircuitCenter + new Vector3(Mathf.Cos(next), 0, Mathf.Sin(next)) * S.CircuitRadius;
            var turn = new Basis(Vector3.Up, Mathf.Atan2(Mathf.Sin(next), -Mathf.Cos(next)));
            var pose = new Transform3D(turn, position);
            if (travel > 0 && !Combatants[^1].CanPatrol(GlobalTransform * pose))
            {
                AdvanceHorse(0, dt);
                FollowSaddle();
                return;
            }
            _angle = next;
            _mounted.Transform = pose;
            AdvanceHorse(travel, dt);
        }
        FollowSaddle();
    }

    // 根据实际行程播放步态，停步时过渡到四蹄着地，避免攻击时悬蹄不动。
    private void AdvanceHorse(float distance, float dt)
    {
        if (!_player.IsPlaying()) _player.Play(S.Trot);
        float stride = RidingSettings.TrotStride * _horse.Scale.X / S.SourceScale;
        _player.Advance(distance * _player.CurrentAnimationLength / stride);
        _gait = Mathf.MoveToward(_gait, distance > 0 ? S.Full : 0, A.HorseBlendSpeed * dt);
        if (_gait >= S.Full) return;
        if (_gait <= 0)
        {
            _skeleton.ResetBonePoses();
            _skeleton.SetBonePoseRotation(_neck, _skeleton.GetBoneRest(_neck).Basis.GetRotationQuaternion()
                * new Quaternion(Vector3.Back, Mathf.Sin(_phase) * S.LookAmount));
            return;
        }
        for (int i = 0; i < _skeleton.GetBoneCount(); i++)
        {
            var rest = _skeleton.GetBoneRest(i);
            _skeleton.SetBonePosePosition(i, rest.Origin.Lerp(_skeleton.GetBonePosePosition(i), _gait));
            _skeleton.SetBonePoseRotation(i, rest.Basis.GetRotationQuaternion().Slerp(_skeleton.GetBonePoseRotation(i), _gait));
        }
    }
}
