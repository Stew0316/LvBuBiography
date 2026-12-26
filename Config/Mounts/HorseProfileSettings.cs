using Godot;

namespace LvBuBiography;

public static class HorseProfileSettings
{
    public const float RecoveryDelay=0.8f, ResumeFraction=0.30f;
    public const string Invalid="坐骑配置缺失或数值无效";
    public const string StaminaFormat="{0}  耐力 {1:0}/{2:0}", Exhausted=" · 恢复中";
    public static readonly Color StaminaColor=new("9ccf86"), TiredColor=new("f0a368");
    public static readonly Vector2 BarSize=new(140,12);
    public static readonly string[] Choices={
        "res://Config/Mounts/Profiles/RedHare.tres",
        "res://Config/Mounts/Profiles/JueYing.tres",
        "res://Config/Mounts/Profiles/DiLu.tres",
        "res://Config/Mounts/Profiles/ZhuaHuangFeiDian.tres",
        "res://Config/Mounts/Profiles/ZhaoYeYuShiZi.tres",
        "res://Config/Mounts/Profiles/Ordinary.tres",
        "res://Config/Mounts/Profiles/HeavyCavalry.tres"
    };
}
