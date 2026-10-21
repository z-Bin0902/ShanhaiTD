# P8：先打磨战斗表现，不扩关卡

本轮以用户指出的动作、塔与地图的融合、画面风格、打击特效为优先项。
关卡数量、英雄和养成扩展暂缓；不把这轮改动称为最终商业美术。

## 已接入的第一轮改动

- 社兵：透明手绘八姿态图，包含待机、三张行走姿态、蓄力、刺击、收招、倒地。
  三张行走姿态按四拍循环。停止移动不再原地踏步，朝向随目标变化。
- 攻击：社兵在 0.10 秒切到刺击姿态，同时呈现命中及血条变化；不修改战斗伤害规则。
- 受击：由高频左右抖动改为一次短促后仰；死亡淡出，复活恢复待机。
- 工事：L1 显示高度从 1.55 调到 1.32（社兵营 1.38），减少遮挡。
  塔绘画饱和度降到 0.78，人物为 0.94；底座仍固定在原塔位。
- 地面关系：塔、士兵、敌人的接触阴影改为中心实、边缘渐隐。
- 绘制：使用手绘贴图着色器，关闭透明边缘的深度写入，支持双面卡片和顶点渐隐。
- 特效：短促炮口闪光、三段飞行残影、弩箭火星、火弹爆心/飞散余烬/尘烟/地面冲击环、
  灵术玉色细光环/碎光、死亡淡墨烟。使用同一个战斗时钟，暂停、倍速、重开仍统一处理。
- 特效对象池上限 128；极端重叠复用最接近结束的效果，不无限创建物体。

## 新美术素材与来源

- 工作区：`game/Assets/_Game/Resources/Art/Production/guard_spear_p8.png`
- 内置 imagegen 生成，之后用同一工具调整排列；没有手工下载网络素材。
- 原图保留于 Codex 生成图片目录，工作区另存版本化 P8 文件，不覆盖 P7 美术。
- RGBA 1774×887，背景透明；Unity 中按实际格子范围和脚底位置校准，不强行等分而截断长枪。
- 图中八姿态不是成熟的逐帧动画序列，后续仍需修正角色结构和帧间连续性。

生成提示词要点（便于继续迭代）：

> Production transparent RGBA 4×2 sprite sheet of a Chinese village spear-and-shield guard.
> Muted teal tunic, ochre lamellar armour, bronze helmet and a small cinnabar plume;
> painterly ink-edged fantasy game style, readable four-head proportions, upper-left lighting.
> Eight consistent full-body poses facing right: idle, left-foot walk, passing walk,
> right-foot walk, spear windup, full spear thrust, recovery, non-gory lying defeated.
> Same costume and scale, foot baselines aligned. No text, grid, background, ground or shadows.

排列修正提示词要点：

> Preserve the exact eight characters, poses, painting style and transparent alpha.
> Arrange in a clean 4×2 layout; reduce uniformly so the longest spear fits within
> about 80% of a cell. Keep consistent character scale and an 85% foot baseline.
> Do not overlap sprites or add any labels, scenery, grid or shadows.

## 看效果的位置

正常进入卷角驿，建造社兵营，点击开始波次；社兵接敌时可以看到出枪与受击。
其他三类塔分别看弩箭、爆燃和灵术。暂停可查看落地位置，倍速可检查反馈是否同步。

已有定格预览用例 `CaptureProductionBattle_ForVisualReview` 输出至
`artifacts/test-results/p8-battle-review.png`；保留原来的 `m0-battle-review.png` 作对照。
该定格为实际渲染管线生成的观察图，不是商店宣传图，也不等于完整手机体验验收。

## 下一步继续做什么

1. 先确认第一关在实际手机画幅下的角色大小、塔占地、遮挡关系。
2. 四塔逐座统一屋顶、石基、木作、操作者与武器的手绘语言。
   本轮没有重画整套塔：塔上操作者仍是之前的几何动作组件，不能当成最终品质。
3. 为主要敌人补真正的攻击、受击、倒地帧；当前敌人这些动作仍由变形/位移模拟。
4. 提升连续动作的衔接、方向变化与攻击节奏，之后配合音效完成打击感。
5. 最后做地图局部动态与界面风格统一。尚未改版整张背景地图、UI、音效或英雄美术。

## 验证边界

2026-09-27，用户明确同意后，只运行 `CaptureProductionBattle_ForVisualReview`。
首次运行暴露 `PaintedGuardAnimator` 在字段初始化时创建 `MaterialPropertyBlock` 的 Unity 生命周期错误；
已将创建移动到组件的 `Initialize` 中，相关 6 个程序集静态编译通过。

定格对照又发现截图专用地面与透明人物按距离混排，背景会覆盖上半场人物及塔身。
只在截图用例中将地面绘制顺序设为 -100，模拟正常界面先绘背景、后绘单位的顺序；
没有修改正常游戏地图或战斗规则。重跑同一个用例通过，结果 XML 为 1 项 Passed（0.422 秒）。
输出 `artifacts/test-results/p8-battle-review.png`，886×498，已人工查看并与旧定格对照。

这张图确认了新社兵贴图可见、塔缩放及色彩调整已生效，没有看到粉色失效材质或透明背景方块。
但定格时敌人尚在桥附近，没有展示社兵近战接触和完整特效；不能据此宣称动作连续性、
打击节奏或最终美术质量验收通过。塔顶几何组件、敌人轮廓与背景风格仍不统一。

用例同时输出了 `Noto Sans CJK SC` 字体加载/字体资源未指定的警告；本图仅包含战场渲染层，
没有覆盖 HUD，中文界面显示需要另行确认，本轮没有扩展为字体修复。
未运行其他测试用例，未开展全项目验收或 Android 打包。
新增姿态切换、特效池容量/暂停、长枪接触时序的回归用例仍没有执行。
新着色器和透明贴图仍需 Xiaomi 17 的真机表现与性能验证。
