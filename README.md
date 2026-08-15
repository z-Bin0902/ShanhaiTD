# 山海·正名（暂定名）

一款以《山海经》为第一部文化母体，采用手工关卡、四塔双分支、可移动英雄与机制型首领的横屏单机塔防游戏。

当前阶段：P0 D2 基础层。Unity Android 工具链已完整验证，首个 Development APK 已构建，30 Hz 战斗基础层与自动测试已落地；Xiaomi 17 尚未连接 ADB，因此真机安装与启动仍待完成。M1 游戏外壳（主菜单 → 南山地图 → 卷角驿 → 返回）、M2 结算与临时进度（胜负统一结算、1–3 卷印、胜利解锁下一节点、会话内进度）与 M3 战斗内容（塔三级升级、出售返还、5 类敌人、10 波、波次补给）已实现并通过自动测试。可玩的塔防关卡、剧情内容与可上架成品均尚未完成。

## 当前可验证基线（2026-08-10）

- Unity 6.3 LTS `6000.3.21f1` 及配套 Android 工具链已通过只校验模式复核；
- P0 D2 Development 包：`artifacts/android/ShanhaiTD-P0-0.0.1.apk`（59,776,056 字节）；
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

## 仓库布局

- `game/`：正式 Unity 6.3 LTS Universal 2D 工程；
- `docs/`：产品、玩法、剧情、技术与发行文档；
- `tools/`：环境安装、校验与后续构建工具；
- `artifacts/`：本地构建与验证产物，不作为 Unity 工程目录。

## 产品目标

- 首发顺序：Android / Google Play 优先；iOS 在预算与 Mac / iPhone 条件具备后跟进
- 核心体验：经典手工关卡塔防、四类工事双分支、英雄走位、敌人反制、机制型异兽首领
- 商业模式：免费序章 + 一次性解锁完整版；后续可做内容型资料片
- 原则：完整离线体验、无体力、无抽卡、不依赖持续联网服务

## 文档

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

> 项目名、世界观名词与商业参数均为工作版本；在商标、商店重名和用户测试完成前不作为最终结论。
