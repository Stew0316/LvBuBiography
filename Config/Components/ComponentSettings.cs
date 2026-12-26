using Godot;

namespace LvBuBiography;

// 根目录 Components 可复用组件库的预制体路径与默认配置常量。
public static class ComponentSettings
{
    // 武将组件预制体（一将一预制体，内置 CharacterActor、专属特效与通用 AI）。
    public const string LvBuComponentScene = "res://Components/Generals/LvBu.tscn";
    public const string WeiYanComponentScene = "res://Components/Generals/WeiYan.tscn";
    public const string ZhaoYunComponentScene = "res://Components/Generals/ZhaoYun.tscn";

    // 兵团与坐骑可复用组件预制体。
    public const string SoldierSquadComponentScene = "res://Components/Soldiers/SoldierSquad.tscn";
    public const string MountUnitComponentScene = "res://Components/Mounts/MountUnit.tscn";
    public const string SoldierDisplayBaseScene = "res://Config/Scenes/Soldiers/SoldierDisplay.tscn";
    public const string MountBaseScene = "res://Config/Mounts/ChestnutHorse.tscn";

    // 环境、天气与战场机关可复用组件预制体。
    public const string BattlefieldEnvironmentScene = "res://Components/Environment/BattlefieldEnvironment.tscn";
    public const string WeatherSystemScene = "res://Components/Environment/WeatherSystem.tscn";
    public const string FieldBrazierScene = "res://Components/Environment/FieldBrazier.tscn";
    public const string ExplosiveOilBarrelScene = "res://Components/Environment/ExplosiveOilBarrel.tscn";
    public const string DestructibleBarricadeScene = "res://Components/Environment/DestructibleBarricade.tscn";

    // 武将、兵团与专属特效子节点名称常量。
    public const string ActorNodeName = "Actor";
    public const string FormationNodeName = "Formation";
    public const string LvBuLightningFxNodeName = "LvBuLightningFx";
    public const string WeiYanBladeFxNodeName = "WeiYanBladeFx";
    public const string ZhaoYunSpearFxNodeName = "ZhaoYunSpearFx";

    // 可复用实战战斗 HUD 预制体（Components/UI/）。
    public const string CombatHudComponentScene = "res://Components/UI/CombatHud.tscn";

    // 通用兵团默认活动边界（未配置时默认兼容演武院场地尺寸）。
    public static readonly Vector4 DefaultSoldierArenaBounds = new(
        -CourtyardBuildSettings.GroundSize.X * CharacterDefaults.Half,
        CourtyardBuildSettings.GroundSize.X * CharacterDefaults.Half,
        -CourtyardBuildSettings.GroundSize.Z * CharacterDefaults.Half,
        CourtyardBuildSettings.GroundSize.Z * CharacterDefaults.Half);

    // 开放野外场景召马时的环向屏外起跑方向偏移（相对召唤者位置）。
    public static readonly Vector2[] OpenFieldCallOffsets =
    {
        new(-22f, 6f), new(22f, 6f), new(-20f, -10f), new(20f, -10f), new(0f, 22f), new(0f, -22f)
    };
}
