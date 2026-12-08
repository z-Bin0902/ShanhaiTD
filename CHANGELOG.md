# 变更记录

本文件只记录**可验收的节点**：每个条目标明版本身份、包含的内容、验证方式与未完成项。
详细决策与过程记录仍见 `docs/`；此处不复述设计理由。

版本身份规则：

- 可玩切片的包名固定为 `com.shanhaitd.prototype`，版本形如 `0.0.<code>-p<slice>`；
- 每次出包含新关卡、新表现层或玩家可见行为变化时，必须递增 `code`；
- 只有真机整局跑通的包才允许写进「已验证」栏。

---

## [0.0.11-p17] - 2026-12-08（架构重构：原生 uGUI 战斗界面、ScriptableObject 数值表与模拟热路径优化）

- **Android 真机验收**：P17 构建、覆盖安装和原存档冷启动回读通过。卷角驿的战斗 HUD 在真机上不可见，导致集结、提前召波和两关连续通关验收阻塞。[验收记录](docs/acceptance/P17_ANDROID.zh-CN.md)

- **战斗 HUD 与交互面板全面迁至原生 `uGUI`（`BattleHudView`）**：在 `Shell Canvas`（`1920x1080` 自适应安全区）上落地原生 uGUI 顶部资源波次栏、波前双路敌情卡、浮层通知、底部四塔建造器（`RawImage` 直切 `tower_bases_p16` 一阶建筑图标）、已建塔升级/集结/出售面板（含下一阶建筑预览）、卷首故事卡（`ChineseTextLayout` 中文折行）以及暂停/音效 `Slider` 设置与退关确认弹窗；接入脏标记缓存避免每帧字符串 GC，并在 `FirstBattleController` 侧通过 `HasExternalHud` 与 `ExternalPointerBlocker` 剥离旧版 `OnGUI` 控件绘制及触控穿透。
- **战斗数值与塔/敌/社兵属性迁入 `ScriptableObject`（`BalanceTable` + `BalanceAsset`）**：新增纯 C# 不可变数值表 `BalanceTable`（零 `UnityEngine` 依赖）与 `BalanceAsset`（`Resources/Content/Balance/balance.default.asset`），将四塔三级属性、社兵三级耐久/护甲/复活时长、五种山海异兽属性（含近战反击伤害 `MeleeDamage`）、售塔返还比例与击鼓催阵奖励系数全部数据驱动化；扩展 `ContentValidator.ValidateBalance`、`LevelCatalog.TryCreateDefaultBalance` 与 `ContentTools.BakeBalance` / `ValidateLevels`。
- **模拟热路径存活索引、步进时钟统一与静态缓存回收**：`PrototypeBattle` 新增紧凑存活列表 `_livingEnemies`、$O(1)$ 字典 `_enemyById` 与零分配事件消费接口 `ConsumeCombatEvents(List<PrototypeCombatEvent>)`，保持 `Enemies` 历史快照兼容的同时消除全波次死敌线性扫描与每 tick 数组分配；`FirstBattleController` 统一改用 `BattleClock` 驱动 30 Hz 固定步进，复用帧内集合缓冲区消除每帧 `HashSet`/`List` 分配，并新增 `ReleaseStaticCaches()` 在退出战斗与销毁时彻底释放静态材质与网格。
- **自动化测试补齐**：新增 `BalanceAssetTests`（EditMode）与 `BattleHudUguiTests`（PlayMode），并补齐 `ShanhaiTD.UI.asmdef` 及 `ShanhaiTD.PlayModeTests.asmdef` 显式程序集引用。

## [0.0.10-p16] 2026-12-08

全战场青绿山水视觉统一、第二关精绘底图接入、战斗战术补齐与本地 CI/Resources 瘦身。

- **建筑与角色全套重制**：
  - 四塔三级（L1/L2/L3 共 12 座）重制为同心暖黄圆石基 + 38° 俯视青绿绘卷建筑图集 `tower_bases_p16.png`，消除底图圆台偏位露边与升级无外观变化问题；升级面板增加下一等级外观预览；
  - 四塔操作员 `tower_crews_p16.png`、社兵 `guard_spear_p8.png` 与墨傀 `enemy_mokui_p10.png` 统一为 3.8 头身 3/4 俯视比例与分等级平台锚点；
  - 新增 `enemies_shanhai_p16.png`（山獐、疾猿、甲魈、墨鸦各 8 姿态完整待机/移动/攻击/受击/化墨死亡动画），替换旧版 `EnemyWalkP7` 跨画风占位图。
