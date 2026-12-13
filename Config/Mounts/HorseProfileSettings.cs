using Godot;

namespace LvBuBiography;

public static class HorseProfileSettings
{
    public const float RecoveryDelay=0.8f, ResumeFraction=0.30f;
    public const string Invalid="坐骑配置缺失或数值无效";
    public const string StaminaFormat="{0}  耐力 {1:0}/{2:0}", Exhausted=" · 恢复中";
    public const string StatsFormat="{0}   疾驰 {1:0.##}   耐力 {2:0}   冲撞 {3:0}   稳定 {4:0}";
    public const string SelectorFormat="{0} · {1}";
    public const string OpponentHint="选择魏延的对练坐骑，按 F4 入场后生效";
    public const string ChooseHint="召马前可选择坐骑，骑兵对练时按 F4 返回可切换坐骑";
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
