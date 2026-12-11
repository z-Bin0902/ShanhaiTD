# 变更记录

本文件只记录**可验收的节点**：每个条目标明版本身份、包含的内容、验证方式与未完成项。
详细决策与过程记录仍见 `docs/`；此处不复述设计理由。

版本身份规则：

- 可玩切片的包名固定为 `com.shanhaitd.prototype`，版本形如 `0.0.<code>-p<slice>`；
- 每次出包含新关卡、新表现层或玩家可见行为变化时，必须递增 `code`；
- 只有真机整局跑通的包才允许写进「已验证」栏。

---

## [1.0.0] - 2026-12-10（南山全卷正式版）

### Changed & Added
- **南山第一章全七关完整开放（零“暂未开放”死胡同）**：新增并烘焙第 3 关《迷榖林》、第 4 关《杻阳水口》、第 5 关《鹿蜀谣谷》、第 6 关《青丘三岔》（三路汇流战术关）与第 7 关《九尾归丘》（12 波终章决战关）共 5 张 `2048×1152` 北宋青绿山水战场底图与关卡资产，全章共 61 处 `20:9` 安全区暖石塔座与 14 处可交互古迹地标，最高可获 `21★` 卷印（可 100% 满额点亮 `18★` 卷印天赋阁）。
- **终章首领决战系统（第六异兽：`讹火九尾`）**：新增 `1536×1152` 12 帧工笔重彩首领图集 `enemy_jiuwei_boss.png`、二阶段首领机制（「浊墨狐火障」周期护体震波 + 半血「九尾怒焰」狂暴加速与双墨鸦护驾）与控制抗性、顶栏智能避让朱金首领血条 `BossHealthBanner`，并在《山海正名录》补齐首领第 6 正名条目。
- **类 Kingdom Rush 三阶挑战模式与 14 枚试炼金印**：每关通关「正名正卷」（20 血 1-3★）后解锁「铁血试炼」（1 血 6 波精锐、`+15%` 血量，授铁血朱印）与「孤印绝境」（1 血 6 波限叁阶禁用肆阶专精，授孤印金章），完整接入出战简报卡、战中顶栏与限阶锁、结算授印及向下兼容存档。
- **正式版外围体验、教学手册与宋画朱印应用图标**：主菜单新增「山间设置」弹窗（音效/环境音量、减动效开关、二次确认重置存档）与三页式「守卷指南」图文战术手册（主菜单与战中暂停均可随时查阅）；通关终章触发《南山全卷·正名礼成》终章贺卷；正式应用名定为《山海·正名》（`1.0.0` / `versionCode 100`），绑定 `512×512` 宋画朱印应用图标 `app_icon_shanhai.png`。

## [0.0.20-p26] - 2026-12-10

### Changed & Added
- **20:9 安全核心区塔位重排与无痕底图重嵌**：针对 `2656×1220`（`20:9`）宽屏上下各裁切 `9.17%` 及顶部状态栏净空，将第一关《卷角驿》与第二关《招摇草坡》全部 18 处塔位统一内收至 `X ∈ [0.222, 0.668], Y ∈ [0.304, 0.730]` 黄金战术腹地（最小间距 `>= 0.145`），无痕修复旧石座草皮并重嵌暖石阵基，连肆阶最高灵塔尖顶亦 100% 不碰顶栏与边缘。
- **智能避让上下自适应面板（零遮挡交互）**：`BattleHudView` 新增 `DockContextualPanel` 与 `IsContextualPanelDockedAtTop`；当点选下半屏塔位（`Y > 0.54`）或下半屏单位时，`TowerPickerPanel` / `TowerActionPanel` / `UnitInspectorPanel` 自动切换停靠于顶栏正下方，选定集结点或神通落点期间自动收起面板，彻底杜绝操作卡片遮挡所选塔身、射程圈与集结圈。
- **丝滑角色运动学与朝向/插值缺陷根除**：修复 `PaintedGuardAnimator` 与 `PaintedEnemyAnimator` 左朝向角色攻击时“反向后退突刺、受击向前滑”的父空间位移符号错误；修复 `EnemyVisualMapPoint` 在减速与眩晕状态下子帧插值前冲回弹抖动；为五种异兽与各阶社兵补齐锚定脚底的蓄力挤压拉伸（Squash & Stretch）、奔跑前倾与墨鸦外翼扇动形变。
- **双人对战与三兵弧形合围交互编排**：`GuardVisualMapPoint` 实装多社兵拦截同一巨兽时的 `±38°` 三点弧形包抄站位（告别重叠成单人）；新增交锋间隙的动态持盾戒备与凶兽嘶吼对峙呼吸步法、迎敌踏步扬尘反馈，以及攻防双方武器交汇中点的刀兵碰撞火花。
- **鲜活索敌追踪建筑机关与三段式发招动态**：`TowerActionRig` 新增 `TrackTarget` 全帧平滑追踪射程内首要敌军（机弩 `1.42×` 鎏金铜弩车实时转向俯仰瞄准与滑轨上弦、燧火双层逆相炉火呼吸与烟囱青烟火星升腾、司灵双层反向旋转八卦星阵与三维椭圆绕塔灵符、社兵迎风招展五顶点燕尾帅旗），并为建筑本体补齐「蓄力预备 → 爆发后坐 → 阻尼回落」全三段弹性曲线。

## [0.0.19-p25] - 2026-12-09

