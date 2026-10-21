# 软件架构（工作稿）

## 1. 架构目标

内部代号暂用 `ShanhaiTD`，避免正式产品改名时重命名全部代码。

架构必须同时满足：

- P0 能在约 2 周内做出 1 图、3 塔、5 敌、10 波的灰盒；
- P1 能扩展到四塔八分支、英雄、首领、剧情和挑战模式；
- 商业版可以接入 iOS、Google Play 与中国大陆渠道，而不让渠道 SDK 污染战斗代码；
- 普通 C# 规则可自动测试，MonoBehaviour 主要承担输入和表现；
- 数据、存档与内容 ID 从第一版可迁移，避免上线后无法兼容旧版本；
- 不为不存在的需求预建大型框架。

## 2. 技术基线

- Unity 6.3 LTS，创建项目后锁定具体补丁版本；
- C#、IL2CPP、ARM64、URP、横屏 2D/2.5D；
- Unity Input System；
- P1 起使用 Addressables 与 Localization；
- UGUI + TextMeshPro；
- Unity Test Framework；
- Git + Git LFS；
- 不在 P0 引入 ECS、Zenject/VContainer、UniTask、Odin、行为树或第三方通用技能框架。

第三方包必须有明确问题、移动端维护记录、许可证和退出方案后才可加入。

## 3. 总体分层

```mermaid
flowchart TD
    Input["触控 / UI 输入"] --> Command["BattleCommand"]
    Command --> Session["BattleSession 应用层"]
    Session --> Domain["战斗规则与运行状态"]
    Content["只读内容定义"] --> Domain
    Domain --> Events["BattleEventBuffer"]
    Events --> View["场景 / 动画 / VFX / 音频"]
    Events --> HUD["战斗 HUD"]
    Result["BattleResult"] --> Meta["战役进度 / 解锁"]
    Meta --> Save["版本化本地存档"]
    Platform["商店 / 云存档 / 隐私适配"] --> Meta
```

核心规则：

- 输入不能直接修改金币、塔、敌人或存档；
- View 不拥有攻击力、生命值、冷却和波次等权威状态；
- 战斗域不引用支付、广告、分析、具体 UI 或渠道 SDK；
- 不使用跨全项目的静态事件总线；每局事件属于自己的 `BattleSession`；
- ScriptableObject 是编辑数据，不是战斗中的可变状态。

## 4. 代码与 Assembly Definition

### P0 实际创建

```text
ShanhaiTD.Core
ShanhaiTD.Content
ShanhaiTD.Battle
ShanhaiTD.Presentation
ShanhaiTD.UI
ShanhaiTD.Editor
ShanhaiTD.Tests.EditMode
ShanhaiTD.Tests.PlayMode
```

P0 先保持少量程序集，缩短编译和调试成本。进入 P1 后按真实边界拆为：

```text
ShanhaiTD.Core
├─ 无玩法含义的 ID、时钟、随机数接口、状态机、结果类型

ShanhaiTD.Content.Runtime
├─ 只读运行定义、ContentCatalog

ShanhaiTD.Content.Authoring
├─ ScriptableObject 与导入逻辑

ShanhaiTD.Battle.Domain
├─ 地图、经济、波次、塔、单位、英雄、技能、状态、胜负

ShanhaiTD.Battle.Presentation
├─ MonoBehaviour、动画、对象池、音画与场景绑定

ShanhaiTD.Meta
├─ 战役地图、卷印、解锁、军略、权益

ShanhaiTD.Persistence
├─ 文件存储、存档快照、备份与迁移

ShanhaiTD.Narrative
├─ 关前/关后演出、战中事件与博物志

ShanhaiTD.Platform
├─ 商店、云存档、隐私、触觉、成就等接口与适配器

ShanhaiTD.UI
├─ Shell、菜单、HUD、设置与无障碍

ShanhaiTD.Application
├─ 应用状态、用例编排与战斗加载

ShanhaiTD.Bootstrap
└─ 唯一组合根、场景状态机与生命周期
```

依赖方向：

