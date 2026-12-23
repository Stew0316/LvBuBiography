# 配置目录说明（`Config/`）

按功能归类；游戏参数、制作参数、验证参数与本机路径分别维护。

## 目录结构

### `Characters/` — 角色运行配置

- `CharacterDefaults.cs`：共用移动、碰撞、动画和骨骼挂点默认值
- `CharacterAppearance.cs`：身体/服装装配约定与换装界面文案
- `CharacterCombat.cs`：连击动作库与普攻入口约定
- `LvBuClassicModel.cs`：原版吕布的模型、骨骼和动作信息
- `LvBu.tres`：战甲版角色入口
- `LvBuHanFarmer.tres`：农家版角色入口
- `Skins/`：服装资源、身体遮挡部位
- `Skills/`：动作速度、刀光区间、出手时点、雷电开关
  - `WeiYanTurnSlash.tres`：魏延回身斩：伤害、冷却、命中范围与动作时点
- `WeiYanSkillSettings.cs`：魏延回身斩的技能标识、按键和按钮文案

### `Combat/` — 战斗规则与 AI

- `WeiYanAiSettings.cs`：回身斩触发角度、反应时间、刀气距离和技能后停顿

### `Mounts/` — 坐骑模型与场景摆放

- `ChestnutHorse.tscn`：演武院枣红马：位置、模型引用与可移动坐骑碰撞体
- `Profiles/*.tres`：每匹名驹、普通马、重骑战马各自的速度、转向、耐力、冲撞力与稳定性
- `HorseProfileSettings.cs`：可选坐骑列表、耐力恢复延时、解除疲劳比例与耐力条
- `CavalrySettings.cs`：`F4` 骑兵对练、双方起点、魏延骑姿、接敌距离、横斩和重劈动作
- `RidingSettings.cs`：`G` 上下马、步态切换门槛、站立动作、马鞍挂点、骑姿、下马空间与界面文案
- `MountTransitionSettings.cs`：上下马时长、跨腿轨迹、脚掌/马镫/左手接触点、空间检查和骑乘披风接缝
- `MountedAttackSettings.cs`：马上三连斩、左右双扫与收招动作、命中窗口
- `MountedSkillSettings.cs`：马上突刺、雷击、武神爆气与终结的坐姿动作、突进距离及按钮文案
- `MountedCombatSettings.cs`：骑乘受击减速、重击硬直与击退、硬直保护、战败姿势和对练提示
- `MountedImpactSettings.cs`：马匹正面冲撞的方向、推挤、伤害、击退、硬直、怒气和重复命中限制
- `MountedFallSettings.cs`：击退参考稳定性、落点范围、飞行轨迹、倒地与起身骨架动作
- `HorseCallSettings.cs`：召马用时、镜头外进场位置、转向、制动、绕行与停靠间距
- `HorseCallAreaConfig.cs`：可复用的召马场地配置（演武院默认跨石坎配置 / 开放野外场景自由召马配置）
- `HorseRunSettings.cs`：共用步态名称与标签样式；旧 `HorseRunPreview` 单独预览脚本保留三秒轮播参数

### `ArtPipeline/Horse/` — 马匹制作参数

- `HorseGeneration.json`：本地混元形体生成入口、参考图、精度与种子
- `HorseBuild.json`：减面、比例、参考图对齐、UV 贴图烘焙与多角度检查
- `HorseGallop.json`：四足骨架、蒙皮分区、关节限位、后腿膝/飞节联动及四拍疾驰基础参数
- `HorseRiding.json`：从原马模型分离下方镫环，抬高后绑定 `Body`；保留鞍布与三种步态
- `HorseGaits.json`：慢步、对角小跑、疾驰的独立周期、落蹄相位、抬蹄和躯干运动

#### 坐骑骑乘与动作说明

- 演武院的坐骑沿用枣红马模型，保持 `0.85` 缩放。步战模式开场与 `R` 复位后马在场外等待召唤，隐藏模型并关闭碰撞。停稳时颈部、头部和尾部轻微摆动，四蹄保持落地。
- 步战时按 `G` 召马，靠近后再按 `G` 或点击上马。`WASD`/方向键默认小跑，按住 `Ctrl` 慢步、`Shift` 疾驰，松开移动键制动至站立。`P` 暂停、慢放同时作用于人马，`R` 复位并下马。
- `HorseMount` 负责移动与步态，`CharacterActor.Riding` 使用原骨架调整跨坐/左手/披风，并随 `Body` 骨骼上的马鞍位置和倾斜同步；原步战动作保持独立。
- 上马约 1.05 秒：短蓄力、蹬地翻身、扶鞍跨腿、压身落座；下马约 0.95 秒，独立的翻腿离鞍、加速下落和屈膝缓冲，移动中先制动。支持马身两侧，动作期间锁定骑行和重复交互，`P` 暂停、慢放和 `R` 复位均同步。
- 上下马先检查地面、落点与身体路径。下马过程中落点或路径被新障碍挡住时返回马鞍。骑乘时 `F3` 仍可开关魏延对练，闪避、喝葫芦及切换武将在下马后恢复。
- 马上 `J` / 左键自动选侧三连斩、`C` / 右键左右双扫；`E` 破阵突刺、`Q` / `K` 雷击、`F` 武神爆气 / 终结。技能保持坐姿与脚蹬接触，雷击、武神可在骑行中释放；突刺沿出手方向前冲，马匹碰撞体负责阻挡。
- 马上技能沿用步战资源的伤害、命中阶段和冷却，上下马共享冷却；武神消耗怒气并持续计时，下马保留剩余时间。技能释放及收招期间不能下马或追加普攻，结束后恢复骑姿。
- 马上技能验证 `--validate-mounted-skills` / `--capture-mounted-skills`；验证脚本、日志、报告与预览位于 `Build/Validation` 和 `Build/Mount/Skills`。
- 两脚通过原骨架 IK 对齐抬高的马镫，左手固定于扶鞍位置，接触点随马身骨骼与步态同步。骑乘期间分开战甲/披风中与腿部粘连的少量三角面，避免跨腿拉尖；下马恢复原服装网格。
- 站立动作在运行时由原始骨骼静止姿势生成，完整覆盖腿部轨道以消除上一种步态残留；步态播放速度根据着地阶段的步幅和实际位移计算，撞墙后停止踏步。
- 上下马验证 `--validate-mount-transitions` / `--capture-mount-transitions`，当前翻身版报告和动作预览在 `Build/Mount/Vault`；之前版本保留在 `Build/Mount/Transitions`。
- 骑乘验证 `--validate-riding` / `--capture-riding`；代码在 `Build/Validation/LvBu3DPreview.RidingValidation.cs`，日志、截图与报告在 `Build/Mount`。
- 运行资产位于 `Resource/Mounts/ChestnutHorse`；制作脚本、Blender 源文件、报告和截图位于 `Build/Horse` 与 `Build/Tools`。

### `Scenes/` — 场景、镜头和演示界面

- `Courtyard/` — 当前演武院
  - `LvBuCourtyard.cs`：场景路径、镜头、灯光、自动演示与界面
  - `CourtyardBuildSettings.cs`：场景生成器的灯光、材质、尺寸、布局与随机种子
  - `CourtyardGrain.gdshader`：场景表面颗粒与粗糙度
  - `CourtyardFlag.gdshader`：旗帜摆动与配色
  - `LvBuCourtyard.tscn`：演武院环境资源
  - `LvBuCourtyardPreview.tscn`：战甲版编辑器预览配置
  - `LvBuFarmerPreview.tscn`：农家版演示入口配置与持刀文案
- `Arena/LvBuDemo.cs`：保留的旧圆形演武台配置
- 旧圆形演武台属于历史版本，其 `Resource/Models` 资产仍受原有 `.gdignore` 忽略。
- 当前可运行入口是 `Scene/LvBu3DPreview.tscn` 与 `Scene/LvBuFarmerPreview.tscn`。

### `Effects/` — 多个角色、场景共用的特效

