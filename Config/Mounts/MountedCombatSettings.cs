namespace LvBuBiography;

public static class MountedCombatSettings
{
    public const float HeavyStun=0.42f, StaggerGrace=0.75f;
    public const float KnockbackDistance=0.55f, KnockbackDuration=0.30f;
    public const float LightSpeedRetention=0.85f, ContactHeight=1.55f;
    public const float DefeatedLeanDegrees=30f, NeckLiftRatio=0.5f;
    public const string NeckBone="Neck";
    public const string HitLabel="受击", CapturedLabel="被压制", DefeatedLabel="战败";
    public const string StaggerHint="骑乘受击，稳住身形后可行动";
    public const string CapturedHint="被连招压制，等待脱离";
    public const string CombatHelp="魏延会追击骑乘目标 · F3 开关对练 · 重击可打断施法 · R 复位";
}