### Changed
- **48° 宋风青绿山水俯视长卷重绘与 9 塔位疏朗化重构**：重绘第一关《卷角驿》与第二关《招摇草坡》战场底图，摒弃满塞天际线与突兀双层灰石盘，采用大面积平远留白与每关 9 处咽喉内嵌暖石阵基（最小间距提升至 `>= 0.145`），同步重标定双关十波平衡。
- **古建底盘暖石色调和与建筑/兵兽比例校准**：统一调和 1-3 阶与 4 阶八宗共 20 座古建石基色温，修正 4 阶方形看板宽高比，将建筑高度恢复至大气协调的 `1.36..1.54`、兵兽提升至 `0.53..0.68`。
- **移除建筑内贴片小人，实装古建自身机关灵枢动态**：战场实机防御塔不再于屋顶/炉口贴附违和人物贴片，改为机弩瞄准弓臂与金矢上弦、燧火炉膛跃火与火星升腾、司灵悬浮八卦符环与灵珠公转、社兵迎风战旗与门灯呼吸动态。
- **战中个体点选属性检视面板与可交互地图古迹**：支持轻触任意在场异兽或社兵弹出实时属性检视卡（动态血条、护甲/碎甲、移速、赏金、实时状态徽章、克制要诀及社兵一键定位兵营）；每关新增 2 处可点选场景古迹（卷角驿「惊蛰古钟亭」「望山烽燧」；招摇草坡「迷榖神树」「招摇镇山碑」）以及单位头顶眩晕星环、灼炎、迟滞脚环、金钟护体与长卷流云落叶细节。

## [0.0.18-p24] - 2026-12-09（四塔四阶 A/B 双专精转职系统、8 项独立冷却塔技、宋风四阶古建图集与双宗择印面板）

- **四塔四阶甲/乙双专精转职与 8 项独立冷却塔技（`PrototypeBattle` / `PrototypeContent` / `BalanceTable`）**：
  - 任意防御塔升至叁阶后解锁甲宗（`BranchA`）与乙宗（`BranchB`）双路线晋升肆阶（`TrySpecializeTower`），出售时按包含转职费用的累计总投入精准返还灵材：
    - **机弩台** → 甲宗「**神机连弩阁**」（极速散射 + `8s` 冷却「**天罗缚足**」：空地通捕并缓速 `70%`） / 乙宗「**破云神臂楼**」（超远射程 + `9s` 冷却「**贯日神矢**」：锁定最高血量异兽真伤重击、残血斩杀并碎甲）；
    - **燧火台** → 甲宗「**赤焰丹鼎台**」（广域爆燃 + `9s` 冷却「**流火焚原**」：范围轰击并附着 `4s` 周期真伤灼烧与灰烬减速） / 乙宗「**震天雷火铳**」（重甲穿透炮 + `10s` 冷却「**雷霆震地**」：范围高伤并震晕陆行异兽使其停步禁反击）；
    - **司灵台** → 甲宗「**太虚破妄坛**」（高伤灵枢 + `8s` 冷却「**九霄雷链**」：灵雷连锁弹射 `4` 名空地敌军并施加 `4s` 彻底碎甲） / 乙宗「**玄冥镇魂阁**」（常态寒魄减速 + `9.5s` 冷却「**归墟回风**」：将范围内空地敌军沿山道倒卷退回上游并深寒缓速）；
    - **社兵营** → 甲宗「**虎贲镇岳府**」（`235` 血 `10` 甲重卫 + `8s` 冷却「**镇岳金钟**」：全队回血 `+85`、护甲 `+6` 并震伤接战群敌） / 乙宗「**飞羽游弈营**」（迅捷扩圈游侠 + `6.5s` 冷却「**惊鸿裂甲戟**」：全队齐射破甲飞戟，可远程猎杀空中墨鸦）。
- **平衡表 ScriptableObject 序列化与卷印天赋联动（`BalanceAsset` / `balance.default.asset` / `ContentValidator` / `ScrollTalentCatalog`）**：
  - 8 大四阶专精的造价、肆阶基础属性、肆阶社兵三维与独立塔技冷却/威力/控制参数全部纳入 `BalanceTable`、`BalanceAsset` 与 `balance.default.asset` 序列化并接入 `ContentValidator` 跨层级校验；大地图「卷印天赋阁」星章加成同步缩放至肆阶双专精。
- **宋风青绿山水四阶 8 座古建图集与专属旌旗特效（`tower_specializations_p24.png` / `PaintedTowerCrew` / `PaintedGuardAnimator` / `FirstBattleController.Models`）**：
  - 全新烘焙 `2048×1024` 四阶八宗古建图集（三层诸葛连弩阁、破云巨型神臂楼、三足赤焰丹鼎台、双管龙首雷火铳、三碑悬浮雷法坛、紫玉星盘镇魂阁、铜狮金鼓虎贲府、栖鹰戟架飞羽营），逐座标定无遮挡守军站位锚点；
  - 虎贲镇岳卫升级玄铁鎏金双燕尾背旗，飞羽游弈卫升级青碧银羽双燕尾背旗，8 项塔技触发时均配专属弹道/爆环特效与朱印技能浮字。
- **战中双宗择印升级面板与实时塔技回气条（`BattleHudView` / `BattlefieldCanvasView`）**：
  - 1-2 阶维持单键快速升级；升至 3 阶后自动展开「甲宗 / 乙宗」双立卷转职卡片（展示四阶古建彩绘图标、宗脉定位、属性预览、绝技说明与造价，同时保留调集结点与出售）；晋升 4 阶后切换为专属「绝技实时回气进度条」面板。

## [0.0.17-p23] - 2026-12-09（全游戏宋风青绿山水画风统一、四塔三阶古建重塑、战场比例校准与动作连贯性重构）

