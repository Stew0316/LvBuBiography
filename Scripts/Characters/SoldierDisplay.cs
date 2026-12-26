using Godot;
using System.Collections.Generic;
using System.Linq;
using S = LvBuBiography.SoldierSettings;
using A = LvBuBiography.SoldierAiSettings;
using G = LvBuBiography.SoldierGroupSettings;

namespace LvBuBiography;

// 战斗编队共用四个展示原型，每个实例独立持有姿态、碰撞和生命。
public partial class SoldierDisplay : Node3D
{
    internal SoldierCombatant[] Combatants { get; private set; }
    public bool AiEnabled { get; private set; } = true;
    internal HorseMount PlayerHorse { get; set; }
    internal ArmyBattle Battle { get; private set; }
    public Vector3 FormationOrigin { get; private set; } = LvBuCourtyard.Start;
    public Vector4 ArenaBounds { get; private set; } = ComponentSettings.DefaultSoldierArenaBounds;

    // 供任意新关卡配置编队布阵中心与走位边界（minX, maxX, minZ, maxZ），并同步刷新全部士卒出生位。
    public void ConfigureArea(Vector3 formationOrigin, Vector4 arenaBounds)
    {
        FormationOrigin = formationOrigin;
        ArenaBounds = arenaBounds;
        if (Combatants == null) return;
        for (int i = 0; i < Combatants.Length; i++)
            Combatants[i]?.UpdateSpawnOrigin(formationOrigin);
    }

    // 切换玩法或重开本轮时重新绑定双方主将和队伍。
    internal void SetBattle(CharacterActor red, CharacterActor blue, bool enabled)
    {
        Battle?.Leave();
        Battle = enabled ? new ArmyBattle(Combatants, red, blue) : null;
    }
    private MeshInstance3D[] _units;
    private int[] _breaths;
    private MountedPose[] _horses;
    private bool _duel, _engaged;
    private float _phase, _angle, _startDelay, _shotDelay;
    private int _first, _entryCursor;
    private HorseImpactDust _landings;
    private readonly HashSet<SoldierCombatant> _attacking = new();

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

    // 先复制纯模型，再绑定战斗节点，避免重复复制碰撞、脚本和受击材质。
    public override void _Ready()
    {
        var originals = S.Units.Select(path => GetNode<MeshInstance3D>(path)).ToArray();
        int total = G.Posts.Length;
        _units = new MeshInstance3D[total];
        _horses = new MountedPose[total];
        Combatants = new SoldierCombatant[total];
        var roots = new Node3D[total];
        for (int i = 0; i < total; i++)
        {
            var role = G.Posts[i].Role;
            var model = originals[(int)role];
            var source = role == A.Role.Rider ? GetNode<Node3D>(S.Mounted) : model.GetParent<Node3D>();
            var unit = source;
            if (i >= originals.Length)
            {
                unit = (Node3D)source.Duplicate();
                unit.Name = string.Format(G.UnitName, i, role);
                AddChild(unit);
                model = unit.GetNode<MeshInstance3D>(source.GetPathTo(model));
            }
            roots[i] = unit;
            _units[i] = model;
        }
        _breaths = _units.Select(mesh => mesh.FindBlendShapeByName(S.Breath)).ToArray();
        for (int i = 0; i < total; i++)
        {
            var role = G.Posts[i].Role;
            if (role == A.Role.Rider)
            {
                _units[i].SetBlendShapeValue(_units[i].FindBlendShapeByName(S.Ride), S.Full);
                _horses[i] = new MountedPose(roots[i]);
            }
            var body = new SoldierCombatant { Name = S.BodyName };
            roots[i].AddChild(body);
            body.Bind(_units[i], i, this);
            Combatants[i] = body;
        }
        _landings = new HorseImpactDust();
        AddChild(_landings);
        ResetPatrol();
    }

    // 复位编队、出招顺序与马匹，关闭 AI 后复位可恢复四个原型的旧站位。
    public void ResetPatrol(bool duel = false)
    {
        _duel = duel;
        _engaged = false;
        _first = _entryCursor = 0;
        _angle = S.StartAngle;
        _startDelay = _shotDelay = 0;
        _attacking.Clear();
        _landings.Clear();
        _landings.Visible = !duel;
        Visible = !duel;
        for (int i = 0; i < Combatants.Length; i++)
        {
            Combatants[i].ResetUnit(!duel, AiEnabled, i < S.Units.Length);
            _horses[i]?.Reset();
        }
        Advance(0, false);
    }