```mermaid
flowchart LR
    ContentRuntime["Content.Runtime"] -->|depends on| Core
    BattleDomain["Battle.Domain"] -->|depends on| Core
    BattleDomain -->|depends on| ContentRuntime
    BattleView["Battle.Presentation"] -->|depends on| BattleDomain
    Meta -->|depends on| Core
    Meta -->|depends on| ContentRuntime
    Persistence -->|depends on| Core
    Persistence -->|depends on| Meta
    Narrative -->|depends on| Core
    Narrative -->|depends on| ContentRuntime
    Platform -->|depends on| Core
    Application -->|depends on| BattleDomain
    Application -->|depends on| Meta
    Bootstrap -->|depends on| Application
    Bootstrap -->|depends on| BattleView
    Bootstrap -->|depends on| Narrative
    Bootstrap -->|depends on| Platform
    Bootstrap -->|depends on| UI
```

箭头统一表示“左侧依赖右侧”。`Core` 不引用任何游戏模块，`Battle.Domain` 只引用 `Core` 和 `Content.Runtime`，`Bootstrap` 可以引用所有需要组装的上层对象。任何循环依赖都视为构建错误。

## 5. 目录结构

```text
Assets/
└─ _Game/
   ├─ Runtime/
   │  ├─ Bootstrap/
   │  ├─ Core/
   │  ├─ Content/
   │  ├─ Battle/
   │  │  ├─ Domain/
   │  │  └─ Presentation/
   │  ├─ Meta/
   │  ├─ Narrative/
   │  ├─ Platform/
   │  └─ UI/
   ├─ Editor/
   ├─ Tests/
   │  ├─ EditMode/
   │  └─ PlayMode/
   ├─ Content/
   │  ├─ Definitions/
   │  ├─ Levels/
   │  ├─ Localization/
   │  ├─ Art/
   │  └─ Audio/
   └─ Scenes/
      ├─ Boot.unity
      ├─ Shell.unity
      └─ Battle/
```

禁止把业务资源放在 `Resources/`。P0 用场景直接引用；P1 内容增多后迁移到 Addressables。

## 6. 游戏生命周期

```mermaid
stateDiagram-v2
    [*] --> Boot
    Boot --> MainMenu
    MainMenu --> CampaignMap
    CampaignMap --> LoadingBattle
    LoadingBattle --> Battle
    Battle --> BattleResult
    BattleResult --> CampaignMap
    Battle --> Paused
    Paused --> Battle
    MainMenu --> Settings
    CampaignMap --> Settings
```

- `GameBootstrap` 是唯一组合根，手动创建服务并注入依赖；
- `GameStateMachine` 管理场景、UI 和资源生命周期；
- 所有异步加载绑定状态级 `CancellationToken`，离开状态后不得继续回调旧场景；
- 支付、分析或云服务初始化失败不能阻止已解锁的离线主线启动；
- Boot 场景保持最小，不承载具体关卡对象。

## 7. 战斗会话

> **实现现状（2026-10 核对）**：线上运行的是 `PrototypeBattle`——单类、自持 tick 计数器、以
> `PrototypeCombatEvent` 作为不可变表现事件。`BattleSession` / `BattleClock` /
> `BattleCommandQueue` / `BattleEventBuffer` 目前只被测试引用，未接入 `FirstBattleController`。
> 因此下文的会话树、命令队列与 30 Hz `BattleClock` 属于**目标形态**；在两者合并或删除骨架之前，
> 修改战斗行为请以 `PrototypeBattle` 为准，不要照本节改代码。

每进入关卡创建一个新的 `BattleSession`：

```text
BattleSession
├─ BattleClock
├─ CommandQueue
├─ BattleState
│  ├─ EconomyState
│  ├─ WaveState
│  ├─ TowerState
│  ├─ UnitState
│  ├─ HeroState
│  └─ ObjectiveState
├─ Systems
│  ├─ CommandSystem
│  ├─ WaveSystem
│  ├─ MovementSystem
│  ├─ TargetingSystem
│  ├─ AbilitySystem
│  ├─ CombatSystem
│  ├─ StatusSystem
│  ├─ DeathLeakSystem
│  └─ ObjectiveSystem
├─ BattleEventBuffer
└─ SeededRandom
```

P0 使用普通对象集合和系统类，不使用 ECS。运行时实体有稳定的 `EntityId`，内容使用稳定 `ContentId`，两者不可混用。

### 固定步进