- **第二关「招摇草坡」精绘地图**：新增 `bg_zhaoyao_caopo_p16.png` 双路线（上路石脊双拱桥、下路花草缓坡、迷榖神树山门）与 12 座圆石台亚像素对齐，同步更新 `PrototypeContent` 与 `level.south-01.zhaoyao-caopo.asset`。
- **战斗规则与操作深度**：燧火台禁对空瞄准/溅射飞行墨鸦（消除第一关无溅射冗余欠债）；社兵营支持手动调整集结点（`TrySetRallyPoint`）；波次刷完且场上有敌时开放「击鼓催阵」（`TryCallWaveEarly`）提前召波获额外灵材；新增第二关 `BalanceSmokeTests` 与对应单测。
- **工程与包体瘦身**：修复 `tools/ci/Test-Project.ps1` 中 `-runTests` 误带 `-quit` 的假绿缺陷，增加 NUnit XML 断言、PlayMode/ContentTools 校验及三处版本核对；新增 `tools/ci/Move-UnusedResources.ps1` 将 85 个未引用/旧版 `Resources` 资产连同 `.meta` 归档至 `ArtSource/ArchivedResources/`。

## [0.0.9-p11] 2026-10-21

工程清理版：不新增玩法，只把「代码/仓库状态与文档不一致」的欠债清掉，并给出一个身份正确、可安装的包。

清理与修复：

- 依赖：`Packages/manifest.json` 移除 13 个零引用包（Unity AI assistant/inference、Timeline、
  Visual Scripting、多人中心、Collab、2D 动画族 animation/aseprite/psdimporter/spriteshape/
  tilemap/tilemap.extras/tooling）；URP 与 2D Sprite 因 `UniversalRP.asset`、`BattlePaint.shader`
  与 `BattleArtBaker` 实际依赖而保留；
- 体积：同一台机器、同一构建配置（Development + LZ4、IL2CPP/ARM64）下，开发包由 **141.5 MB 降到
  83.4 MB（−41%）**，差异来自包与素材移除（`bg_juanjiao_v2` 2.6 MB、源码内 656 KB base64 兜底、
  13 个未使用包的运行时代码与原生库）；
- 素材：删除 `BattleBgData.cs` 的 base64 兜底与重复背景 `bg_juanjiao_v2.png`；背景资源缺失
  改为 `LogError` + 程序化底纹，不再伪装成正常加载；
- 版本：`BundleVersion` 0.0.8-p7 → **0.0.9-p11**，`code` 8 → 11，产物名
  `ShanhaiTD-p11-0.0.9.apk`；构建/部署脚本的版本断言同步改为单一变量；
- 工程：`tools/android/Build-P0Android.ps1`、`Deploy-LatestP0ToDevice.ps1` 的工作区与 Unity 路径
  改为从脚本位置与 `UNITY_EDITOR` 推导，不再写死 `E:\War_With_Nan`；
- 校验：新增 `tools/ci/Test-Project.ps1`（manifest 校验 + Unity Roslyn 静态编译六个运行时程序集，
  可选 EditMode / Android 出包）；
- 归档：`artifacts/setup`（1.26 GB 安装缓存）与 282 个散落日志移出工作区；
- 版本保护：P8–P10 与第二关的 51 个文件补成三个语义提交，打 tag `p10`。

验证边界：

- 静态编译：`Core / Content / Battle / Meta / Presentation / UI` 全部通过（Unity 自带 Roslyn）；
- 出包：Unity 6000.3.21f1 批处理构建成功，APK 由构建脚本自身的 `aapt2`/`apksigner` 校验；
- **Android 模拟器验收（2026-10-21）**：AVD `Medium_Phone_API_36.1`（x86_64，API 36，2400×1080，ABI 列表含 `arm64-v8a` 转译），
  `adb install` 成功（7 秒），冷启动进入主菜单，`logcat` 记录
  `ApplicationInfo 'com.shanhaitd.prototype', Version '0.0.9-p11'`、`CPU 'arm64-v8a'`、`[Boot] SHANHAI TD | 0.0.9-p11`；
  已走通「主菜单 → 南山地图 → 第 1 关介绍 → 战斗」，中文全部正常渲染，波次 1 正常刷怪、血条、漏怪计数、完整度 20→10；
  进程无异常、crash buffer 为空；
- **未做**：真机安装与整局试玩、EditMode/PlayMode 重跑（本次未改动规则代码，但包与素材变了，
  测试结论不能直接外推到新包）、第二关平衡试玩。

模拟器验收发现的两个界面问题（已在 0.0.9-p12 修复，见上）：

