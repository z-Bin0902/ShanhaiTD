# 地图美术 AI 生成提示词（供外部 AI 工具使用）

> 本文档供你把地图美术交给外部 AI 图像工具（Midjourney / Stable Diffusion / DALL·E 等）时直接使用。
> 生成结果只是**背景/氛围图层**，道路、塔位、敌人在游戏内是程序化绘制在背景之上的，因此提示词刻意把画面做成"可留白、可叠加、可读性优先"。
> 工作版本（2026-08-13）：南山战役地图（章节选关）+ 卷角驿战斗背景各一组提示词。

## 0. 视觉总则（来自产品美术原则）

- **枯墨恢复为青绿山水**：主色 = 石青、石绿（代表已正名的秩序），辅以宣纸米白。
- **污染感**：赭红 / 朱砂裂痕只作为少量点缀（代表讹名与污染），不要整图发红。
- **横轴长卷构图**：横向展开，画面重心在中部。
- **可读性优先**：生成图将作为背景，**中段要预留足够干净的留白/低对比区域**，让玩家能看清道路、塔位与敌人。
- 不出现任何文字、印章、UI、图标。
- 不出现真实商标、现代物品、人物特写（若需要人物另出）。

## 1. 南山战役地图（章节选关背景）

用途：游戏"南山·青丘失字"选关页的整屏背景（横屏 16:9，参考 1920×1080）。
**视角要求：2.5D 斜向下（约 45° 俯角），有纵深、体积与光影，不是平面画卷。**
7 个关卡节点（圆点 + 名称）会程序化地叠加在**画进地形里的地标**上，所以每个地标小而清晰、剪影独特、周围地形平缓，让节点看起来是地图的一部分而非浮层。

### 七处地标（由近到远，沿山路）

| 关卡 | 地标形象 |
| --- | --- |
| 卷角驿 | 近山脚下的汉式小驿亭 |
| 招摇草坡 | 一片缓坡草甸 |
| 迷榖林 | 一小片迷榖树林 |
| 杻阳水口 | 溪流汇入的水口 |
| 鹿蜀谣谷 | 一处回音山谷 |
| 青丘三岔 | 一个三岔路口 |
| 九尾归丘 | 远处雾气中的青丘丘台 |

### 中文提示词

```
中国神话风格的 2.5D 斜向下视角战役大地图，青绿山水基调（石青、石绿、宣纸米白）。
镜头从高空以约 45 度俯角斜看南山山域，画面有明确的纵深和体积感：
近景是斜向展开的驿道与土地，中景是起伏的青绿山峦与谷地，远景淡墨群山隐入雾中；
阳光从侧上方打来，山体有柔和的体积阴影，树木、岩石带立体高光。
沿山路由近到远依次点缀七处地标（都不画文字，只画形象）：
一座汉式小驿亭立在近山脚下、一片缓坡草甸、一小片迷榖树林、
一道溪流汇入的水口、一处回音山谷、一个三岔路口、以及远处雾气中的青丘丘台。
每个地标小而清晰、有自身独特剪影，供游戏在其上叠加关卡节点；
地标周围的地形相对平缓干净，方便放置界面元素。
色调以石青石绿为主，仅极少量赭红点缀表示微小的"墨蚀"痕迹；
整体安静、秩序、可探索，不要战斗感，不要文字、印章、UI、水印、现代元素。
细腻手绘 + 体积感渲染，高分辨率，横屏 16:9。
```

### English prompt (copy-ready)

```
2.5D isometric-style campaign map of a mythical Chinese mountain range in blue-green landscape (qinglu shanshui) palette, shiqing/stone-green and rice-paper beige. Camera looks down at roughly 45 degrees with strong depth, volume and soft directional shading: a post-road and open land in the near foreground slanting diagonally, rolling blue-green ridges and valleys in the midground, pale-ink distant peaks fading into mist, sunlight from the upper side casting soft volumetric shadows on terrain, trees and rocks. Along the mountain road from near to far, place seven small landmarks with distinct silhouettes (no text): a small Han-style courier pavilion at the foot of the near hill, a gentle grassy slope, a small grove of sacred trees, a water gap where a brook joins the river, a small echo valley, a three-way fork, and a misty mound of Qingqiu in the far distance. Each landmark sits on calm, relatively flat terrain so game UI nodes can be overlaid on top and read clearly. Palette dominated by shiqing/stone-green with only faint cinnabar cracks suggesting ink corruption. Serene, orderly, explorable; no combat feel. No text, no seals, no UI, no watermark, no modern elements. Delicate hand-painted look with volumetric shading, high resolution, horizontal 16:9.
```

