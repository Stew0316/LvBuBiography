# 可复用场景组件库（`Components/`）

本目录专门存放「跨场景开箱即用」的预制体组件（`.tscn`）与轻量装配外框脚本；底层通用逻辑保留在 `Scripts/`，静态配置与着色器保留在 `Config/`，不破坏现有分层与资源 UID。

## 目录清单

### 1. `Generals/` — 武将预制体组件

一将一预制体，内置 `CharacterActor`、专属特效与通用六将性格 AI。

| 文件 | 说明 |
| --- | --- |
| `GeneralUnit.cs` | 通用武将装配外框（支持 `Player` / `Ai` / `Idle` 切换，自动绑定专属刀光/枪芒/雷电与事件转发） |
| `LvBu.tscn` | 吕布完整组件（含雷霆斩、震天戟、武神降临与专属雷电刀光） |
| `WeiYan.tscn` | 魏延完整组件（含回身斩、裂地斩、狂狼破阵、残血狂暴与刀气特效） |
| `ZhaoYun.tscn` | 赵云完整组件（含银龙破阵、回风扫月、盘龙卷云、百鸟朝凤与龙胆枪芒） |

> 扩展新武将（如关羽、张飞、刘备、典韦）时：只需新增对应 `Config/Characters/*.tres` 并复制一份 `.tscn` 指向新配置即可。

### 2. `Soldiers/` — 兵团可复用组件

已解除演武院边界与原点写死。

| 文件 | 说明 |
| --- | --- |
| `SoldierSquad.tscn` | 独立兵团预制体（拖入任意新关卡，设定 `ArenaBounds` 与布阵原点即可刷出刀盾/枪兵/弓手/骑兵混合编队） |
| `SoldierSquad.cs` | 暴露 `ArenaBounds`、`BindTarget`、`SetArmyBattle`、`ResetSquad`、`Advance` |

### 3. `Mounts/` — 坐骑可复用组件

已解除演武院南门与矮石坎写死。

| 文件 | 说明 |
| --- | --- |
| `MountUnit.tscn` | 通用坐骑预制体（可在 Inspector 切换赤兔/绝影/的卢/爪黄飞电/照夜玉狮子/普通马/重骑战马 `.tres`） |

- 野外新关卡调用 `mount.ConfigureCallArea(HorseCallAreaConfig.CreateOpenField(heightSampler))` 即可按地形起伏自由召马。

### 4. `Environment/` — 环境、天气与机关组件

已与演武院完全解耦。

| 文件 | 说明 |
| --- | --- |
| `BattlefieldEnvironment.tscn` | 环境总控（`EnvironmentDirector`）：传入 `EnvironmentSceneConfig` 即可一键启用昼夜、四生态地形、四天气（含密度参数）、方案 A 战争阴影与棉花糖云雾 |
| `WeatherSystem.tscn` | 纯世界空间雨/雪天气粒子（`WeatherFx`）：调用 `Configure(heightSampler)` 即可独立挂到任意场景 |
| `FieldBrazier.tscn` | 照明火盆（实现 `IVisionLightSource`，自动照亮战争阴影与破雾） |
| `ExplosiveOilBarrel.tscn` | 可引爆火油桶（实现 `IVisionLightSource`，受击爆燃 + 持续火域 + 破雾） |
| `DestructibleBarricade.tscn` | 可破坏木制拒马（受重击、技能或冲撞破拆） |

## 新关卡接入示例

适用于虎牢关、雪原古道、大漠驿站等任意新场景：

```csharp
var env = GD.Load<PackedScene>(ComponentSettings.BattlefieldEnvironmentScene).Instantiate<EnvironmentDirector>();
AddChild(env);
env.Initialize(myLevelConfig, stageRoot, camera);

var lvBu = GD.Load<PackedScene>(ComponentSettings.LvBuComponentScene).Instantiate<GeneralUnit>();
var zhaoYun = GD.Load<PackedScene>(ComponentSettings.ZhaoYunComponentScene).Instantiate<GeneralUnit>();
AddChild(lvBu);
AddChild(zhaoYun);

var squad = GD.Load<PackedScene>(ComponentSettings.SoldierSquadComponentScene).Instantiate<SoldierSquad>();
squad.ArenaBounds = new Vector4(-45f, 45f, -35f, 35f);
AddChild(squad);
squad.BindTarget(lvBu.Actor);

var horse = GD.Load<PackedScene>(ComponentSettings.MountUnitComponentScene).Instantiate<HorseMount>();
AddChild(horse);
horse.ConfigureCallArea(HorseCallAreaConfig.CreateOpenField(myHeightSampler));
```
