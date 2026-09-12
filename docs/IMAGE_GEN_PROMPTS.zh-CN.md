# 全单位 AI 图像生成提示词 v2（风格统一版）

> **v2 更新说明（2026-08-22）**：v1 的 `低模3D + PBR + 三视图 + 浅灰背景` 词干与已定稿的手绘青绿背景（`bg_juanjiao_v2.png` / `art_bg_campaign_south01.png`）风格断裂。第一轮生成暴露的问题：
> ① 四种画风流并存（手绘背景 / 柔焦 3D 渲染立绘 / 卡通发光 sprite / 黑影行走帧）；
> ② 九尾狐 Boss 尾数不足九条；
> ③ 图像模型给司灵台自作主张加上太极图与发光符纸；
> ④ 英雄岑青生成成背面像；
> ⑤ `_cut` 文件与原图字节级相同，是假抠图。
>
> 本版对策：**风格词干只保留一套**（手绘青绿平涂 + 墨线轮廓，锚定两张已定稿背景）；每条 prompt = 「单位主体描述」+「通用风格后缀 STYLE-TAG」，后缀全文只在本文件第一节定义一次，**复制 prompt 时必须把 STYLE-TAG 原文接在后面**；文化红线与游戏内规格写成硬约束。

---

## 零、风格基准（先读）

- **锚定资产**：以 `Resources/Art/Battle/bg_juanjiao_v2.png` 与 `Resources/Art/art_bg_campaign_south01.png` 为全项目唯一风格基准。任何单位立绘放在这两张背景上都不应突兀。
- **色域**：石青、石绿、赭石、米白宣纸色为主，朱砂仅作小面积点缀。禁止高饱和荧光色。
- **三条文化红线**（每条 prompt 已内置，生成后仍要人工复核）：
  1. 九尾狐必须恰好九条尾巴、彼此分离可数；
  2. 禁止太极图、八卦、佛教法轮等通用宗教符号——司灵系用玉磬、编磬、篆纹表达"方术"；
  3. 英雄类必须正面或四分之三侧面，脸部清晰可见。
- **避免清单**（STYLE-TAG 内已含）：发光特效、光晕、欧美卡通高饱和、写实照片质感、景深模糊、场景背景。

## 一、通用风格后缀（STYLE-TAG，接在每条 prompt 之后）

**中文版：**
```
【风格后缀】手绘青绿山水画风的游戏单位立绘，平涂上色，清晰的深墨线勾边；
色域限定为石青、石绿、赭石、米白宣纸色，少量朱砂点缀；笔触参考传统青绿山水
长卷与汉代画像石的平面造型感；剪影清晰、细节适度，缩小到手机屏幕仍能一眼辨认
敌我；单个主体完整入镜，纯透明背景 PNG 抠图（alpha 通道干净无白边），无地面投影，
无文字，无水印。避免：太极图、八卦等宗教符号；发光特效与光晕；高饱和卡通配色；
照片写实质感；景深模糊；任何背景场景元素。
```

**English version:**
```
[STYLE TAG] Hand-painted Chinese blue-green landscape (qinglv shanshui) gouache-style game
character illustration, flat opaque coloring with crisp dark ink-line outlines; limited palette
of stone green, azure blue-green, ochre and rice-paper beige with sparing cinnabar accents;
brushwork inspired by traditional blue-green handscrolls and the flat, planar figures of Han
stone reliefs; clear readable silhouette that stays recognizable at mobile screen size; single
subject fully in frame, isolated on a transparent background (clean alpha cutout PNG, no white
fringe), no ground shadow, no text, no watermark. Avoid: yin-yang or bagua symbols and any
religious icons; glow effects or light bloom; saturated western cartoon style; photorealistic
rendering; depth-of-field blur; any background scenery.
```

---

## 二、游戏内规格（生成之后的硬性验收）