- `LightningSlashSettings.cs`：雷电颜色、刀光、火花、落点光圈和闪光
- `BladeWaveSettings.cs`：刀气参数与发光乘色 `EmissionTint`
- `MartialSkillFxSettings.cs`：横扫、突刺特效参数与发光乘色 `EmissionTint`
- `WarGodAuraSettings.cs`：武神特效参数与发光乘色 `EmissionTint`
- `WeiYanTurnSlashFxSettings.cs`：回身斩环形刀光与收束闪光

### `ArtPipeline/LvBu/` — 吕布的模型制作参数

- `Body/` — 原始模型处理、骨架定义、身体与战甲拆分
  - `LvBuHandBinding.json`：左手手指表面归属、戟杆分离及手腕接缝绑定
  - `LvBuRun.json`：跑步循环的触地、抬脚、前倾、摆臂与导出配置
  - `LvBuCombo.json`：单手斜劈、单手横砍、单手直刺、双手重劈的握点、轨迹和重心
- `Head/` — 头部生成、雕刻、上色、检查与对照方案
  - `LvBuHeadgearPlacement.json`：飘带侧移、冠顶弧面补齐及细金边的形状与材质配置
- `HanFarmer/` — 农家模型生成、服装处理、朴刀及持刀动作
  - `LvBuFarmerGeneration.json`：本地混元生成参数
  - `LvBuFarmerBuild.json`：农家模型比例、上色、部件与动作适配
  - `LvBuFarmerPudao.json`：朴刀尺寸、材质、握持位置与挥刀轨迹

### `Validation/` — 验证输入、阈值和截图参数

- `WeiYanSkillsValidationSettings.cs`：回身斩、AI 选择和输入界面的验证与截图参数
- `BattleValidationSettings.cs`：战斗、碰撞间距和防推挤验证；预期值独立于运行参数
- `ConfigExtractionValidation.json`：场景生成参数抽取前后的节点与资源快照核对
- `LvBuCourtyardValidation.cs`：当前演武院
- `LvBuModularValidation.cs`：身体/战甲穿脱
- `LvBuFarmerValidation.cs`：农家版与朴刀
- `LvBuRunValidation.cs`：跑步切换、循环连续性和动作截图
- `LvBuComboValidation.cs`：四段循环、输入缓存、单/双手握点与动作预览
- `LvBuArenaValidation.cs`：旧圆形演武台
- 检查程序放在 `Build/Validation`，报告和截图也放在 `Build`。

### `Tools/` — 本机制作与启动环境

- `LvBuLocalTools.json`：Godot、Blender 路径，启动入口和日志位置

---

## 常见调整入口

- **角色移动速度**：`Characters/LvBu.tres` 或 `Characters/LvBuHanFarmer.tres`
- **待机持戟外展**：`Characters/LvBu.tres` 的 `IdleWeaponArmOutwardDegrees`（当前 50°）；`CharacterIdlePose.cs` 控制持戟臂骨骼及起手、收招过渡区间。仅调整实例动作，出手阶段保持原姿势；`Build/LvBu/IdlePose` 保存前后预览与 `--capture-idle` 检查结果。
- **胸甲与持戟臂连接**：`ArtPipeline/LvBu/Body/LvBuArmorBinding.json`；`Build/Tools/repair_lvbu_armor.py` 分离原网格粘连的腋下区域、补齐内侧表面，并清除胸甲上的手臂权重。模块化模型重新生成时也会应用；原始备份、可编辑源文件、报告和前后预览在 `Build/LvBu/ArmorBinding`。
- **右手持戟**：`Characters/LvBu.tres` 的 `UseRightHand`；`CharacterHandedPose.cs` 配置双手握点、肘部朝向和重击辅助握杆时段。按角色实际臂长适配整套动作，武器骨骼改为右掌的子骨骼，模型外观和左右装饰保留原位；戟的网格只绑定 `Weapon`，避免换手拉长。右手版预览与日志在 `Build/LvBu/RightHand`。
- **左手手指**：`ArtPipeline/LvBu/Body/LvBuHandBinding.json`；`Build/Tools/repair_lvbu_hands.py` 将误分入戟模型的原始手指表面归回左手，清除手心内的杆身并补齐独立戟杆，统一手背与手腕接缝权重。`palm_fill` 补齐原先被戟杆占据的手心内部，`cuff_finish` 收拢手指下方过长的袖口尖角。`CharacterHandedPose.cs` 的 `FreeHandRollDegrees` 与 `FreeForearmTwistShare` 控制空闲手掌朝向和前臂分担的扭转；重击辅助握杆保留原握点。制作源、备份、近景与检查结果在 `Build/LvBu/Hands`，模块化模型重新生成时自动应用修复。
- **行走动作幅度**：同一角色配置的 `WalkArmAmplitude`（摆臂）、`WalkLegAmplitude`（迈腿/抬脚）、`WalkBobAmplitude`（身体起伏）；步频随速度和步幅同步调整。
- **跑步动作**：角色配置的 `RunActions` 引用独立 `Run` 动作库，`Shift` 切换；`SourceRunSpeed` 为制作步幅对应的速度，`RunMultiplier` 控制实际奔跑速度。
- **跑步制作**：`ArtPipeline/LvBu/Body/LvBuRun.json`；`Build/Tools/export_run_rest.gd` 导出目标骨架，Blender 运行 `Build/Tools/build_lvbu_run.py` 生成动作。可编辑源文件与验证截图在 `Build/LvBu/Run`。
- **跑步双脚横向间距**：`LvBuRun.json` 的 `foot_spacing_scale`，当前为原间距的 70%；仅调整跑步，步行保持原宽度。
- **头冠飘带位置**：`ArtPipeline/LvBu/Head/LvBuHeadgearPlacement.json`；`Build/Tools/place_lvbu_headgear.py` 从原始拆分模型切出左手侧完整飘带后整体平移，重新导出 `Headgear.glb`。另一侧飘带保留原位；原切口封闭。整套模型重新生成时也会应用该配置，近景与制作文件在 `Build/LvBu/HeadgearPlacement`。
- **冠顶收边**：同一配置的 `crown_top` 控制浅弧面高度、轮廓及细金边材质；`Build/Tools/finish_lvbu_crown_top.py` 只在冠顶切口补面，不还原或移动飘带。修改前备份、导入日志和游戏预览放在 `Build/LvBu/CrownTop`。
- **技能动作速度和雷电时点**：`Characters/Skills/`
- **四段普攻**：`LvBu.tres` 的 `CombatActions` 与 `BasicCombo`；连续按 `J` / 左键依次斜劈、横砍、直刺、双手重劈，第四击后回到第一击。动作中允许预存一次下一击；`R` 复位或使用雷霆斩重置序号。
- **普攻制作**：`ArtPipeline/LvBu/Body/LvBuCombo.json`；`Build/Tools/build_lvbu_combo.py` 使用 Blender 烘焙独立 `ClassicCombo.tres`。前三击副手保持空手，重击由副手搭杆并保持固定握距。源文件、报告、预览均在 `Build/LvBu/Combo`；`--capture-combo` 运行游戏内验证。
- **雷电和刀光的外观**：`Effects/LightningSlashSettings.cs`
- **演武院视角和演示节奏**：`Scenes/Courtyard/LvBuCourtyard.cs`
- **农家版朴刀造型和握刀姿势**：`ArtPipeline/LvBu/HanFarmer/LvBuFarmerPudao.json`
- **本机 Godot、Blender 安装位置**：`Tools/LvBuLocalTools.json`

---

## 维护约定

- 根目录 `Config` 只管理主项目配置。`BaseSource`、`addons` 等子模块的静态值和配置保留在各自子模块内，不为了主项目配置抽取而修改子模块，也不让子模块依赖主项目 `Config`。
- 新增配置先归入对应功能目录；根目录只放目录说明。
- 角色、皮肤与技能继续使用 `.tres`；场景配置使用 `.tscn`；制作参数使用 `.json`。
- 现有配置值未因这次归类调整。战甲版和农家版仍是两个独立模型。
- 制作脚本统一按项目根目录解析配置里的相对路径，不按 JSON 所在目录解析。
- 移动资源时同步更新引用，并将已有的 `.uid` 一起移动，避免 Godot 资源身份改变。
- 历史头部方案保留在 `Head`；`Build/LvBu/Archive` 中的历史快照维持原样，不作为当前入口。
- 制作脚本、检查脚本、日志、截图和迁移记录归 `Build`；不放到 `Config`。

