# 单位模型规格书（形象描述 → 可制作模型）

> 本稿是把"形象描述"变成"真正模型"的统一规格：每个单位含 剪影 / 比例 / 结构 / 材质 / 色板 / 动画 / 污染态 / 建模预算 / AI 提示词。
> 适用管线：2.5D 低模（推荐，URP）或 2D 骨骼立绘；两种管线都在 brief 中给出对应字段。
> 造型红线（PRODUCT_BRIEF 第 9 节）：不套用"龙角 + 发光 + 巨兽"通用模板；优先《山海经》原文、画像石、帛画与青铜纹样；不确定的标"本作原创"。

## 1. 通用规格模板

```text
【定位】玩法职责 + 剧情身份
【剪影】一句话侧影识别（可作 AI 关键词）
【比例】身高（游戏单位）；头身比；体宽/体长
【结构】主体部件清单（可动层标注 *）
【材质】表面质感（PBR 关键词）
【色板】主色 / 辅色 / 点缀色（hex）
【动画】待机 / 移动 / 攻击 / 受击 / 死亡 / 特殊（污染/正名）
【污染态】墨蚀表现通道（赭红/朱砂裂痕 or 墨液）
【预算】三角面 / 贴图尺寸 / 骨骼数 / 尺寸约束（2.5D）
【命名】<prefix>_<code>_<variant>
【AI 提示词】中文 + English（复制可用）
```

## 2. 敌人（代码现有 5 类）

敌人统一规则：**走兽/羽族有真实生态轮廓，墨蚀表现为"删改痕迹"而非"腐烂"**——墨傀是无名留下的墨液壳，其余是被污染的原生兽。

### 2.1 墨傀（基础）`enemy_mokui`
- 定位：教学敌人；被删去名字后残留的无名墨壳。
- 剪影：无面人形墨偶，头顶一绺残墨。
- 比例：高 1.0 单位，7 头身，窄肩。
- 结构：墨液躯干*、无面圆头、残破衣裾、足底墨渍。
- 材质：半透明墨液 + 干墨龟裂；PBR：`translucent ink, cracked lacquer`。
- 色板：墨黑 #1E2A2A / 干墨灰 #3A4444 / 衣裾米白残边 #C7B98F。
- 动画：漂移行走、受击溅墨、死亡散成一滩墨。
- 污染态：本身即墨蚀产物，受伤时墨液变稀。
- 预算：1,200 面 / 1K 贴图 / 无骨骼（流体形变）或 12 骨。
- 提示词：
```
低模 3D 敌人模型，无面墨色人形傀儡，躯干为半透明墨液，头顶一绺残墨，
衣裾米白残边，脚底墨渍，青绿山水背景下的墨蚀风格，PBR，1K 贴图，
待机/移动/受击/死亡动画，纯色背景三视渲染。
```

### 2.2 山獐（普通）`enemy_shanzao`
- 定位：普通走兽，速度/血量均衡；山间獐类。
- 剪影：短角小兽、弓背疾走、尾短上翘。
- 比例：高 0.7 单位，四足，体长 1.2。
- 结构：弯短角*、弓形背、细腿、短尾。
- 材质：粗短皮毛，青铜纹样暗纹（肩胛处）。
- 色板：赭褐 #6E4A2E / 腹米白 #D8C9A0 / 角深棕 #3A2A1E。
- 动画：小跑、受击顿足、死亡倒地。
- 预算：800 面 / 1K。
- 提示词：`low-poly 3D goral-like beast, short curved horns, arched back, coarse dun fur with faint bronze pattern on shoulders, tan belly, agile trot, PBR, 1K textures, idle/run/hit/death, plain background three-view render.`

