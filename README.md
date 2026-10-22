# 山海·正名（暂定名）

一款以《山海经》为第一部文化母体，采用手工关卡、四塔双分支、可移动英雄与机制型首领的横屏单机塔防游戏。

当前阶段：第二关「招摇草坡」玩法原型已接入，向 Kingdom Rush 式完整体验推进。**2026-10-22 已产出 `0.0.9-p15` 包（`artifacts/android/ShanhaiTD-p15-0.0.9.apk`，83.4 MB，`versionCode` 15）：关卡与章节目录都改为从 ScriptableObject 资产读取（代码内容只留给测试与烘焙），并加了跨字段校验；EditMode 115/115、PlayMode 27/27。p14/p15 的真机与模拟器冒烟仍未完成（本轮模拟器 GPU 不支持 URP CoreCopy 着色器，adb 反复掉线）。** M1 游戏外壳、M2 统一结算、M3 战斗内容、M4 平衡、M5 双路径见下文基线；M6 按手绘背景完成视觉对齐与平衡重校；M0 表现管线落地了战斗事件时间线、塔动作、锚点、特效池、敌人行走图集与去人物塔基的离线烘焙，并新增版本化战役存档（替代会话内进度）。第二关尚未试玩验收；完整章节、英雄、首领、完整剧情与可上架成品均尚未完成。版本与验收状态以 [变更记录](CHANGELOG.md) 为准。

## 第二关玩法原型（2026-09-27）

- 南山地图前两个节点现已接入真实关卡，其余五个节点仍为内容预告。第二关沿用原有 `level.south-01.zhaoyao-caopo` 编号及 v1 存档格式，不清档；通关卷角驿解锁，地图点击进入或胜利页选择「前往招摇草坡」。第三节点即使被解锁也不能开战，第二关胜利页不提供尚无内容的下一关按钮。
- 招摇草坡：独立双路线（上方石脊长径、下方草坡短径，尾段汇流）、12 个塔位、10 波、初始灵材 320、完整度 20；复用既有四塔和五类敌人，不改第一关数值。
- 波次节奏：草坡山獐 → 石脊墨傀 → 短径快攻 → 上路重甲 → 双路飞行 → 上重下疾 → 重甲换至下路 → 密集群 → 飞行/快敌混合 → 双路综合波。难度与可通关性尚未实测，不将配置完成等同于平衡完成。
- 波前显示每条路线的敌种和数量，选塔或开波时隐藏；战斗中显示当前波次名。开场剧情、战术提示、战斗标题和结算关名均来自对应关卡，不再固定为卷角驿或显示内部 ID。
- 美术范围：第二关使用程序绘制的简易道路/塔位地图，并在 HUD 标注「玩法草图 · 美术待制作」。它不借用第一关精绘地图来掩盖路线差异；英雄、护送实体、草坡机关及第二关精绘美术均未在本轮实现。
- 流程：第一关胜利后可直接进入第二关；失败重试仍使用当前关卡；启动入口校验解锁状态；评级、卷印、下一节点解锁沿用现有进度/存档流程。
- 按用户要求暂不运行测试、画面检查、真机检查或打包；仅完成修改相关 9 个程序集的静态 C# 编译。下面的 98 + 15 项 Unity 通过记录属于加入第二关之前的版本，不能算作第二关验收。
- 下一开发切片：首位可操作英雄岑青（移动指令、自动作战与撤离/复归），再接主动技能；第二关精绘、平衡与真机验收另列待办。

## 第一关可靠性修补（2026-09-27）

