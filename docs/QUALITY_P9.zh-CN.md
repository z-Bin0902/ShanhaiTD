# P9：精品化第一批——四塔美术、声音反馈与体验设置

2026-09-27。用户允许跳出最小改动原则；不等于本轮已经完成商业成品。
继续遵守中国神话、单机离线、无抽卡/体力的产品方向，保留原关卡与存档。
没有购买素材、接入付费服务、上传项目或提交商店。

## 本轮实际接入

- 四塔手绘底座：木构机弩台、青铜燧火工坊、石质司灵坛、瓦顶社兵营。
  采用同一张透明图集；脚底使用现有地图锚点，保留柔边接触阴影。
- 四组手绘操作角色，每组准备/装填蓄力/释放三姿态，替代 P7 的几何小人。
  塔基不参与动作变形，操作角色单独反冲；射击时朝向目标，箭矢仍从炮口锚点发出。
  动作使用战斗时钟，暂停和倍速不使用另一套实时时间。
- 建塔菜单加入当前塔的图像与职责短句；建造、升级加入声音和地面印记反馈。
- 原创程序合成音效：建造、升级、弩箭、火炮、灵术、受击、开波、死亡、漏怪、胜负。
  包含轻量风声背景；不是最终配乐，也不能称为专业混音。
  音效有 10 个并发声部、按类型限流、轻度左右声像，不随同屏攻击无限叠加。
- 暂停面板加入音效音量、环境音量、精简装饰动效；使用独立本地设置键，
  不改关卡进度格式。后台切出自动暂停，回到游戏后由玩家手动继续。
  “精简装饰动效”当前关闭塔上闲置摆动/反冲旋转及建造印记，不关闭必要攻击姿态。
- 菜单和战斗共用中文字体解析：优先游戏字体资源，再选择确实已安装的中文字体，
  避免固定请求缺失的 Noto 字体。没有复制或分发 Windows 系统字体。

## 工程分工

- `PaintedTowerCrew.cs`：角色姿态、图集坐标、炮口位置及自有材质/网格释放。
- `TowerActionRig.cs`：保留旧素材回退，支持手绘角色与目标朝向。
- `FirstBattleController.cs`：接入塔图集、战斗事件、建造菜单和共享字体。
- `FirstBattleExperience.cs`：声音事件、暂停设置、建造反馈、后台暂停。
- `BattleSoundscape.cs`：声部池、原始音色生成、节流、暂停和资源释放。
- `ExperienceSettings.cs`：表现偏好，与战役存档隔离。
- `ChineseGameFont.cs` / `ShellUiFactory.cs`：共用字体所有权与解析。
- `P9ExperienceTests.cs`：姿态/朝向/暂停/释放、音频数据、声音生命周期、字形、设置往返。
- `M0CombatPresentationTests.cs` / `M1ShellSmokeTests.cs`：延用完整流程检查，更新新塔契约。

## 素材与来源

使用内置 imagegen，不使用 CLI/API 付费后备。两个最终素材已复制进工程，旧版未覆盖。

| 工程素材 | 实际尺寸 | 原生成文件 |
| --- | --- | --- |
| `game/Assets/_Game/Resources/Art/Production/tower_crews_p9.png` | 1448×1086 RGBA | `exec-ee723733-a921-4b8a-a524-62009af744e2.png` |
| `game/Assets/_Game/Resources/Art/Production/tower_bases_p9.png` | 1254×1254 RGBA | `exec-59b7059d-75ca-4398-8e8f-7e841df60fdc.png` |

原图目录：`C:/Users/zbin/.codex/generated_images/019fe12d-83f9-7c83-a0ec-b25b1bdfdfdd/`。
贴图无 mipmap，透明边缘，最大 2048，Android ASTC；帧坐标按实际图片标定。
墨魁候选图及一次修订都出现不合格背景，未复制进 Resources、未接入游戏，不能当作完成项。

### 操作角色提示词

Use case: stylized-concept. Asset type: production transparent RGBA sprite atlas for an original Chinese mythology tower-defense game. Create ONE 4-column by 3-row sheet, twelve isolated full-body sprites in equal square cells, landscape 4:3 canvas, preferably 2048x1536. Genuine transparent background, no floor or cast shadow. Columns are four distinct tower crews: column 1 teal-clad Chinese crossbow engineer standing behind a small wooden mounted repeating crossbow aiming right; column 2 ochre-clad fire keeper working a bronze ceramic mortar/fire pot aiming right; column 3 jade-robed Chinese ritualist with a bronze staff and small jade orb; column 4 red-sashed armored barracks captain with spear and small red pennant. Rows are consecutive animation poses of the SAME character/equipment per column: row 1 relaxed ready; row 2 preparing/loading/drawing power; row 3 forceful release/recoil/command. The equipment stays with its operator within the cell. Consistent character scale, costume and anatomy across rows. Feet and equipment contact baseline at 85% of every cell, center at 50%, full silhouette height about 65% of cell, keep 10% clear gutters, all spear tips and bow limbs entirely inside each cell. Warm sunlight upper left, muted teal/ochre/cinnabar/aged bronze palette, hand-painted gouache, controlled dark-brown contours, four-head-high stylized proportions readable when 28 pixels tall, charming premium strategy-game art. Ancient Chinese fantasy, no European knights, no modern objects. NOT pixel art, NOT realistic rendering, NOT flat vector geometric blocks, no baked glow clouds obscuring limbs. No buildings, platforms, scenery, text, labels, borders, grids, watermarks.

### 塔底座提示词

