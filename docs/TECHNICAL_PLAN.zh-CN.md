# 技术路线（工作稿）

> 本文保留引擎与性能层面的早期结论；模块依赖、运行时数据流和分阶段实现以[软件架构](ARCHITECTURE.zh-CN.md)为准，玩法职责以[系统框架](SYSTEMS_FRAMEWORK.zh-CN.md)为准。

## 1. 结论

推荐 **Unity 6.3 LTS + C# + URP + 2D/2.5D 正交视角**。生产期锁定具体补丁、Packages 和移动端 SDK 版本，不在中途追随引擎升级。

选择理由：移动端构建与商店 SDK 生态成熟，国内 Android 渠道资料较多，外包与招聘更容易，且 URP 足以实现青绿山水、纸本纹理和少量 3D 地形结合的视觉目标。Unity 官方说明 6.3 LTS 支持至 2027 年底：<https://unity.com/releases/unity-6/support>。

Godot 适合预算极低且团队熟悉 GDScript 的纯买断项目，但当前 C# 移动端支持仍有实验性限制；Unreal 的包体、渲染和设备适配成本不符合本项目性价比。

## 2. 架构边界

```text
Bootstrap
├─ Content / Data
├─ Save / Profile
├─ Platform Services
├─ Meta Progression
├─ Battle Runtime
│  ├─ Map / Lanes
│  ├─ Wave / Spawn
│  ├─ Units / Towers
│  ├─ Hero / Rally Points
│  ├─ Targeting / Combat
│  ├─ Buff / Status
│  └─ Economy / Result
├─ UI / Presentation
├─ Audio / VFX
└─ Diagnostics
```

- `Battle Runtime` 不直接依赖支付、广告、具体 UI 或商店 SDK。
- `Platform Services` 以接口隔离 Apple、Google Play 和国内 Android 渠道。
- 每个商店使用独立 Build Profile、编译宏和原生插件目录。
- MVP 不上 ECS；使用清晰的普通 C# 域对象、对象池和集中式战斗时钟。
- 逻辑以 20–30 Hz 固定步进，表现层独立插值到 30/60 FPS。

## 3. 数据驱动

首批配置表：

- `TowerConfig`
- `TowerBranchConfig`
- `TowerSkillConfig`
- `HeroConfig`
- `EnemyConfig`
- `ProjectileConfig`
- `StatusEffectConfig`
- `LevelConfig`
- `WaveConfig`
- `ProgressionConfig`
- `EconomyConfig`
- `LocalizationConfig`

每条内容使用永不复用的稳定 ID、Schema 版本和本地化键。编辑数据经过导入校验后生成只读运行数据；构建时自动检查重复 ID、断裂引用、数值范围和路线可达性。

## 4. 地图与寻路

- 首版核心采用预烘焙固定路径与固定营造点，路径拓扑由关卡设计师手工控制。
- 只有少数指定关卡拥有“山口 / 水口”机关；玩家只能切换合法分流，不允许任意封死路线。
- 地图变化时才重算 flow field 或 A*，普通移动不逐帧寻路。
- 第 2 周必须在目标 Android 真机上完成 150 个敌人同时改道的验证；若性能、可读性或关卡平衡不达标，则把改道降级为少数关卡机关。

## 5. 存档与购买权益

- `ProfileSave`：设置、进度、解锁、成就。
- `EntitlementSave`：完整版或章节权益的本地缓存。
- `BattleResumeSave`：中断续玩。
- 写入采用临时文件 + 原子替换，并保留上一版备份。
- 从第一版支持 Schema Migration，至少测试 N-1 / N-2 存档升级。
- 商店购买支持恢复购买；本地加密只能提高修改门槛，无法让纯离线游戏彻底防破解。
- 不在首版销售需要强防刷的消耗型付费货币。

## 6. 性能预算（待真机校准）

- 中端机 60 FPS，最低支持档稳定 30 FPS；
- 同屏 150–200 个敌人、200–300 个投射物；
- 峰值内存目标 400–500 MB 以内；
- 首包目标 250–300 MB 以内；
- 敌人、投射物、伤害数字和特效统一对象池化；
- 索敌使用空间网格，不做全场两两遍历；
- 重点监控水墨粒子、半透明层叠与全屏后处理的 overdraw。

这些数字是前期预算，不是最终设备承诺；第 1 周需明确低、中、高三档测试机并用 Profiler 校准。

## 7. 内容管线

- 原典资料、艺术改编和游戏数值分层存储；
- 概念稿在拆件、动画前完成文化审阅；
- 统一贴图尺寸、Pivot、像素密度、压缩和 SpriteAtlas 规则；
- 所有文字使用本地化键，不把中文烘焙进纹理；
- 中文字体采用常用字子集和回退，控制包体；
- 轻量关卡工具至少支持路径、营造点、守卫集结区、波次时间轴、提前召波奖励、敌人预算和一键合法性校验。

## 8. 最早必须完成的发行验证

- 第 1 周：Android 真机空包安装；准备 Mac、Xcode、证书并完成 iOS 真机空包。
- 第 2 周：动态分流压力测试。
- 第 6 周：一个接近最终画质的关卡在目标设备跑到性能线。
- 第 8 周：至少一个商店完成真实沙盒购买与恢复购买。

参考：

- Unity Android 构建：<https://docs.unity3d.com/cn/6000.0/Manual/android-BuildProcess.html>
- Unity Addressables：<https://docs.unity3d.com/ja/6000.0/Manual/com.unity.addressables.html>
- Godot C# 平台说明：<https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/>
- Unreal 移动开发：<https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-engine-creating-mobile-games>