    // 停战保留当前血量与位置，清理未出手的招式。
    public void ToggleAi()
    {
        AiEnabled = !AiEnabled;
        _attacking.Clear();
        _startDelay = _shotDelay = 0;
        foreach (var unit in Combatants) unit.StopFighting();
    }

    // 仅展示四个原型，退出后恢复整队位置、生命、击飞进度和马匹姿态。
    public void SetFormation(bool inspect)
    {
        Visible = inspect || !_duel;
        _landings.Visible = !inspect && !_duel;
        for (int i = 0; i < Combatants.Length; i++)
        {
            Combatants[i].Inspect(inspect, _duel);
            if (inspect && i >= S.Units.Length) Combatants[i].GetParent<Node3D>().Hide();
            _horses[i]?.Inspect(inspect);
        }
    }

    // 相邻站位错峰进场，用预收集的前排方位角切片以 O(1) 判断是否留出通路。
    private static bool HasOpening(SoldierCombatant candidate, System.ReadOnlySpan<float> frontBearings)
    {
        for (int i = 0; i < frontBearings.Length; i++)
            if (Mathf.Abs(Mathf.AngleDifference(frontBearings[i], candidate.Bearing)) < G.MinFrontAngle)
                return false;
        return true;
    }

    // 前排人数有限，优先让此前出手较少的步卒或骑兵接近，避免全员堵住武将。
    private void AssignFront(float dt)
    {
        System.Span<float> frontBearings = stackalloc float[G.FrontLimit];
        int frontCount = 0;
        foreach (var unit in Combatants)
        {
            unit.RotateFront(dt);
            if (unit.InFront && frontCount < G.FrontLimit)
                frontBearings[frontCount++] = unit.Bearing;
        }
        while (frontCount < G.FrontLimit)
        {
            var activeBearings = frontBearings.Slice(0, frontCount);
            int best = -1;
            for (int n = 0; n < Combatants.Length; n++)
            {
                int i = (_entryCursor + n) % Combatants.Length;
                var candidate = Combatants[i];
                if (!candidate.CanEnter || candidate.InFront || !HasOpening(candidate, activeBearings)) continue;
                if (best < 0 || candidate.Attacks < Combatants[best].Attacks) best = i;
            }
            if (best < 0) break;
            Combatants[best].InFront = true;
            frontBearings[frontCount++] = Combatants[best].Bearing;
            _entryCursor = (best + Combatants.Length / G.FrontLimit + 1) % Combatants.Length;
        }
    }

    // 同一次攻击只占用一个名额，近战与远程分开限流，冷却从收招后独立计算。
    internal bool TryBegin(SoldierCombatant unit)
    {
        if (Battle != null) return Battle.TryBegin(unit,_attacking);
        if (_startDelay > 0 || (unit.Ranged && _shotDelay > 0)) return false;
        int count = 0;
        foreach (var other in _attacking)
            if (unit.Ranged == other.Ranged) count++;
        if (count >= (unit.Ranged ? G.RangedLimit : G.MeleeLimit)) return false;
        _attacking.Add(unit);
        _startDelay = G.StartSpacing;
        if (unit.Ranged) _shotDelay = G.ShotSpacing;
        return true;
    }

    // 击飞落地的尘土由整个编队共用一个绘制节点。
    internal void Land(Vector3 position, Vector3 direction) => _landings.Emit(position, direction, true);