- 此次修补时的内容基线为 1 个可玩关卡、双路线、17 个塔位、4 类三级塔、5 类敌人、10 波；当时地图上的另外 6 个节点尚无可玩内容。后续第二关接入见上文，各日期段落不代表最新配置。
- 主菜单直接持有卷印文字引用，由流程控制器在恢复进度、结算和页面切换时刷新；存档控制器不再从错误的对象层级查找文字。
- 防御塔和士兵按实际剩余路程选择近出口目标；同距离用稳定实体编号打破平局，保持确定性。
- 敌人血条与命中时间线同步：未呈现的伤害暂不从显示生命值扣除，致死目标保留血条至命中；漏怪立即隐藏血条，重开清除待呈现伤害。
- 验证：相关 8 个程序集静态编译通过；当前编译产物中 `PrototypeBattleTests`、`CombatVisualTimelineTests`、`BalanceSmokeTests` 的 37 个纯逻辑测试用例通过（包含 9 个新增用例）。这些用例在独立 .NET 进程调用，不等同于 Unity Test Runner 场景验收。
- 编辑器实测（2026-09-27）：用户经 Hub 打开工程后，在 Unity 6.3 LTS `6000.3.21f1` 的 Test Runner 内运行全部 EditMode / PlayMode，用例分别为 98/98、15/15 通过，失败与跳过均为 0。包含新增主菜单卷印恢复/切页用例和真实胜利返回后的显示断言；报告保存于 `artifacts/tests/editor-editmode-20260927.xml` 与 `artifacts/tests/editor-playmode-20260927.xml`。
- 授权状态：Hub Personal 许可与交互式编辑器可正常使用；先前后台启动存在授权进程 IPC 连接失败，本轮通过已打开的编辑器完成验证，未宣称修复后台启动路径。测试期间出现 `Noto Sans CJK SC` 字体查找日志，中文实际显示与字体回退仍需画面验收。尚未生成包含本轮修复的新 APK，也未完成本轮真机整局验收。
- 待补验收：中文字体与命中血条画面、新安卓包和真机整局；用户选择暂缓这些检查，继续第二关与英雄开发。塔分支、Boss、正名机制、音频及商业发行另行分步推进。

## 当前可验证基线（2026-08-10）

- Unity 6.3 LTS `6000.3.21f1` 及配套 Android 工具链已通过只校验模式复核；
- P0 D2 Development 包：`artifacts/android/ShanhaiTD-P0-0.0.1.apk`（59,776,056 字节；该文件名后来被后续构建覆盖，当前磁盘上同名文件为 108 MB，原始指纹以 `docs/DECISIONS.zh-CN.md` 记录为准）；
- SHA-256：`474643BB62155A036008734E5B5B75E1CECAB72913AF921136F16FECF18C9070`；
- APK 已通过 V2 签名、zipalign 与 aapt2 检查，包名 `com.shanhaitd.prototype`，支持 API 26–36 / arm64-v8a；
- D2 Foundation 的 10 项 EditMode 测试全部通过；Boot 场景和构建白名单的只读契约校验通过；
- D1 仅剩 Xiaomi 17 真机安装、启动与设备信息采集。

## M1 / M2 进度基线（2026-08-12）

- M1 游戏外壳与基础导航：启动进入主菜单；主菜单 → 南山地图（7 节点，仅卷角驿可玩）→ 卷角驿 → 返回闭环；锁定节点仅显示提示；战斗不再自动启动，由 `AppFlowController` 创建与启停；暂停面板新增"返回南山"（含放弃确认）。
- M2 结算与临时进度：战斗结束进入统一结算页；按剩余完整度计算 1–3 卷印（≥12 两枚、≥18 三枚）；胜利解锁目录中下一节点；地图节点按进度显示三态与星级。
- 验证：批量编译通过；EditMode 46 项、PlayMode 4 项测试全绿；Boot 场景契约、Android 构建流程与 `PrototypeBattle` 战斗核心均未改动。
- 进度目前仅存在于当前运行内（M3 落地版本化本地存档）。

## M3 战斗内容基线（2026-08-13）