- 战斗逻辑默认 30 Hz 固定步进；表现按设备帧率插值；
- 暂停和 2× 速度由 `BattleClock` 控制，不让业务代码各自读取 `Time.timeScale`；
- 每帧限制最大追赶步数，避免低帧率时进入“追赶螺旋”；
- 随机行为只使用本局种子化随机源；
- 不承诺跨平台逐位确定性，但记录关卡版本、种子和玩家命令，方便复现问题。

### 每 Tick 顺序

```text
1. 消费玩家命令
2. 波次计时、冷却与状态计时
3. 生成单位，结算周期效果与此前死亡
4. 地面移动、阻挡与交战关系
5. 重建 / 更新空间索引
6. 索敌、AI 与技能决策
7. 普攻、投射物、伤害与治疗请求
8. 统一结算伤害、死亡、奖励与漏怪
9. 波次、首领阶段、目标与胜负
10. 输出只读快照并统一发出战斗事件
```

生命、伤害、金币使用整数，冷却和持续时间保存为 Tick 数；位置允许浮点。死亡实体在统一结算阶段移除，不能在集合遍历中即时删除。更新顺序是规则的一部分，必须有自动测试，不能依赖 MonoBehaviour 的脚本执行顺序、协程、动画事件或 Unity Physics 决定伤害。

## 8. 命令与事件

输入被转换为明确命令：

```text
BuildTowerCommand
UpgradeTowerCommand
SellTowerCommand
SetRallyPointCommand
MoveHeroCommand
CastTacticCommand
CallWaveEarlyCommand
PauseBattleCommand
```

命令由 `BattleSession` 验证：建造点是否合法、金币是否足够、冷却是否完成、目标是否有效。失败返回带原因码的 `CommandResult`，UI 负责展示，不在规则层弹窗。

规则变化产生事件：

```text
TowerBuiltEvent
CurrencyChangedEvent
UnitSpawnedEvent
DamageAppliedEvent
StatusChangedEvent
UnitDiedEvent
EnemyLeakedEvent
WaveStartedEvent
BossPhaseChangedEvent
BattleEndedEvent
```

事件驱动表现、音频、HUD 和调试记录；表现播放完毕不能反向决定规则结果。

## 9. 数据驱动边界

编辑数据使用 ScriptableObject，进入战斗时构建只读运行定义：

```text
TowerDefinition
TowerUpgradeDefinition
AttackDefinition
EnemyDefinition
HeroDefinition
AbilityDefinition
StatusEffectDefinition
LevelDefinition
WaveDefinition
NarrativeSequenceDefinition
ProgressionDefinition
BalanceSettings
```

每项内容必须有：

- 永不复用的稳定字符串 ID；
- Schema 版本；
- 本地化键；
- 明确默认值和范围；
- 引用完整性与重复 ID 校验；
- 内容版本，用于战斗日志和存档迁移。

P0 不做通用“技能节点图”。先实现少量攻击与效果策略；P1 再把反复出现的行为抽成 `Damage`、`ApplyStatus`、`SpawnUnit`、`AreaQuery`、`ModifyStat` 等小型效果原语。复杂首领技能允许写专用代码，避免为一次性机制扭曲通用框架。

## 10. 地图、寻路与索敌

- 主线路径由编辑器预烘焙为 waypoint / spline；
- 固定营造点和守卫集结区域由 `LevelDefinition` 引用；
- 普通敌人只保存路径 ID、段索引和段内进度，不逐帧运行 A*；
- 少数改道关卡只在机关切换时重算合法路线；
- 敌人索引使用分路段空间桶，塔不遍历全场所有单位；
- 目标优先级是数据：最靠近终点、生命最低、飞行优先、标记优先等；
- 兵营单位只在许可区域内寻敌，避免任意全图导航。
- P1 英雄使用设计师烘焙的移动图，仅在玩家下令时执行一次 A*，不逐帧重新寻路。

## 11. 存档

分为：

```text
ProfileSave      战役、卷印、英雄、解锁、博物志
SettingsSave     音画、语言、无障碍、触觉
EntitlementSave  完整版 / DLC 权益缓存
BattleResumeSave 可选的波次间断点
```

