using Godot;
using System.Collections.Generic;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 复用的角色骨架残影对象池：通过复用 MeshInstance3D、ArrayMesh 与材质并切换可见性，避免闪避和大招期间频繁创建销毁节点与显存网格。
internal sealed class ActorGhostTrail
{
    private sealed class GhostSlot
    {
        public bool Active;
        public float Age;
        public float Life;
        public Color Tint;
        public float BaseOpacity;
        public StandardMaterial3D Material;
        public readonly List<(MeshInstance3D Instance, ArrayMesh Mesh)> Parts = new();
    }

    private readonly Node3D _owner;
    private readonly BaseMaterial3D.BlendModeEnum _blendMode;
    private readonly List<GhostSlot> _slots = new();
    private readonly List<MeshInstance3D> _sourceScratch = new(16);

    // 绑定挂载父节点与混合模式，初始化残影对象池。
    internal ActorGhostTrail(Node3D owner, BaseMaterial3D.BlendModeEnum blendMode = BaseMaterial3D.BlendModeEnum.Mix)
    {
        _owner = owner;
        _blendMode = blendMode;
    }

    // 烘焙角色当前骨架姿态到空闲残影槽位中，优先复用已有的 ArrayMesh 与网格节点。
    internal void Snapshot(CharacterActor actor, float life, Color tint, float opacity, bool includeHeadgear, bool clearExisting = false)
    {
        if (clearExisting) Clear();
        GhostSlot slot = AcquireSlot();
        slot.Active = true;
        slot.Age = 0f;
        slot.Life = life;
        slot.Tint = tint;
        slot.BaseOpacity = opacity;
        slot.Material.AlbedoColor = new Color(tint, opacity);

        _sourceScratch.Clear();
        foreach (var mesh in actor.BodyMeshes.Values)
            if (mesh.IsVisibleInTree()) _sourceScratch.Add(mesh);
        for (int i = 0; i < actor.OutfitMeshes.Count; i++)
            if (actor.OutfitMeshes[i].IsVisibleInTree()) _sourceScratch.Add(actor.OutfitMeshes[i]);
        for (int i = 0; i < actor.WeaponMeshes.Count; i++)
            if (actor.WeaponMeshes[i].IsVisibleInTree()) _sourceScratch.Add(actor.WeaponMeshes[i]);
        if (includeHeadgear)
        {
            for (int i = 0; i < actor.HeadgearMeshes.Count; i++)
                if (actor.HeadgearMeshes[i].IsVisibleInTree()) _sourceScratch.Add(actor.HeadgearMeshes[i]);
        }

        for (int i = 0; i < _sourceScratch.Count; i++)
        {
            var source = _sourceScratch[i];
            if (i < slot.Parts.Count)
            {
                var part = slot.Parts[i];
                var baked = source.BakeMeshFromCurrentSkeletonPose(part.Mesh);
                if (baked != part.Mesh)
                {
                    part.Instance.Mesh = baked;
                    slot.Parts[i] = (part.Instance, baked);
                }
                part.Instance.Transform = source.GlobalTransform;
                part.Instance.Visible = true;
            }
            else
            {
                var baked = source.BakeMeshFromCurrentSkeletonPose();
                var instance = new MeshInstance3D
                {
                    Mesh = baked,
                    Transform = source.GlobalTransform,
                    MaterialOverride = slot.Material,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Visible = true
                };
                _owner.AddChild(instance);
                slot.Parts.Add((instance, baked));
            }
        }
        for (int i = _sourceScratch.Count; i < slot.Parts.Count; i++)
            slot.Parts[i].Instance.Visible = false;
    }

    // 推进全部激活残影的淡出进度，到期后仅隐藏回收到池中而非销毁。
    internal void Advance(float elapsed)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            if (!slot.Active) continue;
            slot.Age += elapsed;
            if (slot.Age >= slot.Life)
            {
                DeactivateSlot(slot);
                continue;
            }
            float alpha = slot.BaseOpacity * Mathf.Max(0f, D.Unit - slot.Age / slot.Life);
            slot.Material.AlbedoColor = new Color(slot.Tint, alpha);
        }
    }

    // 隐藏所有激活残影并将其归还对象池。
    internal void Clear()
    {
        for (int i = 0; i < _slots.Count; i++)
            if (_slots[i].Active) DeactivateSlot(_slots[i]);
    }

    // 节点离树时彻底释放池内所有残影网格节点。
    internal void DisposeNodes()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            var parts = _slots[i].Parts;
            for (int j = 0; j < parts.Count; j++)
                if (GodotObject.IsInstanceValid(parts[j].Instance)) parts[j].Instance.QueueFree();
            parts.Clear();
        }
        _slots.Clear();
    }

    // 获取一个空闲残影槽位；若全部槽位都在播放，则按需扩充一个新槽位。
    private GhostSlot AcquireSlot()
    {
        for (int i = 0; i < _slots.Count; i++)
            if (!_slots[i].Active) return _slots[i];

        var slot = new GhostSlot
        {
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = _blendMode
            }
        };
        _slots.Add(slot);
        return slot;
    }

    // 关闭指定残影槽位并隐藏其全部子网格。
    private static void DeactivateSlot(GhostSlot slot)
    {
        slot.Active = false;
        for (int i = 0; i < slot.Parts.Count; i++)
            if (GodotObject.IsInstanceValid(slot.Parts[i].Instance))
                slot.Parts[i].Instance.Visible = false;
    }
}