1. **真抠图**：交付图必须有 alpha 通道（透明底）。v1 的 `_cut` 文件经 md5 比对是原图复制品，一律作废重做或删除。
2. **轮廓测试**：把图缩到 64×64 像素，只看黑色剪影能否区分"人形兽 / 走兽 / 飞禽 / 重甲精英"。不能区分就简化形体重画。
3. **比例表**：所有单位按同一比例并排一张（塔 > 甲魈 > 人形敌人 ≈ 英雄 > 山獐 > 疾猿 > 墨鸦），作为后续批次的尺度标尺。
4. **压缩预算**：进游戏的 sprite 目标 <100 KB/张（Web 友好的 PNG-8 或压缩 PNG-32），打包前打图集；概念参考图不进包体。
5. **命名**：`unit_<name>.png` 为定稿抠图像，`ref_<name>.png` 为带背景参考图；废弃 `_cut`/`_white` 后缀命名。

---

## 三、敌人（5 类）

### 3.1 墨傀（基础敌人 · 被删名者的空壳）
```
无面墨色人形傀儡，躯干如半凝固的墨液，表面有干墨龟裂细纹；头顶一绺残墨向上飘散，
腰间垂落米白色残破衣裾，赤足，脚底晕开淡墨渍。整体墨黑（#1E2A2A）到干墨灰
（#3A4444）过渡，米白残边（#C7B98F）点缀。造型参考汉代画像石中无名仆从的平面
身形——不是腐烂怪物，而是"名字被删除后残留的空壳"，姿态空洞顺从。
```
```
A faceless ink-black humanoid puppet whose torso looks like half-congealed ink with fine
dried-ink crackle texture; a wisp of residual ink drifting up from the crown; tattered
rice-paper-beige (#C7B98F) hem at the waist; barefoot with faint ink stains underfoot.
Ink black (#1E2A2A) to dry-ink grey (#3A4444) body, beige accents. Figure type based on the
flat nameless servants of Han stone reliefs — not a rotting monster but a hollow shell left
after its name was deleted; posture empty and submissive.
```
+ STYLE-TAG

### 3.2 山獐（普通走兽）
```
四足短角小兽（原型为山獐/斑羚），弓背疾走姿态：短角向后弯，背部拱起如张满的弓，
细腿短尾上翘。粗短皮毛为赭褐色（#6E4A2E），腹部米白（#D8C9A0），深棕短角
（#3A2A1E）；肩胛处隐约一组青铜器云雷纹暗斑（汉代铜器纹样，极克制）。
```
```
A four-legged short-horned beast (based on a goral/serow), arched-back trotting pose: horns
curving backward, back bowed like a drawn bow, slim legs, short upturned tail. Coarse dun fur
(#6E4A2E), tan belly (#D8C9A0), deep-brown horns (#3A2A1E); a faint cloud-thunder bronze
pattern on the shoulder blades (Han vessel motif, very restrained).
```
+ STYLE-TAG

### 3.3 疾猿（快速敌人）
```
瘦长的黑毛猿类，四肢修长，身体前倾呈冲刺姿态，长臂几乎触地；眼周一圈米白色环纹
（唯一的亮部，用于小尺寸下辨认朝向）；指节处泛淡墨渍。整体炭黑（#2A2624），
胸腹灰白（#9A9182），眼环米白（#E7D6B0）。
```
```
A lean black-furred ape with long limbs, leaning forward in a sprinting pose, long arms almost
touching the ground; a ring of rice-paper-white around each eye (the only bright marking, so
facing direction reads at small size); faint ink staining on knuckles. Charcoal black (#2A2624)
body, grey-white chest (#9A9182), beige eye rings (#E7D6B0).
```
+ STYLE-TAG

### 3.4 甲魈（重甲精英）
```
矮壮的人形异兽，覆整层青黑色甲壳（#252E35），甲片边缘露出青铜色包角（#8C6E3A）；
面部仅露出一双橙红色眼（#B5402F 点睛），头顶单支断裂的骨角；肩宽背驼，双拳拖地，
行进缓慢沉重。甲壳上有细微的朱砂裂纹（被"正名"之力压出的痕迹，面积不超过甲面一成）。
```
```
A stocky humanoid beast clad in full teal-black carapace armor (#252E35) with bronze fittings
showing at plate edges (#8C6E3A); face hidden except one pair of ember-red eyes (a touch of
#B5402F), a single broken bone horn on the crown; broad hunched shoulders, fists dragging,
slow heavy gait. Fine cinnabar cracks across the shell (marks pressed out by the power of
"right naming", covering under one tenth of the surface).
```
+ STYLE-TAG

