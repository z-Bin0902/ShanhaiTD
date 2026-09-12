# M0 表现与构建管线

本轮范围是战斗表现稳定与 P7 验证，不扩展英雄、Boss 或关卡。保持确定性 30 Hz 战斗规则；逻辑伤害与表现时间分离。

## 运行时链路

1. `PrototypeBattle` 在每个固定 tick 产生不可变战斗事件。
2. `CombatVisualTimeline` 接收事件并按 Windup → Release → Flight → Impact 排程。释放帧实际渲染后才开始飞行计时；同一目标按规则事件顺序播放 Hit → Death。火塔全部溅射共用一次弹丸和地面爆炸。
3. `TowerActionRig` 根据同一时间定义采样动作。机弩动作 0.30 秒短于最短 10 tick 攻击间隔；兵营守卫的重复事件在本次恢复结束前合并。释放时强制呈现释放姿态并从武器下的 `MuzzleAnchor` 发射。
4. `PresentationAnchors` 统一模型脚底、身体、头顶，以及塔基、操作者、炮口；血条、追踪弹丸和命中特效读取对应锚点。敌人和塔都属于战斗根对象，避免游离在场景根层级。
5. 暂停冻结时间线；重开、退出、停用和销毁清空延迟事件及结算期限。逻辑死亡目标保留至弹丸抵达并完成死亡动作；结算有 1.6 秒有限宽限。
6. `CombatFeedbackLayer` 管理有容量上限的特效池；销毁的追踪 Transform 使用最后位置。身体火花与地面爆炸分开。

## 离线资源

Unity 菜单：`ShanhaiTD/Bake M0 Battle Art`，命令入口：`ShanhaiTD.Editor.BattleArtBaker.Bake`。

- 源素材保留。旧 `enemy_walk_atlas_v2.bytes` 仅作为离线输入，战斗运行时不再解码、切图或清背景。
- 离线输出 `Content/Art/EnemyWalkP7.png` 与 `Resources/Art/Production/EnemyWalkP7.spriteatlas`；17 个 Sprite，包括四类敌人各四个行走姿态和墨鸦的干净静态源帧。
- 每个单位帧画布为 256×256，同一角色使用同一缩放，脚底为第 8 像素行。Atlas 禁止旋转和 Tight Packing，保留透明间隔与双线性采样。
- 机弩、司灵和兵营的去人物源图保存在 `ArtSource/TowerBases`。由内置 imagegen 编辑原塔图得到，提示要求只去掉人物及手持武器、保留空平台、原有东方建筑与构图；原图不覆盖。生成图包含烘焙背景棋盘格，必须经过 `BattleArtBaker` 后才可使用。
- 塔层输出 Base 和 FrontOccluder。塔基 Pivot 从底部不透明基础区域的加权中心产生；操作位在源图坐标中定义。Operator、Weapon 和 FX 由动作层管理，不再与原画中的静态人物叠加。
- 墨鸦继续使用局部翼部网格动作；其余行走循环复用 0-1-2-3-2-1。完整的 6–10 帧独立 Attack/Death 美术、正式士兵和声音属于后续 M1，当前不能视为已完成的正式动画资产。

## 验证与部署

- EditMode 覆盖战斗事件顺序、不同飞行时间、慢帧释放、溅射合并、清空、动作时长、所有塔网格正面渲染与离线帧 Pivot。
- PlayMode 覆盖导航、重开、暂停、首次守卫攻击、死亡保留、目标销毁、锚点投影、五次重入的 Mesh/纹理增长，并输出实际战斗审阅图。
- `tools/testing/Test-M0Static.ps1` 仅是使用本机 Unity 引用列表的独立 C# 编译，不能代替 Unity 测试。
- `tools/android/Build-P0Android.ps1` 保留兼容脚本名，默认使用正常编辑器；`-BatchMode` 显式选择无界面入口。先完成导入和项目设置，再锁定源码指纹、构建、校验新产物时间、成功日志、包名、版本、签名证书及 APK SHA-256，最后核对源码没有变化。
- 唯一允许的 P7 身份：`com.shanhaitd.prototype`、`0.0.8-p7`、code `8`、`artifacts/android/ShanhaiTD-P7-0.0.8.apk`。
- 部署脚本拒绝 P6、源码不匹配、多设备、未授权设备及模拟器；安装后读取实际版本，检查启动 10 秒后的进程与本次启动 logcat。没有实体手机时不替代为模拟器验收。
- 结果 XML、日志、渲染图和构建清单位于 `artifacts`。以本次成功验证记录为准；未运行或被许可证阻挡的验证不得计为通过。
