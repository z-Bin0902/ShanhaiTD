using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ShanhaiTD.Content;

namespace ShanhaiTD.Meta
{
    public enum CompendiumCraftKind
    {
        TowerJiNu = 0,
        TowerSuiHuo = 1,
        TowerSiLing = 2,
        TowerSheBing = 3,
        SkillSkyfire = 4,
        SkillMilitia = 5
    }

    public sealed class CompendiumBeastEntry
    {
        public CompendiumBeastEntry(
            EnemyArchetype kind,
            string persistenceKey,
            string displayName,
            string titleTag,
            string habitatStage,
            ContentId primaryUnlockLevelId,
            bool isFlying,
            string counterAdvice,
            string unverifiedFragment,
            string shanhaiLore)
        {
            Kind = kind;
            PersistenceKey = persistenceKey ?? throw new ArgumentNullException(nameof(persistenceKey));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            TitleTag = titleTag ?? string.Empty;
            HabitatStage = habitatStage ?? string.Empty;
            PrimaryUnlockLevelId = primaryUnlockLevelId;
            IsFlying = isFlying;
            CounterAdvice = counterAdvice ?? string.Empty;
            UnverifiedFragment = unverifiedFragment ?? string.Empty;
            ShanhaiLore = shanhaiLore ?? string.Empty;
        }

        public EnemyArchetype Kind { get; }

        public string PersistenceKey { get; }

        public string DisplayName { get; }

        public string TitleTag { get; }

        public string HabitatStage { get; }

        public ContentId PrimaryUnlockLevelId { get; }

        public bool IsFlying { get; }

        public string CounterAdvice { get; }

        public string UnverifiedFragment { get; }

        public string ShanhaiLore { get; }
    }

    public sealed class CompendiumCraftEntry
    {
        public CompendiumCraftEntry(
            CompendiumCraftKind kind,
            TowerArchetype? towerArchetype,
            string sealGlyph,
            string displayName,
            string roleTag,
            string tacticalAdvice,
            string craftLore)
        {
            Kind = kind;
            TowerArchetype = towerArchetype;
            SealGlyph = sealGlyph ?? throw new ArgumentNullException(nameof(sealGlyph));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            RoleTag = roleTag ?? string.Empty;
            TacticalAdvice = tacticalAdvice ?? string.Empty;
            CraftLore = craftLore ?? string.Empty;
        }

        public CompendiumCraftKind Kind { get; }

        public TowerArchetype? TowerArchetype { get; }

        public string SealGlyph { get; }

        public string DisplayName { get; }

        public string RoleTag { get; }

        public string TacticalAdvice { get; }

        public string CraftLore { get; }
    }