1. 关卡介绍卡在 2400×1080 下正文横向溢出卡片，首行左右都被裁掉；
2. 塔位选择在 20:9 下不稳定：部分塔位点击不弹出择塔面板，面板弹出后点卡片可能被判为「空白点击」而关闭。

## [0.0.9-p15] 2026-10-22

关卡与章节目录都改为「资产是唯一运行时来源」，代码内容只留给测试与烘焙。

- **章节资产**：新增 `ChapterAsset`（节点 id / 名称 / 地图坐标 / 顺序 / 是否可玩），
  `LevelCatalog.TryCreateChapter` 从 `Resources/Content/Chapters/chapter.south-01.asset` 读取；
  已烘焙入库。战役地图、存档合并、关卡标题全部改走该资产。
- **去掉静默回退**：`LevelCatalog.TryCreateLevel` 不再回退到 `PrototypeContent`——
  资产缺失记 `LogError` 并拒绝开战；章节缺失时地图显示「战役内容缺失」占位节点，而不是假装可玩。
- **表现层解耦**：`FirstBattleController.BeginBattle` 增加可选标题参数，由流程层从章节资产传入，
  Presentation 不再依赖作者层。
- **校验**：`ContentValidator.ValidateChapter`（章节 id/名称/副标题、节点顺序 1..N 连续、至少一个可玩节点）；
  `Validate Levels` 额外检查「可玩节点必须有对应关卡资产」。
- **测试**：EditMode **115/115**（新增章节往返 1、章节校验 2、目录行为 3）、PlayMode **27/27**；
  目录测试断言「未烘焙的关卡返回 false 而不是回退」。
- 包体 83.4 MB；本版玩法数值未改。

验证边界：p15 的设备冒烟未完成——本轮模拟器（swiftshader）报
`Hidden/CoreSRP/CoreCopy shader is not supported on this GPU`，加上 adb 反复掉线，
应用停在启动阶段；p13 的模拟器冒烟仍然有效，p14/p15 的真机与模拟器验证都待补。

## [0.0.9-p14] 2026-10-21

内容出代码：关卡从硬编码 C# 迁到 ScriptableObject，并加上跨字段校验。

- **作者层**：新增程序集 `ShanhaiTD.Content.Authoring`
  - `LevelAsset`（ScriptableObject）：路径点、塔位、波次、经济与文案均为可序列化字段，可在 Inspector 编辑；
  - `LevelCatalog`：优先 `Resources/Content/Levels/<id>.asset`，缺失或损坏时回退代码内容并 `LogError`，避免黑屏。
- **烘焙**：`ShanhaiTD/Content/Bake Level Assets` 把两关生成到 `Assets/_Game/Resources/Content/Levels/`，
  已执行一次，两个资产入库。
- **校验**：`ContentValidator`（纯 C#，无 UnityEngine）检查跨字段规则——无路径 / 无塔位 / 无波次、
  波名重复、塔位重叠、路径重复点、刷怪路径越界、单波数量上限；
  `ShanhaiTD/Content/Validate Levels` 在编辑器与 `-executeMethod` 下均可运行，批处理失败即抛。
- **测试**：EditMode **109/109**（新增 10：内容校验 5、中文换行 4、资产往返 1），PlayMode **27/27**；
  PlayMode 日志确认 `[Content] Level 'level.south-01.juanjiao-yi' loaded from Content/Levels/...` 共 8 次，
  即测试实际走的是资产而不是回退。
- **验证边界**：p14 的模拟器冒烟本轮未完成（隔夜后模拟器 adb 反复掉线、应用停在启动阶段）；
  p13 的模拟器冒烟仍有效，且本版玩法代码未改动。

## [0.0.9-p13] 2026-10-21

纯重构版，不含玩法改动。

- **拆分 `FirstBattleController`**（原 4,300 行）为三个 partial 文件：
  - `FirstBattleController.cs`（1,049 行）：生命周期、固定步进、结算上报、重开、塔操作；
  - `FirstBattleController.Field.cs`（802 行）：IMGUI 战场 / HUD / 塔面板 / 故事卡与几何换算；
  - `FirstBattleController.Models.cs`（2,448 行）：3D 模型层、单位同步、手写动画与特效锚点。
  拆分前后方法集合一致（151 个，无缺失、无重复），静态编译通过。
- **修复既有测试缺陷**：`CombatVisualTimelineTests.Cue(...)` 用 `new EntityId(0)` 构造事件，
  命中 `EntityId` 的零值保护，导致 7 个用例必然抛异常；改为 `EntityId.None`。
  这也是拆分前 EditMode 只有 92/99 的根因——该问题在 2026-09-27 的编辑器实测里没有暴露。