### 变体选项
- 需要更"卷轴"感：把 `2.5D isometric-style` 改为 `2.5D with long handscroll (shoujuan) creases at the edges`。
- 需要更多山雾：加入 `layered mist between the ridges`，并把 `mist` 权重提高。
- 地标更突出：把 `small landmarks` 改为 `distinct landmarks with warm accent roofs`（让驿站/丘台更容易被节点覆盖时看清）。

## 2. 卷角驿战斗背景（战斗地图背景层）

用途：进"卷角驿"战斗时，战场最底层的背景氛围图（横屏，与战场同样宽高比）。
**关键约束**：敌人沿程序化道路行进（目前南线 + 北线两条路，起点左上、终点右下），塔位散布。因此背景必须是**弱对比、低饱和的"地板与山体"图层**，道路轮廓由游戏另行绘制，背景里不要画明显的路，避免与程序化道路冲突。

### 中文提示词

```
青绿山水画风的低对比背景图层，横屏，用于塔防游戏战场背景。
画面是柔和的山地地貌：深青绿低饱和的山体剪影、淡墨远山、
稀疏草木与浅色砾石地面，色调统一在石青、石绿与宣纸米白之间；
整体明度较低、对比度很弱，让前景的道路与单位清晰可辨。
不要画道路、不要画建筑、不要画人物、不要画文字和UI。
画面四周（尤其是顶部与底部边缘）可以稍深一点，方便游戏叠加 UI。
宁静、空旷、像刚被修复的古老山野。高分辨率、细腻手绘。
```

### English prompt (copy-ready)

```
Low-contrast background layer in blue-green landscape painting style, horizontal, for a tower-defense battlefield. Soft mountainous terrain: deep muted blue-green mountain silhouettes, pale-ink distant peaks, sparse vegetation and light gravel ground, unified in shiqing green, stone green and rice-paper beige. Overall low brightness and weak contrast so foreground roads and units stay clearly readable. Do NOT draw roads, buildings, characters, text or UI. Slightly darker edges (top and bottom) for UI overlay. Serene, spacious, like an ancient wild mountain just restored. High resolution, delicate hand-painting.
```

### 变体选项
- 章节污染叙事（可选）：`add faint cinnabar crack marks on the rocks to suggest fading ink corruption, kept very subtle`。
- 更空旷：`flatten the ground plane and reduce texture detail`（方便读敌人）。

## 3. 生成后的接入约定

1. **只做背景层**：道路、塔位、敌人、射程圈都是程序化绘制；不要尝试让 AI 生成带塔/敌人的整图。
2. **宽高比**：优先 16:9（参考 1920×1080）；如 AI 只支持方形，请裁切为 16:9 后再用。
3. **文件**：放入 `game/Assets/_Game/Content/Art/`（尚未创建则先建），命名 `art_bg_campaign_south01` / `art_bg_battle_juanjiao`；导入设置用 Sprite(2D and UI) / Single / 默认压缩。
4. **授权记录**：AI 生成图请记录所用工具、模型、日期，并按项目"资源授权记录"要求归档（外购/外包资源同规则）。
5. **替换方式（当前灰盒）**：两处都是运行时程序化背景，接入真实美术时由代码读取 Sprite 替换；届时再补一张"背景 + 道路 + 塔位"的合成验证截图。

## 4. 想要更统一的系列图

同一 AI 会话内依次生成（保持角色/画风一致）：
1. 南山战役背景（本页第 1 组）
2. 卷角驿战斗背景（本页第 2 组）
3. 后续关卡可复用第 1、2 组的风格词干，仅改地形关键词（如水口、迷榖林、青丘三岔）。