Use case: stylized-concept. Production asset: one genuine transparent RGBA atlas, 2 columns by 2 rows, four original Chinese mythology tower-defense BUILDINGS WITHOUT PEOPLE, square 1024x1024. Each building centered in its own equal 512x512 tile with ground center at tile x50%, y88%, full silhouette inside x10%-90%, y12%-88%. Warm upper-left sunlight, 3/4 elevated strategy-game viewpoint, painterly gouache, charming chunky readable silhouette, muted warm wood and grey stone, blue-green roof tile, aged bronze, small cinnabar accents. Strong economical shapes legible at 70 pixels high, not micro-detail or pixel art, no heavy black outlines. Top left: Ji Nu timber crossbow watchtower, wide grey stone hexagonal base, timber braces, open wooden upper fighting platform with LOW railing at about 65% of building height; NO roof or weapon covering that platform. Top right: Sui Huo squat bronze and earthenware fire-workshop on rough stone base, curved Chinese tiled little rear canopy, open clear front working terrace at 45% height, small orange furnace doorway low in building, NO cannon or weapons. Bottom left: Si Ling jade ritual shrine, low tiered white-grey stone dais, small bronze incense vessels at corners and one rear arch with a restrained Chinese cloud motif, OPEN clear standing place in CENTER at 40% height, NO giant orb or statue. Bottom right: She Bing village barracks, low blue-green curved tiled roof, warm timber gate and plaster walls on compact stone foundation, rolled blankets and spears at sides, small red pennant, open front entry. Exactly four standalone buildings, common world scale and lighting, no people, no floating effects, no floor terrain, no grass field, no cast shadow, no text, no labels, no borders, no grid, no watermark. Preserve full transparent gutters between tiles.

## 验证记录

- 修改相关的 6 个程序集静态编译通过；不等于 Android 构建或真机验证。
- 首次 Unity PlayMode 20 项：19 通过，1 失败；报告 `artifacts/test-results/p9-playmode-first.xml`。
  失败为 `M1ShellSmokeTests` 仍断言旧塔的 Pivot 和 FrontOccluder。
  已更新为新图集、底座位置、对应 UV 区域与原地图锚点的契约检查。
- 首次已通过的新检查：四塔姿态/朝向/稳定底座/重复采样/资源释放、
  音效采样有限/幅度有界/确定性、声音暂停与释放、中文“山海”字形。
- 后续补充设置保存/重新读取/音量边界检查，总计变为 21 项。
  整组复核曾因之前的单截图授权边界被拦截；用户随后明确回复“允许运行这 21 项用例”，
  并在中断后回复“继续”。已在当前打开的 Unity 6000.3.21f1 内完成整组复核，未另启编辑器。
- 最终 Unity PlayMode：**21/21 通过，0 失败，0 跳过**。
  执行时间 2026-09-27 10:22:28–10:22:37 UTC，用例耗时约 8.86 秒。
  报告已归档为 `artifacts/test-results/p9-playmode-verified.xml`，并与 Test Runner 全绿结果核对。
  覆盖表现用例 9 项、外壳流程 2 项、结算流程 3 项、P9 体验 5 项、结算导航 2 项。
  新塔契约与设置往返均通过；本轮验证未要求追加代码修复。
- 本次运行重新生成了 `artifacts/test-results/p9-battle-review.png` 并实际查看，旧 P8 图仍保留。
  定格不包含 HUD，也没有覆盖每种攻击接触瞬间；不是手机或动画品质验收。
  四塔底座/操作角色已出现在实际战场，没有明显不透明底框或粉色缺失材质；
  但敌人仍是旧版深紫风格，与地图及新塔不统一，角色在小画面中的细节也偏密。
  因此“程序检查通过”不代表“美术与打击手感已定稿”。
- 尚未做实机混音试听、Android 性能与触控、商店发布或完整游戏验收。

## 下一开发切片

后续进展：下述墨傀样板已在 P10 接入并通过当前 27 项 PlayMode 检查，
详见 [P10 视觉记录](VISUAL_POLISH_P10.zh-CN.md)。连续动作的人工体验和手机验收仍待完成。

先完成一种代表性敌人“墨傀”的视觉样板，不扩关卡数量：统一轮廓、色调和比例，
制作可辨认的行走/攻击/受击/死亡状态，再接入既有命中时间线。
验收重点是手机尺寸下能否看清动作、与社兵交战时接触是否可信、致死反馈是否与血条同步；
连续画面与实际游玩通过后，再推广到其他敌种。旧候选素材仍不纳入完成项。

## 成品路线与质量门槛（未完成项）

1. **战斗样板定稿**：敌人统一风格及真正的攻击/死亡帧；连续动作细化；
   手机尺寸下检查塔、人、路的比例和遮挡；统一 HUD/按钮/提示的视觉层级；
   真机试听音色，加入有授权的原创主题配乐；第一关完整游玩与难度盲测。
2. **战术深度**：首位可操作英雄的移动、自动战斗、撤离/复归及主动技能；
   四塔终阶分支与清晰克制；精英和机制型首领；不能只增加血量。
3. **剧情与成长闭环**：关前冲突、战中事件、关后剧情推进；怪物图鉴、
   正名机制、可理解的解锁与有限成长；引导要通过游玩完成，不堆说明文字。
4. **内容扩展**：先让第二关玩法与美术完整，再按不同战术任务扩关，
   每关必须引入有意义的变化。当前第三关以后不能当作可玩完成内容。
5. **可靠性与发行**：存档损坏/退出恢复、长时间运行、不同画幅、温升帧率、
   合法可分发的内置中文字体、可读性与无障碍；随后才处理付费解锁、购买恢复、
   素材权利清单、隐私与商店材料。发行规则届时以实际目标地区和官方要求核验。

原先“两人、15 天×每天 5 小时、100 美元”仍是已知约束；本轮扩大开发范围不代表增加预算，
也不承诺在剩余原工期内交付 Kingdom Rush 体量。每批用实际可玩成果和验收决定是否扩展。
