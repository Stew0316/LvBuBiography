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

### 5. `UI/` — PC 端游实战战斗 HUD 组件

完全场景无关，通过 `CombatHudContext` 委托桥接即可直接复用到任意关卡。

| 文件 | 说明 |
| --- | --- |
| `CombatHud.tscn` / `CombatHud.cs` | 战斗 HUD 总装组件：装配左上武将、左下八角小地图、中下操作台、右上菜单与连击 |
| `CombatHudContext.cs` | 场景无关数据桥接上下文与 `QuickItemState` 快捷消耗品状态机 |
| `HeroStatusWidget.cs` | 左上角古铜破框头像（吕布双雉鸡翎破框而出）+ 等级徽章 + 红血条 + 金架势条 + 战意菱形点 |
| `BattleMinimapWidget.cs` | 左下角古风青铜回纹八角小地图（顶沿按城池太守府中心实时显示八方位如 `并州 - 西南侧`、地形等高线、方案 A 战争阴影、火盆与敌我标点） |
| `ActionBarWidget.cs` | 中下方操作台组件（赤焰龙髓炉 + 物品槽 + 「漢」字战旗 + 多技能槽 + 破框武神大圆印） |
| `TopRightMenuWidget.cs` | 右上角横排三块古铜汉漆匾额（`行囊 O` · `成长 I` · `系统 Esc`，无下拉）+ 居中 War3 风格「军帐系统」弹窗 + 水墨飞白连击/击破 |
| `ProgressionModalWidget.cs` | 独立可复用武将成长弹窗（七维属性总览、战前 Q 绝技切换、技能树/装备/名将领悟三页签与顶部成长提示条，支持关闭演武调试按钮） |
| `EventBannerWidget.cs` | 通用浮层战报与事件提示横幅（支持自动淡入淡出、多语言回调动态重译，可用于增援播报、升级领悟提示与城池事件） |

### 6. `Camera/` — 通用战斗镜头组件

| 文件 | 说明 |
| --- | --- |
| `BattleCameraRig.cs` | 正交俯视角战斗镜头（偏航/俯仰/缩放、重击纵震、破防/拼刀/大招横震、相机相对水平移动方向投影） |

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
