using Godot;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

[GlobalClass]
public partial class CharacterSkillDefinition : Resource
{
    [Export] public string Id { get; set; } = string.Empty;
    [Export] public StringName Animation { get; set; } = string.Empty;
    [Export] public float PlaybackSpeed { get; set; } = D.Unit;
    [Export] public float TrailStartPhase { get; set; } = D.TrailStart;
    [Export] public float TrailEndPhase { get; set; } = D.TrailEnd;
    [Export] public float ImpactPhase { get; set; } = D.ImpactPhase;
    [Export] public bool Lightning { get; set; }
}