### 2.3 疾猿（快速）`enemy_jiyuan`
- 定位：快速穿插敌人；长臂猿型。
- 剪影：长臂过膝、躬身前扑、尾卷。
- 比例：高 0.9 单位，前臂特长。
- 结构：长臂*、卷尾、面部一圈青白纹（画像石风格）。
- 材质：灰褐短毛，面部纹为浅刻。
- 色板：灰褐 #4E4440 / 面纹青白 #C8D8C8 / 掌米白 #E7D6B0。
- 动画：荡行/快跑、扑击、受击后仰。
- 预算：1,000 面 / 1K。
- 提示词：`low-poly 3D swift gibbon-like ape, overlong forearms, crouched lunge, curled tail, grey-brown fur, pale jade-white face markings in han pictorial-stone style, PBR, idle/run/pounce/hit, plain background.`

### 2.4 甲魈（重甲）`enemy_jiaxiao`
- 定位：重甲精英；山魈披铜甲。
- 剪影：宽肩巨躯、铜甲覆背、獠牙外露。
- 比例：高 1.4 单位，体宽 1.0，7 头身偏壮。
- 结构：青铜胸甲*（编缀甲片）、獠牙面、执巨盾/重锤（P1）、背部甲片如鳞。
- 材质：锻铜甲（青绿铜锈 #4E7A5C）、粗皮。
- 色板：铜锈青绿 #4E7A5C / 铁灰 #5A6B66 / 面深褐 #3A2A1E / 獠牙米白。
- 动画：沉重步行、甲片碰撞、受击甲闪、死亡甲碎。
- 预算：2,400 面 / 2K（甲片细节）。
- 提示词：`low-poly 3D armored mandrill-like xiao elite, bronze lamellar cuirass with green patina, bared tusks, heavy gait, rattling armor, PBR 2K, idle/walk/hit/death, plain background.`

### 2.5 墨鸦（飞行）`enemy_moya`
- 定位：飞行敌人；墨羽鸦群。
- 剪影：尖喙、双叉尾羽、墨羽带星点。
- 比例：翼展 1.6 单位，体长 0.5。
- 结构：墨羽翼*、尖喙、尾叉、爪收。
- 材质：墨羽（哑光黑 + 青绿羽光）、喙为青铜色。
- 色板：墨黑 #1E2A2A / 羽光青 #2E6E5C / 喙铜 #8C6E3A。
- 动画：盘旋滑翔、俯冲、受击落羽、死亡散羽。
- 预算：900 面 / 1K（羽为半透明面片）。
- 提示词：`low-poly 3D ink-crow flying enemy, black matte feathers with faint green sheen, sharp bronze beak, forked tail, gliding loop and dive animations, PBR, plain background three-view.`

## 3. P1 敌人（行为锚点 + 形象锚点）

| 代码/行为 | 形象锚点 | 说明 |
| --- | --- | --- |
| 灵障魇影 | 半透明墨雾人形，体表浮篆文"阙" | 灵障吸收术法；玉磬显形 |
| 水祟 | 青黑水形兽（水纹肌理），无固定形态 | 沿水路加速；导水印改道 |
| 治疗/召唤者 | 白袍持墨笔的"校勘影"（墨线织体） | 以笔墨补全友军；需打断 |
| 分裂敌人 | 陶俑形小兽（铜纹拼接缝） | 受击分裂为更小陶俑 |
| 潜行/遁地 | 土色皮影兽，贴地时只露轮廓光 | 玉磬显形或守卫截停 |
| 攻城者 | 巨木车 + 石首（撞城槌） | 暂时封锁/削弱工事 |

## 4. 英雄

### 4.1 岑青（默认英雄）`hero_cenqing`
- 定位：年轻校山使；标记弱点、重绘集结点、正名操作。
- 剪影：短打劲装 + 长卷轴背筒 + 悬腰笔墨。
- 比例：高 1.7 单位，6.5 头身，少年清瘦。
- 结构：劲装*（束袖）、背卷筒、腰挂墨笔与玉印、发髻束带。
- 材质：麻布劲装 + 皮革束带 + 青玉印。
- 色板：青灰劲装 #3E5C5B / 米白内衬 #E7D6B0 / 玉印青白 #A8BFB2 / 朱砂束带 #B5402F。
- 动画：奔跑、施法（提笔）、正名（盖印）、受击、倒下复归。
- 预算：3,000 面 / 2K；骨骼 30+（含卷筒/笔墨附属）。
- 提示词：
```
low-poly 3D young female cartographer-hero of Han-era Chinese style, short practical jacket
with rolled sleeves, long scroll tube on her back, ink brush and jade seal at her waist,
hair in a topknot with band, qinglv palette (blue-grey jacket #3E5C5B, rice-paper lining,
jade seal, cinnabar sash), PBR 2K, run/cast/name-seal/hit/defeat animations,
plain background three-view render.
```

