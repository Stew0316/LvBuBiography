using Godot;
using System;
using B = LvBuBiography.BerserkFxSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class CharacterActor
{
    public GeneralPersonality? PersonalityOverride { get; set; }
    public GeneralAiProfile AiProfile => GeneralAiSettings.For(PersonalityOverride ?? Definition.AiPersonality);
    public bool IsBerserk { get; private set; }
    public int BerserkTriggerCount { get; private set; }
    public event Action BerserkEntered;
    private BerserkAura _berserkAura;

    // 狂暴期间提升出招攻速、伤害与移速。
    private float BerserkAttackSpeedMultiplier => IsBerserk ? AiProfile.BerserkSpeedScale : D.Unit;
    private float BerserkDamageMultiplier => IsBerserk ? AiProfile.BerserkDamageScale : D.Unit;
    private float BerserkMoveSpeedMultiplier => IsBerserk ? Mathf.Lerp(D.Unit, AiProfile.BerserkSpeedScale, B.MoveSpeedShare) : D.Unit;

    // 懒加载狂暴状态气场节点，挂在角色子树下但使用世界坐标绘制。
    private BerserkAura EnsureBerserkAura()
    {
        if (_berserkAura != null) return _berserkAura;
        _berserkAura = new BerserkAura { Name = B.NodeName };
        AddChild(_berserkAura);
        return _berserkAura;
    }

    // 生命值下降至性格阈值以下时触发残血狂暴状态（如魏延 ≤40% 生命）。
    private void CheckBerserkActivation()
    {
        if (IsDefeated || IsBerserk || AiProfile.BerserkHealthRatio <= 0f) return;
        if (Health / Definition.MaxHealth > AiProfile.BerserkHealthRatio) return;
        IsBerserk = true;
        BerserkTriggerCount++;
        EnsureBerserkAura().Activate(this);
        BerserkEntered?.Invoke();
    }

    // 推进狂暴气场特效时钟，战败时自动收起。
    private void AdvanceBerserk(float elapsed) => _berserkAura?.Advance(elapsed, this);

    // 复位狂暴状态、触发计数与气场特效。
    private void ResetBerserk()
    {
        IsBerserk = false;
        BerserkTriggerCount = 0;
        _berserkAura?.Clear();
    }
}
