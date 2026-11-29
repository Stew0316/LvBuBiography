using Godot;

namespace LvBuBiography;

public static class WeiYanSettings
{
    public const string DefinitionPath = "res://Config/Characters/WeiYan.tres";
    public const string NodeName = "WeiYan";
    public const string SwitchLabel = "切换武将 F2";
    public const string Help = "F2 切换武将 · WASD 移动 · Shift 疾跑 · 空格 闪避 · J / 左键 普攻 · C 回身斩 · E 裂地斩 · Q / K 拖刀破阵 · F 狂狼破阵 · P 暂停 · R 满血满怒";
    public const string WalkStatus = "持刀行走";
    public const string Appearance = "黑绿重甲";
    public const string Subtitle = "魏延 / 左手长刀 · 三段普攻 · 回身斩 · 蓄力裂地斩 · 狂狼破阵";
    public static readonly Vector3 Spawn = new(1.8f, 0.03f, 0.5f);
    public const string AttackLabel = "三连斩 J";
    public const string SkillLabel = "拖刀破阵 K";
    public static readonly float[] DemoAttackTimes = { 6.8f, 7.65f, 8.55f, 17f };
    public static readonly float[] DemoHeadings = { 0f, 0f, 0f, 0f };
    public const Key SwitchKey = Key.F2;
}