    /// <summary>
    /// Authoritative lore and tactical catalogue for the Shanhai True-Naming Compendium
    /// (《山海正名录》: 异兽正名卷 + 百工神通卷).
    /// </summary>
    public static class ShanhaiCompendiumCatalog
    {
        private static readonly ReadOnlyCollection<CompendiumBeastEntry> Beasts =
            new List<CompendiumBeastEntry>
            {
                new CompendiumBeastEntry(
                    EnemyArchetype.MoKui,
                    "mokui",
                    "墨傀",
                    "残卷游墨 · 惑道前驱",
                    "初见地标：第一关 · 卷角驿",
                    new ContentId("level.south-01.juanjiao-yi"),
                    isFlying: false,
                    counterAdvice: "成群结队沿山道推进。宜以「社兵营」在双路交汇口聚怪阻截，再配「燧火台」一炮清群。",
                    unverifiedFragment: "卷角驿残页上最早涌出的无名黑影，形如披甲木偶，踏过之处山名尽褪。",
                    shanhaiLore: "《南山校记》：古卷失修，被抹去真名的山间木石受浊墨浸染，凝为傀形。其本身并无凶性，唯循卷尾封印本能前行；守卷人以朱砂正其出处，浊墨自散，复归山林草木。"),
                new CompendiumBeastEntry(
                    EnemyArchetype.ShanZao,
                    "shanzao",
                    "山獐",
                    "林涧轻蹄 · 踏雾急行",
                    "初见地标：第一关 · 卷角驿",
                    new ContentId("level.south-01.juanjiao-yi"),
                    isFlying: false,
                    counterAdvice: "步履轻捷、护甲薄弱。可在弯道内侧布设「机弩台」连珠点射，切忌任其借群怪掩护冲过山门。",
                    unverifiedFragment: "竹林雾气中一闪而过的青角走兽，蹄音细碎急促，常赶在墨潮最前探路。",
                    shanhaiLore: "《南山经·卷角附考》：招摇山麓多山獐，食灵草而善奔。官图抹去驿名后，涧鹿惊走失途，额间沾染残墨而狂奔不止；待驿名重录于卷，便复归溪畔饮泉。"),
                new CompendiumBeastEntry(
                    EnemyArchetype.JiYuan,
                    "jiyuan",
                    "疾猿",
                    "危崖腾跃 · 迅捷突袭",
                    "初见地标：第一关 · 卷角驿",
                    new ContentId("level.south-01.juanjiao-yi"),
                    isFlying: false,
                    counterAdvice: "全陆行异兽中行进最快，极易趁社兵交战空隙穿插漏网。建议以「山社义勇」临时堵截或高频「机弩台」收尾。",
                    unverifiedFragment: "自北线岩壁蹿下的长臂异猿，纵跃如风，往往在守军换防间隙直扑卷尾。",
                    shanhaiLore: "《南山经·堂庭山记》：山中多白猿，捷若飞矢。因迷榖古道字迹残缺，群猿失其栖木之名，遂沿山梁疾奔求归；正名归卷后，常于崖上鸣啸为行旅引路。"),
                new CompendiumBeastEntry(
                    EnemyArchetype.JiaXiao,
                    "jiaxiao",
                    "甲魈",
                    "玄岩披甲 · 破阵重卫",
                    "初见地标：第一关 · 卷角驿",
                    new ContentId("level.south-01.juanjiao-yi"),
                    isFlying: false,
                    counterAdvice: "身披厚重玄岩甲，普通弩箭难以贯入。须立「司灵台」以贯甲灵弹破之，或落「朱批天火」碎甲后集火围剿。",
                    unverifiedFragment: "步履沉重如擂山鼓的披甲巨兽，寻常羽箭击之火星四溅，唯灵枢符印可破其背甲。",
                    shanhaiLore: "《南山校记·重器篇》：杻阳山阴产玄铁青石，失名山灵负岩为甲，力大无穷，一旦越过山门便会撕裂大片画卷。以司灵正印叩其额心真名，重甲即解。"),
                new CompendiumBeastEntry(
                    EnemyArchetype.MoYa,
                    "moya",
                    "墨鸦",
                    "断云掠羽 · 凌空飞禽",
                    "初见地标：第二关 · 招摇草坡",
                    new ContentId("level.south-01.zhaoyao-caopo"),
                    isFlying: true,
                    counterAdvice: "凌空飞越山道，地面「燧火台」与「社兵营」完全无法触及！务必在航道旁提前布设「机弩台」与「司灵台」，危急时可用「朱批天火」对空轰杀。",
                    unverifiedFragment: "招摇草坡上空盘旋的墨羽飞禽，不履山径、不受兵拦，专为啄食残卷朱印而来。",
                    shanhaiLore: "《南山校记·飞羽篇》：本为山间报晓苍鸦，误饮砚池宿墨而双翼漆黑，乘风直掠山门。唯有仰射劲弩与天火朱印可涤其羽上浊墨，令其重现青羽本相。"),
                new CompendiumBeastEntry(
                    EnemyArchetype.JiuWei,
                    "jiuwei",
                    "讹火九尾",
                    "终章首领 · 青丘失名灵主",
                    "初见地标：第七关 · 九尾归丘",
                    new ContentId("level.south-01.jiuwei-guiqiu"),
                    isFlying: false,
                    counterAdvice: "拥有极高气血与灵甲，周期施放「浊墨狐火障」治疗随行群兽并灼烧社兵；半血触发「九尾怒焰」加速并召唤墨鸦护驾！务必以「破云神臂楼」「太虚破妄坛」及「朱批天火」破甲集火，并留防空余力清剿伴飞墨鸦。",
                    unverifiedFragment: "青丘神坛深处盘踞的九尾巨影，尾端燃着吞噬山名的暗赤讹火，一啸而百兽皆狂。",
                    shanhaiLore: "《南山经·青丘终考》：青丘之山，有兽焉，其状如狐而九尾，本为镇守南山画卷之瑞兽。因官图私删山泽真名，九尾受万千失名怨墨反噬，化为赤墨讹火。待守卷人于归丘神坛重镌「青丘」朱印，浊焰顿化白金瑞光，南山全卷自此礼成。")
            }.AsReadOnly();

