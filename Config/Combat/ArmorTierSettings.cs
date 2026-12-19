using Godot;

namespace LvBuBiography;

// 第五阶段：四档霸体等级，区分轻霸体（典韦/狂暴普攻）、重霸体（蓄力/重技）与绝对霸体（大招/重创）。
public enum ArmorTier
{
    None = 0,
    LightArmor = 1,
    HeavyArmor = 2,
    Unbreakable = 3
}

// 霸体差异、破霸体阈值与霸体受击金光反馈参数。
public static class ArmorTierSettings
{
    // 破势值达到该阈值的重击/蓄力/强技可击穿重霸体，仅被绝对霸体免疫。
    public const float SuperBreakPostureThreshold = 32f;
    // 轻霸体抵挡轻击时减免的架势消耗倍率与受击后仰缩放。
    public const float LightArmorPostureScale = 0.72f;
    public const float LightArmorRecoilScale = 0.45f;
    public const float HeavyArmorRecoilScale = 0.30f;
    public const float UnbreakableRecoilScale = 0.14f;

    // 霸体扛招时的金属钝响与金橙护体闪环参数。
    public const string Sound = "res://Resource/Audio/Combat/ArmorClang.wav";
    public const float VolumeDb = -3.8f;
    public const float GlintLife = 0.30f;
    public const int RingSegments = 20, SparkCount = 10;
    public const float RingStartRadius = 0.28f, RingExpand = 0.72f, RingThickness = 0.09f;
    public const float SparkTravel = 0.75f, SparkLength = 0.20f, SparkWidth = 0.036f;
    public static readonly Color CoreColor = new("fff6d6");
    public static readonly Color LightColor = new("e8c468");
    public static readonly Color HeavyColor = new("ff9b24");
    public static readonly Color UnbreakableColor = new("ff4b24");
}