### 3.5 墨鸦（飞行敌人）
```
通体墨色的飞鸦，翼展宽大，翅尖羽毛分裂成墨滴状飞散；单足收拢，飞行姿态侧视；
眼一点朱砂红（#B5402F）。翅膀展开时翼下有淡淡的青灰色晕染（#4A5A5E→透明），
表示由墨构成。体型是五类敌人中最小的，剪影必须是清晰的"V 字飞鸟"。
```
```
An ink-black crow with a wide wingspan, wing-tip feathers splitting apart like scattered ink
droplets; feet tucked, shown in side-view flight; one cinnabar-red eye (#B5402F). A faint
blue-grey wash under the open wings (#4A5A5E fading to transparency), as if formed from ink.
Smallest of the five enemies; silhouette must read as a crisp "V" of flying bird.
```
+ STYLE-TAG

---

## 四、首领：九尾狐（南山·青丘失字）

```
《山海经·南山经》青丘神兽九尾狐，山神级别的大型狐形异兽，肩高约一人半。
**恰好九条尾巴**——一条不多、一条不少——九尾各自独立、彼此分离，呈扇形向身后
完全展开，每一根都清晰可数；尾梢泛青白色焰纹渐变（#A8CFC8→透明）。青灰色长毛
（#4A5A5E），额间一道朱砂色"删痕"（#B5402F 的 X 形旧疤），双目金色竖瞳（#C9A85D）。
气质威严、陌生、可敬而不可爱——不是萌宠，是受香火的山神；姿态端正蹲坐，正视前方。
**九条尾巴是硬性要求：数出来必须是 9。**
```
```
The nine-tailed fox (jiuweihu) from the Classic of Mountains and Seas — a god-tier fox spirit,
standing about one and a half human tall. **Exactly nine tails** — neither more nor fewer —
nine separate tails fanned fully behind it, every one clearly countable, tips fading into
pale jade-white flame gradient (#A8CFC8 to transparent). Blue-grey long fur (#4A5A5E),
a single cinnabar "deletion scar" on the forehead (an X-shaped old wound, #B5402F),
golden vertical pupils (#C9A85D). Dignified, unfamiliar, revered — not cute, not a pet:
a mountain god receiving offerings; sits upright, facing forward.
**Nine tails is a hard requirement: the picture must show exactly nine, countable.**
```
+ STYLE-TAG

---

## 五、英雄（4 位，一律正面或 3/4 正面，脸必须清晰可见）

### 5.1 岑青（默认英雄 · 年轻校山使）
```
正面四分之三视角。汉代年轻女性校山使，清瘦少年感的 6.5 头身；发髻高束、束带垂落。
青灰色短打劲装束袖（#3E5C5B），内衬米白（#E7D6A0），朱砂束带（#B5402F）紧系腰间；
背后斜挎长卷轴筒，腰挂一支墨笔与一枚青玉印（#A8BFB2）。神情认真执拗，
眉眼干净，目光直视观者。**面部清晰可见，不得背对画面。**
```
```
Three-quarter front view. A young female cartographer-officer of Han-era style, lean and
youthful, 6.5 heads tall; hair in a high topknot with a falling ribbon. Blue-grey short jacket
with rolled sleeves (#3E5C5B), rice-paper inner lining (#E7D6A0), cinnabar sash tied tight
(#B5402F); a long scroll tube slung across her back, an ink brush and a pale jade seal
(#A8BFB2) at her belt. Earnest, stubborn expression, clean brows and eyes, looking straight
at the viewer. **Face must be clearly visible; never shown from behind.**
```
+ STYLE-TAG

### 5.2 石九（山地营造师）
```
正面视角。矮壮有力的男性山地营造师，5.5 头身，方脸短须；土黄色粗麻短褐
（#A08A5C），腰系粗麻绳（#E7D6B0），左臂木护臂、右臂石片护臂（#4A5A5E），
背上鼓囊囊的凿具袋插着锤与钎。笑容憨厚，站姿如磐石。**面部清晰可见。**
```
```
Front view. A stocky, powerful male mountain engineer, 5.5 heads tall, square face with
short beard; earth-yellow coarse hemp tunic (#A08A5C), thick hemp rope at waist (#E7D6B0),
wooden guard on left arm and stone-plate guard on right (#4A5A5E), a bulging tool bag on his
back with hammer and chisel handles sticking out. Honest warm grin, stands like bedrock.
**Face must be clearly visible.**
```
+ STYLE-TAG

