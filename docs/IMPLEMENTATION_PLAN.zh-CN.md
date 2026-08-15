# 实施顺序与 P0 开工清单

## 1. 当前环境

2026-08-10 检查结果：

- Git 已安装；
- Git LFS 3.5.1 已安装并为当前仓库初始化；
- 工作区已初始化为 `main` 分支，但尚未创建首个提交；
- Unity Hub 3.20.0 已安装在 `F:\Unity\Unity Hub\Unity Hub.exe`，Unity Personal 许可已激活；
- 错误的 `6000.5.7f1` 队列已取消；Hub 已退出；
- Unity 官方 CLI `1.0.0-beta.3` 已安装并通过 SHA-256 校验，用于代替已弃用且在本机无响应的 Hub CLI；
- `Unity 6.3 LTS 6000.3.21f1` 已安装到标准 Hub 目录，编辑器版本、签名、Hub 登记与 Unity Personal 许可证均已校验；
- 正式 Universal 2D 工程已创建在 `E:\War_With_Nan\game`，`ProjectVersion.txt`、URP 2D 设置与 `packages-lock.json` 已验证；
- P0 引导代码已由 Unity 实际编译，Force Text、Visible Meta Files、Linear、横屏、Input System Only 与 Android P0 参数已写入，`Boot.unity` 已由 Editor API 生成；
- Android Build Support 与完整配套工具链已安装，并通过安装器 `VerifyOnly` 复核：OpenJDK 17.0.18、NDK r27c、CMake 3.22.1、Build Tools 36、Platform Tools 36、Android API 34 / 35 / 36 与 Command-line Tools 16.0；
- Command-line Tools 的官方短 SDK 路径别名已解决 Windows `MAX_PATH` 限制，Unity 会自动使用该别名；未修改系统长路径策略，也未创建目录联接；
- 首次 Gradle 依赖已通过本机代理下载并一次性缓存，后续构建可直接复用；
- 正式 P0 D2 Development APK 已构建到 `artifacts/android/ShanhaiTD-P0-0.0.1.apk`，大小 59,776,056 字节，SHA-256 为 `474643BB62155A036008734E5B5B75E1CECAB72913AF921136F16FECF18C9070`；
- APK 已通过 V2 签名、zipalign 与 aapt2 检查；包名为 `com.shanhaitd.prototype`，最低 / 目标 API 为 26 / 36，仅包含 arm64-v8a；
- D2 已实现 `Core / Content / Battle / Presentation / UI` 程序集边界、ContentId、EntityId、种子随机源、30 Hz BattleClock、暂停 / 2×、命令队列、事件缓冲和最小 BattleSession；10 项 EditMode 测试全部通过；
- Boot 场景现为“缺失时生成、存在时只读校验”，手工与自动构建共用严格场景白名单，模板 SampleScene 已移出 Build Settings；
- Android Studio 位于 `F:\Android_install`，系统 SDK 与 ADB 已存在于用户目录；正式 Unity 构建仍优先使用 Hub 随 Editor 安装的受支持工具链；
- Android 真机为 Xiaomi 17，尚未连接并授权 ADB；系统版本和 Root 状态待连接后读取；
- 未安装独立 .NET SDK；Unity 自带编译链，因此不是 P0 首要阻塞；
- 现有 VS Code 已安装 Microsoft Unity、C#、C# Dev Kit 与 .NET Runtime 扩展；不另装 Visual Studio Community；
- 当前没有纳入计划的 Mac / Xcode / iOS 真机环境。

## 2. 环境闸门

正式写 Unity 代码前完成：

1. ~~在 Hub 中取消错误且卡住的 `6000.5.7f1` 队列并退出 Hub~~（已完成）；
2. ~~接受所需模块许可后，安装 `Unity 6.3 LTS 6000.3.21f1`~~（已完成）；
3. ~~同时安装 Android Build Support、Android SDK & NDK Tools 与 OpenJDK；不要另配系统 Java~~（已完成并通过 `VerifyOnly`）；
4. ~~创建 URP 2D 项目并锁定 `ProjectVersion.txt` 与 `packages-lock.json`~~（已完成）；
5. ~~设置 Visible Meta Files、Force Text、线性颜色空间和横屏~~（已完成）；
6. ~~配置 UnityYAMLMerge~~（已完成）；
7. 在 Android 真机运行一个只有背景和版本号的空包（APK 已构建并完成静态校验，待 Xiaomi 17 连接 ADB 后安装与启动）；
8. 记录实际 Editor、SDK、NDK、OpenJDK、ADB 与目标手机版本（构建机工具版本已记录，目标手机信息待采集）；
9. iOS 记录为 P1 之后的外部依赖，不消耗本轮预算和工时。

