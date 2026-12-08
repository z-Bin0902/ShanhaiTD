# P17 Android 真机验收记录

2026 年 12 月 8 日。**Android 构建、覆盖安装和原存档冷启动回读通过。P17 真机战斗验收失败，卷角驿的战斗 HUD 不可见。** [卷角驿现场](p17/battle-hud-missing.jpg)

## 构建与安装

| 项目 | 核对结果 |
| --- | --- |
| GitHub 源码 | `p17` 标签解析到 `68818fb3a038a5e70bca11d21effc3fe9ef083b5`，构建时与本地提交及源码树一致 |
| Git 源码树 | `391c47e58321ef93656d1833d0ef4a815b7c107c` |
| 构建前后源码指纹 | `C70BE2F5C9B3C3DD9D61489B7BB8774DEEB6EE8840F0F3A2946707C2A57C59DC` |
| 工具链与产物 | Unity 6000.3.21f1，ARM64 Android 开发包 `ShanhaiTD-p17-0.0.11.apk`，54,705,139 字节（52.2 MiB） |
| APK SHA-256 | `03E7C9E4826C314DC80464D89216331B619BDE49EF2B56BBD2E9384486B96C93`，与手机上已安装的 `base.apk` 一致 |
| 签名 | Android Debug 证书，APK Signature Scheme v2 通过。证书 SHA-256 为 `5F949AE54D7FD1E4A6A1ADD655DF77C7A417988B0D77B830A9F00565AC363CE6` |
| 手机安装版本 | `com.shanhaitd.prototype`，`0.0.11-p17`，`versionCode=17` |
| 实体设备 | 仅一台 ADB 已授权手机，型号 `25113PN0EC`，Android 17，Adreno 840，OpenGL ES 3.2，横屏 2656×1220 |
| 存档 | 使用 `adb install -r` 从 P15 更新。备份、升级后和冷启动后的存档哈希一致。新进程主菜单显示「卷印 6」，与已有两关各三星一致。 |

[P17 源码](https://github.com/z-Bin0902/ShanhaiTD/tree/p17) · [构建清单](p17/build-manifest.json) · [冷启动主菜单](p17/cold-start-menu.jpg)

## 真机结果

| 验收项 | 本次结果 |
| --- | --- |
| 主菜单、战役地图、关卡介绍 | 真机手动点击可导航到卷角驿。 |
| uGUI 战斗触控 | **阻塞。** 卷角驿场景、塔位和塔正常绘制。顶部状态栏、开波按钮和塔面板不可见。日志仍记录到司灵台与燧火台的触控建造和扣费。试玩者确认，冷启动后重复进入仍可复现。 |
| 社兵集结、提前召波 | 待真机验收。EditMode 的集结范围与提前召波奖励用例通过。 |
| 招摇草坡战斗表现 | 待真机验收。现有进关记录仅确认加载了卷角驿。 |
| 连续通关、胜利结算及新写盘 | 待真机验收。已验证的是原存档保留和回读。 |
| 运行日志 | 采样期间未发现崩溃、FATAL、ANR 或关键资源加载错误。 |

同一 P17 提交的 Unity 内容校验通过，EditMode 123/123、PlayMode 28/28。现有 HUD PlayMode 测试通过程序调用按钮事件检查行为，最终屏幕像素由真机验收检查。

## 已复现问题

### 阻塞：Android 战斗 HUD 不可见

1. 启动 P17，依次点击「开始游戏」、南山地图「卷角驿」、「进入关卡」。
2. 观察入场和关闭卷首故事卡后的画面。
3. 点击空塔位，观察建塔面板。冷启动后重复一次。

预期显示战斗状态栏、开波、暂停、倍速和当前可用的塔位面板，各按钮的显示位置与触控区域一致。实际战场占满屏幕，HUD 和塔面板不可见，部分触控仍能改变战况。运行日志记录 `externalHud=True`。复现时检测到的屏幕安全区为 `x=150, y=0, width=2506, height=1220`。优先检查战场全屏 IMGUI 与 Screen Space Overlay Canvas 的 Android 合成顺序。当前原因尚待验证。[真机截图](p17/battle-hud-missing.jpg) · [战场绘制](../../game/Assets/_Game/Presentation/FirstBattleController.Field.cs) · [Canvas 设置](../../game/Assets/_Game/UI/ShellUiFactory.cs)

修复验收需在同一手机上看见并实际触控开波、暂停、倍速、建塔、升级、集结和提前召波。随后连续通关卷角驿与招摇草坡，记录第二关战斗表现、两次结算、写盘及冷启动回读。新增的回归检查应能识别「界面可点击但像素不可见」。

### 工具链：Unity 已退出而 PowerShell 仍在等待

P17 Android 构建日志已记录同次构建生成新 APK，Unity 退出码为 0。外层构建脚本仍在等待，签名核验和清单发布未自动执行。导入 P17 时运行内容校验也遇到同类现象，EditMode、PlayMode 改由 Unity 直接执行并读取新的 NUnit XML。

本次 Android 验收先确认新 APK 和生成时间来自已记录的这次构建，再核对构建日志、构建前后源码指纹、版本、签名和 APK SHA-256，最后生成成功清单。修复验收需让正常脚本在本机只等待所启动的 Unity 编辑器进程完成，继续执行签名核验及清单发布，并在 Unity 返回失败时拒绝发布。[Android 构建入口](../../tools/android/Build-P0Android.ps1) · [测试入口](../../tools/ci/Test-Project.ps1)