- 塔三级线性升级：新增 `TowerLevelStats` 与 `GetTowerStats(kind, level)`，L1 与 `TowerDefinition` 保持一致（由测试强制）；`PrototypeBattle` 新增 `TryUpgradeTower` / `SellTower`（出售返还已投入 70%），战斗 HUD 点击已有塔显示升级/出售面板，塔位显示等级。
- 敌人 3 类扩到 5 类：新增山獐（普通）、墨鸦（飞行，本轮仅以速度/血量区分，对空免疫机制留待后续）；卷角驿 4 波扩到 10 波（教学→验证→组合→扭转→考试），波次完成发放固定补给（约 30% 经济来源）。
- 验证：批量编译通过；EditMode 59 项、PlayMode 4 项测试全绿；Boot 场景契约、Android 构建流程未改动。
- 说明：`BattleSession` 与 `PrototypeBattle` 仍未集成（保持自成一体）；终阶双分支、提前召波、飞行对空免疫、英雄均属后续切片。

## M4 首轮平衡与脚本化通关基线（2026-08-13）

- 用无渲染脚本跑通 10 波黄金场景：四塔齐备以 14 完整度通关（有挑战非碾压）；三塔（去破甲 / 去范围）仍可通关；单塔必败。满足 P0"至少 2 种布局可通关、塔职不可互换"验收。
- 首轮平衡：提高射程与伤害、初始金币 240→300；甲魈护甲 16→40 使破甲塔不可替代；燧火溅射半径提升、破甲降为 0 以明确"清集群 vs 破重甲"职责。
- 新增 `BalanceSmokeTests`（EditMode）：固定种子黄金场景，防止经济 / 职责回归。职责差异另有聚焦单测（破甲 / 溅射 / 减速）。
- 验证：批量编译通过；EditMode 62 项、PlayMode 4 项测试全绿；Boot 场景、Android 构建流程未改动。

## M5 战斗与地图迭代（2026-08-13）

- 修复"通关后无法返回"：结算页按钮把事件**值**捕获进闭包（订阅发生在之后，闭包读到 null），改为 lambda 引用事件字段；新增 `ResultNavigationTests` 真实点击按钮回归（胜利返回、失败重试）。
- 卷角驿改为**双路径**：主路（山道南线）+ 副路（山径北线），波 5/7/9/10 敌人分走两路，迫使分兵防守；塔位从 6 增至 **10**（覆盖两路与汇合点）。`EnemySpawnDefinition` 增加 `PathIndex`，新增 `PrototypePath` 模型，战斗核心与表现层均按路径索引定位。
- 平衡回归随多路径更新：黄金场景指挥官改为每塔职 2 座覆盖双路；四塔齐备以 10–18 完整度通关、三塔可通关、单塔必败仍成立。
- 新增[地图美术 AI 生成提示词](docs/MAP_ART_PROMPTS.zh-CN.md)，供外部 AI 生成南山战役背景与卷角驿战斗背景（背景层，道路/塔位/敌人由程序绘制）。
- 验证：批量编译通过；EditMode 63 项、PlayMode 6 项测试全绿；Boot 场景、Android 构建流程未改动。

## M6 视觉对齐与平衡重校基线（2026-08-22）

- 接入 AI 生成的手绘背景后按画作重校：塔位 16 → 12 逐一对应画中石台；双线终点收在山门拱门（~0.90, 0.43）；北线按画作重新采样；战役地图背景按画作宽高比 contain（letterbox）。**该数字已被后续修补推翻：下半幅另有 5 座画中石台在 P7 前补登记，第一关现为 17 个塔位（见 `PrototypeContent.CreateLevelOne`）。**
- 平衡重校：黄金场景指挥官改为波次感知选位（1–3 波守南、4 波收山门、5 波起补北）；减速不低于基础速度 50%；燧火半径 0.12→0.16、冷却 30→26。
- 已知待调：无溅射阵容仍可满完整度通关（穿甲锁场后 DPS 过剩），留给盲测数据驱动。
- 验证：EditMode 71 项（69 过 / 2 批处理无图形设备忽略 / 0 失败）、PlayMode 6/6 全绿。详细决策见 `docs/DECISIONS.zh-CN.md`。

