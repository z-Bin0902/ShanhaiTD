# 内容、测试与构建流水线（工作稿）

## 1. 目标

真正的量产风险不是“能否写出一个塔”，而是第 8 关以后是否仍需程序员手接、配置错误是否能在构建前发现、平衡修改是否会破坏旧关、不同渠道包是否互相污染。

```mermaid
flowchart TD
    Source["关卡场景 + ScriptableObject + 本地化表"] --> Validate["Validate"]
    Validate --> Bake["确定性 Bake"]
    Bake --> Catalog["只读 ContentCatalog"]
    Catalog --> Runtime["Battle Runtime"]
    Catalog --> Sim["无渲染平衡模拟"]
    Catalog --> CI["CI 测试与构建"]
    CI --> Artifacts["Android / iOS / 渠道制品 + 符号 + 构建清单"]
```

## 2. 内容唯一真源

- 空间内容：Unity 场景中的路径、入口、出口、营造点、集结区、机关和表现锚点；
- 数值和组合：ScriptableObject；
- 剧情正文：本地化表，关卡和波次只引用 `DialogueCueId`；
- 运行时：Bake 后的只读 DTO / ContentCatalog；
- 战斗代码不使用 `AssetDatabase`，不扫描 `Resources`，不靠对象名称找内容；
- 稳定 Content ID 与 Unity GUID 分离，已上线 ID 永不复用。

建议公共头：

```text
ContentHeader
├─ id
├─ schemaVersion
├─ contentRevision
├─ tags
└─ provenance / review metadata（编辑期）
```

波次时间统一用 Tick，生命、金币和基础伤害优先用整数；难度采用“基础波次 + 少量显式 override”，不复制三套完整波次。

## 3. 关卡 Bake

场景 Authoring 组件：

```text
PathAuthoring
SpawnGateAuthoring
GoalAuthoring
BuildSpotAuthoring
RallyAreaAuthoring
HeroWalkGraphAuthoring
MechanicTriggerAuthoring
ViewAnchorAuthoring
```

Bake 输出 `LevelRuntimeAsset`：采样路径、累计距离、有向连接、入口出口、营造点、英雄移动图、机关 ID 与触发条件。Battle 只读取 Bake 结果，不在开局扫描场景 GameObject。

Bake 必须确定性：相同输入得到相同内容哈希；构建清单记录 `contentHash`。

## 4. 工具分阶段

### P0：只做四个高收益能力

- Scene Gizmo 显示路线、入口、出口、营造点和集结区；
- Inspector 编辑 10 波；
- `Validate Current Level`；
- `Play From Wave N` 并可指定随机种子。

P0 不做拖拽时间轴、Excel 双向同步、随机波次生成、AI 自动调参、通用技能图、远程 Addressables 或独立桌面编辑器。

### P1：轻量 Level Workbench

- 场景与波次联动；
- 按路线分轨的波次时间轴；
- 敌人块复制、拖动和批量修改间隔；
- 总时长、军资、敌人 EHP、峰值同屏和路线压力预览；
- 提前召波奖励、剧情 Cue 与机关 Cue；
- 从模板创建普通关、Boss 关和挑战变体；
- 一键 Bake、校验、从任意波启动并输出测试报告。

仍以 Unity Inspector / SceneView 的薄封装为主。

### 商业版

只在真实吞吐证明需要时增加：

- 批量关卡审计和内容状态面板；
- 波次可视化 Diff；
- 难度 / 挑战派生检查；
- 章节包体、内存与图集预算；
- 本地化、授权来源和文化审阅汇总；
- 自动关卡截图与冒烟录像。

自动化规则：某操作每关重复至少 3 次，或一次错误会浪费 30 分钟以上，才值得造工具。

## 5. 校验与构建门禁

校验分 `Error` 和 `Warning`。Error 阻止测试构建和 CI；Warning 的放行必须记录责任人、原因和失效日期。

### 必查项

- Schema：ID 格式、重复 / 废弃 ID、断引用、错误版本；
- 路线：入口可达终点、分流合法、无零长度、飞行 / 地面匹配；
- 场景：营造点不压道路与 UI 禁区，必需相机边界和目标存在；
- 波次：时间非负、间隔大于零、路线和敌人有效、能正常结束；
- 首领：阶段可达、正名只结算一次、不会软锁；
- 塔敌：升级图无环、状态有上限、奖励只发一次、不存在无解组合；
- 体验：敌情预览与实际内容一致，关键机制不只靠颜色；
- 内容：本地化键、Sprite、音效、头像和表现引用完整；
- 资源：尺寸、Pivot、压缩、图集、声道、采样率、命名和授权记录；
- 存档：已上线 ID 未删除 / 重用，N-1 / N-2 样本可迁移；
- 发布：生产包无作弊菜单、Development Build、测试支付和未声明 SDK。