- **验证**：EditMode **99/99**、PlayMode **27/27**（拆分前后各跑一次，结果一致）。
- 包体仍为 83.4 MB；本版无玩法改动。

## [0.0.9-p12] 2026-10-21

修复模拟器验收发现的两处 20:9 界面问题，并把输入处理与构建流程各收紧一步。

- **换行**：新增 `ChineseTextLayout.WrapLines`（按可用宽度硬换行，标点不落行首、优先在标点后断行）。
  战斗内 IMGUI 故事卡与战役地图的 uGUI 关卡卡都改用它；两张卡片在 2400×1080 下文字完全落在卡内，
  断行处不再出现行首标点。
- **塔位输入**：选择改为统一的指针处理——`MouseUp` + 最近塔位 66 px 半径（原为每个塔位一个
  82 px 隐形 `GUI.Button`），故事卡、暂停、择塔/塔面板打开时不接受塔位选择，点面板外会收起。
- **诊断**：Development 构建输出一次布局（屏幕 / 安全区 / scale / mapRect / 塔位数）和每次点击的
  最近塔位距离，便于以后定位命中问题。
- **回归（Android 模拟器 API 36 / 2400×1080）**：主菜单 → 南山地图 → 关卡卡（换行正确）→
  进入关卡 → 战斗故事卡（换行正确）→ 点塔位 9 弹出择塔面板 → 落印机弩台（灵材 300→220）→
  开波，墨傀入场、血条与计数正常。
- **测试方法记录**：约 20 FPS 的模拟器上 `adb shell input tap`（≈50 ms）会被漏掉，
  改用 150–200 ms 按压（`input swipe x y x y 200`）后稳定命中；真机 60 FPS 是否需要同样时长未验证。
- **构建流程**：Unity 6.3 的增量 Gradle 步骤会把 `data.unity3d` 重复打进 APK（83.4 MB → 129.7 MB），
  本次遇到两次；`Build-P0Android.ps1` 现在默认先清 `Library/Bee/Android/Prj/IL2CPP/Gradle`，
  需要增量时显式传 `-Incremental`。

## [p10] 2026-09-27

- 内容：第二关「招摇草坡」接入（双路线、12 塔位、10 波、初始灵材 320），南山地图第 2 节点可玩；
- 表现：P8 社兵八姿态与柔边接触阴影、P9 四塔底座与三姿态操作者、P10 墨傀 12 姿态与散墨死亡；
- 音频：运行时合成 11 类战斗音与山风环境声（无第三方音频素材）；
- 字体：菜单与战斗共用 `ChineseGameFont` 解析链（尚未内置可分发字体）；
- 存档：`campaign-progress-v1.json` 版本化进度，主档校验失败回退 `.bak`；
- 验证：EditMode 98 例、PlayMode 27 例通过（`artifacts/test-results/p10-playmode-verified.xml`）；
- 未完成：真机整局验收、第二关试玩与平衡、字体回退画面检查。

## [p7] 2026-09-12

- 表现管线：`PrototypeBattle` 事件 → `CombatVisualTimeline`（Windup/Release/Flight/Impact）→ `TowerActionRig` + `CombatFeedbackLayer`；
- 美术：离线烘焙 `EnemyWalkP7` 图集与四塔去人物塔基；
- 模型工作台：`ModelWorkshop` / `ModelPreview` 场景 / `ModelLayerDiagnostic`；
- 构建：`tools/android/Build-P0Android.ps1` 源码指纹 + 产物校验，`Deploy-LatestP0ToDevice.ps1` 真机部署；
- 产物：`artifacts/android/ShanhaiTD-P7-0.0.8.apk`（145 MB，调试签名）；
- 未完成：真机整局、8 人盲测。

## [p0-p6] 2026-08-10 → 2026-09-06

P0 灰盒到 M6 美术对齐的连续切片：

- M1 外壳（主菜单 / 南山地图 / 战斗 / 结算四页闭环）；
- M2 统一结算与星级（≥12 两枚、≥18 三枚）；
- M3 塔三级升级、出售返还 70%、5 类敌人、10 波；
- M4 首轮平衡（黄金场景：多阵容可通关、单塔必败）；
- M5 双路径（南线 + 北线）与结算返回修复；
- M6 手绘背景接入后的塔位重校与 letterbox 对齐；
- 产物：`ShanhaiTD-P0-0.0.1.apk` → `ShanhaiTD-P6-0.0.7.apk`。