独立 .NET SDK 可在需要命令行工具或外部测试项目时再装，不阻塞 Unity P0。

## 3. P0 默认假设

在用户没有进一步指定时使用：

- 内部代码代号与命名空间：`ShanhaiTD`；
- Android 优先开发，iOS 保留兼容并在 P1 前验证；
- 横屏、URP、2D 占位图形；
- 目标比例先以 16:9 设计，同时验证 19.5:9 与 4:3；
- P0 不做最终美术、剧情、英雄、终阶分支、支付、分析和云存档；
- P0 只有标准难度；
- 鼠标与触控走同一 Input Adapter；
- 代码和数据必须有最小自动测试，不接受“先写完以后再测”。

## 4. P0 工作包

| 顺序 | 工作包 | 交付物 | 验收 |
| ---: | --- | --- | --- |
| 0 | 项目基础 | Unity 工程、asmdef、Git 设置、Android 空包 | Fresh Open 可编译，真机启动 |
| 1 | Foundation | ContentId、EntityId、结果类型、BattleClock、SeededRandom | EditMode 单测通过 |
| 2 | 内容定义 | Tower / Enemy / Level / Wave / Balance ScriptableObject | 重复 ID 和断引用可报错 |
| 3 | 地图路径 | PathAuthoring、Bake、入口出口、敌人沿路移动 | 5 类敌人都可到达终点 |
| 4 | 战斗核心 | BattleSession、固定 Tick、命令队列、事件缓冲 | 无场景可跑固定 Tick |
| 5 | 敌人与胜负 | 生成、移动、生命、死亡、漏怪、完整度 | 敌人死亡 / 漏过行为正确 |
| 6 | 三类塔 | 机弩、戍卫、抛石，建造、索敌、攻击、阻挡 | 三塔各解决一种波次问题 |
| 7 | 经济与升级 | 金币、击杀奖励、三级升级、出售 | 所有花费由命令验证 |
| 8 | 波次 | 10 波、固定补给、胜负判定；提前召波为 Stretch | 最后一波和延迟生成无软锁 |
| 9 | 表现与 UI | 几何视图、HUD、范围、速度、暂停、结果页 | 手机屏可读、单指可操作 |
| 10 | 工具与测试 | Validate、Play From Wave、黄金场景、压力场景 | Preflight 全绿 |
| 11 | Android 包 | Development APK、性能记录、前后台恢复 | 目标真机完成一局 |
| 12 | 盲测 | 至少 8 名非亲友、统一问卷和战斗日志 | 达成 P0 退出条件 |

## 5. P0：15 天 / 75 小时硬排期

| 天 | 5 小时内容 | 当日硬验收 |
| ---: | --- | --- |
| D1 | 3h 环境与 Android 模块；1h 创建 URP 2D 工程；1h 空包 | 手机可安装并启动空场景；未通过则 D2 继续环境 |
| D2 | asmdef、ID / 内容骨架、30 Hz BattleClock、命令 / 事件最小框架、EditMode 冒烟测试 | 无场景战斗 Tick 可运行，测试全绿 |
| D3 | 单条折线路径、Bake 数据、敌人逻辑移动与表现同步 | 普通敌人连续 10 次稳定抵达终点 |
| D4 | 生命、伤害、死亡、漏怪、关隘完整度、击杀奖励与 5 类敌人数据 | 五类敌人均能生成、死亡或漏过 |
| D5 | 固定建造点、鼠标 / 触控命令、金币、建造、三级纯数值升级与出售 | 非法消费被拒绝，金币不会为负 |
| D6 | 机弩：范围、索敌、快速直伤、对空与三级数据 | 能稳定处理飞行和单体波 |
| D7 | 抛石：地面范围伤害、溅射与三级数据 | 对密集波明显优于机弩；逻辑即时判伤 |
| D8 | 戍卫：逻辑守卫、阻挡、受伤、阵亡与复归；飞行绕过 | 能截停快速地面敌；不做通用寻路 |
| D9 | 波次调度、倒计时、10 波、胜利、失败与重开 | 从开始到结算完整跑通，无生成软锁 |
| D10 | 五敌反制矩阵、初始金币、造价、奖励与首轮平衡 | 至少 2 种布局可通关，三塔均有用途 |
| D11 | HUD、塔菜单、范围预览、暂停、结算、横屏触控与安全区 | 单指可完成全局，手机文字可读 |
| D12 | 内容校验、经济 / 伤害 / 波次测试、脚本化通关与回归 | 一条预设建造脚本可无场景跑完 10 波 |
| D13 | Android Development 包、前后台恢复、性能压力与触控修复 | 目标手机连续完成 3 局，峰值稳定 30 FPS |
| D14 | 风险缓冲；无阻塞时制作试玩包、问卷并组织 3–5 人盲测 | 先清阻断 Bug，不用新功能挤掉稳定性 |
| D15 | 风险缓冲、高频问题修复、最终回归、归档 APK、Go / No-Go | 给出通过、继续迭代或停止的明确结论 |