快速检查可在保存时运行；全项目重检只在显式 Preflight 与 CI 执行。`OnValidate` 只报告，不静默批量改写资产。

## 6. 平衡模拟

无渲染模拟器调用与真机相同的 Battle Domain，不能另写一套简化“伪战斗”。

### P0

为固定布局与升级时序建立黄金场景，记录：

- 胜负与结束 Tick；
- 漏怪来源；
- 金币获得、花费与剩余；
- 每塔伤害占比；
- 各波存活时间；
- 峰值敌人和投射物数量。

### P1

每关维护新手保守、设计意图、熟练反制三套命令脚本，多种 Seed 批跑并输出 CSV / HTML。日志包含玩家命令、Seed 和 Content Hash，支持复现失败局。

### 商业版

夜间运行全关 / 全难度关键 Seed，对关键数值做 ±10% 敏感性扫描和历史版本回归。模拟用于发现数值回归、软锁和明显唯一解，不能替代真人判断乐趣。

## 7. 自动化测试

### EditMode

- 伤害、护甲、灵抗、索敌、状态叠加与免疫；
- 金币、出售、升级前置、奖励单次结算；
- 路径进度、阻挡、死亡与漏怪；
- 波次、提前召波、胜负和首领阶段；
- 配置解析、ID 注册、存档迁移和损坏恢复；
- 平台适配器的 Fake Contract Tests。

### PlayMode

- 出生 → 寻路 → 受击 → 死亡 → 发钱；
- 出生 → 到达终点 → 扣完整度；
- 建造、升级、出售、集结、英雄、暂停与 2×；
- 首领阶段、正名、胜负、重开和场景卸载；
- 前后台恢复后计时不跳变。

### 真机

- 安装、冷启动、进入一关、锁屏 / 切后台 / 恢复；
- 安全区、触控、音频焦点、耳机和系统中断；
- 离线启动与已购权益；
- 最低档设备 150 敌人压力场景；
- Release / IL2CPP / 裁剪后的实际包。

## 8. 资源命名、导入与授权

路径和文件名使用 ASCII、无空格、`lower_snake_case`；中文展示名只存在本地化表。

```text
level.chapter01.03
enemy.suanyu.scout
tower.jinu.branch_a

spr_enemy_suanyu_body_a
anim_enemy_suanyu_run
sfx_tower_jinu_fire_01
vfx_status_burn
music_ch01_battle
```

启用 Visible Meta Files 与 Force Text。使用 Default Preset 管理 Sprite、纹理和音频导入，再由检查器报告偏差；不让 AssetPostprocessor 静默修改艺术家源文件。

源文件放在 `ArtSource/` 并使用 LFS，不进入游戏构建。每个外购 / 外包资源保存：作者、来源、合同 / 许可证、发票、允许平台与地域、是否可修改、署名要求。字体、音乐、古籍影印图和博物馆图片分别核权。

P0 直接引用资源；P1 只有在内存和加载分析证明收益后使用本地 Addressables，不做远程热更新。

## 9. Git 与协作

推荐短分支的 trunk-based 流程：

- `main` 始终可构建；
- `feature/<issue>-<name>` 存活 1–3 天；
- 仅发版冻结建立 `release/x.y`，修复同步回 main；
- 不设长期 `develop`；
- main 合并前通过编译、Validate、EditMode 和短 PlayMode；
- 一个关卡同一时间只有一个 owner，避免 Unity YAML 冲突；
- ProjectSettings、Packages、存档 Schema、Build 和平台插件设置需要明确代码所有者。

LFS 用于 PSD / PSB、AI / Clip、Blend / FBX、WAV / FLAC、视频和字体等大二进制源文件。`.unity`、`.prefab`、`.asset`、`.anim`、`.controller` 和 `.meta` 保持普通文本 Git。定期验证 Fresh Clone、LFS 拉取和构建。

签名密钥、证书、API Key 和服务账号不入库；在秘密管理器和离线安全备份中双份保存。

## 10. Preflight、CI 与构建

所有构建走同一个命令行入口，不依赖某台开发机当前打开的设置。

### P0

- 本地 Preflight：导入 / 编译、内容校验、EditMode、Android 开发 APK；
- 两周原型不让远程 CI 配置阻塞玩法，但必须能重复生成真机包。