## M0 表现管线基线（2026-09-06，P7）

- 表现链路：`PrototypeBattle` 每个 tick 产生不可变事件，`CombatVisualTimeline` 按 Windup → Release → Flight → Impact 排程；`TowerActionRig` 采样动作并从 `MuzzleAnchor` 发射；`PresentationAnchors` 统一脚底/身体/头顶/塔基/炮口锚点；`CombatFeedbackLayer` 容量上限特效池。逻辑与表现分离，暂停冻结时间线，重开清空延迟事件。详见 `docs/M0_PIPELINE.zh-CN.md`。
- 美术管线：菜单 `ShanhaiTD/Bake M0 Battle Art` 离线烘焙 `EnemyWalkP7` 图集（17 帧）与四塔去人物塔基（Base / FrontOccluder 两层）；源素材保留在 `ArtSource/TowerBases`。
- 版本化本地存档：`CampaignProgressStore` / `CampaignPersistenceController` 落地，进度不再仅存于会话内。
- 模型工作台：`ModelWorkshop` / ModelPreview 场景 / `ModelLayerDiagnostic`，配套单位建模规格书 `docs/MODEL_BRIEFS.zh-CN.md`。
- 构建与部署脚本化：`tools/android/Build-P0Android.ps1`（源码指纹锁定 + 产物校验）与 `Deploy-LatestP0ToDevice.ps1`；P7 身份 `com.shanhaitd.prototype` / `0.0.8-p7` / code 8。
- 状态：P7 APK 已构建（文件时间戳 2026-09-12，141.5 MB，调试签名；已被 0.0.9-p11 取代）；真机部署验收与 8 人盲测仍未完成。

## 当前优先项：P8 战斗视觉打磨（2026-09-27）

按用户反馈，暂缓新关卡与英雄功能扩展，先改善第一关的动作、工事与地图的融合、打击反馈。
已接入手绘社兵八姿态、塔尺寸与饱和度调整、柔边接触阴影、分层飞行与命中特效。
这不是整套最终美术：四塔操作者和敌人攻击/死亡帧仍需专门制作。
素材来源、提示词要点与后续顺序见 [P8 视觉打磨记录](docs/VISUAL_POLISH_P8.zh-CN.md)。

## 当前进展：P9 精品化第一批（2026-09-27）

在用户允许扩大改造范围后，接入四塔统一手绘底座与三姿态操作角色、射击朝向、
图像化建造选择、建造升级反馈、原创合成战斗声音/风声、音量与精简装饰动效设置、
后台自动暂停，以及菜单/战斗共用的中文字体解析。旧素材和战役存档保留。
用户明确授权后，已在 Unity 6000.3.21f1 完成当前 21 项 PlayMode 验证：21 通过、0 失败、0 跳过；
报告为 `artifacts/test-results/p9-playmode-verified.xml`，并重新生成、查看了战场定格。
这份验证不替代连续动画、音频试听或 Android 真机验收。
这不是成品完成声明；敌人美术、英雄/塔分支/Boss、连续动画与实机混音、发行仍待完成。
实现范围、素材提示词、测试边界和成品质量门槛见 [P9 精品化记录](docs/QUALITY_P9.zh-CN.md)。

## 当前进展：P10 墨傀视觉样板（2026-09-27）

墨傀已接入独立透明手绘 12 姿态（待机、行走、挥击、受击、四阶段散墨死亡），
补充墨滴特效、阻挡待机及交战朝向。社兵受击/血条/死亡与敌人挥击接触点同步，
不改变权威伤害和关卡数据。用户授权后的 PlayMode 验证 27/27 通过，0 失败、0 跳过；
报告 `artifacts/test-results/p10-playmode-verified.xml`，实际战场定格 `artifacts/test-results/p10-battle-review.png`。
其他敌种、连续动作的人工体验验收与手机验证尚未完成。
素材、改动、提示词及验证边界见 [P10 视觉记录](docs/VISUAL_POLISH_P10.zh-CN.md)。