    // 按演武场时钟推进整队，跳过阵亡或视野外隐藏单位的骨骼/呼吸计算以降低开销。
    public void Advance(float dt, bool formation, CharacterActor target = null)
    {
        _phase = Mathf.PosMod(_phase + dt * S.BreathSpeed, Mathf.Tau);
        for (int i = 0; i < _units.Length; ++i)
        {
            if (Combatants[i].IsDefeated || Combatants[i].VisionHidden || !_units[i].IsVisibleInTree()) continue;
            _units[i].SetBlendShapeValue(_breaths[i], S.Half + S.Half * Mathf.Sin(_phase + i * S.PhaseDelay));
        }
        if (formation || _duel) return;
        _landings.Advance(dt);
        _startDelay -= dt;
        _shotDelay -= dt;
        _attacking.Clear();
        foreach (var unit in Combatants)
        {
            unit.AdvanceReaction(dt);
            if (unit.Busy) _attacking.Add(unit);
        }
        bool engage = AiEnabled && target != null && Battle?.Over != true;
        _engaged |= engage;
        if (engage && Battle != null) Battle.Plan(dt);
        else if (engage && !target.IsDefeated && !target.IsRecoveringFromFall) AssignFront(dt);
        for (int n = 0; n < Combatants.Length; n++)
        {
            int i = (_first + n) % Combatants.Length;
            var unit = Combatants[i];
            float travel = engage ? unit.Fight(dt, target) : 0;
            if (_horses[i] == null || unit.IsDefeated || unit.VisionHidden || !unit.IsVisibleInTree()) continue;
            if (Battle == null && !_engaged && !AiEnabled && i < S.Units.Length && !unit.Staggered)
                travel = Patrol(unit, dt);
            _horses[i].Advance(travel, dt, _phase);
        }
        if (engage) _first = (_first + 1) % Combatants.Length;
    }

    // 被动陪练时保留第一匹马的巡场与避让。
    private float Patrol(SoldierCombatant unit, float dt)
    {
        float travel = dt * S.TrotSpeed;
        float next = Mathf.PosMod(_angle - travel / S.CircuitRadius, Mathf.Tau);
        var position = S.CircuitCenter + new Vector3(Mathf.Cos(next), 0, Mathf.Sin(next)) * S.CircuitRadius;
        var turn = new Basis(Vector3.Up, Mathf.Atan2(Mathf.Sin(next), -Mathf.Cos(next)));
        var pose = new Transform3D(turn, position);
        if (travel > 0 && !unit.CanPatrol(GlobalTransform * pose)) return 0;
        _angle = next;
        unit.GetParent<Node3D>().Transform = pose;
        return travel;
    }

    private sealed class MountedPose
    {
        private readonly Node3D _horse, _rider;
        private readonly Skeleton3D _skeleton;
        private readonly AnimationPlayer _player;
        private readonly int _neck, _body;
        private readonly Transform3D _seatOffset;
        private float _gait, _phase;

        // 每匹马单独定位鞍点并驱动自己的骨架。
        internal MountedPose(Node3D root)
        {
            _rider = root.GetNode<Node3D>(S.Rider);
            _horse = root.GetNode<Node3D>(S.Horse);
            _skeleton = Parts<Skeleton3D>(_horse).Single();
            _body = _skeleton.FindBone(RidingSettings.BodyBone);
            _neck = _skeleton.FindBone(RidingSettings.IdleBones[0]);
            _seatOffset = _skeleton.GetBoneGlobalRest(_body).AffineInverse()
                * new Transform3D(Basis.Identity, RidingSettings.SeatModelPosition);
            _player = Parts<AnimationPlayer>(_horse).Single();
            _player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            _player.GetAnimation(S.Trot).LoopMode = Animation.LoopModeEnum.Linear;
        }

        // 清空上一回合的步态和播放位置。
        internal void Reset()
        {
            _gait = 0;
            _player.Stop();
            _skeleton.ResetBonePoses();
            FollowSaddle();
        }

        // 展示时四蹄落地，返回时从已保存的步态进度恢复。
        internal void Inspect(bool inspect)
        {
            if (inspect) _skeleton.ResetBonePoses();
            else AdvanceHorse(0, 0);
            FollowSaddle();
        }

        // 由实际移动路程控制马匹步频和骑乘位置。
        internal void Advance(float travel, float dt, float phase)
        {
            _phase = phase;
            AdvanceHorse(travel, dt);
            FollowSaddle();
        }

        // 让骑手以鞍面为支点跟随马身，避免缩放骑手或积累帧间偏移。
        private void FollowSaddle()
        {
            var saddle = _skeleton.GlobalTransform * _skeleton.GetBoneGlobalPose(_body) * _seatOffset;
            var forward = saddle.Basis.Orthonormalized() * _horse.Basis.Orthonormalized().Inverse();
            _rider.GlobalTransform = new Transform3D(forward, saddle.Origin - forward.Y * S.SeatHeight);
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
}