---

## 静态值维护补充

- **魏延回身斩**：切换魏延后按 `C`，无额外冷却、30 点伤害、2.7 米环形范围。蓄势时只播放起手动作，不显示地面范围提示；转身结束时统一判定一次命中，可在前摇期间离开范围躲避；命中不穿墙。
- **魏延 AI**：感知范围内每次进入背后立即请求一次回身斩，不再等待观察时间或额外冷却；停留背后不连续重复。正在攻击或收招时完成当前动作再响应。正面在满怒且大招决策间隔结束时优先狂狼破阵；其余时间优先可用的裂地斩，冷却时接三段普攻，中距离使用拖刀刀气。
- **回身斩动作制作**：`ArtPipeline/WeiYan/WeiYanTurnSlash.json`；`Build/Tools/build_weiyan_turn_slash.gd` 重采样现有横扫动作并叠加骨盆一周旋转，输出 `Resource/Animations/WeiYanSkills.tres`。使用原模型骨架与左手持刀绑定，不重建模型。
- **回身斩验证**：`--validate-weiyan-skills`；游戏内截图：`--capture-weiyan-skills`。报告、日志和起手/转身/命中截图保存在 `Build/WeiYan/TurnSlash`。
- **场景生成器**：`Build/Tools/LvBuCourtyardBaker*.cs` 从 `CourtyardBuildSettings.cs` 和对应着色器读取参数；已保存场景仍由 `LvBuCourtyard.tscn` 承载。调整生成参数后需重新生成场景才会改变保存的资源。
- **朴刀参数**：缠绕接缝比例、半径倍率与手臂伸展限制位于 `ArtPipeline/LvBu/HanFarmer/LvBuFarmerPudao.json` 的 `wrap_seam_pitch_ratio`、`wrap_seam_radius_multiplier`、`ik_reach_ratio`。
- **魏延预览视角**：模型预览角度位于 `ArtPipeline/WeiYan/WeiYanBuild.json` 的 `render.views`；战斗预览镜头位于 `WeiYanCombat.json` 的 `review_camera_scale_multiplier`、`review_camera_direction`。
- **静态值抽取记录**：原文件、迁移脚本及验证结果保存在 `Build/ConfigExtraction` 和 `Build/Tools`；数组下标、循环递增、归一化边界与数学公式结构常数保留在算法中。

---

## 功能模块与阶段说明

### 战斗反馈与蓄力裂地斩

- **裂地斩**：`Characters/Skills/WeiYanGroundCleave.tres`；切换魏延后按 `E`，58 点伤害、9 秒冷却、3.6 米/65 度前方扇形。总动作 2.55 秒，1.428 秒落刀，约 1.12 秒收招；起手后朝向锁定，蓄力中后段抗打断，起手与收招可被重击打断。
- **裂地斩动作**：`ArtPipeline/WeiYan/WeiYanGroundCleave.json`；`Build/Tools/build_weiyan_ground_cleave.gd` 重采样现有双手重劈并保留原握持、模型与回身斩动作。两份动作生成器均保留同一动作库内的其他技能。
- **裂地表现**：预警、裂纹、尘土、刀弧位于 `Effects/WeiYanGroundCleaveSettings.cs`；参考 `effect/src/fx/impacts/ground-slam.js` 和 `melee/heavy-cleave.js`。
- **第一批受击反馈**：`Combat/HitFeedbackSettings.cs` 与 `Effects/HitFlash.gdshader`；普通命中 35 毫秒停顿、重击 75 毫秒，重击可打断时产生 0.32 秒硬直与 0.45 米击退，结束后有短暂抗连续硬直。轻击不打断，霸体照常扣血并显示反馈。范围命中的停顿/镜头取最大值，不按目标数相加。
- 真实命中统一传递 `DamageInfo`；刀波也触发接触火星、命中声、身体短闪和方向性上身受挫，远程命中不冻结施法者。独立闪光蒙皮层保留战神及换装材质。
- 原创合成命中/蓄力/落地音效：`Audio/CombatAudio.json`；生成器 `Build/Tools/generate_combat_audio.py`，运行资源位于 `Resource/Audio/Combat`。
- 验证：`--validate-combat-feedback`；截图：`--capture-combat-feedback`；报告和截图在 `Build/CombatFeedback`。回归检查包含魏延回身斩、基础战斗、吕布技能与战神状态。

### 魏延大招：狂狼破阵

- **玩法时序**：`Characters/WeiYanUltimateSettings.cs`；0.6 秒压刀蓄势，随后冲阵横斩、追身斩、交叉刀气，命中时点为 0.6～0.88 / 1.12 / 1.68 秒（不含命中停顿）。总动作 3.08 秒，终式后约 1.4 秒收招。前三阶段抗打断但照常受伤，收招可被重击打断。
- **伤害与霸体**：`Characters/Skills/WeiYanWolfRush.tres`；总伤害 120，按 25% / 25% / 50% 分为 30、30、60。首刀命中后锁住受击者的移动和技能，保持受挫姿态，前两刀不击退，第三刀击退 0.9 米。目标死亡、施法者死亡或复位会解除连段束缚；落空后保持原方向，不重新追踪。末段刀气不重复伤害已经吃到终式的目标，碰墙停止。
- **怒气与输入**：`WeiYan.tres` 的 `UltimateSkill` 指向狂狼破阵。`F2` 切换魏延后按 `F` 释放，消耗 100 怒气；`R` 复位并回满双方怒气。大招命中不返还自身怒气。AI 在正面 5.2 米以内、视线可达且满怒时尝试，开局至少等待 8 秒，两次决策间隔至少 18 秒；不打断正在执行的动作或三段普攻，背后回身斩仍优先。
- **动作制作**：`ArtPipeline/WeiYan/WeiYanWolfRush.json`；`Build/Tools/build_weiyan_wolf_rush.gd` 组合原有横扫与斜劈，保留左手持刀和共享动作库中的回身斩、裂地斩。
- **外观**：`Effects/WeiYanUltimateFxSettings.cs`；墨绿刀弧、青白刀锋、两次短暂的黑色身体残影，最后交叉刀气前行。参考 `effect/src/fx/moves/dash-strike.js` 和 `melee/double-slash.js`。音效参数在 `Audio/CombatAudio.json`。
- 验证：`--validate-wolf-ultimate`；实际渲染截图：`--capture-wolf-ultimate`；验证代码、制作脚本、日志、报告和截图保存在 `Build/WeiYan/WolfRush`、`Build/Validation`、`Build/Tools`。

### 空格短闪避

- **玩法入口**：`Characters/DodgeSettings.cs`。`WASD` / 方向键 + 空格沿当前移动方向短滑步，方向与镜头一致；只按空格沿当前面朝方向后撤，闪避过程中不自动转身。位移 2.4 米、移动段 0.3 秒、总动作 0.4 秒，开始后的 0.14 秒免疫攻击伤害，冷却从触发时计 0.5 秒。撞墙或碰到角色会停止位移，不能穿过碰撞体。
- **动作规则**：持戟压低重心、方向性身体倾斜和脚步，使用现有骨架与腿部 IK，保留角色武器握持。闪避不能取消正在执行的攻击、技能、受击硬直或魏延大招束缚；闪避结束即可正常移动或攻击。成功闪避没有额外伤害倍率，反击机会来自对方的收招。
- **输入与界面**：空格从原技能快捷键中移除，`Q` / `K` 保留原技能；面板增加闪避按钮和冷却显示。切换魏延手动控制时同样可以闪避；此次不为魏延 AI 增加自动闪避。农家版预览也沿用共用角色控制。
- **外观**：`Effects/DodgeFxSettings.cs`，包含轻量地面尘土、短风线和一次淡色残影；参考 `effect/src/fx/moves/dash-strike.js`。音效参数在 `Audio/CombatAudio.json`，生成资源为 `Resource/Audio/Combat/DodgeStep.wav`。
- 验证：`--validate-dodge`；渲染截图：`--capture-dodge`。代码位于 `Build/Validation/LvBu3DPreview.DodgeValidation.cs`，报告、日志和截图位于 `Build/Dodge`。检查包含移动/无敌窗口/冷却、不同物理帧率与慢放、墙与角色碰撞、暂停复位、按键迁移、攻击限制、魏延大招连段。