- `SaveEnvelope` 保存 Schema、游戏版本、时间戳、校验值和负载；
- 写入临时文件后原子替换，并保留上一版备份；
- 从 P1 起测试 N-1、N-2 迁移；
- 存档损坏优先恢复备份，不封禁单机玩家；
- 商店收据负责恢复付费权益，本地加密只提高普通修改门槛；
- P0 不承诺持久战役进度；P1 先实现“波次开始检查点”恢复，不序列化飞行中的投射物、半次攻击和动画状态。
- 如果商业测试证明必须任意时刻恢复，再扩展完整 Battle Snapshot；不在 P1 预付这一复杂度。

## 12. 平台边界

玩法与 Meta 只依赖接口：

```text
IStoreBilling
IEntitlementVerifier
ICloudSave
IAnalytics
ICrashReporter
IPrivacyConsent
IHaptics
IAchievements
IReviewPrompt
```

提供 `Offline/Mock` 实现，使编辑器、自动测试和无商店包可以完整游玩。Apple、Google Play 和中国大陆渠道分别放在独立程序集与 Build Profile 中；渠道预处理器宏不得进入战斗域。

## 13. 性能预算

- 中端目标机 60 FPS，最低支持档稳定 30 FPS；
- 战斗逻辑 30 Hz；
- 中端逻辑模拟平均预算不超过 4 ms，最低档不超过 8 ms；
- 敌人、守卫、投射物、伤害数字与特效对象池化；
- 同屏预算起点：150–200 敌人、200–300 投射物；
- 峰值内存起点 400–500 MB，首包起点 250–300 MB；
- 透明水墨和全屏后处理必须以 GPU overdraw 真机测量；
- 稳态热路径尽量零 GC，不使用 LINQ、闭包和字符串拼接；
- 逻辑、渲染、包体数字都是预算，不是承诺，P1 第一个最终画质关卡后校准。

## 14. 分阶段实现

### P0

- 5 个运行程序集和 2 个测试程序集；
- Boot → 单关 Battle → Result；
- 固定路径、营造点、3 塔、5 敌、10 波、金币、升级、出售、漏怪；
- ScriptableObject 定义、内容目录、基础校验；
- EditMode 规则测试与一个 PlayMode 冒烟测试；
- 不接 Addressables、支付、分析、云存档或剧情系统。

### P1

- 拆 Battle Domain / Presentation；
- 四塔八分支、兵营集结、英雄、图印、Boss、挑战模式；
- 战役 Shell、剧情、存档迁移、本地化框架；
- Addressables、本地内容校验、波次编辑辅助；
- Android 真机性能与 iOS 空包链路；
- Mock 商店和一次沙盒恢复购买验证。

### 商业版

- 5 章内容管线、完整进度与博物志；
- 各商店适配、隐私、崩溃监控、可选云存档；
- 自动化构建、设备矩阵、商店素材与发行包；
- 版本升级、存档迁移、客服诊断包和发布回滚流程。

## 15. 明确不做

- 全局 Service Locator 或到处使用静态单例；
- 让 MonoBehaviour 成为规则唯一来源；
- 为所有技能创建万能可视化脚本语言；
- 每个敌人一个 `Update()` 再全场扫描目标；
- 运行时通过对象名称或数组下标保存进度；
- 在玩法程序集直接调用 Apple、Google 或安卓渠道 SDK；
- P0 期间优化尚未出现的 40 关内容问题。

## 16. 架构验收

- EditMode 测试可在不加载场景的情况下跑完 10 波并得到稳定结果；
- 将塔或敌人视图替换成几何图形，不影响战斗规则；
- 换成 Mock 商店后，完整游戏流程仍能运行；
- 新增普通敌人只需配置和已有行为组合，不修改 WaveSystem；
- 新关卡不需要复制战斗管理器；
- 战斗退出后没有残留订阅、协程、异步回调或 DontDestroyOnLoad 场景对象；
- 内容 ID 重复、路线断裂、负数造价和缺失本地化键会在构建前失败。

参考：

- Unity 6 支持周期：<https://unity.com/releases/unity-6/support>
- Addressables：<https://docs.unity3d.com/Manual/com.unity.addressables.html>
- Input System：<https://docs.unity3d.com/Manual/com.unity.inputsystem.html>
- Android 环境：<https://docs.unity3d.com/Manual/android-sdksetup.html>
