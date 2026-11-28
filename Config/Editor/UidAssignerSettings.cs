namespace LvBuBiography;

public static class UidAssignerSettings
{
    public const string MetadataKey = "uid";
    public const string MenuName = "Assign UIDs to current scene";
    public const string EditorOnlyError = "[UidAssigner] This action can only be run in the editor.";
    public const string MissingSceneError = "[UidAssigner] No edited scene root found. Open a scene in the editor first.";
    public const string GuidFormat = "N";
}
