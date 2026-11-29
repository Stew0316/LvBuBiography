using Godot;

namespace LvBuBiography;

public static class LvBuSkillSettings
{
    public const string SweepId = "halberd_sweep", DashId = "halberd_dash";
    public const Key SweepKey = Key.C, DashKey = Key.E, ThunderKey = Key.Q;
    public const string SweepLabel = "横扫千军  C", DashLabel = "破阵突刺  E", ThunderLabel = "雷击  Q";
    public const string Help = "WASD 移动 · Shift 疾跑 · 空格 闪避 · J / 左键 普攻 · C 横扫 · E 突刺 · Q 雷击 · F 武神 / 终结 · F2 切换 · P 暂停 · R 满血满怒复位";
    public const float PanelHeight = 178f;
    public const float WallNormalThreshold = 0.5f;
}
