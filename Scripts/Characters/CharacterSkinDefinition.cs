using Godot;

namespace LvBuBiography;

// A costume contains fitted skinned meshes. Its temporary import skeleton is discarded at equip time.
[GlobalClass]
public partial class CharacterSkinDefinition : Resource
{
    [Export] public string DisplayName { get; set; } = string.Empty;
    [Export] public PackedScene Outfit { get; set; }
    [Export] public Godot.Collections.Array<StringName> HiddenBodyParts { get; set; } = new();
}