### 4.2 后续英雄（形象锚点，P1）
- **石九**：山地营造师——矮壮、背负锛凿袋、护臂为木石拼接，色板土黄 + 铁青。
- **白荇**：行医者——素白长衣、药囊与青竹杖，色板月白 + 竹青。
- **闻朔**：巡图官——玄色官服、佩尺剑与铜符，色板玄黑 + 铜金。

## 5. 战术图印（4 枚）

| 图印 | 形象 | 色板 |
| --- | --- | --- |
| 援山印 | 山形玉印，印钮为山形 | 青玉 + 墨 |
| 敕雷印 | 雷纹铜印，印面刻"雷" | 铜 + 金 |
| 社稷印 | 方土印，印钮为禾穗 | 赭土 + 米白 |
| 导水印 | 水纹印，印钮为浪 | 青 + 白 |

规格统一：方印 2×2×2.5 单位（场景内放大到 0.35 单位高），1 面印面贴图（篆字），获得/使用动画 0.2s。命名 `seal_<code>`。

## 6. 首领：九尾狐（南山·青丘失字）

- 定位：第一章首领，三阶段；正名条件"真身只对三块旧碑回应"。
- 剪影：九尾大狐，尾影分路；站立近人高，伏行更巨。
- 比例：体长 3.2 单位，肩高 1.6，九尾展开宽 4.0。
- 结构：九尾*（每尾独立骨骼，尾梢青白焰纹）、青灰狐毛、额间一枚"删痕"（朱砂 X）、三旧碑回应态（尾尖泛青）。
- 材质：长毛（半透明层叠）+ 尾焰（粒子/面片）。
- 色板：青灰 #4A5A5E / 尾焰青白 #A8CFC8 / 额痕朱砂 #B5402F / 眼金 #C9A85D。
- 动画：踱步、尾影分路（分形）、扑击、受击、**正名态**（尾焰转青、额痕消散、反身守卷）、归山。
- 红线：非人、陌生、可敬但不可爱化（CAMPAIGN_STORY 第 2 节）；不套"发光巨兽"模板。
- 预算：6,000 面 / 2K–4K；骨骼 45+（九尾独立）。
- 提示词：
```
low-poly 3D nine-tailed fox boss from the Classic of Mountains and Seas, blue-grey long fur,
nine independently rigged tails with pale jade-white flame tips, a cinnabar "deletion mark"
scar on its brow, golden eyes, majestic and alien rather than cute, qinglv palette,
PBR 4K, walk/tail-fork/pounce/hit/naming-state/recede animations,
plain background three-view render.
```

## 7. 制作流程与验收

1. **原型**：每单位先出侧影剪影（黑白 2–3 张），确认"能从剪影认出是谁"再上材质。
2. **着色**：按色板锁色，全单位共用青绿/墨/朱砂/金四色族，保证战场同屏不花。
3. **动画**：至少覆盖 待机/移动/攻击/受击/死亡；特殊单位加污染态/正名态。
4. **接入**：命名按 `docs/CONTENT_PIPELINE.zh-CN.md` 第 8 节（`enemy_<code>_<variant>`、`hero_<code>`、`seal_<code>`）；源文件进 `ArtSource/` 走 LFS，游戏内用烘焙后资源。
5. **验收**：最小手机屏（1080p 横屏）剪影可读；污染/正名不只靠颜色（加纹样与动效）；授权记录归档。
6. **AI 提示词复用**：本稿第 2/4/6 节提示词可直接复制给 3D 生成工具（Tripo/Meshy 等）或作为美术初稿参考；风格词干统一为 `qinglv shanshui + Han-era artifacts + ink outline + low-poly PBR`。
