# P10：墨傀视觉样板与近战命中同步

2026-09-27。本轮只完善一种代表性敌人的完整表现链路；不增加关卡、英雄或付费系统。
沿用中国神话、单机离线方向，不更改伤害、血量、波次、关卡解锁或正式战役存档。

## 本轮完成

- 墨傀换为透明手绘图集：无面墨壳、残墨发绺、灰绿破衣、米白残边，撤去旧紫色怪兽形象。
  沿用《模型规格书》的角色身份与色板；策略视角强调手机尺寸轮廓，旧 3D 七头身不作为本图集的硬约束。
- 12 个绘制姿态：待机 1、行走 3、攻击前摇/接触/收招 3、受击 1、死亡散墨 4。
  行走按 1-2-3-2 循环；被阻挡不再原地走路；近战朝向交战社兵。
- 全部姿态由战斗时间采样，暂停保持不动，倍速沿用同一战斗时钟。
  图集逐帧校准脚底，统一像素密度；死亡帧逐渐降低，不放大墨渍填满画框。
  脚底根节点和尺寸不因受击/死亡改变，不再旋转缩小行走卡片伪装死亡。
- 墨傀受击和死亡各补 4 个短时墨滴，复用现有有容量上限的特效池；不添加血腥效果。
- 修正敌人反击的表现先后：社兵受击、血条变化、死亡在 0.12 秒挥击接触点呈现。
  权威战斗逻辑仍在原 tick 计算伤害；只延后显示。致死社兵在命中前保留，之后播放死亡并隐藏。
  同一目标的 Hit → Death 顺序保持，重开清空未呈现事件。
- 新图集缺失时保留原敌人素材回退；其他四类敌人本轮没有改为新图集。

## 相关文件

- `game/Assets/_Game/Presentation/PaintedEnemyAnimator.cs`：12 姿态采样、图集坐标、透明消散。
- `FirstBattleController.cs`：新墨傀接入、移动/朝向、血条与死亡保留。
- `CombatVisualTimeline.cs`：敌人反击的延迟接触与社兵显示生命值。
- `CombatFeedbackLayer.cs`：复用池的墨滴效果。
- `game/Assets/_Game/Tests/PlayMode/P10EnemyPresentationTests.cs`：新增 6 项场景/时间线检查。
- `M0CombatPresentationTests.cs`：保留既有检查，纳入新贴图内存统计，截图改存 P10 路径。

## 验证记录

- 6 个相关程序集静态编译通过；新增测试曾有 Unity/Core 同名 `EntityId` 冲突，已使用显式别名解决。
- 用户明确授权运行 27 项用例及生成定格后，在已打开的 Unity 6000.3.21f1 执行。
- **PlayMode 27/27 通过，0 失败，0 跳过**；2026-09-27 10:40:11–10:40:21 UTC，约 9.95 秒。
- 报告：`artifacts/test-results/p10-playmode-verified.xml`。新检查覆盖全部 12 姿态、固定时钟、朝向、
  阻挡待机、近战血条与受击同步、致死社兵保留、四阶段墨傀死亡、墨滴结束清理、事件顺序和重开。
- 实际生成并查看 `artifacts/test-results/p10-battle-review.png`：新墨傀出现在第一关道路上，
  无明显不透明底框或缺失材质。旧 P9 定格未覆盖。
- 定格不含 HUD，也不展示交战过程；姿态/时序断言不能代替对连续动作和打击手感的人工验收。
  未完成 Android 真机、触控、帧率、混音或第一关整局盲测；没有打包、安装、购买、上传。

## 素材与生成记录

使用内置 imagegen 技能和工具，未使用 CLI/API 付费后备。新图集为 1448×1086 RGBA，保留原生成 alpha。
抽样约 78.5% 像素 alpha ≤ 2；结合实际渲染检查透明背景，而非仅凭文件包含 alpha 通道判断。
无 mipmap、双线性过滤、Clamp、最大 2048、Android ASTC，沿用现有导入设置。

- 工程文件：`game/Assets/_Game/Resources/Art/Production/enemy_mokui_p10.png`。
- 原文件：`C:/Users/zbin/.codex/generated_images/019fe12d-83f9-7c83-a0ec-b25b1bdfdfdd/exec-23e0d060-a94a-42f6-9c10-d709b770be14.png`。
- 本轮新图首次生成即采用；之前 P9 不合格候选未引入工程。

### 实际提示词

Use case: stylized-concept.
Asset type: production game sprite animation atlas with GENUINELY TRANSPARENT alpha background, 4 columns by 3 rows, twelve separate equal-size cells, landscape 4:3 canvas. No backdrop pixels, no checkerboard painting, no ground plane, no cast shadows.
Subject: the SAME original Chinese fantasy ink puppet Mo Kui in all twelve cells. Faceless smooth dark charcoal head with one upward ink wisp, narrow shoulders, worn grey-green ink robe and a few warm parchment-beige torn hems, dark ink hands and feet. Five-head-high readable stylized proportions. No horns, no monster teeth, no purple glow, no armor, no weapon. Hand-painted gouache strategy-game art, clear economical silhouettes, warm light upper left, muted charcoal #1e2a2a and dry grey ink #3a4444, tiny beige cloth accents #c7b98f. NOT pixel art, NOT photorealism. Designed to read at 38 pixels tall on a bright Chinese mountain landscape.
Composition: elevated three-quarter game viewpoint, character always facing RIGHT, same camera, same identity, same proportions and absolute scale. Each 1/12 cell contains a complete isolated sprite with 12 percent empty transparent gutters. Standing foot baseline at 85 percent down each cell, root centered at 50 percent across. All stretched hands remain within their own cell. No text, no labels, no gridlines, no borders, no watermark, no scenery.
Frames in reading order: top row 1 quiet ready upright, 2 left-foot forward walking with arm counter-swing, 3 passing walking pose with feet together, 4 right-foot forward walking with opposite arms. Middle row 1 attack anticipation leaning back drawing right ink arm, 2 forceful open-hand rightward swipe at shoulder height with clearly extended arm, 3 attack follow-through returning arm, 4 struck recoil with head and shoulders back and visible two or three small ink flecks (not blood). Bottom row 1 knees bending body starting to melt, 2 kneeling torso slumping into ink, 3 body dissolved to a small low dark ink splash retaining beige cloth scraps, 4 only a few low scattered ink droplets and scraps. The last four death poses get progressively LOWER but stay at the SAME baseline and root rather than being enlarged to fill their cells. All empty space including spaces between sprites must be real transparency, not a colored background. Deliver only the single transparent sprite atlas.

## 接下来

先用连续交战画面与手机尺寸检查这个样板的步频、挥击幅度、墨滴可读性、血条遮挡；
确认后再按各自生态轮廓制作山獐、疾猿、甲魈、墨鸦，不把墨傀动作直接换皮复制给走兽/飞禽。
英雄、塔分支、Boss 和完整商业发行仍按 P9 成品路线另行分批交付。