### 5.3 白荇（行医者）
```
正面四分之三视角。清瘦温和的女性行医者，修长 7 头身；月白色长衣（#D8E4D8）
外罩一层薄纱，竹簪绾发；一手提草编药囊，一手拄竹青杖（#4A7A6A）。
神情安静悲悯，眉目低垂似在倾听。**面部清晰可见。**
```
```
Three-quarter front view. A slender, gentle female healer, tall at 7 heads; moon-white robe
(#D8E4D8) with a sheer outer layer, bamboo hairpin holding her bun; one hand carrying a woven
grass medicine pouch, the other resting on a bamboo-green staff (#4A7A6A). Quiet, compassionate
expression, eyes lowered as if listening. **Face must be clearly visible.**
```
+ STYLE-TAG

### 5.4 闻朔（巡图官）
```
正面视角。高大端正的男性巡图官，7.5 头身；玄黑蓝色官服宽袖（#1C2A30），肩披石青
披风（#2E6E5C），腰佩刻度尺剑与青铜符牌（#8C6E3A）。蓄须，眉峰如刀，神情沉稳
威严但不邪恶——他是制度的执行者而非反派脸谱。**面部清晰可见。**
```
```
Front view. A tall, upright male map inspector, 7.5 heads tall; dark blue-black official robe
with wide sleeves (#1C2A30), stone-blue-green cape over the shoulders (#2E6E5C), a graduated
ruler-sword and bronze tally tablet at his belt (#8C6E3A). Bearded, blade-like brows, steady
and authoritative but not villainous — he is an executor of the system, not a stock villain.
**Face must be clearly visible.**
```
+ STYLE-TAG

---

## 六、基础防御塔（4 类 × L1/L2/L3）

> 塔的统一构图：**单一建筑主体居中，占画面高度约八成，底部完整落地**；三级之间保持同一地基与主体轮廓，靠增建部件体现成长（L1 简朴 → L2 加建 → L3 高大完备），不要三级长得像三种塔。

### 6.1 机弩台（快速物理 / 对空）
- **L1 木构弩机墩**：单层木构平台，一台小型弩机（青铜机括 #8C6E3A）架于木墩上，榫卯结构外露，顶部一小垛木栅。色调：原木赭（#A08A5C）、深木（#6B4A34）、青铜件、米白麻绳绑扎。
```
EN: Single-story timber platform with one small crossbow (bronze mechanism, #8C6E3A) mounted
on a wooden block; visible mortise-and-tenon joints, a small wooden palisade on top.
Palette: raw wood ochre (#A08A5C), dark timber (#6B4A34), bronze fittings, beige rope lashings.
```
- **L2 加双层射架与矢匣**：L1 地基上加第二层射架，两侧加矢匣（箭簇露出），弩机放大。
```
EN: Second firing deck added above the L1 base, quiver boxes on both sides (arrowheads
visible), enlarged crossbow.
```
- **L3 加高望楼与测风旗**：三层望楼结构，顶置测风旗（米白旗面、墨色旗杆），主弩升级为大型床弩。
```
EN: Three-story watchtower structure, a wind-vane banner on top (beige flag, ink-dark pole),
main crossbow upgraded to a large bed-crossbow.
```