- **全游戏宋风勾线青绿山水画风统一与第一关「卷角驿」疏朗重绘（`bg_juanjiao_v3.png` / `PrototypeContent` / `level.south-01.juanjiao-yi.asset`）**：
  - 按第二关「招摇草坡」与南山大地图的宋代青绿山水长卷工笔规范，全新绘制 `2048×1152` 第一关「卷角驿」战场画卷（古松岭北道、溪岸木拱桥南道、青瓦朱柱驿站牌坊山门）；
  - 将第一关原先拥挤的 17 处建造点精炼为与第二关完全一致的 **12 座等比雕花圆形青石台**，1:1 像素级对齐南北双线 16 点路径与石台坐标，并重新标定 10 波怪潮节奏以严格通过全策略平衡烟雾测试。
- **四塔三阶递进古建重塑与社兵三阶旌旗甲胄进阶（`tower_bases_p16.png` / `PaintedGuardAnimator`）**：
  - 全新绘制 `2048×2048` 12 座差异化古建图集并消除封闭白底镂空伪影，拉开每座防御塔 Lv.1 → Lv.2 → Lv.3 的材质、高度与器械跨度：机弩（竹木望楼 → 青砖重檐四臂床弩阁 → 汉白玉台基鎏金龙头神机楼）、燧火（夯土陶瓮火灶 → 玄武岩青铜火鸦丹鼎台 → 重檐城堞鎏金虎蹲神火炮台）、司灵（青石孤碑残坛 → 八角汉白玉悬璧灵坛 → 三重飞檐双环浑天观星台）、社兵（木栅茅草营寨 → 青砖瓦顶军堡 → 朱门铜钉鎏金虎贲帅府）；
  - 社兵小队随兵营等级同步进化外观（Lv.1 轻甲巡卒 → Lv.2 朱红燕尾单背旗 → Lv.3 朱砂鎏金双燕尾背旗与甲胄金辉；主动神通「山社义勇」佩青玉符诏背旗）。
- **战场建筑/人物/血条比例重标定与无遮挡细节呈现（`FirstBattleController.Models` / `PaintedTowerCrew` / `BattlefieldCanvasView`）**：
  - 校准三阶塔身（`1.20 / 1.24 / 1.28`）、塔顶专职守军（`0.21`）、拦路社兵（`0.48..0.53`）、五类异兽（`墨傀 0.45 / 山獐 0.46 / 疾猿 0.47 / 墨鸦 0.49 / 甲魈 0.58`）及纤细生命条尺寸，使双关满建 12 塔与兵线交战依然疏朗通透；
  - 逐阶校准 12 座古建守军站位锚点（机弩三阶移驻二层朱漆回廊、燧火与司灵移驻前台，完整露出顶层金龙巨弩、青铜丹鼎、虎蹲重炮、悬空玉璧、浑天金环与虎贲朱门）。
- **角色动作连贯性与高帧率插值修复（`guard_spear_p8.png` / `PaintedEnemyAnimator` / `FirstBattleController`）**：
  - 采用全图连通域聚类重烘焙 `guard_spear_p8.png` 与 `tower_crews_p16.png`，彻底根除社兵长矛跨格断尖与封闭镂空漏白；
  - 修复异兽行进/飞行途中受远程箭炮命中时强切仰天击飞帧（`Pose 6 / Pose 7`）导致的动作抽搐——移动中受击保持连续迈步/振翅并叠加弹性微退与受击白闪，疾猿近战回气保持伏地蓄势（`Pose 1`），同时修复 120Hz+ 高刷帧间 `EnemyIsAdvancing` 步态不断流与塔顶守军平滑时钟驱动。

## [0.0.16-p22] - 2026-12-09（参考《Kingdom Rush》全流程运行时动画表现与打击感大升级）

- **全游戏 Q 弹交互、面板弹入与顶栏数值反馈底座（`UiMotion` / `ShellUiFactory` / `BattleHudView`）**：
  - 新增零 GC 交互动效组件 `UiTactileSpring`、`UiModalPopIn` 与 `UiStatFeedback`，自动接入全游戏按钮、选塔卡片、双主动神通印章、山道催波鼓印、大地图关卡勋章及全部宣纸立卷面板（按压下沉 `0.92x`、松手欠阻尼超调回弹 `1.065x -> 1.00x`，面板无透明度衰减纯缩放弹簧展开，灵材入账跳动、山门受损震颤，并完整遵循「精简装饰动效」开关）。
- **社兵与义勇真实出营跑位、近战蓄力突刺与兵刃交锋火星（`FirstBattleController.Models` / `PaintedGuardAnimator` / `CombatFeedbackLayer`）**：
  - 彻底告别社兵调集结点或新建兵营时的“瞬移”：社兵现会从兵营石台迈步跑出、在迁驻新集结点时沿山道以稳定步速奔跑就位（途中自动朝向行进方向、播放四帧疾跑前倾颠簸并扬起微尘），山社义勇召唤落地自带弹性落阵回弹；
  - 重调社兵待机呼吸、举盾收矛蓄力（`-0.022`）至刺出（`+0.058`）及受击后仰暖白高光，并在近战接战瞬间迸发金属交锋火星（`SpawnMeleeClash`）。
- **四塔拔地弹跳落成、开火后坐弹振与高抛火炮弹道（`FirstBattleController.Models` / `PaintedTowerCrew` / `CombatFeedbackLayer`）**：
  - 建塔与升阶瞬间触发锁定石台底盘零漂移的体积守恒弹性拔地落成动画（`0.28y -> 1.15y -> 0.95y -> 1.00y`），配套烟尘环与金色/青玉飞星（`SpawnConstructionBurst`）；
  - 塔顶守军新增蓄力后仰与击发后坐微跳，塔身同步按塔种产生开火弹振（燧火重蹲、机弩弦震、司灵灵脉升腾）；燧火台火炮抬升为高抛弧线（`arcHeight 0.78`）并新增炉口炮烟（`SpawnCannonMuzzleSmoke`），司灵台新增破甲法阵波纹（`SpawnArcaneCastPulse`）；
  - 朱批天火落印、燧火重炮轰击、建塔落印与山门漏怪接入受控阻尼微震屏（`TriggerImpactShake`，结束后严格归零 `Vector2.zero`）。
