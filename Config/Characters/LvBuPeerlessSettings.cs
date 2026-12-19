using Godot;

namespace LvBuBiography;

// 吕布完整强化配置：C 横扫击退回架势、E 破阵穿人破防、完美弹反强化与专属被动「无双战意」。
public static class LvBuPeerlessSettings
{
    // C 技「横扫千军」：大范围击退与每命中一名目标额外恢复架势。
    public const float SweepKnockback = 2.0f;
    public const float SweepKnockDuration = 0.28f;
    public const float SweepStun = 0.30f;
    public const float SweepPosturePerHit = 4.0f;
    public const float SweepMaxPostureRestore = 24.0f;

    // E 技「破阵突刺」：命中格挡敌将时的额外破防架势伤害倍率。
    public const float DashGuardBreakMultiplier = 2.2f;

    // 完美格挡反击窗强化：下一击伤害提升 35% 且全程赋予重霸体。
    public const float ParryCounterDamageMultiplier = 1.35f;

    // 吕布专属被动「无双战意」：连续命中叠层（最多 5 层），脱战 4 秒后每秒衰减 1 层。
    public const int MaxStacks = 5;
    public const float StackDecayDelay = 4.0f;
    public const float StackDecayInterval = 1.0f;
    public const float DamagePerStack = 0.03f;
    public const float PostureBreakPerStack = 0.04f;
    public const float RageGainPerStack = 0.03f;
    public static readonly Color StackColor = new("ffb347");
    public static readonly Color MaxStackColor = new("ff5a24");
}