        private static readonly ReadOnlyCollection<CompendiumCraftEntry> Crafts =
            new List<CompendiumCraftEntry>
            {
                new CompendiumCraftEntry(
                    CompendiumCraftKind.TowerJiNu,
                    TowerArchetype.JiNu,
                    "弩",
                    "机弩台",
                    "百工一卷 · 速射防空",
                    "造价低廉、射速最快，且是应对飞行「墨鸦」的主力防空工事。配合「朱批天火」碎甲效果，连珠快箭亦能迅速倾泻成吨伤害。",
                    "《百工营造志》：取招摇山韧竹为臂、青铜为枢。壹阶立木望台，贰阶筑重檐连弩阁，叁阶成鎏金凌云箭楼；肆阶可择「神机连弩阁（天罗缚足）」或「破云神臂楼（贯日神矢）」分宗专精。"),
                new CompendiumCraftEntry(
                    CompendiumCraftKind.TowerSuiHuo,
                    TowerArchetype.SuiHuo,
                    "火",
                    "燧火台",
                    "百工二卷 · 爆燃清群",
                    "抛射赤焰火球轰击地面密集妖潮，对被「社兵营」拦聚成团的墨傀、山獐杀伤极巨；但火球落于地表，不可攻击空中「墨鸦」。",
                    "《百工营造志》：引地脉石脂与赤铜丹炉合炼。壹阶设石砌火盆，贰阶起青铜兽首丹灶，叁阶化朱金飞檐火阁；肆阶可择「赤焰丹鼎台（流火焚原）」或「震天雷火铳（雷霆震地）」分宗专精。"),
                new CompendiumCraftEntry(
                    CompendiumCraftKind.TowerSiLing,
                    TowerArchetype.SiLing,
                    "灵",
                    "司灵台",
                    "百工三卷 · 贯甲克重",
                    "凝聚山海正名灵息，百分之百无视异兽护甲，且可对空迎击墨鸦。命中高甲「甲魈」与「讹火九尾」时点亮青玉「破」印，是破重甲与斩首领的定海神针。",
                    "《百工营造志》：承五藏山经古碑规制。壹阶立青玉符碑，贰阶悬司南灵盘，叁阶筑青绿金顶观星坛；肆阶可择「太虚破妄坛（九霄雷链）」或「玄冥镇魂阁（归墟回风）」分宗专精。"),
                new CompendiumCraftEntry(
                    CompendiumCraftKind.TowerSheBing,
                    TowerArchetype.SheBing,
                    "兵",
                    "社兵营",
                    "百工四卷 · 驻守拦路",
                    "每营常驻三名持矛社兵拦截地面来敌，支持随时轻触「调集结点」迁驻多路交汇处。将社兵驻于燧火台与司灵台射程交叠点，乃守卷上策。",
                    "《南山乡社志》：驿道虽失其名，乡社义士犹守故土。壹阶结茅寨木栅，贰阶建青瓦武库，叁阶立旌旗严整之镇岳演武堂；肆阶可择「虎贲镇岳府（镇岳金钟）」或「飞羽游弈营（惊鸿裂甲戟）」分宗专精。"),
                new CompendiumCraftEntry(
                    CompendiumCraftKind.SkillSkyfire,
                    null,
                    "火",
                    "朱批天火",
                    "正名神通 · 全图落印碎甲",
                    "无视距离点选全图任意位置降下天火大印，同时重创地面与空中墨鸦，并对幸存重甲异兽与首领施加「碎甲」状态，令全军箭矢打出满额伤害！",
                    "《正名神通考》：守卷人执朱砂巨椽凌空落印，如天火坠地。凡印痕所及，一切浊墨铁甲尽皆崩解，为扭转危局之第一杀招。"),
                new CompendiumCraftEntry(
                    CompendiumCraftKind.SkillMilitia,
                    null,
                    "勇",
                    "山社义勇",
                    "正名神通 · 道路召卫堵截",
                    "轻触任意山道即可临时召集两名山社持矛义勇拦路迎敌。无论是开局省钱过渡，还是半途拦截突袭疾猿与牵制首领，皆极为灵动。",
                    "《正名神通考》：击响山社铜钲，林间猎户与守山乡勇闻声即至，横矛立于险径。待妖潮退却，复揖手隐入青绿云烟之中。")
            }.AsReadOnly();

        public static IReadOnlyList<CompendiumBeastEntry> AllBeasts => Beasts;

        public static IReadOnlyList<CompendiumCraftEntry> AllCrafts => Crafts;

        public static CompendiumBeastEntry GetBeastEntry(EnemyArchetype kind)
        {
            for (var i = 0; i < Beasts.Count; i++)
            {
                if (Beasts[i].Kind == kind)
                {
                    return Beasts[i];
                }
            }

            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        public static bool TryResolveBeastByKey(string key, out EnemyArchetype kind)
        {
            if (!string.IsNullOrWhiteSpace(key))
            {
                for (var i = 0; i < Beasts.Count; i++)
                {
                    if (string.Equals(Beasts[i].PersistenceKey, key, StringComparison.Ordinal))
                    {
                        kind = Beasts[i].Kind;
                        return true;
                    }
                }
            }

            kind = default;
            return false;
        }
    }
}