- **五类异兽差异化步态、踏尘飞影与卷首/大地图/结算演出（`PaintedEnemyAnimator` / `MainMenuView` / `CampaignMapView` / `BattleResultView`）**：
  - 五类异兽强化差异化步态质感（墨傀傀儡顿步、疾猿腾跃前倾、山獐轻快小跑、甲魈沉重晃肩踏步扬尘、墨鸦振翅高度起伏与地面投影联动缩放）及高对比度受击白闪；
  - 卷首主界面加入青绿云海画卷慢速呼吸推拉与题名立牌悬浮，南山大地图加入解锁山道鎏金流光导引脉冲与地标勋章微浮，结算页加入「守成 / 残卷」大印砸落盖章与三星逐颗冲击金环庆典演出。

## [0.0.15-p21] - 2026-12-09（大地图「卷印天赋阁」局外成长、实时存档与《山海正名录》异兽百工双卷图鉴）

- **「卷印天赋阁」局外星章养成与免费洗印（`ScrollTalentCatalog` / `CampaignMapView` / `AppFlowController`）**：
  - 在大地图顶部增设青绿描金「天赋阁」入口（带可用星印金点提醒）与宣纸描金六格天赋立卷，支持消耗通关所得「卷印 ★」研习六项二阶天赋（壹阶耗 `1★`、贰阶耗 `2★`，支持「洗印重研」一键 100% 免费退还星印）：
    - **驿传粮秣**（开局灵材 `+35/+75`、催阵赏金上限提升）、**连珠劲弩**（机弩伤害与攻速/射程提升）、**烈燧燎原**（燧火伤害与爆燃溅射扩圈）、**破妄灵枢**（司灵破甲灵弹增伤与射程提升）、**镇岳社甲**（社兵气血/护甲提升与整备复活缩短）、**朱批神速**（朱批天火与山社义勇回气冷却缩减 `16%/30%`、天火增伤、义勇延时增血）；
  - 开局通过 `ScrollTalentCatalog.ApplyTalents` 生成不可变修饰副本注入 `FirstBattleController`，在零改动默认无头平衡回归测试的前提下真实改变实战数值。
- **《山海正名录》双卷图鉴（`ShanhaiCompendiumCatalog` / `CampaignMapView`）**：
  - 在大地图顶部增设「正名录」入口，提供**「异兽正名卷」**（墨傀、山獐、疾猿、甲魈、墨鸦）与**「百工神通卷」**（四座三阶递进防御塔三联建筑画卷 + 朱批天火/山社义勇双神通大印）双页签切换；
  - 战中击败异兽或通关对应地标自动将其由「墨影残录」剪影点亮为全彩原画并加盖朱砂**「已正名」**方印，解锁实时面板属性（自动联动当前天赋加成）、破阵克制要诀与《南山经》正名考据小传。
- **向后兼容存档升级与实时落盘（`CampaignProgressStore` / `CampaignPersistenceController`）**：
  - `SaveDataV1` 无损兼容读取旧版 P17~P20 存档，新增天赋阶级与已正名异兽持久化字段，并在点印或洗印瞬间实时写入主存档与 `.bak` 备份。

## [0.0.14-p20] - 2026-12-09（战中双主动神通技能、道路入口来敌预警催波印章、击败赏金跳字与破甲状态反馈）

- **战中双主动神通印章技能（`PrototypeBattle` / `BattleHudView` / `CombatFeedbackLayer` / `BattleSoundscape`）**：
  - 在确定性战斗核心与右下角青绿描金神通栏实装两枚主动技能印章（带冷却遮罩、实时读秒、选中呼吸光晕、屏幕边缘瞄准框及防误触取消）：
    - **「朱批天火」（`SkyfireSeal`）**：全图点选落印范围轰炸（同时命中地面与飞行墨鸦），造成随波次成长的无视护甲天火伤害，并对幸存异兽施加 `180 ticks` 全额**碎甲（`ArmorSunder`）**效果，令所有箭塔、火炮与社兵对其打出满额无减免伤害；配套天火流星落印、双环冲击波与青铜重印程序化音效；
    - **「山社义勇」（`MilitiaCall`）**：轻触山道附近自动吸附最近道路点，临时召集 2 名持矛「山社义勇」驻守拦路（血条下方附带鎏金驻守倒计时条，时间耗尽或力战退场后化墨消散）；配套山社青玉阵纹与号角战鼓程序化音效。
- **道路入口来敌预警与直点催波鼓印（`BattlefieldCanvasView`）**：
  - 每条下一波有来敌的山道起点自动点亮青绿描金**「入卷催波鼓印」**（自动避让全部石台，无来敌路线自动隐藏），实时展示该路线本波来敌数量及**「空袭 · 墨鸦」「重甲 · 甲魈」**高危预警铭牌；支持直接在地图入口轻触鼓印开波或提前击鼓催阵。
- **击败赏金跳字、破甲符印与山门漏怪屏闪（`BattlefieldCanvasView` / `FirstBattleController`）**：
  - 新增 24 槽零 GC 对象池化战场飘字系统：异兽化墨时在头顶弹出**「`+X 灵材`」**鎏金赏金跳字，提前催波弹出**「`催阵 +X 灵材`」**，首次破甲弹出青玉**「`破甲`」**并奏响碎甲清音，山门漏怪弹出朱砂**「`-X 卷损`」**并触发屏幕边缘朱砂警示脉冲；
  - 升级异兽头顶血条状态徽章：高护甲甲魈默认显示玄铁**「甲」**字盾印，被司灵台破甲或被朱批天火碎甲期间实时翻转为青玉鎏金**「破」**字破甲符印并高亮血条边框。