### 马上普攻

- 吕布骑乘时，`J` / 鼠标左键发动三连斩。每一段起手时按马头朝向判断左右，选择 5.5 米内最近的可攻击敌人，忽略墙后的目标、倒地者和空马。没有敌人时可以对木桩练习。无目标或目标正好在中线上时，第一刀默认朝右，后续沿用上一刀方向。挥击途中不换边，也不改变马匹朝向。
- `Mounts/MountedAttackSettings.cs` 配置选侧距离、左右动作与换边过渡。三段动作分别为 0.46 / 0.36 / 0.60 秒，伤害 20 / 20 / 32。连按时从上一刀结束姿势直接接下一刀，只有停止连按或三段结束才进入 0.26 秒归位。每次最多缓存下一次输入，命中停顿期间也接受缓存。
- `C` / 鼠标右键为独立的马上强攻击：左右双扫，总动作 1.12 秒后归位，每侧 34 点伤害；可单独发动，也可在一段普攻中缓存，在该段完成后接强攻。强攻不被普攻输入打断。下马后 `C` 恢复原来的横扫千军。骑行过程中均可攻击，上下马与攻击互斥。
- 手臂与转腰、探身、侧倾姿势叠加到骑乘姿势上，双脚保持马镫接触；左手随发力短暂离开扶缰点，归位后重新扶缰。右手与武器保留现有绑定。握持轨迹以骨盆为原点、骑手右/上/前方向定义，单位为世界米。动作端点、时间、伤害与攻击窗口均在上述配置中调整。
- 判定沿实际戟刃连续扫掠，起手和收招不造成伤害，每段对同一目标只结算一次，保留墙体遮挡和原有命中声音/火星/闪光。命中停顿只作用于骑手动作时钟，马匹继续受移动输入控制。
- 使用 `--validate-mounted-attacks` 验证，`--capture-mounted-attacks` 录制。检查代码位于 `Build/Validation/LvBu3DPreview.MountedAttackValidation.cs`，报告、日志、关键帧与预览位于 `Build/Mount/Attacks/ThreeHit`。

### 骑乘受击与魏延反击

- 上马保留 `F3` 对练开关和魏延当前的出招节奏。魏延会追击骑手，按距离选择普攻、裂地斩或刀气，近身绕到他背后可触发回身斩。可在命中前骑出范围。狂狼破阵首刀命中会暂时锁住人马，末段解除压制并尝试将骑手打落，交叉刀气对同一目标不再重复结算。
- 马匹载人时用马身碰撞体判定命中，伤害、怒气、受击反馈和战败归骑手。空马不受伤。轻击使上身受挫、短暂顿帧并保留 85% 骑速，当前动作随后继续。
- 普通重击可打断马上攻击、施法、突刺和下马前的制动，清空排队招式并保留已消耗的冷却。硬直 0.42 秒，赤兔在前 0.30 秒内后移最多 0.55 米，其他坐骑按稳定性换算，遇障碍受阻。硬直结束后 0.75 秒内或武神霸体期间仍扣血，普通重击不会再次打断。战败后马匹停下，按 `R` 复位。
- 使用 `--validate-mounted-combat` 验证，`--capture-mounted-combat` 录制。检查代码位于 `Build/Validation/LvBu3DPreview.MountedCombatValidation.cs`，报告、日志、截图与预览位于 `Build/Mount/Combat`。

### 骑马冲撞

- 按 `G` 上马，朝敌人骑行。慢步接触只会受阻。小跑时马头接触会把步行的对方推向较近的一侧，移动 0.28 至 0.60 米，不扣血也不打断动作。按住 `Shift` 和方向键助跑，达到疾驰速度后正面撞上敌人才会造成伤害。
- 按接触前的速度结算。`RidingSettings.cs` 中小跑和疾驰的门槛分别为每秒 1.8 米和 4 米。以赤兔为例，疾驰从每秒 4 米到 6.5 米，伤害从 12 增至 30，击退从 1.7 米增至 2.2 米，硬直从 0.34 秒增至 0.52 秒。遇墙受阻，闪避无敌和霸体沿用步战规则。冲撞命中可获得 4 点怒气，武神期间遵循原有怒气规则。
- 一次接触只处理同一敌人一次，持续顶住或换挡不会追加伤害。马匹从接触点移动至少 1.4 米且与敌人身体间距超过 0.55 米后，才允许重新冲撞该目标。空马、上下马、下马前制动和受击击退不触发冲撞。木桩与墙仍会挡马。
- 冲撞和马上招式分别结算。`J` 三连斩每段就近选侧，`C` 双扫仍覆盖左右。雷击或破阵突刺与冲撞可以在同一趟中分别命中。扬尘参数在 `Effects/HorseImpactDustSettings.cs`，命中反馈沿用 `Combat/HitFeedbackSettings.cs`。
- 使用 `--validate-mounted-impact` 验证，`--capture-mounted-impact` 实录。检查代码位于 `Build/Validation/LvBu3DPreview.MountedImpactValidation.cs`，报告与预览位于 `Build/Mount/Impact`。

### 重击落马与起身

- 在演武院按 `G` 上马，开启 `F3` 对练，在魏延正面约 2.4 米处等待蓄力裂地斩。坐稳后或下马制动时，单次可打断的重击达到坐骑的稳定性数值（赤兔为 50 点）就会尝试打落骑手。裂地斩为 58 点，狂狼破阵终式为 60 点，回身斩为 30 点。霸体能防止非致命落马，致命一击不受伤害门槛和霸体限制。
- 落点优先顺着受击方向选取，同时检查地面、路径和躺倒所需的空间。遇到障碍会改选其他方向。非致命受击时，所有候选点受阻则保留原有的马上受击处理，上下马翻身时沿用原动作。
- 落马时空马停在原处，骑手离鞍 0.66 秒、倒地 0.52 秒、起身 0.84 秒。包括重击停顿在内约 2.1 秒。期间不会重复受伤或接受操作，技能冷却继续计时。起身后可步战，也可在马旁按 `G` 重新上马。魏延会绕过挡路的空马。吕布和魏延战败后均不会起身，随时可按 `R` 复位。
- 使用 `--validate-mounted-fall` 验证，`--capture-mounted-fall` 实录。检查代码位于 `Build/Validation/LvBu3DPreview.MountedFallValidation.cs`，报告与预览位于 `Build/Mount/Fall`。

### 吕布火焰燃尽与魏延冰雪消融

- 武将资源中的 `Defeat` 选择战败表现。`Characters/LvBu.tres` 使用 `Flame`（2），黑红火焰沿身体燃烧，装备逐渐焦黑碎裂，最后留下余烬。`Characters/WeiYan.tres` 使用 `Frost`（1），身体和装备迅速覆霜，随后逐渐化为冰晶。`None`（0）保留普通战败处理。
- 步战时从受到致命一击的姿势屈膝后倒。骑乘时优先落马，必要时使用可通行的下马点。四周完全封闭时在鞍上播放各自的战败效果，结束后留下空马。
- 倒地回弹结束后停留 0.15 秒，随后约 0.25 秒完成起火或覆霜。燃尽或消融阶段共 2.6 秒，余烬与冰晶自行飘散。倒地时停用角色碰撞。暂停、慢放和 `R` 复位会同步控制火光、粒子和角色材质。
- `Effects/DefeatSettings.cs` 配置倒地曲线、时长、火焰、余烬、冰晶与地面火光。`Effects/DefeatDissolve.gdshader` 控制角色表面和消失边界。`Effects/DefeatFlame.gdshader` 控制火舌、焰心与烟气。
- 使用 `--validate-defeat` 验证双人效果，`--capture-defeat` 录制。报告和实机预览位于 `Build/Combat/Defeat`。`--validate-frost` 保留原有普攻选侧与吕布倒地回归检查。检查脚本位于 `Build/Validation/LvBu3DPreview.MountedFallValidation.cs`。