D14–D15 的 10 小时是风险缓冲，不预先承诺新功能。只有 D13 验收全部通过后，才按顺序考虑 2×、提前召波、可移动集结点、目标优先级、临时音效与日志导出。

截至 2026-08-10，D1 的电脑端环境、完整 Android 工具链、工程创建和 Development APK 已完成，仅剩 Xiaomi 17 的 ADB 授权、安装、启动和设备信息采集；D2 Foundation 与 10 项 EditMode 测试也已完成。下一实现切片是 D3 的折线路径、单敌人生成 / 移动 / 漏怪及几何表现。当前 APK 仍是基础工程验证包，不代表玩法或成品已经完成。

### M1 / M2 追加进度（2026-08-12）

在 P0 战斗排期之外，先完成了游戏外壳与结算两小步（约一个工作日 + 收尾）：

- **M1 游戏外壳与基础导航**：启动进入主菜单；`AppFlowController` 成为唯一页面总管（MainMenu / CampaignMap / Battle / Result）；南山地图登记 7 节点（仅卷角驿可玩）；锁定节点只提示"此段山卷尚未展开"；卷角驿有关卡卡片（敌情预览）；战斗控制器改为由 flow 创建与启停（`BeginBattle` / `StopBattle`），不再自动启动；暂停面板新增"返回南山"（含放弃本局确认）。外壳 UI 使用 uGUI 运行时自建，Boot 场景与 `ProjectBootstrap` 契约零改动。
- **M2 结算与临时进度**：战斗结束进入统一结算页（`BattleResultView`，胜负同一面板，失败可"再战一次"）；按剩余完整度计算 1–3 卷印（≥12 两枚、≥18 三枚，规则在 `ShanhaiTD.Meta.StarRating`）；`CampaignProgress` 记录胜利解锁目录中下一节点并保留最佳星级；地图节点按进度渲染（锁定 / 已解锁 / 星级）。
- 新增 `ShanhaiTD.Meta` 程序集；`ShanhaiTD.UI` 引用 Meta；EditMode 新增 Meta 规则测试，PlayMode 新增结算链路测试。
- 验证：批量编译通过；EditMode 46/46、PlayMode 4/4 全绿；Boot 场景、Android 构建流程与 `PrototypeBattle` 战斗核心均未改动。
- 进度仅存在于当前运行内；**M3 将落地版本化本地存档**（ProfileSave 骨架、Schema 迁移与损坏恢复按架构文档第 11 节执行）。

下一实现切片二选一：按 P0 排期继续 D3 战斗内容（路径、波次、塔升级、经济），或先做 M3 本地存档。建议先继续战斗内容，让灰盒玩法尽早成形；M3 存档在玩法基本可玩后一次到位。

### M3 战斗内容追加进度（2026-08-13）

在 M1/M2 外壳与结算之后，把"卷角驿"从 3 敌 4 波升级为可通关、可重玩的 P0 灰盒关卡（合并覆盖 D5 / D9 / D10 的部分内容）：

