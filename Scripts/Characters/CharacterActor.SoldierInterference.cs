using Godot;
using System.Collections.Generic;
using A = LvBuBiography.AttackSettings;
using D = LvBuBiography.CharacterDefaults;
using S = LvBuBiography.SoldierInterferenceSettings;

namespace LvBuBiography;

public partial class CharacterActor
{
    public float? TenacityOverride { get; set; }
    public float EffectiveTenacity => Mathf.Max(0f, TenacityOverride ?? (Definition.Tenacity + ProgressionTenacityBonus));
    public TenacityGrowthStage TenacityStage => EffectiveTenacity >= S.LateTenacityThreshold
        ? TenacityGrowthStage.Late
        : EffectiveTenacity >= S.MidTenacityThreshold
            ? TenacityGrowthStage.Mid
            : TenacityGrowthStage.Early;

    public int SoldierPressureHits => _soldierPressureHits;
    public int SoldierStaggerCount { get; private set; }
    public int NearbyEnemySoldiers { get; private set; }
    public float CrowdMoveScale { get; private set; } = D.Unit;

    private int _soldierPressureHits;
    private float _soldierPressureWindow;
    private float _crowdSampleTimer;

    // 根据当前韧性成长阶段与武神降临状态，返回普通士兵造成架势伤害的附加倍率。
    internal float SoldierPostureScale()
    {
        float scale = TenacityStage switch
        {
            TenacityGrowthStage.Late => S.LatePostureScale,
            TenacityGrowthStage.Mid => S.MidPostureScale,
            _ => S.EarlyPostureScale
        };
        if (IsUltimateActive) scale *= S.WarGodSoldierPostureScale;
        return scale;
    }

    // 返回武神降临开启期间对各类架势伤害提供的额外抗性倍率。
    internal float WarGodPostureResistanceScale()
        => IsUltimateActive ? S.WarGodGeneralPostureScale : D.Unit;

    // 结算普通士兵连续命中造成的累积干扰硬直：单兵难打断，前期多兵连击可硬直，中期护技能，后期基本免硬直。
    private bool TryTriggerSoldierCrowdStagger(DamageInfo hit)
    {
        if (hit.Attacker is not SoldierCombatant || IsDefeated || IsMounted || IsPostureBroken || IsCapturedByCombo)
            return false;

        _soldierPressureHits++;
        _soldierPressureWindow = S.PressureWindowSeconds;

        if (IsUltimateActive || CurrentArmorTier >= ArmorTier.LightArmor || _staggerGrace > 0f || _hitStunRemaining > 0f)
            return false;

        TenacityGrowthStage stage = TenacityStage;
        if (stage == TenacityGrowthStage.Late)
            return false;

        if (stage == TenacityGrowthStage.Mid)
        {
            if (IsActing && ActiveSkill != null && ActiveSkill.HitKind == AttackKind.Skill)
                return false;
            if (_soldierPressureHits < S.MidStaggerHits)
                return false;
        }
        else if (_soldierPressureHits < S.EarlyStaggerHits)
        {
            return false;
        }

        _soldierPressureHits = 0;
        _soldierPressureWindow = 0f;
        SoldierStaggerCount++;
        InterruptAction();
        _hitStunRemaining = stage == TenacityGrowthStage.Early ? S.EarlyStaggerDuration : S.MidStaggerDuration;
        _knockDuration = S.SoldierStaggerKnockDuration;
        _knockDistance = S.SoldierStaggerKnockback;
        _knockRemaining = _knockDuration;
        Vector3 dir = new(hit.Direction.X, 0f, hit.Direction.Z);
        _knockDirection = dir.LengthSquared() > MultiGeneralSettings.DirectionEpsilon
            ? dir.Normalized()
            : -(GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading));
        _staggerGrace = Mathf.Max(_staggerGrace, S.SoldierStaggerGrace);
        return true;
    }

    // 推进士兵连续命中计时窗口，并周期采样近身敌方士兵数量以计算围堵移速阻碍。
    private void AdvanceSoldierInterference(float elapsed)
    {
        if (_soldierPressureWindow > 0f)
        {
            _soldierPressureWindow = Mathf.Max(0f, _soldierPressureWindow - elapsed);
            if (_soldierPressureWindow <= 0f) _soldierPressureHits = 0;
        }

        if (IsDefeated || IsMounted || !IsInsideTree())
        {
            NearbyEnemySoldiers = 0;
            CrowdMoveScale = D.Unit;
            return;
        }

        _crowdSampleTimer -= elapsed;
        if (_crowdSampleTimer > 0f) return;
        _crowdSampleTimer = S.CrowdSampleInterval;
        RefreshNearbySoldierCrowd();
    }

    private CylinderShape3D _crowdShape;
    private PhysicsShapeQueryParameters3D _crowdQuery;
    private Godot.Collections.Array<Rid> _crowdExclude;
    private readonly HashSet<ulong> _crowdSeen = new();

    // 立即采样角色近身半径内的敌方存活士兵数并刷新围堵减速系数（武神降临免疫围堵减速）。
    internal void RefreshNearbySoldierCrowd()
    {
        if (IsDefeated || IsMounted || !IsInsideTree())
        {
            NearbyEnemySoldiers = 0;
            CrowdMoveScale = D.Unit;
            return;
        }
        int count = 0;
        _crowdSeen.Clear();
        if (_crowdQuery == null)
        {
            _crowdShape = new CylinderShape3D { Radius = S.CrowdRadius, Height = S.CrowdHeight };
            _crowdExclude = new Godot.Collections.Array<Rid> { GetRid() };
            _crowdQuery = new PhysicsShapeQueryParameters3D
            {
                Shape = _crowdShape,
                CollisionMask = A.TargetLayer,
                Exclude = _crowdExclude,
                CollideWithBodies = true,
                CollideWithAreas = false
            };
        }
        _crowdQuery.Transform = new Transform3D(Basis.Identity, CombatOrigin + Vector3.Up * S.CrowdHeight * D.Half);
        var results = GetWorld3D().DirectSpaceState.IntersectShape(_crowdQuery, A.MaxTargets);
        for (int i = 0; i < results.Count; i++)
        {
            if (results[i][A.ColliderKey].AsGodotObject() is not SoldierCombatant soldier) continue;
            if (soldier.IsDefeated || !_crowdSeen.Add(soldier.GetInstanceId())) continue;
            if (!ArmyBattle.CanHit(soldier, this)) continue;
            count++;
        }
        NearbyEnemySoldiers = count;
        CrowdMoveScale = IsUltimateActive || count == 0
            ? D.Unit
            : Mathf.Max(S.MinCrowdMoveScale, D.Unit - count * S.CrowdSlowPerSoldier);
    }

    // 复位士兵干扰计数、围堵状态与硬直统计，保留测试或成长系统设置的韧性覆写。
    private void ResetSoldierInterference()
    {
        _soldierPressureHits = 0;
        _soldierPressureWindow = 0f;
        _crowdSampleTimer = 0f;
        SoldierStaggerCount = 0;
        NearbyEnemySoldiers = 0;
        CrowdMoveScale = D.Unit;
    }
}