### 召马与停靠

- 步战时按 `G` 或点击“召马”。首次召马根据当前镜头选择画面外的起跑点，从演武院正门跑入，目标用时 4 秒。马在吕布身侧约 1.65 米处停稳后，再按 `G` 翻身上马。下马或落马后，空马留在原处。吕布走远后按 `G`，马从停留位置跑来，近距离会提前到达。
- 召马期间吕布可以移动、攻击或迎向马匹。空马按吕布的新位置调整路线，不触发冲撞伤害。马到达后等待上马，不会一直跟随。受击硬直、倒地、起身等状态结束后才能上马。通路堵住时，请到空地再按 `G`。`P` 暂停与慢放同步影响召马，`R` 取消召马并复位。
- 使用 `--validate-horse-call` 验证，`--capture-horse-call` 录制。脚本位于 `Build/Validation/LvBu3DPreview.HorseCallValidation.cs`，报告与动图位于 `Build/Mount/Call`。

### 坐骑属性与选择

- 在演武院左上角分别为吕布和魏延选马。吕布在按 `G` 召马前选择，召马后可在步战按 `R` 复位再换马。
- 魏延默认骑普通马。对练前可将「魏延 · 普通马」切换为「魏延 · 绝影」，按 `F4` 入场。骑战按 `R` 重开会保留选择，按 `F4` 返回步战后可重新选择。
- `Characters/LvBu.tres` 和 `Characters/WeiYan.tres` 的 `DefaultMount` 分别指向赤兔、普通马。独立放置的 `ChestnutHorse.tscn` 默认使用普通马。
- 每份 `Mounts/Profiles/*.tres` 都可单独调参。增加坐骑时复制一份资源，修改文件名、`DisplayName` 和参数，再把路径加入 `HorseProfileSettings.Choices`。若需更换某个武将的默认马，修改该武将的 `DefaultMount` 引用。

| 文件名 | 名称 | 疾驰速度 | 耐力 | 冲撞力 | 稳定性 | 特长 |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| `RedHare.tres` | 赤兔 | 6.50 | 120 | 30 | 50 | 吕布默认，极速最高 |
| `JueYing.tres` | 绝影 | 6.05 | 150 | 24 | 44 | 连续疾驰最久 |
| `DiLu.tres` | 的卢 | 5.90 | 100 | 23 | 46 | 转向、制动最快 |
| `ZhuaHuangFeiDian.tres` | 爪黄飞电 | 6.30 | 95 | 25 | 40 | 起步加速最快 |
| `ZhaoYeYuShiZi.tres` | 照夜玉狮子 | 5.75 | 115 | 27 | 58 | 名驹中最稳 |
| `Ordinary.tres` | 普通马 | 5.15 | 72 | 18 | 32 | 普通骑兵通用 |
| `HeavyCavalry.tres` | 重骑战马 | 4.75 | 105 | 38 | 66 | 冲撞、稳定性最高，预留给重骑兵 |

- `WalkSpeed`、`TrotSpeed`、`GallopSpeed` 单位为米/秒，`Acceleration` 和 `Braking` 为米/秒²，`TurnSpeed` 为弧度/秒。三挡速度应落在 `RidingSettings` 的对应步态区间。
- `MaxStamina` 为耐力上限。按 `Shift` 疾驰且实际速度达到每秒 4 米后，每秒消耗 `StaminaCost`。停止消耗 0.8 秒后，每秒恢复 `StaminaRecovery`。耗尽后降为小跑，恢复到上限的 30% 才能再次疾驰。空马也能恢复。共用一份资源的马各自结算耐力。
- `ImpactPower` 为满速冲撞伤害，疾驰门槛处为其 40%，按接触速度插值并取整。击退距离随冲撞力增加，骑手所受击退距离按 `50 / Stability` 缩放。`Stability` 同时作为单次重击落马门槛，仍遵循硬直保护、霸体、致命伤和落点检查。

### 演武院骑兵对练

- 按 `F4` 让吕布和魏延直接骑马入场。全景镜头跟随两人中点，近看跟随吕布。骑战中暂时移除木桩并锁定操作吕布。`F3` 开关魏延 AI，`R` 以本轮选择重开骑战，再按 `F4` 恢复步战和木桩。
- 魏延默认骑普通马，远距离会追击、冲撞，近距离横斩，每第三次出手改用重劈。横斩伤害 22，重劈伤害 52。骑手承伤，空马不受伤。魏延被打落后起身切回步战。吕布起身后可步战，或按 `G` 召回自己的马、靠近后按 `G` 上马。
- 重骑战马已可在下拉框试骑，重骑兵兵种尚未加入。普通马和绝影各有独立的 `RidingModel`，双方骑乘均保留模型原色。没有设置 `RidingModel` 的配置使用原枣红马模型。
- `Ordinary.tres` 引用 `Resource/Mounts/Ordinary/OrdinaryRiding.glb`，使用栗棕毛色、素皮鞍和灰色鞍垫。魏延默认骑这匹马，属性仍由 `Ordinary.tres` 统一提供。
- `JueYing.tres` 引用 `Resource/Mounts/JueYing/JueYingRiding.glb`，使用黑色马身和绿色马具。
- 魏延的选马列表包含其默认坐骑，以及 `HorseProfileSettings.Choices` 中指定了 `RidingModel` 的坐骑。更换坐骑时模型和属性一同切换。
- 调试构建下，普通马用 `--validate-ordinary` 验证换马、步态与骑姿，用 `--capture-ordinary` 录制试骑。绝影对应 `--validate-jueying` 和 `--capture-jueying`。报告和预览分别位于 `Build/Horse/Ordinary` 和 `Build/Horse/JueYing`。
- 使用 `--validate-cavalry` 检查各匹马的实测速度、冲撞、落马、召马、耐力及双骑对战；`--capture-cavalry` 录制。脚本位于 `Build/Validation/LvBu3DPreview.CavalryValidation.cs`，报告、截图与预览位于 `Build/Mount/Cavalry`。

### 演武院群战

- `Scene/LvBu3DPreview.tscn` 默认由吕布面对 6 名刀盾兵、4 名枪兵、4 名弓箭手和 2 名骑兵。魏延在场边待命，按 `F3` 可让他参战。`F2` 换将后士卒会转向当前操控的武将。`F4` 双骑对练期间士兵退出交互，魏延的对练开关单独保留。
- 按 `T` 切换士兵 AI，保留当前站位与血量。关闭后再按 `R` 可练习攻击固定目标，第一匹马恢复巡场。按 `V` 近看四个原型，再按 `V` 或 `Esc` 回到原战局。全景与近看均跟随当前武将，滚轮缩放已禁用，保留近看与全景切换按钮。
- 前排最多 4 人，最多 2 名近战和 1 名弓手同时出招。外围士卒轮换补位，普攻保留各兵种原有的冷却和动作，头顶只显示血量与失血。按 `C` 横扫可同时击飞多名步卒。骑兵受重击会后退。上马后小跑可推开步卒，按住 `Shift` 疾驰冲撞会造成伤害。
- 右上角统计本轮击破、连击和最高连击。每次对士卒造成有效命中计一次，骑手与马身共用同一目标。超过 2.35 秒未命中会结束本次连击。暂停或展示期间计时停止，按 `R` 复位清空本轮统计。
- 相关配置：
  - `Combat/SoldierGroupSettings.cs`：编队、出手人数、站位、受击位移、倒地时间和连击统计
  - `Combat/SoldierAiSettings.cs`：各兵种速度、攻击距离、起手、恢复、冷却与伤害
  - `Scenes/Soldiers/SoldierSettings.cs`：血量、碰撞、血条、展示与巡场
  - `Scenes/Courtyard/CourtyardBuildSettings.cs`：34 × 26 场地、围墙与外围摆设。石砖按材质合批。烘焙时使用图形模式。