### 6.2 燧火台（范围溅射 / 清集群）
- **L1 陶土火膛墩**：圆墩形陶土火膛（赭陶 #A08A5C→#6E4A2E），膛口有火焰浮雕，底部通风口三个。**注意：火焰用平涂的朱砂/赭红色块表现，不加光晕特效。**
```
EN: Round clay fire-chamber mound (ochre pottery #A08A5C to #6E4A2E), a flame relief carved
at the mouth, three vent openings at the base. NOTE: flames rendered as flat cinnabar/ochre
color shapes — absolutely no glow effects.
```
- **L2 加风箱与储油陶缸**：一侧加木质风箱（把手外露），另一侧加储油陶缸两叠。
```
EN: Wooden bellows added on one side (handle exposed), two stacked oil jars on the other.
```
- **L3 加转台与陶范火口**：顶部加旋转发射台，陶范火口加宽，整体加高一层；火口内壁朱砂色。
```
EN: Rotating launch platform added on top, widened clay-mold fire mouth, whole tower one tier
taller; cinnabar lining inside the mouth.
```

### 6.3 司灵台（破甲 / 克重甲）
- **L1 玉石法坛墩**：方形青白玉台（#A8BFB2→#D8E4D8），中置一面青铜磬（#8C6E3A，曲尺形磬片悬于木架），台周撒米白石粒（#E7D6B0）。**禁止出现太极图、八卦符——方术感全部来自玉磬与篆纹玉片。**
```
EN: Square pale-jade platform (#A8BFB2 to #A8BFB2-D8E4D8) with a bronze chime stone suspended
from a small wooden frame (#8C6E3A, an L-shaped chime plaque); beige stone pellets scattered
around the base (#E7D6B0). STRICTLY NO taiji/yin-yang or bagua symbols — all "mystic" feeling
comes from the jade chime and seal-script jade plaques alone.
```
- **L2 加挂钟架与篆文幡**：四柱小钟架立于台上，垂两条米白幡条（幡面为**几何篆纹图案**，非文字、非符非符箓），磬下加莲纹座。
```
EN: Four-column bronze bell frame on the platform, two beige pennants hanging (decorated with
geometric seal-pattern motifs — NOT text, NOT talisman scripts); lotus-pattern pedestal under
the chime.
```
- **L3 加双层台与主磬**：玉台升为两层，主磬放大居中、磬面刻星象浅浮雕（日月星辰），钟架扩展至二层。
```
EN: Two-tier jade pedestal, enlarged central chime with celestial relief (sun, moon, stars),
bell frame extended to the second tier.
```

### 6.4 社兵营（减速 / 补漏 / 拦截）
- **L1 版筑土垒 + 木栅**：版筑土墙一段（夯土层理 #A08A5C），前立尖头木栅三排。
```
EN: A section of rammed-earth rampart with visible layer lines (#A08A5C), three rows of
pointed wooden palisades in front.
```
- **L2 加岗楼与盾架**：土垒一角起小型岗楼（茅顶），墙后立一排木盾。
```
EN: Small watchtower with thatched roof at one corner of the rampart, a row of wooden shields
set behind the wall.
```
- **L3 加旌旗阵列与烽台**：岗楼升为烽台，插三面朱砂色三角旌旗（#B5402F），土垒加长加厚。
```
EN: Watchtower upgraded to a beacon platform with three cinnabar triangular banners (#B5402F),
rampart longer and thicker.
```

---

## 七、终阶分支塔（8 款，均为对应基础塔的"L4 形态"：更大、更复杂、主题部件明确）

| 分支 | 主体描述要点 |
| --- | --- |
| **飞矢楼**（机弩·多目标） | 三层箭楼，每层三面开射窗，窗内弩机探出；楼顶旗杆一面米白令旗。 |
| **破山弩**（机弩·穿透破甲） | 单座巨型床弩，青铜弩臂加长，配一支粗如儿臂的巨矢；底座改为石制配重墩。 |
| **震岳礮**（燧火·重击眩晕） | 大型配重杠杆礮车，石弹筐内一颗青灰色石弹；木架以粗麻绳绞紧。 |
| **流火坛**（燧火·区域封锁） | 三足青铜大坛（#8C6E3A），坛口陶范火槽环绕一周，坛身铸火纹带。火焰平涂、无光效。 |
| **玉磬司**（司灵·控制增益） | 双层玉台上一组**编磬**（大小磬片一列悬于横梁），玉片篆纹几何纹样；无太极、无符箓文字。 |
| **雷篆台**（司灵·连锁爆发） | 玉台中央立青铜雷纹柱（云雷纹浮雕），柱顶一片竖立的磬；周围地面刻放射状篆纹凹槽。无闪电光效，雷意靠纹样表达。 |
| **玄甲营**（社兵·坚守嘲讽） | 石基堡楼，正面一排玄铁盾墙（#252E35），楼顶垛口后露两杆长戟；旗为深青色。 |
| **山行队**（社兵·高伤陷阱） | 半开放工棚，棚下停一架独轮栈车，车上载捆扎好的尖木桩（陷阱材料）；棚柱挂工具袋。 |