- **塔升级与出售**：新增 `TowerLevelStats` 三级曲线与 `PrototypeContent.GetTowerStats(kind, level)`，L1 与既有 `TowerDefinition` 保持一致（EditMode 测试强制，防止数据分叉）；`PrototypeBattle` 新增 `TryUpgradeTower`（满级 / 金币不足 / 无塔拒绝）与 `SellTower`（返还已投入 70%，无塔返回 -1）；战斗 HUD 点击已有塔弹出升级 / 出售面板，塔位显示 `Lv.N`。
- **5 类敌人**：新增山獐（普通）、墨鸦（飞行，本轮仅以速度 / 血量区分，不做对空免疫机制，留给后续战斗迭代）。
- **10 波内容**：按"教学 → 验证 → 组合 → 扭转 → 考试"重排 10 波，新增波次完成固定补给（`WaveDefinition.FixedSupply`，约 30% 经济来源）。
- 验证：批量编译通过；EditMode 59/59、PlayMode 4/4 全绿；Boot 场景、Android 构建流程与 `PrototypeBattle` 其余行为未改动。
- 未做（明确留后）：`BattleSession` 与 `PrototypeBattle` 集成、终阶双分支、提前召波、飞行对空免疫、英雄 / 图印。

下一步建议：先做 **M4 首轮平衡与脚本化通关**（D10/D12）——用命令脚本跑通 10 波、验证"至少 2 种布局可通关、三塔各有用途"，再决定是否进入真机打包或 M3 本地存档。

### M4 首轮平衡与脚本化通关（2026-08-13）

- 用无渲染脚本跑通 10 波黄金场景（`BalanceSmokeTests`，固定种子）：四塔齐备以约 14 完整度通关（有挑战非碾压）；三塔（去破甲 / 去范围）仍可通关；单塔必败。满足 P0"至少 2 种布局可通关、塔职不可互换"的验收。
- 首轮平衡调整：射程与伤害整体上调、初始金币 240→300；甲魈护甲 16→40 让破甲塔（司灵）不可替代；燧火溅射半径提升、破甲降为 0，明确"清集群"与"破重甲"职责分离。这些是起调值，待盲测数据替换。
- 职责差异另有聚焦 EditMode 单测（破甲优于机弩、溅射命中集群、社兵减速）。
- 验证：批量编译通过；EditMode 62/62、PlayMode 4/4 全绿；Boot 场景、Android 构建流程未改动。

## 6. P0 退出条件

### 15 天技术交付

- 目标 Android 手机连续完成 3 局，无崩溃、软锁或无法操作；
- 胜利、失败、暂停、重开与前后台恢复正确；
- 三塔、五敌、十波完整可用，至少 2 种布局可通关；
- 峰值战斗稳定 30 FPS；
- Fresh Open 可编译，核心 EditMode 测试全绿。

### 真正的玩法验证

- 90% 测试者能在 3 分钟内理解建塔、升级、波次和关隘；
- 大多数测试者无需口头帮助完成一局；
- 至少出现 3 种成功布局；
- 三类塔都有不可替代的用途；
- 玩家失败后能说明原因；
- 至少一半测试者愿意主动再玩一局或尝试更高评价；
- 累计至少 8 名目标玩家盲测；15 天内先争取 3–5 名；
- 没有最终美术也能证明基础循环有趣。

若只达到技术交付，应称为“P0 测试候选版”，不能宣称玩法已经验证。未达到时先改核心，不以增加英雄、剧情、随机成长或美术包装掩盖问题。

## 7. P1 启动顺序

P0 通过后依次实现：

1. 第四类方术塔与统一伤害 / 状态管线；
2. 八个终阶分支和每支一个代表能力；
3. 兵营集结、英雄与两枚图印；
4. Level Workbench 与四关内容；
5. 首领阶段、正名和挑战规则；
6. 战役 Shell、剧情、本地化键与存档检查点；
7. 第一张最终品质场景；
8. Android / iOS、购买恢复和性能验证；
9. 30–50 人盲测、价格测试与商业版 Go / No-Go。

## 8. 仍需用户确认

为了估算成品而不是只写原型，需要：

- Android 系统版本与是否 Root；
- 用户目前在程序、Unity、美术、音频和发行上的熟悉程度；
- 中国大陆是否必须与海外同步首发；
- 计划从哪里招募 3–5 名首轮试玩者、之后如何补足至少 8 名。

已确认：单人负责人 + Codex、15 天 × 5 小时、100 美元、个人主体、Android 优先、法定居住地与收款银行均在中国大陆、Xiaomi 17 真机。剩余问题不阻塞 P0 编程，但会影响测试与商业版排期。
