using Godot;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

[GlobalClass]
public partial class CharacterSkillDefinition : Resource
{
    [Export] public float CooldownSeconds { get; set; } = BattleSettings.NoCooldown;
    [Export] public bool DealsDamage { get; set; } = true;
    [Export] public float Damage { get; set; }
    [Export] public float PostureDamage { get; set; }
    [Export] public ImpactWeight ImpactWeight { get; set; }
    // 招式霸体区间内生效的霸体等级（默认重霸体，大招与专属重创可设为绝对霸体）。
    [Export] public ArmorTier ArmorTier { get; set; } = ArmorTier.HeavyArmor;
    [Export] public float ArmorStartPhase { get; set; }
    [Export] public float ArmorEndPhase { get; set; }
    [Export] public string Id { get; set; } = string.Empty;
    [Export] public string DisplayName { get; set; } = string.Empty;
    [Export] public StringName Animation { get; set; } = string.Empty;
    [Export] public float PlaybackSpeed { get; set; } = D.Unit;
    [Export] public float TrailStartPhase { get; set; } = D.TrailStart;
    [Export] public float TrailEndPhase { get; set; } = D.TrailEnd;
    [Export] public float ImpactPhase { get; set; } = D.ImpactPhase;
    [Export] public bool BladeWave { get; set; }
    [Export] public float AdvanceDistance { get; set; }
    [Export] public float AdvanceStartPhase { get; set; }
    [Export] public float AdvanceEndPhase { get; set; } = D.Unit;
    [Export] public bool HitDuringAdvance { get; set; }
    [Export] public bool StopAdvanceOnCollision { get; set; }
    [Export] public bool Lightning { get; set; }
    [Export] public AttackKind HitKind { get; set; } = AttackKind.Skill;
    [Export] public float HitRange { get; set; } = AttackSettings.Range;
    [Export] public float HitArcDegrees { get; set; } = AttackSettings.ArcDegrees;
    [Export] public float HitHeight { get; set; } = AttackSettings.Height;
    [Export] public bool ShowImpactRing { get; set; } = LightningSlashSettings.DefaultShowImpactRing;
}
