using Godot;
using System;
using ZU = LvBuBiography.ZhaoYunUltimateSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterActor
{
    public bool IsZhaoYunUltimate => ActiveSkill?.Id == ZU.SkySlamId;
    public bool HasZhaoYunMultiHit => ActiveSkill?.Id is ZU.FourThrustId or ZU.TornadoId or ZU.SkySlamId;
    public bool HasZhaoYunFxSkill => HasZhaoYunMultiHit || ActiveSkill?.Id is ZU.DragonChargeId or ZU.WhirlSweepId or ZU.ChargedHeavyId;
    public event Action<bool> ZhaoYunThrustTriggered;
    private ZhaoYunUltimateFx _zhaoYunUltimateFx;
    private Vector3 _zyForward;
    private int _zyStageIndex;
    private bool _zyCueFired, _zySecondaryCueFired;

    // 启动赵云专属技能或派生连招序列，锁定基准朝向并重置节拍状态。
    private void BeginZhaoYunUltimate()
    {
        _zyStageIndex = 0;
        _zyCueFired = false;
        _zySecondaryCueFired = false;
        _zyForward = GlobalBasis * Vector3.Back.Rotated(Vector3.Up, Heading);
        _zyForward = new Vector3(_zyForward.X, 0f, _zyForward.Z).Normalized();
        if (_zyForward.LengthSquared() <= 0f) _zyForward = Vector3.Back;
        if (HasZhaoYunMultiHit) _zhaoYunUltimateFx?.Begin(this);
    }

    // 计算龙胆四连刺与惊龙坠（空中前跃 3m 精准落入 Q 龙卷风眼）的水平位移向量。
    private Vector3 ZhaoYunUltimateMovement(float step, float movementDelta)
    {
        if (_advanceBlocked || ActiveSkill == null) return Vector3.Zero;
        float prev = _actionTime;
        float next = _actionTime + step;
        string id = ActiveSkill.Id;

        if (id == ZU.SkySlamId)
        {
            float span = ZU.SkyLeapEndTime - ZU.SkyLeapStartTime;
            float p0 = Mathf.SmoothStep(0f, D.Unit, Mathf.Clamp((prev - ZU.SkyLeapStartTime) / span, 0f, D.Unit));
            float p1 = Mathf.SmoothStep(0f, D.Unit, Mathf.Clamp((next - ZU.SkyLeapStartTime) / span, 0f, D.Unit));
            return _zyForward * (ZU.SkyLeapForwardDistance * (p1 - p0)) / movementDelta;
        }

        if (id == ZU.FourThrustId)
            return ComputeLinearStepMove(prev, next, ZU.FourHitTimes, ZU.FourHitCount, ZU.FourFinalIndex, ZU.FourRegularStep, ZU.FourFinalStep) / movementDelta;

        return Vector3.Zero;
    }

    // 累加多段直刺序列中每一段出枪的前突步幅位移。
    private Vector3 ComputeLinearStepMove(float prev, float next, float[] hitTimes, int count, int finalIdx, float regStep, float finStep)
    {
        float dist = 0f;
        for (int i = 0; i < count; i++)
        {
            bool isFinal = i == finalIdx;
            float hitT = hitTimes[i];
            float win = isFinal ? ZU.FinalStepWindow : ZU.StepWindow;
            float start = hitT - win;
            float p0 = Mathf.SmoothStep(0f, D.Unit, Mathf.Clamp((prev - start) / win, 0f, D.Unit));
            float p1 = Mathf.SmoothStep(0f, D.Unit, Mathf.Clamp((next - start) / win, 0f, D.Unit));
            dist += (isFinal ? finStep : regStep) * (p1 - p0);
        }
        return _zyForward * dist;
    }

    // 推进赵云全套技能（银龙破阵/回风扫月/盘龙卷云/惊龙坠/龙胆四连刺/蓄力重刺）的伤害与专属特效。
    private void AdvanceZhaoYunUltimate()
    {
        if (!HasZhaoYunFxSkill || ActiveSkill == null) return;
        var skill = ActiveSkill;
        string id = skill.Id;

        if (id == ZU.DragonChargeId)
        {
            if (!_zyCueFired && _actionTime >= ZU.ChargeFxStartTime)
            {
                _zyCueFired = true;
                _zhaoYunUltimateFx?.SpawnThrust(this, _zyForward, 0f, ZU.ChargeThrustHeight, 0, false, forceGhost: true, reachOverride: ZU.ChargeThrustReach);
            }
            if (!_zySecondaryCueFired && _actionTime >= ZU.ChargeFxEndTime)
            {
                _zySecondaryCueFired = true;
                _zhaoYunUltimateFx?.SpawnThrust(this, _zyForward, 0f, ZU.ChargeFinalThrustHeight, ZU.FourFinalIndex, true, forceGhost: true, reachOverride: ZU.ChargeFinalThrustReach);
                ZhaoYunThrustTriggered?.Invoke(true);
            }
            return;
        }

        if (id == ZU.WhirlSweepId)
        {
            if (!_zyCueFired && _actionTime >= ZU.WhirlFxTime)
            {
                _zyCueFired = true;
                _zhaoYunUltimateFx?.SpawnWhirlRing(this, ZU.WhirlRingRadius);
                ZhaoYunThrustTriggered?.Invoke(false);
            }
            return;
        }

        if (id == ZU.ChargedHeavyId)
        {
            if (!_zyCueFired && ActionPhase >= skill.ImpactPhase)
            {
                _zyCueFired = true;
                _zhaoYunUltimateFx?.SpawnThrust(this, _zyForward, 0f, ZU.WhirlThrustHeight, ZU.FourFinalIndex, true, forceGhost: true, reachOverride: ZU.WhirlThrustReach);
                ZhaoYunThrustTriggered?.Invoke(true);
            }
            return;
        }

        if (id == ZU.TornadoId)
        {
            if (!_zyCueFired && _actionTime >= ZU.TornadoSpawnTime)
            {
                _zyCueFired = true;
                Vector3 center = GlobalPosition + _zyForward * ZU.TornadoSpawnDistance;
                float tickDmg = SkillDamage(skill) * ZU.TornadoTickDamageRatio;
                _zhaoYunUltimateFx?.SpawnTornado(this, skill, center, tickDmg);
                ZhaoYunThrustTriggered?.Invoke(false);
            }
            return;
        }

        if (id == ZU.SkySlamId)
        {
            if (!_zyCueFired && _actionTime >= ZU.SkyChargeCueTime)
            {
                _zyCueFired = true;
                _zhaoYunUltimateFx?.SpawnChargeGlint(this, extraHeight: ZU.SkyChargeGlintExtraHeight);
            }
            if (!_zySecondaryCueFired && _actionTime >= ZU.SkyImpactTime)
            {
                _zySecondaryCueFired = true;
                Vector3 impact = GlobalPosition + _zyForward * ZU.SkyImpactForwardOffset;
                _zhaoYunUltimateFx?.SpawnSkySlam(this, impact, ZU.SkyImpactRadius);
                float damage = SkillDamage(skill);
                foreach (var target in AttackResolver.TargetsInSector(this, impact, ZU.SkyImpactRadius, ZU.FullCircleArcDegrees, skill.HitHeight))
                {
                    Vector3 pushDir = AttackResolver.TargetOrigin(target) - impact;
                    pushDir.Y = 0f;
                    pushDir = pushDir.LengthSquared() > MultiGeneralSettings.DirectionEpsilon ? pushDir.Normalized() : _zyForward;
                    AttackResolver.ApplyHit(this, target, (IAttackTarget)target, AttackKind.Skill, damage, pushDir, ImpactWeight.Heavy, true,
                        postureDamage: skill.PostureDamage);
                }
                ZhaoYunThrustTriggered?.Invoke(true);
            }
            return;
        }

        if (id == ZU.FourThrustId)
        {
            if (!_zyCueFired && _actionTime >= ZU.FourChargeCueTime)
            {
                _zyCueFired = true;
                _zhaoYunUltimateFx?.SpawnChargeGlint(this);
            }
            while (_zyStageIndex < ZU.FourHitCount && _actionTime >= ZU.FourHitTimes[_zyStageIndex])
            {
                int idx = _zyStageIndex++;
                bool isFinal = idx == ZU.FourFinalIndex;
                float range = isFinal ? ZU.FinalRange : ZU.RegularRange;
                float arc = isFinal ? ZU.FinalArc : ZU.RegularArc;
                float damage = SkillDamage(skill) * (isFinal ? ZU.FourFinalRatio : ZU.FourRegularRatio);
                _zhaoYunUltimateFx?.SpawnThrust(this, _zyForward, ZU.FourLateralOffsets[idx], ZU.FourHeightOffsets[idx], idx, isFinal);
                ApplyZhaoYunSectorHit(skill, _zyForward, range, arc, damage, isFinal);
                ZhaoYunThrustTriggered?.Invoke(isFinal);
            }
        }
    }

    // 对指定方向扇形内的全部敌对目标结算赵云多段刺击伤害与受击反馈。
    private void ApplyZhaoYunSectorHit(CharacterSkillDefinition skill, Vector3 dir, float range, float arc, float damage, bool isFinal)
    {
        var weight = isFinal ? ImpactWeight.Heavy : ImpactWeight.Light;
        float posture = skill.PostureDamage * (isFinal ? ZU.FourFinalRatio : ZU.FourRegularRatio);
        foreach (var target in AttackResolver.TargetsInSector(this, GlobalPosition, range, arc, skill.HitHeight))
            AttackResolver.ApplyHit(this, target, (IAttackTarget)target, skill.HitKind, damage, dir, weight, isFinal, postureDamage: posture);
    }

    // 中断或复位时清理赵云技能序列状态与音效。
    private void CancelZhaoYunUltimate()
    {
        _zyStageIndex = ZU.CancelledStageSentinel;
        _zyCueFired = _zySecondaryCueFired = false;
        _zhaoYunUltimateFx?.CancelAction();
    }
}