**已落地（2026-10）**：`tools/ci/Test-Project.ps1` 是上述 Preflight 的最小实现——校验
`Packages/manifest.json`、用 Unity 自带 Roslyn 静态编译六个运行时程序集（不启动编辑器），
可选 `-RunEditModeTests` 与 `-BuildAndroid`。路径从脚本位置与 `UNITY_EDITOR` 推导，不写死盘符。

**未落地**：远程 CI（无 `.github`）、PlayMode 自动回归、内容校验器（关卡仍写在 C# 里）。
本节其余描述属于目标形态。

### P1

- PR / Windows：编译 → 全内容校验 → EditMode → 短 PlayMode → 平衡 Smoke；
- main 夜间：完整模拟 + Android QA APK；
- 有 Mac 后定时生成 iOS Xcode 工程、编译并形成 TestFlight 候选；
- Google Play / Apple 沙盒购买与恢复购买；
- 构建输出 `build-manifest.json`。

```text
gameVersion / storeBuildNumber
gitSha / contentHash
unityVersion / packagesLockHash
channel / locales
saveSchema / contentSchema
utcTimestamp
```

### 商业版

- Android 内测 APK 与 Google Play AAB；
- iOS Archive / IPA、TestFlight 和 App Store；
- 国内渠道只在出版 / 运营合作方和渠道清单确定后接入；
- 人工批准上传，自动递增 Android versionCode / iOS build number；
- 归档 Android mapping / native symbols、Apple dSYM / IL2CPP symbols、日志、SDK 清单和商店素材版本。

参考：

- Unity 命令行构建：<https://docs.unity3d.com/cn/6000.0/Manual/build-command-line.html>
- Unity Test Framework：<https://docs.unity3d.com/Packages/com.unity.test-framework@2.0/manual/edit-mode-vs-play-mode-tests.html>
- Android App Bundle：<https://developer.android.com/guide/app-bundle>
- Apple 测试与发布：<https://developer.apple.com/documentation/xcode/distributing-your-app-for-beta-testing-and-releases>

## 11. 渠道变体

每个渠道一个 `BuildFlavor / ChannelConfig`：

- Application Identifier、名称、图标；
- 包格式、签名和版本号；
- 商店 Provider 与逻辑商品 → SKU 映射；
- Crash / Analytics Provider；
- 隐私清单与允许 SDK；
- 系统版本、CPU、语言和网络能力。

P1 只实现 `Internal`、`GooglePlaySandbox`、`AppleTestFlight`。国内厂商变体属于商业发行阶段。`#if` 只存在于平台 Adapter 程序集；CI 检查最终二进制中的 SDK 与渠道 Allowlist，防止中国包混入 Google SDK 或声明无分析却携带分析库。

## 12. 日志、崩溃与分析

### P0

- `NullAnalytics`、`NullCrashReporter`；
- 本地环形结构化日志；
- 测试者可主动导出版本、Content Hash、关卡、Seed、最近命令和异常，不含身份信息。

### P1

- 优先使用 TestFlight 与 Play Console / Android vitals 自带能力；
- 不够时再选一个通过隐私、数据地域和合同审查的 Crash SDK；
- Release 符号必须上传和归档；
- 只采集回答产品问题所需的聚合事件，不发送逐帧位置、逐次攻击、广告 ID、收据原文和玩家输入。

## 13. Definition of Done

### 功能

- 验收条件和不做项已记录；
- 不越过 Battle / Platform 边界；
- 自动测试覆盖成功、失败和服务缺失；
- 序列化变更有 Schema / Migration；
- Preflight 全绿，移动端性能敏感路径已验证；
- 调试开关不进入生产包。

### 关卡

- 有设计卡：教学、验证、组合、扭转、考试、局时、经济和失败解释；
- 路线、营造点、波次、机关和剧情 Cue 校验通过；
- Fresh Profile 可通关，无软锁、无限波和奖励重复；
- 至少目标策略和边界策略自动回归通过；
- 完成盲测，记录完成率、失败波次、重试和失败理解；
- 最低档真机达到帧率与内存预算；
- 本地化、无障碍提示、文化审阅与资源授权完成；
- 无 Blocker / Critical 缺陷。

### Release Candidate

- Fresh Clone 可复现构建，Manifest 与源码 Tag 对应；
- 新装、升级、N-1 / N-2 存档、重装按预期；
- 支付、恢复、退款与离线权益完成沙盒验证；
- Android / iOS 最低设备完整 Smoke；
- 包名、签名、权限、SDK、隐私清单和版本正确；
- 符号可还原测试崩溃；
- 商店素材、评级、隐私 / 支持链接和本地化完成；
- 有客服、补丁、回滚和首发值班方案。

