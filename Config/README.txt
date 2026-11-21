配置目录说明

按功能归类；游戏参数、制作参数、验证参数与本机路径分别维护。

Characters/                         角色运行配置
  CharacterDefaults.cs              共用移动、碰撞、动画和骨骼挂点默认值
  CharacterAppearance.cs            身体/服装装配约定与换装界面文案
  LvBuClassicModel.cs                原版吕布的模型、骨骼和动作信息
  LvBu.tres                         战甲版角色入口
  LvBuHanFarmer.tres                 农家版角色入口
  Skins/                            服装资源、身体遮挡部位
  Skills/                           动作速度、刀光区间、出手时点、雷电开关

Scenes/                             场景、镜头和演示界面
  Courtyard/                        当前演武院
    LvBuCourtyard.cs                场景路径、镜头、灯光、自动演示与界面
    LvBuCourtyard.tscn              演武院环境资源
    LvBuCourtyardPreview.tscn       战甲版编辑器预览配置
    LvBuFarmerPreview.tscn          农家版演示入口配置与持刀文案
  Arena/LvBuDemo.cs                  保留的旧圆形演武台配置
  旧圆形演武台属于历史版本，其 Resource/Models 资产仍受原有 .gdignore 忽略。
  当前可运行入口是 Scene/LvBu3DPreview.tscn 与 Scene/LvBuFarmerPreview.tscn。

Effects/                            多个角色、场景共用的特效
  LightningSlashSettings.cs          雷电颜色、刀光、火花、落点光圈和闪光

ArtPipeline/LvBu/                   吕布的模型制作参数
  Body/                             原始模型处理、骨架定义、身体与战甲拆分
  Head/                             头部生成、雕刻、上色、检查与对照方案
  HanFarmer/                        农家模型生成、服装处理、朴刀及持刀动作
    LvBuFarmerGeneration.json       本地混元生成参数
    LvBuFarmerBuild.json            农家模型比例、上色、部件与动作适配
    LvBuFarmerPudao.json            朴刀尺寸、材质、握持位置与挥刀轨迹

Validation/                         验证输入、阈值和截图参数
  LvBuCourtyardValidation.cs         当前演武院
  LvBuModularValidation.cs           身体/战甲穿脱
  LvBuFarmerValidation.cs            农家版与朴刀
  LvBuArenaValidation.cs             旧圆形演武台
  检查程序放在 Build/Validation，报告和截图也放在 Build。

Tools/                              本机制作与启动环境
  LvBuLocalTools.json                Godot、Blender 路径，启动入口和日志位置

常见调整入口

角色移动速度：Characters/LvBu.tres 或 Characters/LvBuHanFarmer.tres
技能动作速度和雷电时点：Characters/Skills/
雷电和刀光的外观：Effects/LightningSlashSettings.cs
演武院视角和演示节奏：Scenes/Courtyard/LvBuCourtyard.cs
农家版朴刀造型和握刀姿势：ArtPipeline/LvBu/HanFarmer/LvBuFarmerPudao.json
本机 Godot、Blender 安装位置：Tools/LvBuLocalTools.json

维护约定

新增配置先归入对应功能目录；根目录只放目录说明。
角色、皮肤与技能继续使用 .tres；场景配置使用 .tscn；制作参数使用 .json。
现有配置值未因这次归类调整。战甲版和农家版仍是两个独立模型。
制作脚本统一按项目根目录解析配置里的相对路径，不按 JSON 所在目录解析。
移动资源时同步更新引用，并将已有的 .uid 一起移动，避免 Godot 资源身份改变。
历史头部方案保留在 Head；Build/LvBu/Archive 中的历史快照维持原样，不作为当前入口。
制作脚本、检查脚本、日志、截图和迁移记录归 Build；不放到 Config。
