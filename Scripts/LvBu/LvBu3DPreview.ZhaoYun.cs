using Godot;
using C = LvBuBiography.LvBuCourtyard;
using Z = LvBuBiography.ZhaoYunSettings;
using ZU = LvBuBiography.ZhaoYunUltimateSettings;

namespace LvBuBiography;

public partial class LvBu3DPreview
{
    private CharacterActor _zhaoYun;
    private LightningSlash _zhaoYunFx;

    // 在演武场生成赵云及其独立龙胆枪拖尾特效，接入命中与破防反馈。
    private void BuildZhaoYun()
    {
        if (CharacterOverride != null) return;
        var definition = (CharacterDefinition)GD.Load<CharacterDefinition>(Z.DefinitionPath).Duplicate();
        definition.WalkSpeed = _lvBu.Definition.WalkSpeed;
        definition.RunMultiplier = _lvBu.Definition.RunMultiplier;
        definition.TurnSpeed = _lvBu.Definition.TurnSpeed;
        definition.Gravity = _lvBu.Definition.Gravity;
        _zhaoYunFx = new LightningSlash { Name = Z.FxNodeName };
        AddChild(_zhaoYunFx);
        _zhaoYun = GD.Load<PackedScene>(CharacterDefaults.BaseScene).Instantiate<CharacterActor>();
        _zhaoYun.Name = Z.NodeName;
        _zhaoYun.Definition = definition;
        _zhaoYun.Position = Z.Spawn;
        AddChild(_zhaoYun);
        _zhaoYun.SetHeading(Z.SpawnHeading);
        _zhaoYun.FillArenaRage();
        _zhaoYun.TrailSampled += (inner, tip) => { if (!_zhaoYun.HasZhaoYunMultiHit) _zhaoYunFx?.AddTrail(inner, tip); };
        _zhaoYun.SkillImpacted += (skill, point) => { if (!_zhaoYun.HasZhaoYunMultiHit) _zhaoYunFx?.Strike(point, skill.Lightning, skill.ShowImpactRing); };
        _zhaoYun.HitLanded += OnCombatHit;
        _zhaoYun.PostureBroken += OnPostureBreak;
        _zhaoYun.GrievousLanded += OnGrievousLanded;
        _zhaoYun.ZhaoYunThrustTriggered += isFinal =>
        {
            if (_actor == _zhaoYun)
                TriggerCombatKick(isFinal ? ZU.FinalCameraKick : ZU.RegularCameraKick);
        };
        SetupZhaoYunCapture();
    }

    partial void SetupZhaoYunCapture();

    // 为演武场中的赵云挂载头顶生命与架势状态条。
    private void BuildZhaoYunHud(Control root)
    {
        if (_zhaoYun == null) return;
        root.AddChild(new CharacterHealthBar { Name = Z.HealthBarNode, Actor = _zhaoYun, Camera = _camera, ControlledActor = () => _actor });
    }

    // 按吕布、魏延、赵云的顺序轮换当前玩家操控的武将。
    private CharacterActor NextPlayableActor()
    {
        if (_actor == _lvBu && _weiYan != null) return _weiYan;
        if (_actor == _weiYan && _zhaoYun != null) return _zhaoYun;
        return _lvBu;
    }

    // 驱动未受控状态下的赵云在演武场待命并保持归位，混战与骑战时暂离场边。
    private void SimulateZhaoYun(float delta, float rate)
    {
        if (_zhaoYun == null || _actor == _zhaoYun) return;
        bool hide = _armyMode || _duel;
        _zhaoYun.Visible = !hide;
        if (hide) return;
        Vector3 move = Vector3.Zero;
        if (!_zhaoYun.IsActing && !_zhaoYun.IsDefeated && !_zhaoYun.IsCombatLocked)
        {
            Vector3 toHome = Z.Spawn - _zhaoYun.Position;
            toHome.Y = 0;
            if (toHome.Length() > Z.ShowcaseReturnRadius)
                move = toHome.Normalized();
            else
                _zhaoYun.SetHeading(Z.SpawnHeading);
        }
        _zhaoYun.Simulate(delta, move, false, rate);
    }

    // 复位演武场中的赵云站位、独立拖尾特效、朝向与满怒状态。
    private void ResetZhaoYun()
    {
        if (_zhaoYun == null) return;
        _zhaoYunFx?.Clear();
        _zhaoYun.Visible = !_armyMode && !_duel;
        _zhaoYun.ResetActor(Z.Spawn, Z.SpawnHeading);
        _zhaoYun.FillArenaRage();
    }
}
