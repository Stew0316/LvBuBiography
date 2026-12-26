namespace LvBuBiography;

// 首轮手感参数。武将的七项基础属性分别保存在角色资源中。
public static class PostureSettings
{
    public const string Invalid = "武将属性不能为负数。";
    public const float StatOffset = 100f, SoldierMight = 80f, SoldierDefense = 100f;
    public const float Light = 5f, Heavy = 20f, Skill = 18f, HeavySkill = 28f;
    public const float Soldier = 1.5f, SoldierInterval = .35f;
    public const float LightGain = 3f, HeavyGain = 8f;
    public const float Disengage = 3f;
    public const float High = .75f, Middle = .5f, Low = .25f;
    public const float Wounded = .8f, Hurt = .55f, Critical = .3f;
    public const float BreakSeconds = 2f, StandRatio = .45f, Protection = 1.6f;
    public const float WarningRatio = .25f, PulseRate = 12f, ConsumableFullTolerance = 0.5f;
}