### 演武院两军混战

- 在 `Scene/LvBu3DPreview.tscn` 按 `M` 或点击“两军混战”进入，再按 `M` 返回围攻。吕布军为红方，魏延军为蓝方。每军有 3 名刀盾兵、2 名枪兵、2 名弓箭手和 1 名骑兵。玩家只操控吕布，混战时禁用 `F2` 换将。两军会各自接敌，魏延追击吕布并处理近身的敌兵。`F3` 和 `T` 可分别切换魏延与双方士卒的 AI。点击左上角“演武设置”可选马或进入双骑对练。按 `V` 近看时暂停战局，返回后继续。
- 武将对士卒的伤害乘 1.7，士卒对武将的伤害乘 0.7，结果取整。双方武将单挑与士卒间的伤害沿用原值。友军保留碰撞，近战、坐骑冲撞和技能均不会伤害友军。弓手射出的箭会越过友军，并可被前面的敌军拦下。普通攻击没有读条，出手后的剩余冷却会保留。
- 顶部显示主将生命和存活士卒。击败魏延获胜，吕布战败则失败，士卒全灭仍可继续战斗。结算统计吕布击破的士卒、实际造成的伤害、对士卒的最高连击和双方折损。按 `R` 清零战绩并重开，保留本模式的 AI 开关。返回围攻时恢复进入混战前的士卒开关。
- 相关配置：
  - `Combat/ArmySettings.cs`：双方站位、人数限制、伤害倍率、镜头、军旗与界面
  - `Scenes/Soldiers/ArmyUniform.gdshader`：保留原贴图，按阵营给士卒的衣甲着色
  - `Scenes/Courtyard/CourtyardFlag.gdshader`：演武院旗帜的风动与阵营配色

### 第一阶段：武将属性体系与动态架势破防

- **吕布（`Characters/LvBu.tres`）**：生命 1000、武力 100、防御 80、架势 300、韧性 80、破势 90、恢复 15，第一阶段保留现有四段普攻。
- **魏延（`Characters/WeiYan.tres`）**：生命 850、武力 85、防御 70、架势 220、韧性 60、破势 75、恢复 12。初始属性对照定义位于 `Characters/GeneralAttributeSettings.cs`。
- **攻防与架势规则（`Combat/PostureSettings.cs`）**：生命伤害按 `(100 + 武力) / (100 + 防御)` 换算；受击架势消耗区分轻普攻 5、重普攻 20、普通技能 18、重技能 28、蓄力裂地斩与焚天重劈 35，并按 `(100 + 破势) / (100 + 韧性)` 换算；小兵仅造成受韧性减免的少量架势伤害（基础 1.5，间隔 0.35 秒）。主动命中敌将恢复架势（轻击 +3、重击 +8）。脱离交战 3 秒后按剩余生命分四档（100% / 80% / 55% / 30%）自然恢复架势。
- **武将头顶双条与破防表现（`Effects/PosturePresentation.cs`、`Characters/PosturePoseSettings.cs`、`Audio/CombatAudio.json`）**：武将头顶显示姓名、无缝紧贴的红色生命条与金黄色架势条（不显示“生命/架势”标签文字，右侧附紧凑数值，架势低于 25% 闪烁提示），小兵保持单生命条。架势归零触发破防音效、震屏、碎裂金环与立体金片迸发（参照 `effect/src/fx/impacts/crit-hit.js` 与 `ice-shatter.js`）、单膝跪地动作与头顶「破」字，持续 2 秒禁止主动攻击，起身后恢复 45% 架势并获得 1.6 秒破防保护期。
- 演武场实战验证：`--validate-posture`；实机渲染截图：`--capture-posture`。脚本位于 `Build/Validation/LvBu3DPreview.PostureValidation.cs` 与 `Config/Validation/PostureValidationSettings.cs`，报告与截图位于 `Build/Combat/Posture`。

### 第二阶段：六段循环普攻、独立重击/蓄力、两套派生与破防怒气

- **破防怒气奖励（`Characters/WarGodSettings.cs`）**：敌对武将被己方打崩架势时，额外为攻击方增加 25 点怒气（`PostureBreakRage`），受最大怒气上限与武神状态约束。
- **六段循环普攻（`Characters/LvBu.tres`、`ArtPipeline/LvBu/Body/LvBuCombo.json`）**：在原有四段基础上新增第五段低位上挑（`HalberdUppercut.tres`）与第六段转身回扫（`HalberdSpinSweep.tres`），连续按 `J` / 左键顺接六段循环；骑马仍保持三连斩。
- **独立重击与蓄力攻击（`Characters/HeavyAttackSettings.cs`、`Effects/HeavyChargeFx.cs`）**：步战按 `K` 或鼠标右键释放独立重击（`HalberdHeavyStrike.tres`，20 点基础破势、命中敌将回 8 点架势）；长按进入蓄力聚能姿态，满蓄松开或超时自动释放蓄力重击（`HalberdChargedHeavy.tres`，35 点基础破势、出手带霸体）。`Q` 保留为雷击 / 拖刀破阵。
- **两套派生连招**：第 2 段普攻后接 `K` / 右键触发派生一「旋风横扫」（`HalberdDeriveSweep.tres`，280° 范围横扫、24 点基础破势）；第 3～5 段普攻后接 `K` / 右键触发派生二「裂空突劈」（`HalberdDeriveSlam.tres`，前冲重劈、30 点基础破势、带霸体），均支持动作中预存输入。
- **武将攻速倍率（`Characters/LvBu.tres`）**：`CharacterDefinition` 新增全局 `AttackSpeed`（默认 1.0），吕布当前配置为 1.15（步战普攻、重击、派生与技能出手提速 15%）。
- 第二阶段验证：`--validate-phase2`；实机渲染截图：`--capture-phase2`。脚本位于 `Build/Validation/LvBu3DPreview.Phase2Validation.cs` 与 `Config/Validation/Phase2ValidationSettings.cs`，报告与截图位于 `Build/Combat/Phase2`。

### 第三阶段：防御、完美格挡、拼刀与闪避衔接

- **防御与完美格挡（`Characters/GuardSettings.cs`、`Audio/CombatAudio.json`、`ArtPipeline/LvBu/Body/LvBuCombo.json`）**：步战按住 `L` 进入双手斜架方天画戟防御姿态（`GuardHold`），可正面挡住 150° 扇区来招。提前按住为普通格挡：挡普攻不扣血、只扣架势；挡重击/技能扣 30% 生命并只扣 8 点基础架势；架势归零触发破防。来招前 0.18s 内按 `L` 触发完美格挡：零血损、回 12 点架势与 10 点怒气、反扣攻击方 28 点基础架势并造成短暂失衡，随后 0.45s 反击窗内可直接按 `J` / `K` 破防反击。
- **拼刀系统（`Scripts/Combat/AttackResolver.cs`、`Scripts/Characters/CharacterActor.Guard.cs`、`Scripts/Effects/GuardClashFx.cs`）**：双方近战招式判定窗口交汇时触发拼刀，仅抵消彼此本次命中（双方均不扣生命与架势），不锁镜头、不进入 QTE，同招式范围内的其他目标照常受击。
- **闪避衔接（`Characters/DodgeSettings.cs`、`Scripts/Characters/CharacterActor.Dodge.cs`）**：防御架势中按空格可直接转入闪避；普攻/重击/派生进入 78% 后摇阶段可提前闪避取消；闪避 0.24s 后的尾段支持缓存普攻、重击或防御，主滑步（0.30s）结束后立即衔接起招。
- 第三阶段验证：`--validate-phase3`；实机渲染截图：`--capture-phase3`。脚本位于 `Build/Validation/LvBu3DPreview.Phase3Validation.cs` 与 `Config/Validation/Phase3ValidationSettings.cs`，报告与截图位于 `Build/Combat/Phase3`。