## [0.0.13-p19] - 2026-12-08（青绿山水全界面美术升级、南山大地图重铸与异兽行进节奏/体型校准）

- **南山大地图与全流程青绿山水国风升级（`CampaignMapView` / `MainMenuView` / `BattleResultView` / `bg_juanjiao_v3`）**：
  - 全新绘制 `2048×1152` 宋风青绿山水《第一章·南山》全景大地图 `art_bg_campaign_south01.png`（卷角驿、招摇草坡、迷榖金树坛、杻阳飞瀑阁、鹿蜀花溪碑、青丘华表三岔、九尾云巅金殿七大古风地标精准落位）；大地图升级为全屏墨绢描金装裱（彻底消除 20:9+ 宽屏手机侧边死白）、弧形山道步印轨迹（解锁鎏金朱砂、未开古墨暗金）、呼吸金晕双环地标勋章、朱砂篆意序数方印（「壹」至「柒」）、竹简铭牌及带圆形地标缩略窗的宣纸烫金关卡详情立卷；
  - 全新绘制 `2048×1152` 主界面青绿山水云海长卷 `art_bg_main_menu.png`，重做主界面宣纸描金卷轴立牌、阳刻「山海」朱砂印与墨玉卷印底栏，同步升级结算页立卷与战斗 HUD 四角描金角花；
  - 对第一关「卷角驿」底图 `bg_juanjiao_v3.png` 执行零像素位移的宋风青绿山水与宣纸天际色彩统一，消除旧版高饱和荧光卡通色差，与第二关及四塔建筑浑然一体。
- **敌人行进节奏放缓 42%、120Hz 亚帧平滑插值与体型比例收窄 23%~26%（`FirstBattleController` / `PaintedEnemyAnimator`）**：
  - 新增 `LiveBattlePaceScale = 0.58f` 与 `BattleClock.InterpolationAlpha` 亚帧路径/动画平滑插值，在保持底层 30Hz 确定性规则与全部自动化平衡测试 100% 不变的前提下，将真机敌人行进速度放缓 42%（过图时长由 `6.9~17.1s` 提升至 `12.0~29.5s`）并消除低步频卡顿；同步调优异兽行走/振翅/挥击关键帧驻留时长与步伐起伏，看清每一帧手绘动作；
  - 将墨傀、山獐、疾猿、墨鸦、甲魈战场体型统一缩小 `23%~26%`（并同步收敛社兵体型与头顶血条尺寸），使人物异兽与城门、石台、四塔建筑比例自然协调。

## [0.0.12-p18] - 2026-12-08（修复 P17 安卓真机战斗 HUD 遮挡与 PowerShell 构建等待挂起）

- **修复 Android 真机战斗 HUD 被 IMGUI 全屏覆盖不可见（`BattlefieldCanvasView`）**：定位 P17 真机阻塞根因——Unity 在所有 `ScreenSpaceOverlay` `Canvas` 之后合成 `MonoBehaviour.OnGUI()`，导致 `FirstBattleController.OnGUI()` 的全屏背景与战场绘制将 `Shell Canvas` 上的 `BattleHudView` 像素完全遮盖（而 `EventSystem` 仍响应底层不可见按钮触控）。现已新增原生 uGUI 战场视口 `BattlefieldCanvasView` 挂载于 `Shell Canvas` 底层（sibling `0`，位于 `BattleHudRoot` sibling `1` 之下），统一承载 16:9 等比铺满手绘地图、战术范围与社兵集结半径光环、3D 模型 `RenderTexture`、塔阶角标、单位血条与屏幕触控落点，并在 `HasExternalHud` 激活时令 `FirstBattleController.OnGUI()` 零绘制退出（`OnGuiDrawCount == 0`）；同时为 20:9+ 刘海宽屏扩展弹窗遮罩边界并调优高分屏触控拖拽容差。
- **修复 Unity 退出后外层 PowerShell 构建/校验脚本挂起（`Build-P0Android.ps1` / `Test-Project.ps1`）**：移除 Windows PowerShell 5.1 中会创建 Win32 Job Object 并等待常驻后台孙守护进程（`GradleDaemon java.exe`、`VBCSCompiler.exe`、`UnityPackageManager.exe`、`adb.exe`）退出的 `Start-Process -Wait`，改为通过 `System.Diagnostics.Process`（`UseShellExecute = $false`，无标准流句柄继承）直接启动并仅对所启动的 `Unity.exe` 进程句柄调用 `WaitForExit()`，确保编辑器退出后立即进入签名核验与清单发布，并在 `Test-Project.ps1` 中新增 `Test-ProcessWaitIsolation` 自动回归门禁。
- **新增「可点击但像素被遮挡」GPU 像素回归与双关连打测试（`BattleHudUguiTests`）**：在 PlayMode 中将 `Shell Canvas` 经真实 GPU UI 管线光栅化至离屏 `RenderTexture` 并回读像素（含模拟全屏遮挡层的负向对照校验），同时以真实屏幕坐标 `EventSystem.RaycastAll` 走通入卷、选址建塔、升级、社兵集结调遣、击鼓催阵、倍速暂停及第一关至第二关连续通关六星流程。

## [0.0.11-p17] - 2026-12-08（架构重构：原生 uGUI 战斗界面、ScriptableObject 数值表与模拟热路径优化）

- **Android 真机验收**：P17 构建、覆盖安装和原存档冷启动回读通过。卷角驿的战斗 HUD 在真机上不可见，导致集结、提前召波和两关连续通关验收阻塞。[验收记录](docs/acceptance/P17_ANDROID.zh-CN.md)

