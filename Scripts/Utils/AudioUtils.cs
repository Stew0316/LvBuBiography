using Godot;
using System.Collections.Generic;
using C = LvBuBiography.HitFeedbackSettings;

namespace LvBuBiography;

// 通用三维战斗音效构建与资源缓存工具，统一衰减距离并消除首次播放磁盘读取卡顿。
public static class AudioUtils
{
    private static readonly Dictionary<string, AudioStream> StreamCache = new();

    // 加载并缓存音频资源，确保同一音效路径只读取一次磁盘。
    public static AudioStream LoadCached(string resourcePath)
    {
        if (string.IsNullOrEmpty(resourcePath)) return null;
        if (StreamCache.TryGetValue(resourcePath, out var cached) && GodotObject.IsInstanceValid(cached))
            return cached;
        var loaded = GD.Load<AudioStream>(resourcePath);
        if (loaded != null) StreamCache[resourcePath] = loaded;
        return loaded;
    }

    // 创建遵循统一战斗听距与衰减参数的三维音效播放器并挂载到指定父节点。
    public static AudioStreamPlayer3D CreateCombatPlayer3D(
        Node parent,
        AudioStream stream = null,
        float volumeDb = C.SoundVolumeDb,
        float pitchScale = CharacterDefaults.Unit,
        int maxPolyphony = 1)
    {
        var player = new AudioStreamPlayer3D
        {
            Stream = stream,
            VolumeDb = volumeDb,
            PitchScale = pitchScale,
            UnitSize = C.SoundUnitSize,
            MaxDistance = C.SoundMaxDistance,
            MaxPolyphony = maxPolyphony
        };
        parent.AddChild(player);
        return player;
    }

    // 按资源路径加载（带缓存）并挂载遵循统一战斗衰减参数的三维音效播放器。
    public static AudioStreamPlayer3D CreateCombatPlayer3D(
        Node parent,
        string streamPath,
        float volumeDb = C.SoundVolumeDb,
        float pitchScale = CharacterDefaults.Unit,
        int maxPolyphony = 1)
        => CreateCombatPlayer3D(parent, LoadCached(streamPath), volumeDb, pitchScale, maxPolyphony);
}