### 第四阶段：专属重创动画、受击反馈与破防特效

- **专属重创招式与动作（`Combat/GrievousSettings.cs`、`Characters/Skills/HalberdGrievous.tres`、`Characters/Skills/WeiYanGrievous.tres`）**：敌将破防跪地且位于 3.2 米触发范围内时，步战按 `K` / 鼠标右键发动专属重创（重击按钮同步提示“重创 K”），支持从防御、普攻、重击/派生命中后摇及闪避尾段缓存无缝切入，自动转身贴身并锁定敌将破防窗口直至命中。吕布专属动作 `AttackGrievous`（`ArtPipeline/LvBu/Body/LvBuCombo.json`，Blender 烘焙至 `Resource/Animations/ClassicCombo.tres`）为高举聚势斜劈“天戟断岳”（基础伤害 150）；魏延专属动作 `WeiYanGrievous`（`ArtPipeline/WeiYan/WeiYanGrievous.json`，`Build/Tools/build_weiyan_grievous.gd` 导出至 `Resource/Animations/WeiYanSkills.tres`）为“狼牙断骨”（基础伤害 120），魏延 AI 在吕布破防时也会主动抢占重创窗口。
- **霸体减伤与重创结算（`Scripts/Characters/CharacterActor.Grievous.cs`）**：重创期间攻击方拥有全程霸体，受到的生命与架势伤害按 25% 大幅减免且架势不会归零破防；命中仅结算锁定敌将单目标，不波及旁侧单位。不按残血阈值自动处决：敌将存活时结束跪地、恢复 35% 架势并获得破防保护，同时承受强顿帧、0.72 秒硬直与 2.1 米击退；伤害足以致死时直接衔接火焰燃尽或冰雪消融战败演出。
- **破防与重创视觉/音效反馈（`Scripts/Effects/CharacterHitFeedback.Grievous.cs`、`Audio/CombatAudio.json`）**：破防敌将脚下新增随剩余时间收缩并由金转橙红的提示环与上升金芒，头顶「破」字外框随脉冲闪烁；重创起手触发刃尖金芒闪光、收束聚势环与 `GrievousWindup.wav`，命中爆发白炽星芒、交叉血色斩痕、地面裂纹、双层冲击环（致命时 1.5 倍）、方向性飞散火星、26° 深后仰闪白、强震屏与专属合成音效 `GrievousHit.wav`（参照 `effect/src/fx/impacts/crit-hit.js` 与 `melee/heavy-cleave.js`）。
- 第四阶段验证：`--validate-phase4`；实机渲染截图：`--capture-phase4`。脚本位于 `Build/Validation/LvBu3DPreview.Phase4Validation.cs` 与 `Config/Validation/Phase4ValidationSettings.cs`，报告与截图位于 `Build/Combat/Phase4`。

### 第五阶段：武将 AI 个性、霸体差异、主动防御与反击

- **六大名将 AI 性格档案（`Combat/GeneralAiSettings.cs`、`Scripts/Combat/WeiYanCombatAi.cs`）**：建立通用步战 AI 性格配置（`WeiYan` / `ZhangFei` / `GuanYu` / `LiuBei` / `ZhaoYun` / `DianWei`），由 `CharacterDefinition.AiPersonality` 与 `CharacterActor.PersonalityOverride` 驱动。魏延激进追击并在生命 ≤40% 进入狂暴状态；张飞高频贴身施压；关羽拉扯控距寻机重击；刘备游走防反并预留掩护残血友军阈值；赵云灵活游走且面对来招优先在无敌帧覆盖窗口主动侧闪并衔接反击；典韦常态进攻自带轻霸体。
- **四档霸体差异与护体反馈（`Combat/ArmorTierSettings.cs`、`Scripts/Characters/CharacterActor.Armor.cs`、`Scripts/Effects/CharacterHitFeedback.Armor.cs`）**：区分 `None` / `LightArmor`（典韦常态、狂暴普攻：抗轻击并减免轻击架势与受挫倾角，可被普通重击打断）/ `HeavyArmor`（蓄力重击、裂空突劈、蓄力裂地斩、狂暴重击：抗普通重击，可被破势 ≥32 的蓄力重击或高强技击穿）/ `Unbreakable`（武神降临、狂狼破阵冲阵、专属重创：免疫一切常规与蓄力打断）。霸体扛招时触发分色护体闪环与金属钝响 `ArmorClang.wav`。
- **魏延残血狂暴状态（`Effects/BerserkFxSettings.cs`、`Scripts/Effects/BerserkAura.cs`、`Scripts/Characters/CharacterActor.Berserk.cs`）**：生命降至 40% 及以下自动触发狂暴，播放专属怒吼 `BerserkRoar.wav` 与双拍心跳红环、地裂与上升火星（参照 `effect/src/fx/status/rage.js`），头顶姓名显示多语言「狂暴」标识，攻速 +18%、伤害 +15%、移速提升、出招间隔缩减至 65%，且普攻获轻霸体、重击升为重霸体。
- **AI 主动防御、定时完美格挡与反击（`ArtPipeline/WeiYan/WeiYanGuard.json`、`Build/Tools/build_weiyan_guard.gd`）**：为魏延新增独立防御动画 `WeiYanGuard` 导出至 `Resource/Animations/WeiYanSkills.tres` 并配置到 `WeiYan.tres`。敌将正面挥招时，AI 按冷却与架势门槛周期性交替使用提前普通格挡（接招后反击）与命中前定时完美格挡（弹反后立即衔接重击或破防专属重创），保留原有背后即刻回身斩规则。
- 第五阶段验证：`--validate-phase5`；实机渲染截图：`--capture-phase5`。脚本位于 `Build/Validation/LvBu3DPreview.Phase5Validation.cs` 与 `Config/Validation/Phase5ValidationSettings.cs`，报告与截图位于 `Build/Combat/Phase5`。

### 第七阶段：等级成长、技能树、装备与名将领悟

- **成长核心与属性结算（`Progression/ProgressionSettings.cs`、`Scripts/Progression/CharacterProgression.cs`、`Scripts/Characters/CharacterActor.Progression.cs`）**：建立 1～20 级等级与经验成长体系，击败士兵、破防敌将、发动专属重创、击败名将及赢得两军混战均可实时获取经验并升级，同步提升生命、武力、防御、架势、韧性、破势、恢复七维核心属性并奖励技能点；Lv.1 初始档案与默认初始装备保持零额外加成，完全兼容第一至第六阶段原有基线；韧性随等级、技能树与装备成长可突破 110 门槛，自动晋升为后期对兵免硬直阶段。
- **三系技能树与战前绝技装配**：包含「戟道·破军」「霸体·铁壁」「武神·战意」共 12 个分级节点，支持前置依赖校验、多级强化与全额洗点重置；支持在成长面板左侧随时切换 `Q` 槽位战前绝技（震天戟·裂岳砸地 / 雷霆斩·引雷劈空）。
- **四大装备槽位与六大名将领悟**：提供兵器、战甲、头冠、兵符 4 槽共 12 件初始/精良/神兵装备（按等级或击败敌将自动解锁）；提供魏延、赵云、张飞、关羽、刘备、典韦 6 项名将领悟，通过对应实战行为积累领悟进度，领悟达成额外奖励技能点并可同时装备 2 项（Lv.5 起扩充至 3 项），为残血增伤、闪避冷却缩减、破防回怒、重创增伤、架势自然恢复与轻霸体减伤提供差异化构筑。
- **界面与持久化（`Scripts/LvBu/LvBu3DPreview.Progression.cs`）**：演武院按 `I` 或点击右上角成长卡片打开独立层级成长模态面板（自动暂停战斗、完整支持五国语言即时切换），正常游玩自动读写 `user://progression.json`，自动化验证会话隔离不污染用户存档。
- 第七阶段验证：`--validate-phase7`；实机渲染截图：`--capture-phase7`。脚本位于 `Build/Validation/LvBu3DPreview.Phase7Validation.cs` 与 `Config/Validation/Phase7ValidationSettings.cs`，报告与截图位于 `Build/Combat/Phase7`。