## 仓库布局

- `game/`：正式 Unity 6.3 LTS Universal 2D 工程；
- `docs/`：产品、玩法、剧情、技术与发行文档；内容系统与可建模形象规格见 `BUILDING_SYSTEM` / `MAP_SYSTEM` / `MISSION_SYSTEM` / `MODEL_BRIEFS`；
- `tools/`：环境安装、校验与后续构建工具；
- `artifacts/`：本地构建与验证产物，不作为 Unity 工程目录。

## 产品目标

- 首发顺序：Android / Google Play 优先；iOS 在预算与 Mac / iPhone 条件具备后跟进
- 核心体验：经典手工关卡塔防、四类工事双分支、英雄走位、敌人反制、机制型异兽首领
- 商业模式：免费序章 + 一次性解锁完整版；后续可做内容型资料片
- 原则：完整离线体验、无体力、无抽卡、不依赖持续联网服务

## 文档

- [变更记录](CHANGELOG.md)（版本身份、每个切片的验收状态与未完成项）
- [既有共识与边界](docs/CONSENSUS.zh-CN.md)
- [产品定义](docs/PRODUCT_BRIEF.zh-CN.md)
- [核心玩法规格](docs/GAMEPLAY_SPEC.zh-CN.md)
- [五章战役与人物弧](docs/CAMPAIGN_STORY.zh-CN.md)
- [软件架构](docs/ARCHITECTURE.zh-CN.md)
- [系统框架](docs/SYSTEMS_FRAMEWORK.zh-CN.md)
- [内容、测试与构建流水线](docs/CONTENT_PIPELINE.zh-CN.md)
- [成品缺口与上线清单](docs/SHIP_READINESS.zh-CN.md)
- [实施顺序与 15 天 P0 开工清单](docs/IMPLEMENTATION_PLAN.zh-CN.md)
- [MVP 路线图](docs/MVP_ROADMAP.zh-CN.md)
- [技术路线](docs/TECHNICAL_PLAN.zh-CN.md)
- [市场、商业化与发行约束](docs/MARKET_AND_PUBLISHING.zh-CN.md)
- [关键决策记录](docs/DECISIONS.zh-CN.md)
- [地图美术 AI 生成提示词](docs/MAP_ART_PROMPTS.zh-CN.md)
- 内容系统规格：[建筑与工事](docs/BUILDING_SYSTEM.zh-CN.md) · [地图](docs/MAP_SYSTEM.zh-CN.md) · [关卡任务](docs/MISSION_SYSTEM.zh-CN.md) · [可建模形象](docs/MODEL_BRIEFS.zh-CN.md)
- 表现与美术记录：[M0 表现管线](docs/M0_PIPELINE.zh-CN.md) · [P8 视觉打磨](docs/VISUAL_POLISH_P8.zh-CN.md) · [P9 精品化](docs/QUALITY_P9.zh-CN.md) · [P10 墨傀](docs/VISUAL_POLISH_P10.zh-CN.md)
- 提示词：[图像生成](docs/IMAGE_GEN_PROMPTS.zh-CN.md)

## 工程校验入口

```
powershell -NoProfile -ExecutionPolicy Bypass -File tools\ci\Test-Project.ps1
```

默认做两件事：校验 `Packages/manifest.json` 与已移除包的清单，然后用 Unity 自带的 Roslyn 把
`Core / Content / Battle / Meta / Presentation / UI` 依依赖顺序静态编译一遍，不需要启动编辑器。
追加 `-RunEditModeTests` 跑 EditMode，追加 `-BuildAndroid` 出开发包；Unity 路径取 `-UnityPath`、
环境变量 `UNITY_EDITOR` 或 Hub 默认目录。

> 项目名、世界观名词与商业参数均为工作版本；在商标、商店重名和用户测试完成前不作为最终结论。