- **战斗 HUD 与交互面板全面迁至原生 `uGUI`（`BattleHudView`）**：在 `Shell Canvas`（`1920x1080` 自适应安全区）上落地原生 uGUI 顶部资源波次栏、波前双路敌情卡、浮层通知、底部四塔建造器（`RawImage` 直切 `tower_bases_p16` 一阶建筑图标）、已建塔升级/集结/出售面板（含下一阶建筑预览）、卷首故事卡（`ChineseTextLayout` 中文折行）以及暂停/音效 `Slider` 设置与退关确认弹窗；接入脏标记缓存避免每帧字符串 GC，并在 `FirstBattleController` 侧通过 `HasExternalHud` 与 `ExternalPointerBlocker` 剥离旧版 `OnGUI` 控件绘制及触控穿透。
- **战斗数值与塔/敌/社兵属性迁入 `ScriptableObject`（`BalanceTable` + `BalanceAsset`）**：新增纯 C# 不可变数值表 `BalanceTable`（零 `UnityEngine` 依赖）与 `BalanceAsset`（`Resources/Content/Balance/balance.default.asset`），将四塔三级属性、社兵三级耐久/护甲/复活时长、五种山海异兽属性（含近战反击伤害 `MeleeDamage`）、售塔返还比例与击鼓催阵奖励系数全部数据驱动化；扩展 `ContentValidator.ValidateBalance`、`LevelCatalog.TryCreateDefaultBalance` 与 `ContentTools.BakeBalance` / `ValidateLevels`。
- **模拟热路径存活索引、步进时钟统一与静态缓存回收**：`PrototypeBattle` 新增紧凑存活列表 `_livingEnemies`、$O(1)$ 字典 `_enemyById` 与零分配事件消费接口 `ConsumeCombatEvents(List<PrototypeCombatEvent>)`，保持 `Enemies` 历史快照兼容的同时消除全波次死敌线性扫描与每 tick 数组分配；`FirstBattleController` 统一改用 `BattleClock` 驱动 30 Hz 固定步进，复用帧内集合缓冲区消除每帧 `HashSet`/`List` 分配，并新增 `ReleaseStaticCaches()` 在退出战斗与销毁时彻底释放静态材质与网格。
- **自动化测试补齐**：新增 `BalanceAssetTests`（EditMode）与 `BattleHudUguiTests`（PlayMode），并补齐 `ShanhaiTD.UI.asmdef` 及 `ShanhaiTD.PlayModeTests.asmdef` 显式程序集引用。

## [0.0.10-p16] 2026-12-08

全战场青绿山水视觉统一、第二关精绘底图接入、战斗战术补齐与本地 CI/Resources 瘦身。

- **建筑与角色全套重制**：
  - 四塔三级（L1/L2/L3 共 12 座）重制为同心暖黄圆石基 + 38° 俯视青绿绘卷建筑图集 `tower_bases_p16.png`，消除底图圆台偏位露边与升级无外观变化问题；升级面板增加下一等级外观预览；
  - 四塔操作员 `tower_crews_p16.png`、社兵 `guard_spear_p8.png` 与墨傀 `enemy_mokui_p10.png` 统一为 3.8 头身 3/4 俯视比例与分等级平台锚点；
  - 新增 `enemies_shanhai_p16.png`（山獐、疾猿、甲魈、墨鸦各 8 姿态完整待机/移动/攻击/受击/化墨死亡动画），替换旧版 `EnemyWalkP7` 跨画风占位图。
- **第二关「招摇草坡」精绘地图**：新增 `bg_zhaoyao_caopo_p16.png` 双路线（上路石脊双拱桥、下路花草缓坡、迷榖神树山门）与 12 座圆石台亚像素对齐，同步更新 `PrototypeContent` 与 `level.south-01.zhaoyao-caopo.asset`。
- **战斗规则与操作深度**：燧火台禁对空瞄准/溅射飞行墨鸦（消除第一关无溅射冗余欠债）；社兵营支持手动调整集结点（`TrySetRallyPoint`）；波次刷完且场上有敌时开放「击鼓催阵」（`TryCallWaveEarly`）提前召波获额外灵材；新增第二关 `BalanceSmokeTests` 与对应单测。
- **工程与包体瘦身**：修复 `tools/ci/Test-Project.ps1` 中 `-runTests` 误带 `-quit` 的假绿缺陷，增加 NUnit XML 断言、PlayMode/ContentTools 校验及三处版本核对；新增 `tools/ci/Move-UnusedResources.ps1` 将 85 个未引用/旧版 `Resources` 资产连同 `.meta` 归档至 `ArtSource/ArchivedResources/`。

## [0.0.9-p11] 2026-10-21

工程清理版：不新增玩法，只把「代码/仓库状态与文档不一致」的欠债清掉，并给出一个身份正确、可安装的包。

清理与修复：

- 依赖：`Packages/manifest.json` 移除 13 个零引用包（Unity AI assistant/inference、Timeline、
  Visual Scripting、多人中心、Collab、2D 动画族 animation/aseprite/psdimporter/spriteshape/
  tilemap/tilemap.extras/tooling）；URP 与 2D Sprite 因 `UniversalRP.asset`、`BattlePaint.shader`
  与 `BattleArtBaker` 实际依赖而保留；
- 体积：同一台机器、同一构建配置（Development + LZ4、IL2CPP/ARM64）下，开发包由 **141.5 MB 降到
  83.4 MB（−41%）**，差异来自包与素材移除（`bg_juanjiao_v2` 2.6 MB、源码内 656 KB base64 兜底、
  13 个未使用包的运行时代码与原生库）；
