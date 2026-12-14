namespace LvBuBiography;

// 武将七维基础属性配置，供角色资源校验与后续等级、技能树、装备成长系统扩展使用。
public readonly record struct GeneralAttributeProfile(
    float MaxHealth,
    float Might,
    float Defense,
    float MaxPosture,
    float Tenacity,
    float BreakPower,
    float PostureRecovery);

public static class GeneralAttributeSettings
{
    public const string HealthName = "生命", MightName = "武力", DefenseName = "防御";
    public const string PostureName = "架势", TenacityName = "韧性", BreakPowerName = "破势", RecoveryName = "恢复";

    public static readonly GeneralAttributeProfile LvBu = new(
        MaxHealth: 1000f,
        Might: 100f,
        Defense: 80f,
        MaxPosture: 300f,
        Tenacity: 80f,
        BreakPower: 90f,
        PostureRecovery: 15f);

    public static readonly GeneralAttributeProfile WeiYan = new(
        MaxHealth: 850f,
        Might: 85f,
        Defense: 70f,
        MaxPosture: 220f,
        Tenacity: 60f,
        BreakPower: 75f,
        PostureRecovery: 12f);
}