每款英文描述模板：`[中文要点的英文翻译] + "upgraded final-form variant of the [base tower name], visibly larger and more elaborate than level three"` + STYLE-TAG。

---

## 八、战术图印（4 枚）

统一构图：**方形印章单枚居中，微俯 15° 视角，印钮在上、印面向下前方**；尺寸小巧精致，玉石/青铜/陶土材质感分明。

| 图印 | 印钮造型 | 主色 |
| --- | --- | --- |
| **援山印** | 微缩三峰连绵山形钮 | 青白玉 #A8BFB2 + 石青 #2E6E5C |
| **敕雷印** | 蜷曲云雷纹钮（浮雕） | 青铜 #8C6E3A + 绿锈 #4E7A5C |
| **社稷印** | 一束粟穗钮（三穗聚拢） | 赭陶 #A08A5C + 米白穗 #E7D6B0 |
| **导水印** | 三层翻卷浪涛钮 | 青釉陶 #4A7A6A→#6E9A8A |

```
EN template: Low-angle game prop illustration of a single pre-Qin-style square seal stamp,
shown from a slightly elevated 15-degree angle, finial on top and seal face facing down-front.
Finial shape: <shape>. Material colors: <palette>. Small and refined.
[STYLE TAG]
```
注：印面篆文若 AI 写不好汉字，允许印面留白或用抽象几何篆纹替代——**不要强行生成错字**。

---

## 九、P1 敌人（行为锚点 + 形象锚点，6 类）

| 敌人 | 形象锚点（一句话） |
| --- | --- |
| **灵障魇影**（吸收术法） | 半透明的灰紫色雾状人影（#4E4440→透明），轮廓如被橡皮擦过一半，胸口有一块"空白洞"。 |
| **水祟**（沿水路加速） | 青黑色的鱼首人身妖，下半身为水流状拖尾而非双腿；身上有鳞片状墨渍。 |
| **校勘影**（治疗/召唤者） | 身披米白校勘袍的瘦削影子文人，手持长笔，腰间挂着数枚空白木牍；面部只有一道横线代表眼睛。 |
| **陶俑分裂兽**（分裂） | 陶土色的胖俑，表面有预制裂缝纹（分裂线），双臂短粗；裂缝处透出内部更深的陶色。 |
| **皮影遁地兽**（潜行/遁地） | 皮影戏风格的扁平兽形，关节处有铰链状分段线；潜行态半身没入地面，只露背脊。 |
| **攻城槌车**（攻城/封锁） | 先秦轒辕车：木框架顶盖覆湿革（下垂的深褐色皮革裙边），车下藏撞木，车轮高大。 |

每款英文描述 = 中文锚点的直译 + STYLE-TAG；生成时同样遵守第二章规格。

---

## 十、使用说明

1. **复制格式**：`[某单位的主体描述] + [第一节 STYLE-TAG 全文]` → 一次性粘贴给 Midjourney / SD / DALL·E。中英任选其一即可，英文通常更稳。
2. **透明底**：Midjourney 不出 alpha，需生成后在抠图工具（remove.bg / PS）二次处理；SD + ControlNet 或 DALL·E 编辑模式可直接要求透明背景。**抠完务必检查 alpha 边缘无白边。**
3. **一致性技巧**：同批单位在同一次会话里连续生成；Midjourney 用 `--sref <背景图URL>` 锁风格；SD 用两张定稿背景垫底跑 IP-Adapter。
4. **验收顺序**：轮廓测试（64px）→ 文化红线复核（九尾/无太极/英雄正脸）→ 比例表并排 → 压缩入包。
5. **替换路径**：定稿图存 `Resources/Art/Units/`（命名 `unit_<name>.png`），同步删除假 `_cut` 重复文件。
