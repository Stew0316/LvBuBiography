using Godot;

namespace LvBuBiography;

public static class LvBuSkillSettings
{
    public const string SweepId = "halberd_sweep", DashId = "halberd_dash", EarthshakerId = "halberd_earthshaker";
    public const Key SweepKey = Key.C, DashKey = Key.E, ThunderKey = Key.Q;
    public const string SweepLabel = "横扫千军  C", DashLabel = "破阵突刺  E", ThunderLabel = "雷击  Q", EarthshakerLabel = "震天戟  Q";
    public const string Help = "WASD 移动 · Shift 疾跑 · 空格 闪避 · J / 左键 六段普攻 · K / 右键 重击/蓄力/派生 · L 防御/弹反 · C 横扫 · E 突刺 · Q 震天戟 · F 武神 · F2 切换 · R 复位";
    public const float PanelHeight = 178f;
    public const float WallNormalThreshold = 0.5f;
}