- 素材：删除 `BattleBgData.cs` 的 base64 兜底与重复背景 `bg_juanjiao_v2.png`；背景资源缺失
  改为 `LogError` + 程序化底纹，不再伪装成正常加载；
- 版本：`BundleVersion` 0.0.8-p7 → **0.0.9-p11**，`code` 8 → 11，产物名
  `ShanhaiTD-p11-0.0.9.apk`；构建/部署脚本的版本断言同步改为单一变量；
- 工程：`tools/android/Build-P0Android.ps1`、`Deploy-LatestP0ToDevice.ps1` 的工作区与 Unity 路径
  改为从脚本位置与 `UNITY_EDITOR` 推导，不再写死 `E:\War_With_Nan`；
- 校验：新增 `tools/ci/Test-Project.ps1`（manifest 校验 + Unity Roslyn 静态编译六个运行时程序集，
  可选 EditMode / Android 出包）；
- 归档：`artifacts/setup`（1.26 GB 安装缓存）与 282 个散落日志移出工作区；
- 版本保护：P8–P10 与第二关的 51 个文件补成三个语义提交，打 tag `p10`。

验证边界：

- 静态编译：`Core / Content / Battle / Meta / Presentation / UI` 全部通过（Unity 自带 Roslyn）；
- 出包：Unity 6000.3.21f1 批处理构建成功，APK 由构建脚本自身的 `aapt2`/`apksigner` 校验；
- **Android 模拟器验收（2026-10-21）**：AVD `Medium_Phone_API_36.1`（x86_64，API 36，2400×1080，ABI 列表含 `arm64-v8a` 转译），
  `adb install` 成功（7 秒），冷启动进入主菜单，`logcat` 记录
  `ApplicationInfo 'com.shanhaitd.prototype', Version '0.0.9-p11'`、`CPU 'arm64-v8a'`、`[Boot] SHANHAI TD | 0.0.9-p11`；
  已走通「主菜单 → 南山地图 → 第 1 关介绍 → 战斗」，中文全部正常渲染，波次 1 正常刷怪、血条、漏怪计数、完整度 20→10；
  进程无异常、crash buffer 为空；
- **未做**：真机安装与整局试玩、EditMode/PlayMode 重跑（本次未改动规则代码，但包与素材变了，
  测试结论不能直接外推到新包）、第二关平衡试玩。

模拟器验收发现的两个界面问题（已在 0.0.9-p12 修复，见上）：

1. 关卡介绍卡在 2400×1080 下正文横向溢出卡片，首行左右都被裁掉；
2. 塔位选择在 20:9 下不稳定：部分塔位点击不弹出择塔面板，面板弹出后点卡片可能被判为「空白点击」而关闭。

## [0.0.9-p15] 2026-10-22

关卡与章节目录都改为「资产是唯一运行时来源」，代码内容只留给测试与烘焙。

- **章节资产**：新增 `ChapterAsset`（节点 id / 名称 / 地图坐标 / 顺序 / 是否可玩），
  `LevelCatalog.TryCreateChapter` 从 `Resources/Content/Chapters/chapter.south-01.asset` 读取；
  已烘焙入库。战役地图、存档合并、关卡标题全部改走该资产。
- **去掉静默回退**：`LevelCatalog.TryCreateLevel` 不再回退到 `PrototypeContent`——
  资产缺失记 `LogError` 并拒绝开战；章节缺失时地图显示「战役内容缺失」占位节点，而不是假装可玩。
- **表现层解耦**：`FirstBattleController.BeginBattle` 增加可选标题参数，由流程层从章节资产传入，
  Presentation 不再依赖作者层。
- **校验**：`ContentValidator.ValidateChapter`（章节 id/名称/副标题、节点顺序 1..N 连续、至少一个可玩节点）；
  `Validate Levels` 额外检查「可玩节点必须有对应关卡资产」。
- **测试**：EditMode **115/115**（新增章节往返 1、章节校验 2、目录行为 3）、PlayMode **27/27**；
  目录测试断言「未烘焙的关卡返回 false 而不是回退」。
- 包体 83.4 MB；本版玩法数值未改。

验证边界：p15 的设备冒烟未完成——本轮模拟器（swiftshader）报
`Hidden/CoreSRP/CoreCopy shader is not supported on this GPU`，加上 adb 反复掉线，
应用停在启动阶段；p13 的模拟器冒烟仍然有效，p14/p15 的真机与模拟器验证都待补。

## [0.0.9-p14] 2026-10-21

内容出代码：关卡从硬编码 C# 迁到 ScriptableObject，并加上跨字段校验。

- **作者层**：新增程序集 `ShanhaiTD.Content.Authoring`
  - `LevelAsset`（ScriptableObject）：路径点、塔位、波次、经济与文案均为可序列化字段，可在 Inspector 编辑；
  - `LevelCatalog`：优先 `Resources/Content/Levels/<id>.asset`，缺失或损坏时回退代码内容并 `LogError`，避免黑屏。
- **烘焙**：`ShanhaiTD/Content/Bake Level Assets` 把两关生成到 `Assets/_Game/Resources/Content/Levels/`，
  已执行一次，两个资产入库。
- **校验**：`ContentValidator`（纯 C#，无 UnityEngine）检查跨字段规则——无路径 / 无塔位 / 无波次、
  波名重复、塔位重叠、路径重复点、刷怪路径越界、单波数量上限；
  `ShanhaiTD/Content/Validate Levels` 在编辑器与 `-executeMethod` 下均可运行，批处理失败即抛。
- **测试**：EditMode **109/109**（新增 10：内容校验 5、中文换行 4、资产往返 1），PlayMode **27/27**；
  PlayMode 日志确认 `[Content] Level 'level.south-01.juanjiao-yi' loaded from Content/Levels/...` 共 8 次，
  即测试实际走的是资产而不是回退。