### 第八阶段：特殊地形（山坡/高台/山谷）、战争阴影视野与昼夜天气系统

- **三层正交环境预设与可复用组件架构**（`Environment/EnvironmentSettings.cs`、`Environment/EnvironmentSceneConfig.cs`、`Scripts/Environment/EnvironmentDirector.cs`、`CourtyardEnvironmentAdapter.cs`）：提供时段（白天/黄昏/黑夜）× 地表（石砖/草地/沙漠/雪地）× 天气（晴朗/雨天/大雾/下雪天）独立组合，默认白昼+石砖+晴朗 100% 保持第一至第七阶段基线；顶部环境条支持按 `U` 展开下拉框实时热切，并为有效果天气提供独立强度参数滑块（25%～200%，晴天自动隐藏不用参数；雨天=雨滴密度、大雾=雾气浓度、下雪天=雪花密度，各天气独立记忆）。核心组件（`EnvironmentDirector`、`TerrainFieldBuilder`、`WeatherFx`、`BattlefieldVision`、`FieldBrazier`、`ExplosiveOilBarrel`、`DestructibleBarricade`）已与演武院完全解耦，未来任意新关卡只需构造 `EnvironmentSceneConfig`（注入边界、高度采样、散点避让、土径与装饰坐标）并实现 `IVisionLightSource` 接入光源即可直接复用，演武院专属东墙隘口与铺石切换隔离于 `CourtyardEnvironmentAdapter.cs`。
- **演武院东侧野外地形区与关卡机关**（`Scripts/Environment/TerrainFieldBuilder.cs`、`FieldBrazier.cs`、`ExplosiveOilBarrel.cs`、`DestructibleBarricade.cs`、`Environment/TerrainField.gdshader`、`GrassTuft.gdshader`、`TerrainRock.gdshader`）：在演武院东墙中段开启 6 米隘口通道，向东无缝拓展 X ∈ [17, 47], Z ∈ [-15, 15] 的可玩三维山坡高台（+2.4m）与南侧山谷（-1.6m）及外延连绵远景地平线（消除边缘悬空切块感），步战与骑马皆可穿行，按 `F7` 可在演武院与东侧地形区一键往返；石砖生态下演武院 100% 保持原版铺石与材质，切至沙漠/草地/雪地时自动隐藏石砖并与东侧地形共享世界空间连续着色器且三大生态彻底差异化（沙漠：斜向风吹沙纹 + 细沙微法线 + 石英微闪 + 戈壁沙棘；草地：各向同性繁茂三叶草甸 + 多色野花斑点 + 碎石古道 + 全域短草/高草/立体灌木丛；雪地：圆润蓬松雪被 + 光滑镜面冻冰斑块与冰裂纹 + 冰晶微闪 + 六棱冰凌晶簇；多生态棱角砂岩/苔岩/覆雪寒岩）；内置 5 座照明火盆、3 个可引爆火油桶（爆燃 + 持续火域 + 破雾照明，草地延长时间、雨天缩短）与 2 组可破坏拒马。
- **可复用场景组件库**（根目录 `Components/`、配置入口 `Config/Components/ComponentSettings.cs`、`Config/Mounts/HorseCallAreaConfig.cs`）：提供跨场景开箱即用的预制体零件库，包含武将预制体（`Components/Generals/LvBu.tscn`、`WeiYan.tscn`、`ZhaoYun.tscn` + `GeneralUnit.cs` 内置专属特效与通用 AI）、去演武院边界写死的兵团组件（`Components/Soldiers/SoldierSquad.tscn`）、支持开放野外召马的坐骑组件（`Components/Mounts/MountUnit.tscn`）以及独立环境/天气/机关预制体（`Components/Environment/*.tscn`）；详见 `Components/README.md`。
- **方案 A 局部战争阴影与双向战斗联动**（`Scripts/Environment/BattlefieldVision.cs`、`Environment/VisionOverlay.gdshader`、`Scripts/Environment/WeatherFx.cs`）：黑夜/大雾/下雪天/谷底自动启用带世界空间领域扭曲噪波与柔边的战争阴影（72 射线墙体与山脊遮挡 + 火盆/火油亮圈 + 敌我同盲 + 危招显形），大雾通过双层世界空间射线分层棉花糖云团（多团蓬松圆瓣平滑融合、迎光柔白顶面与柔影云腹、随风独立飘动且无面片穿插硬边）营造云雾氛围，雨天（斜落雨丝 + 地面水花涟漪）与下雪天（多尺寸柔边阵风飘雪）同样采用纯世界坐标下落与屏外无缝回绕，绝不随角色平移；登高台视野 +3.5m 且高打低伤害 +12%/破势 +15%，谷底视野 -2.2m，横扫/震天戟/武神降临可破雾 3.5 秒；雨天雷霆斩导电伤害 +22%/破势 +25% 且闪避 +8%、弓手射程缩减；沙漠步战 -8% 而骑马免疫；雪地击退 +18% 且与下雪天共同放缓架势自然恢复。
- **第八阶段验证**：`--validate-phase8`；实机渲染截图：`--capture-phase8`。脚本位于 `Build/Validation/LvBu3DPreview.Phase8Validation.cs` 与 `Config/Validation/Phase8ValidationSettings.cs`，报告与场景截图位于 `Build/Combat/Phase8`。

### PC 端游实战战斗 HUD（`UI/CombatHudSettings.cs`、`Components/UI/`）

- **端游实战布局**：左上角 1:1 手绘古铜破框头像（吕布双雉鸡翎破框而出 + 盾形 `Lv.x` + 红血条 + 鎏金架势条 + 立体战意红珠）；左下角青铜回纹八角小地图（顶沿通过 `MapRegionSpec` 按城池中心地标「太守府/中庭」实时显示八方位如 `并州 - 西南侧`，不显示天气/昼夜字样）；中下方方案 8「汉弓弧形战阵阵盘」（青铜双弧弓脊 + 弓弭尖饰 + 朱漆甲扣 + 沿弧圆形古铜槽：药葫芦 `H`/凝神散 `1`/烈火酒 `2`/弧顶 3 主动冷却技 `C/E/Q` + 破框武神大圆印 `F`）；右上角横排三块双线铆钉汉漆古铜匾额（`行囊 O` · `成长 I` · `系统 Esc`，无下拉，点系统弹出居中 War3 风格「军帐系统」窗）+ 动态水墨飞白楷书连击与击破。
- **零回归演武场调试台**：原演武场开发调试栏完整收纳于按 `F8` 展开的调试抽屉，历史自动化验证脚本全部兼容。

---

## 多语言支持（`Lang/`）

- 根目录 `Lang/` 存放全部语言配置与译文：`languages.json` 定义受支持语言清单、默认语言、区域别名及各语言字体回退链；`zh-CN.json`（简体中文）、`zh-TW.json`（繁体中文）、`ja.json`（日语）、`ko.json`（韩语）、`en.json`（英语）按统一键名存放所有玩家可见文本。
- 运行时由 `Scripts/Localization/Localization.cs` 加载并支持游戏内左上角下拉框即时切换（同步刷新窗口标题、面板按钮、下拉项、悬浮提示、血条姓名、破防印记、军旗与木桩/坐骑 3D 标签）；首次启动按本机系统语言自动匹配对应语言包，系统语言不在语言包内（如法语等）时默认回退简体中文，手动切换后持久化至 `user://language.cfg`；启动参数支持 `--lang=<code>`（如 `--lang=en` / `--lang=ja` / `--lang=ko` / `--lang=zh-TW` / `--lang=zh-CN`）。
- 静态键名与入口路径定义在 `Config/Localization/LocalizationKeys.cs` 与 `Config/Localization/LocalizationSettings.cs`。
- 验证：`--validate-localization`；实机渲染截图：`--capture-localization`。脚本位于 `Build/Validation/LvBu3DPreview.LocalizationValidation.cs`，报告与五语截图位于 `Build/Localization`。