- **验证边界**：p14 的模拟器冒烟本轮未完成（隔夜后模拟器 adb 反复掉线、应用停在启动阶段）；
  p13 的模拟器冒烟仍有效，且本版玩法代码未改动。

## [0.0.9-p13] 2026-10-21

纯重构版，不含玩法改动。

- **拆分 `FirstBattleController`**（原 4,300 行）为三个 partial 文件：
  - `FirstBattleController.cs`（1,049 行）：生命周期、固定步进、结算上报、重开、塔操作；
  - `FirstBattleController.Field.cs`（802 行）：IMGUI 战场 / HUD / 塔面板 / 故事卡与几何换算；
  - `FirstBattleController.Models.cs`（2,448 行）：3D 模型层、单位同步、手写动画与特效锚点。
  拆分前后方法集合一致（151 个，无缺失、无重复），静态编译通过。
- **修复既有测试缺陷**：`CombatVisualTimelineTests.Cue(...)` 用 `new EntityId(0)` 构造事件，
  命中 `EntityId` 的零值保护，导致 7 个用例必然抛异常；改为 `EntityId.None`。
  这也是拆分前 EditMode 只有 92/99 的根因——该问题在 2026-09-27 的编辑器实测里没有暴露。
- **验证**：EditMode **99/99**、PlayMode **27/27**（拆分前后各跑一次，结果一致）。
- 包体仍为 83.4 MB；本版无玩法改动。

## [0.0.9-p12] 2026-10-21

修复模拟器验收发现的两处 20:9 界面问题，并把输入处理与构建流程各收紧一步。

- **换行**：新增 `ChineseTextLayout.WrapLines`（按可用宽度硬换行，标点不落行首、优先在标点后断行）。
  战斗内 IMGUI 故事卡与战役地图的 uGUI 关卡卡都改用它；两张卡片在 2400×1080 下文字完全落在卡内，
  断行处不再出现行首标点。
- **塔位输入**：选择改为统一的指针处理——`MouseUp` + 最近塔位 66 px 半径（原为每个塔位一个
  82 px 隐形 `GUI.Button`），故事卡、暂停、择塔/塔面板打开时不接受塔位选择，点面板外会收起。
- **诊断**：Development 构建输出一次布局（屏幕 / 安全区 / scale / mapRect / 塔位数）和每次点击的
  最近塔位距离，便于以后定位命中问题。
- **回归（Android 模拟器 API 36 / 2400×1080）**：主菜单 → 南山地图 → 关卡卡（换行正确）→
  进入关卡 → 战斗故事卡（换行正确）→ 点塔位 9 弹出择塔面板 → 落印机弩台（灵材 300→220）→
  开波，墨傀入场、血条与计数正常。
- **测试方法记录**：约 20 FPS 的模拟器上 `adb shell input tap`（≈50 ms）会被漏掉，
  改用 150–200 ms 按压（`input swipe x y x y 200`）后稳定命中；真机 60 FPS 是否需要同样时长未验证。
- **构建流程**：Unity 6.3 的增量 Gradle 步骤会把 `data.unity3d` 重复打进 APK（83.4 MB → 129.7 MB），
  本次遇到两次；`Build-P0Android.ps1` 现在默认先清 `Library/Bee/Android/Prj/IL2CPP/Gradle`，
  需要增量时显式传 `-Incremental`。

## [p10] 2026-09-27

- 内容：第二关「招摇草坡」接入（双路线、12 塔位、10 波、初始灵材 320），南山地图第 2 节点可玩；
- 表现：P8 社兵八姿态与柔边接触阴影、P9 四塔底座与三姿态操作者、P10 墨傀 12 姿态与散墨死亡；
- 音频：运行时合成 11 类战斗音与山风环境声（无第三方音频素材）；
- 字体：菜单与战斗共用 `ChineseGameFont` 解析链（尚未内置可分发字体）；
- 存档：`campaign-progress-v1.json` 版本化进度，主档校验失败回退 `.bak`；
- 验证：EditMode 98 例、PlayMode 27 例通过（`artifacts/test-results/p10-playmode-verified.xml`）；
- 未完成：真机整局验收、第二关试玩与平衡、字体回退画面检查。

## [p7] 2026-09-12

- 表现管线：`PrototypeBattle` 事件 → `CombatVisualTimeline`（Windup/Release/Flight/Impact）→ `TowerActionRig` + `CombatFeedbackLayer`；
- 美术：离线烘焙 `EnemyWalkP7` 图集与四塔去人物塔基；
- 模型工作台：`ModelWorkshop` / `ModelPreview` 场景 / `ModelLayerDiagnostic`；
- 构建：`tools/android/Build-P0Android.ps1` 源码指纹 + 产物校验，`Deploy-LatestP0ToDevice.ps1` 真机部署；
- 产物：`artifacts/android/ShanhaiTD-P7-0.0.8.apk`（145 MB，调试签名）；
- 未完成：真机整局、8 人盲测。

## [p0-p6] 2026-08-10 → 2026-09-06

P0 灰盒到 M6 美术对齐的连续切片：

- M1 外壳（主菜单 / 南山地图 / 战斗 / 结算四页闭环）；
- M2 统一结算与星级（≥12 两枚、≥18 三枚）；
- M3 塔三级升级、出售返还 70%、5 类敌人、10 波；
- M4 首轮平衡（黄金场景：多阵容可通关、单塔必败）；
- M5 双路径（南线 + 北线）与结算返回修复；
- M6 手绘背景接入后的塔位重校与 letterbox 对齐；
- 产物：`ShanhaiTD-P0-0.0.1.apk` → `ShanhaiTD-P6-0.0.7.apk`。
