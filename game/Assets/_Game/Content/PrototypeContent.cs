using System;

namespace ShanhaiTD.Content
{
    /// <summary>Authored battles, default combat balance table, and the South chapter catalogue.</summary>
    public static class PrototypeContent
    {
        internal static readonly BalanceTable DefaultBalance = CreateDefaultBalanceTable();

        public static PrototypeLevelDefinition CreateLevelOne()
        {
            var mainPath = new PrototypePath(
                new ContentId("path.south-01.juanjiao-yi.main"),
                "山道南线",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.7820f),
                    new NormalizedPoint(0.0850f, 0.7840f),
                    new NormalizedPoint(0.1750f, 0.7860f),
                    new NormalizedPoint(0.2450f, 0.7680f),
                    new NormalizedPoint(0.2780f, 0.7420f),
                    new NormalizedPoint(0.3220f, 0.7240f),
                    new NormalizedPoint(0.3820f, 0.7180f),
                    new NormalizedPoint(0.4450f, 0.7380f),
                    new NormalizedPoint(0.4980f, 0.7780f),
                    new NormalizedPoint(0.5550f, 0.8320f),
                    new NormalizedPoint(0.6250f, 0.8650f),
                    new NormalizedPoint(0.6950f, 0.8380f),
                    new NormalizedPoint(0.7220f, 0.7550f),
                    new NormalizedPoint(0.7320f, 0.6600f),
                    new NormalizedPoint(0.7480f, 0.5920f),
                    new NormalizedPoint(0.7920f, 0.5650f),
                    new NormalizedPoint(0.8400f, 0.5300f),
                    new NormalizedPoint(0.8820f, 0.4780f)
                });

            var sidePath = new PrototypePath(
                new ContentId("path.south-01.juanjiao-yi.side"),
                "山径北线",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.1480f),
                    new NormalizedPoint(0.0850f, 0.1680f),
                    new NormalizedPoint(0.1550f, 0.2250f),
                    new NormalizedPoint(0.2150f, 0.2450f),
                    new NormalizedPoint(0.2850f, 0.2050f),
                    new NormalizedPoint(0.3650f, 0.1800f),
                    new NormalizedPoint(0.4380f, 0.1980f),
                    new NormalizedPoint(0.4750f, 0.2580f),
                    new NormalizedPoint(0.4760f, 0.3380f),
                    new NormalizedPoint(0.5180f, 0.3920f),
                    new NormalizedPoint(0.5950f, 0.4180f),
                    new NormalizedPoint(0.6550f, 0.4450f),
                    new NormalizedPoint(0.7000f, 0.4820f),
                    new NormalizedPoint(0.7380f, 0.5380f),
                    new NormalizedPoint(0.7480f, 0.5920f),
                    new NormalizedPoint(0.7920f, 0.5650f),
                    new NormalizedPoint(0.8400f, 0.5300f),
                    new NormalizedPoint(0.8820f, 0.4780f)
                });

            var landmarks = new[]
            {
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.juanjiao.bell"),
                    BattlefieldLandmarkKind.BellPavilion,
                    "惊蛰古钟亭",
                    "叩钟震敌",
                    "免费触发（22秒冷却）：音波震晕北岭异兽1.3秒并造成32点真伤",
                    new NormalizedPoint(0.6280f, 0.1720f),
                    goldCost: 0,
                    cooldownTicks: 660,
                    isOneTimePermanent: false,
                    effectRadius: 0.25f,
                    effectPower: 32,
                    bonusGold: 0),
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.juanjiao.beacon"),
                    BattlefieldLandmarkKind.SignalBeacon,
                    "望山烽燧",
                    "燃燧扩程 · 55",
                    "耗55灵材永续点燃：全军防御塔射程+8%，即刻获20灵材斥候补给",
                    new NormalizedPoint(0.4600f, 0.8550f),
                    goldCost: 55,
                    cooldownTicks: 0,
                    isOneTimePermanent: true,
                    effectRadius: 1.0f,
                    effectPower: 8,
                    bonusGold: 20)
            };

            return new PrototypeLevelDefinition(
                new ContentId("level.south-01.juanjiao-yi"),
                "卷角驿",
                "卷上此处一片空白，驿道旁却炊烟未绝。先守住残卷，再查明是谁抹去了村名。",
                startingGold: 300,
                startingLives: 20,
                paths: new[] { mainPath, sidePath },
                buildSites: new[]
                {
                    new NormalizedPoint(0.2320f, 0.3180f),
                    new NormalizedPoint(0.4040f, 0.3040f),
                    new NormalizedPoint(0.5632f, 0.3272f),
                    new NormalizedPoint(0.2514f, 0.5175f),
                    new NormalizedPoint(0.4608f, 0.5248f),
                    new NormalizedPoint(0.6678f, 0.5818f),
                    new NormalizedPoint(0.2360f, 0.6820f),
                    new NormalizedPoint(0.3980f, 0.6620f),
                    new NormalizedPoint(0.6380f, 0.7300f)
                },
                waves: new[]
                {
                    new WaveDefinition(
                        "一·墨影试路",
                        new[]
                        {
                            Spawn(EnemyArchetype.MoKui, 0, 0),
                            Spawn(EnemyArchetype.MoKui, 20, 0),
                            Spawn(EnemyArchetype.MoKui, 20, 0),
                            Spawn(EnemyArchetype.MoKui, 20, 0),
                            Spawn(EnemyArchetype.MoKui, 20, 0),
                            Spawn(EnemyArchetype.MoKui, 20, 0),
                            Spawn(EnemyArchetype.MoKui, 20, 0),
                            Spawn(EnemyArchetype.MoKui, 20, 0),
                            Spawn(EnemyArchetype.MoKui, 20, 0),
                            Spawn(EnemyArchetype.MoKui, 20, 0)
                        },
                        fixedSupply: 18),
                    new WaveDefinition(
                        "二·山獐踏径",
                        new[]
                        {
                            Spawn(EnemyArchetype.ShanZao, 0, 0),
                            Spawn(EnemyArchetype.MoKui, 12, 0),
                            Spawn(EnemyArchetype.ShanZao, 12, 0),
                            Spawn(EnemyArchetype.MoKui, 12, 0),
                            Spawn(EnemyArchetype.ShanZao, 12, 0),
                            Spawn(EnemyArchetype.MoKui, 12, 0),
                            Spawn(EnemyArchetype.ShanZao, 16, 0),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.ShanZao, 16, 0)
                        },
                        fixedSupply: 22),
                    new WaveDefinition(
                        "三·疾猿穿驿",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiYuan, 0, 0),
                            Spawn(EnemyArchetype.MoKui, 18, 0),
                            Spawn(EnemyArchetype.JiYuan, 18, 0),
                            Spawn(EnemyArchetype.MoKui, 16, 0),
                            Spawn(EnemyArchetype.ShanZao, 14, 0),
                            Spawn(EnemyArchetype.JiYuan, 16, 0),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.JiYuan, 16, 0),
                            Spawn(EnemyArchetype.ShanZao, 14, 0),
                            Spawn(EnemyArchetype.JiYuan, 18, 0)
                        },
                        fixedSupply: 26),
                    new WaveDefinition(
                        "四·甲魈压阵",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0, 0),
                            Spawn(EnemyArchetype.MoKui, 20, 0),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.JiaXiao, 30, 0),
                            Spawn(EnemyArchetype.JiYuan, 16, 0),
                            Spawn(EnemyArchetype.JiYuan, 16, 0),
                            Spawn(EnemyArchetype.JiaXiao, 32, 0),
                            Spawn(EnemyArchetype.ShanZao, 16, 0),
                            Spawn(EnemyArchetype.ShanZao, 16, 0)
                        },
                        fixedSupply: 30),
                    new WaveDefinition(
                        "五·墨鸦飞掠",
                        new[]
                        {
                            Spawn(EnemyArchetype.MoYa, 0, 0),
                            Spawn(EnemyArchetype.MoYa, 16, 1),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.MoYa, 16, 0),
                            Spawn(EnemyArchetype.ShanZao, 14, 1),
                            Spawn(EnemyArchetype.MoYa, 16, 1),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.MoYa, 16, 0),
                            Spawn(EnemyArchetype.MoYa, 18, 1),
                            Spawn(EnemyArchetype.JiYuan, 16, 0),
                            Spawn(EnemyArchetype.MoYa, 18, 0)
                        },
                        fixedSupply: 30),
                    new WaveDefinition(
                        "六·甲羽合围",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0, 1),
                            Spawn(EnemyArchetype.MoYa, 10, 1),
                            Spawn(EnemyArchetype.MoYa, 10, 1),
                            Spawn(EnemyArchetype.JiaXiao, 28, 1),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.MoYa, 12, 1),
                            Spawn(EnemyArchetype.JiYuan, 16, 0),
                            Spawn(EnemyArchetype.JiaXiao, 26, 1),
                            Spawn(EnemyArchetype.MoYa, 10, 1),
                            Spawn(EnemyArchetype.JiaXiao, 24, 1),
                            Spawn(EnemyArchetype.MoYa, 12, 1),
                            Spawn(EnemyArchetype.ShanZao, 14, 0)
                        },
                        fixedSupply: 34),
                    new WaveDefinition(
                        "七·疾流成潮",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiYuan, 0, 0),
                            Spawn(EnemyArchetype.ShanZao, 12, 1),
                            Spawn(EnemyArchetype.JiYuan, 12, 0),
                            Spawn(EnemyArchetype.MoKui, 10, 1),
                            Spawn(EnemyArchetype.JiYuan, 12, 0),
                            Spawn(EnemyArchetype.ShanZao, 10, 1),
                            Spawn(EnemyArchetype.MoYa, 12, 0),
                            Spawn(EnemyArchetype.JiYuan, 12, 1),
                            Spawn(EnemyArchetype.MoKui, 10, 0),
                            Spawn(EnemyArchetype.ShanZao, 10, 1),
                            Spawn(EnemyArchetype.JiYuan, 12, 0),
                            Spawn(EnemyArchetype.MoYa, 14, 1),
                            Spawn(EnemyArchetype.JiYuan, 12, 0)
                        },
                        fixedSupply: 38),
                    new WaveDefinition(
                        "八·重甲合围",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0, 0),
                            Spawn(EnemyArchetype.JiaXiao, 10, 0),
                            Spawn(EnemyArchetype.ShanZao, 2, 0),
                            Spawn(EnemyArchetype.MoKui, 2, 0),
                            Spawn(EnemyArchetype.ShanZao, 2, 0),
                            Spawn(EnemyArchetype.MoKui, 2, 0),
                            Spawn(EnemyArchetype.ShanZao, 2, 0),
                            Spawn(EnemyArchetype.MoKui, 2, 0),
                            Spawn(EnemyArchetype.JiYuan, 2, 0),
                            Spawn(EnemyArchetype.MoKui, 2, 0),
                            Spawn(EnemyArchetype.JiaXiao, 28, 0),
                            Spawn(EnemyArchetype.ShanZao, 3, 0),
                            Spawn(EnemyArchetype.MoKui, 3, 0),
                            Spawn(EnemyArchetype.ShanZao, 3, 0),
                            Spawn(EnemyArchetype.JiYuan, 4, 0)
                        },
                        fixedSupply: 42),
                    new WaveDefinition(
                        "九·四路同卷",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0, 1),
                            Spawn(EnemyArchetype.JiaXiao, 8, 1),
                            Spawn(EnemyArchetype.JiaXiao, 8, 1),
                            Spawn(EnemyArchetype.JiaXiao, 8, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0),
                            Spawn(EnemyArchetype.ShanZao, 1, 0)
                        },
                        fixedSupply: 46),
                    new WaveDefinition(
                        "十·残卷终试",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0, 1),
                            Spawn(EnemyArchetype.JiaXiao, 8, 1),
                            Spawn(EnemyArchetype.JiaXiao, 8, 1),
                            Spawn(EnemyArchetype.JiaXiao, 8, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.ShanZao, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 1),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0),
                            Spawn(EnemyArchetype.MoKui, 1, 0)
                        },
                        fixedSupply: 50)
                },
                grid: LevelGrid.Continuous,
                backgroundResource: "Art/Battle/bg_juanjiao_v3",
                tacticalHint: "精炼九处咽喉石基；可轻触北岭古钟与南溪烽燧助战，点选异兽可查属性。",
                landmarks: landmarks);
        }

        /// <summary>Second battle: a winding ridge and a short grassy trail share a late choke.</summary>
        public static PrototypeLevelDefinition CreateLevelTwo()
        {
            var ridge = new PrototypePath(
                new ContentId("path.south-01.zhaoyao-caopo.ridge"), "上路·石脊长径",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.1180f),
                    new NormalizedPoint(0.0720f, 0.1450f),
                    new NormalizedPoint(0.1050f, 0.2180f),
                    new NormalizedPoint(0.1750f, 0.2820f),
                    new NormalizedPoint(0.2450f, 0.3350f),
                    new NormalizedPoint(0.3250f, 0.3750f),
                    new NormalizedPoint(0.3680f, 0.4560f),
                    new NormalizedPoint(0.4360f, 0.4860f),
                    new NormalizedPoint(0.5040f, 0.4340f),
                    new NormalizedPoint(0.4920f, 0.3420f),
                    new NormalizedPoint(0.4180f, 0.2620f),
                    new NormalizedPoint(0.4180f, 0.1850f),
                    new NormalizedPoint(0.4880f, 0.1380f),
                    new NormalizedPoint(0.5650f, 0.1650f),
                    new NormalizedPoint(0.5950f, 0.2480f),
                    new NormalizedPoint(0.6520f, 0.3050f),
                    new NormalizedPoint(0.6880f, 0.3650f),
                    new NormalizedPoint(0.6740f, 0.4480f),
                    new NormalizedPoint(0.6620f, 0.5320f),
                    new NormalizedPoint(0.7000f, 0.6000f),
                    new NormalizedPoint(0.7780f, 0.6180f),
                    new NormalizedPoint(0.8520f, 0.5700f),
                    new NormalizedPoint(0.9050f, 0.5020f)
                });
            var trail = new PrototypePath(
                new ContentId("path.south-01.zhaoyao-caopo.trail"), "下路·草坡短径",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.8750f),
                    new NormalizedPoint(0.0920f, 0.8520f),
                    new NormalizedPoint(0.1680f, 0.7850f),
                    new NormalizedPoint(0.2460f, 0.7640f),
                    new NormalizedPoint(0.3280f, 0.7660f),
                    new NormalizedPoint(0.4060f, 0.7920f),
                    new NormalizedPoint(0.4850f, 0.8180f),
                    new NormalizedPoint(0.5850f, 0.8180f),
                    new NormalizedPoint(0.6720f, 0.7720f),
                    new NormalizedPoint(0.7120f, 0.6900f),
                    new NormalizedPoint(0.7000f, 0.6000f),
                    new NormalizedPoint(0.7780f, 0.6180f),
                    new NormalizedPoint(0.8520f, 0.5700f),
                    new NormalizedPoint(0.9050f, 0.5020f)
                });

            var landmarks = new[]
            {
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.zhaoyao.migu"),
                    BattlefieldLandmarkKind.MiguSacredTree,
                    "迷榖神树",
                    "摇树落金",
                    "免费触发（22秒冷却）：金叶灵风席卷汇流口缓速45%、造成34灵伤并获12灵材",
                    new NormalizedPoint(0.7620f, 0.4350f),
                    goldCost: 0,
                    cooldownTicks: 660,
                    isOneTimePermanent: false,
                    effectRadius: 0.25f,
                    effectPower: 34,
                    bonusGold: 12),
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.zhaoyao.stele"),
                    BattlefieldLandmarkKind.ZhaoyaoRuneStele,
                    "招摇镇山碑",
                    "启碑碎甲 · 60",
                    "耗60灵材唤醒古碑：每10秒向石脊敌军震落破甲灵波（碎甲3.5秒并造成40灵伤）",
                    new NormalizedPoint(0.6380f, 0.1620f),
                    goldCost: 60,
                    cooldownTicks: 300,
                    isOneTimePermanent: true,
                    effectRadius: 0.24f,
                    effectPower: 40,
                    bonusGold: 0)
            };

            return new PrototypeLevelDefinition(
                new ContentId("level.south-01.zhaoyao-caopo"), "招摇草坡",
                "村民循草坡短径撤往迷榖林，官图却将此路抹去。岑青留下一行校记：路仍有人行，不能只信卷上墨线。",
                startingGold: 300, startingLives: 20,
                paths: new[] { ridge, trail },
                buildSites: new[]
                {
                    new NormalizedPoint(0.2220f, 0.4020f),
                    new NormalizedPoint(0.3300f, 0.3040f),
                    new NormalizedPoint(0.4320f, 0.4120f),
                    new NormalizedPoint(0.5300f, 0.3040f),
                    new NormalizedPoint(0.6150f, 0.4380f),
                    new NormalizedPoint(0.2710f, 0.5560f),
                    new NormalizedPoint(0.5760f, 0.5900f),
                    new NormalizedPoint(0.3280f, 0.6960f),
                    new NormalizedPoint(0.4860f, 0.7060f)
                },
                waves: new[]
                {
                    new WaveDefinition(
                        "一·草间足迹",
                        new[]
                        {
                            Spawn(EnemyArchetype.ShanZao, 0, 1),
                            Spawn(EnemyArchetype.ShanZao, 26, 1),
                            Spawn(EnemyArchetype.ShanZao, 26, 1),
                            Spawn(EnemyArchetype.ShanZao, 26, 1),
                            Spawn(EnemyArchetype.ShanZao, 26, 1),
                            Spawn(EnemyArchetype.ShanZao, 26, 1),
                            Spawn(EnemyArchetype.ShanZao, 26, 1),
                            Spawn(EnemyArchetype.ShanZao, 26, 1)
                        },
                        fixedSupply: 24),
                    new WaveDefinition(
                        "二·石脊墨影",
                        new[]
                        {
                            Spawn(EnemyArchetype.MoKui, 0, 0),
                            Spawn(EnemyArchetype.MoKui, 16, 0),
                            Spawn(EnemyArchetype.MoKui, 16, 0),
                            Spawn(EnemyArchetype.MoKui, 16, 0),
                            Spawn(EnemyArchetype.ShanZao, 18, 1),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.ShanZao, 18, 1),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.MoKui, 16, 0),
                            Spawn(EnemyArchetype.MoKui, 16, 0)
                        },
                        fixedSupply: 28),
                    new WaveDefinition(
                        "三·短径急行",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiYuan, 0, 1),
                            Spawn(EnemyArchetype.ShanZao, 20, 1),
                            Spawn(EnemyArchetype.JiYuan, 20, 1),
                            Spawn(EnemyArchetype.ShanZao, 18, 1),
                            Spawn(EnemyArchetype.MoKui, 18, 0),
                            Spawn(EnemyArchetype.JiYuan, 18, 1),
                            Spawn(EnemyArchetype.MoKui, 16, 0),
                            Spawn(EnemyArchetype.JiYuan, 20, 1),
                            Spawn(EnemyArchetype.ShanZao, 18, 1),
                            Spawn(EnemyArchetype.JiYuan, 20, 1)
                        },
                        fixedSupply: 32),
                    new WaveDefinition(
                        "四·甲过石脊",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0, 0),
                            Spawn(EnemyArchetype.MoKui, 16, 0),
                            Spawn(EnemyArchetype.JiaXiao, 22, 0),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.JiaXiao, 24, 0),
                            Spawn(EnemyArchetype.ShanZao, 18, 1),
                            Spawn(EnemyArchetype.JiYuan, 18, 1),
                            Spawn(EnemyArchetype.JiaXiao, 24, 0),
                            Spawn(EnemyArchetype.MoKui, 16, 0),
                            Spawn(EnemyArchetype.ShanZao, 18, 1)
                        },
                        fixedSupply: 34),
                    new WaveDefinition(
                        "五·鸦越草坡",
                        new[]
                        {
                            Spawn(EnemyArchetype.MoYa, 0, 1),
                            Spawn(EnemyArchetype.MoYa, 22, 1),
                            Spawn(EnemyArchetype.MoKui, 16, 0),
                            Spawn(EnemyArchetype.MoYa, 20, 0),
                            Spawn(EnemyArchetype.JiYuan, 18, 1),
                            Spawn(EnemyArchetype.MoYa, 22, 1),
                            Spawn(EnemyArchetype.MoYa, 20, 0),
                            Spawn(EnemyArchetype.ShanZao, 18, 1),
                            Spawn(EnemyArchetype.MoYa, 22, 1),
                            Spawn(EnemyArchetype.MoYa, 20, 0)
                        },
                        fixedSupply: 38),
                    new WaveDefinition(
                        "六·上重下疾",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0, 0),
                            Spawn(EnemyArchetype.JiYuan, 16, 1),
                            Spawn(EnemyArchetype.ShanZao, 16, 1),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.JiaXiao, 28, 0),
                            Spawn(EnemyArchetype.JiYuan, 18, 1),
                            Spawn(EnemyArchetype.ShanZao, 16, 1),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.JiaXiao, 28, 0),
                            Spawn(EnemyArchetype.ShanZao, 16, 1),
                            Spawn(EnemyArchetype.JiYuan, 18, 1),
                            Spawn(EnemyArchetype.MoKui, 14, 0)
                        },
                        fixedSupply: 42),
                    new WaveDefinition(
                        "七·墨潮换径",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0, 1),
                            Spawn(EnemyArchetype.JiaXiao, 10, 1),
                            Spawn(EnemyArchetype.JiaXiao, 10, 1),
                            Spawn(EnemyArchetype.JiYuan, 14, 0),
                            Spawn(EnemyArchetype.JiaXiao, 12, 1),
                            Spawn(EnemyArchetype.MoYa, 20, 0),
                            Spawn(EnemyArchetype.JiaXiao, 14, 1),
                            Spawn(EnemyArchetype.JiYuan, 16, 0),
                            Spawn(EnemyArchetype.JiaXiao, 14, 1),
                            Spawn(EnemyArchetype.MoKui, 14, 1),
                            Spawn(EnemyArchetype.JiaXiao, 16, 1),
                            Spawn(EnemyArchetype.MoYa, 20, 0),
                            Spawn(EnemyArchetype.ShanZao, 16, 1)
                        },
                        fixedSupply: 46),
                    new WaveDefinition(
                        "八·密影合流",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0, 1),
                            Spawn(EnemyArchetype.JiaXiao, 12, 1),
                            Spawn(EnemyArchetype.MoKui, 12, 0),
                            Spawn(EnemyArchetype.MoKui, 14, 1),
                            Spawn(EnemyArchetype.ShanZao, 12, 0),
                            Spawn(EnemyArchetype.JiaXiao, 16, 1),
                            Spawn(EnemyArchetype.MoKui, 12, 0),
                            Spawn(EnemyArchetype.MoKui, 14, 1),
                            Spawn(EnemyArchetype.JiaXiao, 20, 0),
                            Spawn(EnemyArchetype.JiaXiao, 16, 1),
                            Spawn(EnemyArchetype.MoKui, 12, 0),
                            Spawn(EnemyArchetype.ShanZao, 14, 1),
                            Spawn(EnemyArchetype.JiYuan, 16, 0),
                            Spawn(EnemyArchetype.MoKui, 14, 1)
                        },
                        fixedSupply: 48),
                    new WaveDefinition(
                        "九·风急羽乱",
                        new[]
                        {
                            Spawn(EnemyArchetype.MoYa, 0, 1),
                            Spawn(EnemyArchetype.JiYuan, 18, 0),
                            Spawn(EnemyArchetype.MoYa, 20, 0),
                            Spawn(EnemyArchetype.ShanZao, 16, 1),
                            Spawn(EnemyArchetype.MoYa, 20, 1),
                            Spawn(EnemyArchetype.JiaXiao, 24, 0),
                            Spawn(EnemyArchetype.MoYa, 20, 0),
                            Spawn(EnemyArchetype.JiYuan, 18, 1),
                            Spawn(EnemyArchetype.MoYa, 20, 1),
                            Spawn(EnemyArchetype.JiaXiao, 16, 1),
                            Spawn(EnemyArchetype.JiaXiao, 14, 1),
                            Spawn(EnemyArchetype.MoYa, 20, 0),
                            Spawn(EnemyArchetype.MoYa, 20, 1),
                            Spawn(EnemyArchetype.MoYa, 20, 0)
                        },
                        fixedSupply: 52),
                    new WaveDefinition(
                        "十·留路于卷",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0, 1),
                            Spawn(EnemyArchetype.JiaXiao, 8, 1),
                            Spawn(EnemyArchetype.JiaXiao, 8, 1),
                            Spawn(EnemyArchetype.JiaXiao, 10, 1),
                            Spawn(EnemyArchetype.MoYa, 18, 0),
                            Spawn(EnemyArchetype.ShanZao, 12, 1),
                            Spawn(EnemyArchetype.JiaXiao, 12, 1),
                            Spawn(EnemyArchetype.JiaXiao, 12, 1),
                            Spawn(EnemyArchetype.MoKui, 14, 0),
                            Spawn(EnemyArchetype.JiaXiao, 18, 0),
                            Spawn(EnemyArchetype.MoYa, 18, 1),
                            Spawn(EnemyArchetype.JiYuan, 16, 0),
                            Spawn(EnemyArchetype.JiaXiao, 12, 1),
                            Spawn(EnemyArchetype.JiaXiao, 12, 1),
                            Spawn(EnemyArchetype.MoYa, 18, 0),
                            Spawn(EnemyArchetype.MoYa, 18, 1),
                            Spawn(EnemyArchetype.JiYuan, 16, 0)
                        },
                        fixedSupply: 54)
                },
                grid: LevelGrid.Continuous,
                backgroundResource: "Art/Battle/bg_zhaoyao_caopo_p16",
                tacticalHint: "下路短、上路曲折；可唤醒北岭镇山碑与汇流迷榖金树，点选异兽可查属性。",
                landmarks: landmarks);
        }

        /// <summary>Third battle: Migu Sacred Forest — glowing golden leaves and twin woodland streams merging before the grove gate.</summary>
        public static PrototypeLevelDefinition CreateLevelThree()
        {
            var northPath = new PrototypePath(
                new ContentId("path.south-01.migu-lin.north"), "上路·林涧北径",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.2250f),
                    new NormalizedPoint(0.0750f, 0.2520f),
                    new NormalizedPoint(0.1250f, 0.3050f),
                    new NormalizedPoint(0.1800f, 0.3550f),
                    new NormalizedPoint(0.2550f, 0.3620f),
                    new NormalizedPoint(0.3350f, 0.3450f),
                    new NormalizedPoint(0.4150f, 0.3750f),
                    new NormalizedPoint(0.4580f, 0.4450f),
                    new NormalizedPoint(0.5080f, 0.5150f),
                    new NormalizedPoint(0.5880f, 0.5450f),
                    new NormalizedPoint(0.6520f, 0.5920f),
                    new NormalizedPoint(0.7120f, 0.5720f),
                    new NormalizedPoint(0.7720f, 0.5150f),
                    new NormalizedPoint(0.8160f, 0.4700f)
                });

            var southPath = new PrototypePath(
                new ContentId("path.south-01.migu-lin.south"), "下路·古木南径",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.8750f),
                    new NormalizedPoint(0.0850f, 0.8250f),
                    new NormalizedPoint(0.1450f, 0.7520f),
                    new NormalizedPoint(0.2100f, 0.7150f),
                    new NormalizedPoint(0.3050f, 0.6950f),
                    new NormalizedPoint(0.3950f, 0.6520f),
                    new NormalizedPoint(0.4850f, 0.6620f),
                    new NormalizedPoint(0.5750f, 0.6720f),
                    new NormalizedPoint(0.6320f, 0.6320f),
                    new NormalizedPoint(0.6520f, 0.5920f),
                    new NormalizedPoint(0.7120f, 0.5720f),
                    new NormalizedPoint(0.7720f, 0.5150f),
                    new NormalizedPoint(0.8160f, 0.4700f)
                });

            var landmarks = new[]
            {
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.migu.tree"),
                    BattlefieldLandmarkKind.MiguSacredTree,
                    "迷榖引路神木",
                    "佩枝照雾",
                    "免费触发（20秒冷却）：金枝灵风席卷林径缓速45%、造成36灵伤并赐14灵材",
                    new NormalizedPoint(0.6550f, 0.2150f),
                    goldCost: 0,
                    cooldownTicks: 600,
                    isOneTimePermanent: false,
                    effectRadius: 0.28f,
                    effectPower: 36,
                    bonusGold: 14),
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.migu.bell"),
                    BattlefieldLandmarkKind.BellPavilion,
                    "幽林清音钟亭",
                    "鸣钟破雾",
                    "免费触发（22秒冷却）：钟声穿透古木震晕南径群兽1.3秒并造成34真伤",
                    new NormalizedPoint(0.5180f, 0.8250f),
                    goldCost: 0,
                    cooldownTicks: 660,
                    isOneTimePermanent: false,
                    effectRadius: 0.27f,
                    effectPower: 34,
                    bonusGold: 0)
            };

            return new PrototypeLevelDefinition(
                new ContentId("level.south-01.migu-lin"),
                "迷榖林",
                "《南山经》载招摇山有木名迷榖，佩之不迷。浊墨遮蔽金枝后，山獐与疾猿尽失归路，在林涧间横冲直撞。",
                startingGold: 320,
                startingLives: 20,
                paths: new[] { northPath, southPath },
                buildSites: new[]
                {
                    new NormalizedPoint(0.2260f, 0.4520f),
                    new NormalizedPoint(0.3780f, 0.4380f),
                    new NormalizedPoint(0.5020f, 0.3380f),
                    new NormalizedPoint(0.5880f, 0.4600f),
                    new NormalizedPoint(0.2420f, 0.6120f),
                    new NormalizedPoint(0.4020f, 0.5860f),
                    new NormalizedPoint(0.5520f, 0.6120f),
                    new NormalizedPoint(0.3680f, 0.7300f),
                    new NormalizedPoint(0.7020f, 0.6820f)
                },
                waves: new[]
                {
                    new WaveDefinition("一·雾锁林涧", new[]
                    {
                        Spawn(EnemyArchetype.ShanZao, 0, 0), Spawn(EnemyArchetype.MoKui, 18, 0),
                        Spawn(EnemyArchetype.ShanZao, 18, 0), Spawn(EnemyArchetype.MoKui, 18, 0),
                        Spawn(EnemyArchetype.ShanZao, 18, 0), Spawn(EnemyArchetype.MoKui, 18, 0),
                        Spawn(EnemyArchetype.ShanZao, 18, 0), Spawn(EnemyArchetype.MoKui, 18, 0),
                        Spawn(EnemyArchetype.ShanZao, 18, 0)
                    }, fixedSupply: 24),
                    new WaveDefinition("二·古木惊蹄", new[]
                    {
                        Spawn(EnemyArchetype.ShanZao, 0, 1), Spawn(EnemyArchetype.ShanZao, 16, 0),
                        Spawn(EnemyArchetype.MoKui, 16, 1), Spawn(EnemyArchetype.JiYuan, 18, 0),
                        Spawn(EnemyArchetype.ShanZao, 16, 1), Spawn(EnemyArchetype.MoKui, 16, 0),
                        Spawn(EnemyArchetype.JiYuan, 18, 1), Spawn(EnemyArchetype.ShanZao, 16, 0),
                        Spawn(EnemyArchetype.MoKui, 16, 1)
                    }, fixedSupply: 28),
                    new WaveDefinition("三·双径猿啼", new[]
                    {
                        Spawn(EnemyArchetype.JiYuan, 0, 0), Spawn(EnemyArchetype.JiYuan, 16, 1),
                        Spawn(EnemyArchetype.ShanZao, 14, 0), Spawn(EnemyArchetype.MoKui, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 16, 0), Spawn(EnemyArchetype.JiYuan, 16, 1),
                        Spawn(EnemyArchetype.ShanZao, 14, 0), Spawn(EnemyArchetype.JiYuan, 16, 1),
                        Spawn(EnemyArchetype.MoKui, 14, 0), Spawn(EnemyArchetype.JiYuan, 16, 0)
                    }, fixedSupply: 32),
                    new WaveDefinition("四·林荫重影", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.MoKui, 16, 0),
                        Spawn(EnemyArchetype.JiaXiao, 22, 1), Spawn(EnemyArchetype.ShanZao, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 24, 0), Spawn(EnemyArchetype.JiYuan, 16, 1),
                        Spawn(EnemyArchetype.MoKui, 14, 0), Spawn(EnemyArchetype.JiaXiao, 24, 1),
                        Spawn(EnemyArchetype.ShanZao, 14, 0)
                    }, fixedSupply: 36),
                    new WaveDefinition("五·暗叶掠鸦", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 0), Spawn(EnemyArchetype.MoYa, 18, 1),
                        Spawn(EnemyArchetype.JiYuan, 16, 0), Spawn(EnemyArchetype.MoYa, 18, 0),
                        Spawn(EnemyArchetype.MoYa, 18, 1), Spawn(EnemyArchetype.ShanZao, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 18, 0), Spawn(EnemyArchetype.MoYa, 18, 1),
                        Spawn(EnemyArchetype.JiYuan, 16, 0), Spawn(EnemyArchetype.MoYa, 18, 1)
                    }, fixedSupply: 38),
                    new WaveDefinition("六·北甲南猿", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 18, 0),
                        Spawn(EnemyArchetype.JiYuan, 12, 1), Spawn(EnemyArchetype.JiYuan, 12, 1),
                        Spawn(EnemyArchetype.ShanZao, 12, 1), Spawn(EnemyArchetype.JiaXiao, 22, 0),
                        Spawn(EnemyArchetype.JiYuan, 12, 1), Spawn(EnemyArchetype.MoYa, 18, 0),
                        Spawn(EnemyArchetype.JiaXiao, 22, 0), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 18, 1), Spawn(EnemyArchetype.ShanZao, 14, 1)
                    }, fixedSupply: 42),
                    new WaveDefinition("七·落叶狂潮", new[]
                    {
                        Spawn(EnemyArchetype.ShanZao, 0, 0), Spawn(EnemyArchetype.MoKui, 8, 1),
                        Spawn(EnemyArchetype.ShanZao, 8, 0), Spawn(EnemyArchetype.MoKui, 8, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 18, 1), Spawn(EnemyArchetype.ShanZao, 8, 0),
                        Spawn(EnemyArchetype.MoKui, 8, 1), Spawn(EnemyArchetype.ShanZao, 8, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 18, 0)
                    }, fixedSupply: 46),
                    new WaveDefinition("八·铁木横江", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 16, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.MoKui, 10, 0), Spawn(EnemyArchetype.ShanZao, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 18, 1), Spawn(EnemyArchetype.JiaXiao, 18, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.JiYuan, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 18, 1), Spawn(EnemyArchetype.MoYa, 14, 1)
                    }, fixedSupply: 50),
                    new WaveDefinition("九·百禽穿林", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 12, 0), Spawn(EnemyArchetype.MoYa, 14, 0),
                        Spawn(EnemyArchetype.JiaXiao, 18, 1), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 12, 1), Spawn(EnemyArchetype.MoYa, 14, 0),
                        Spawn(EnemyArchetype.JiaXiao, 18, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.JiYuan, 12, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 1), Spawn(EnemyArchetype.ShanZao, 10, 1)
                    }, fixedSupply: 52),
                    new WaveDefinition("十·金枝重明", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 12, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 1), Spawn(EnemyArchetype.JiaXiao, 14, 0),
                        Spawn(EnemyArchetype.ShanZao, 8, 0), Spawn(EnemyArchetype.MoKui, 8, 1),
                        Spawn(EnemyArchetype.ShanZao, 8, 0), Spawn(EnemyArchetype.MoKui, 8, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0)
                    }, fixedSupply: 56)
                },
                grid: LevelGrid.Continuous,
                backgroundResource: "Art/Battle/bg_migu_lin_v1",
                tacticalHint: "双溪抱林汇于东门；善用迷榖神木落金缓速与南径清音钟亭震晕突袭疾猿。",
                landmarks: landmarks);
        }

        /// <summary>Fourth battle: Niuyang Water-Gap — twin stone-arch river bridges and emerald islands guarding the sluice gate.</summary>
        public static PrototypeLevelDefinition CreateLevelFour()
        {
            var upperBridge = new PrototypePath(
                new ContentId("path.south-01.niuyang-shuikou.upper"), "上路·石峡古桥径",
                new[]
                {
                    new NormalizedPoint(0.0250f, 0.1300f),
                    new NormalizedPoint(0.0950f, 0.1800f),
                    new NormalizedPoint(0.1380f, 0.2350f),
                    new NormalizedPoint(0.1150f, 0.2950f),
                    new NormalizedPoint(0.1750f, 0.3450f),
                    new NormalizedPoint(0.2520f, 0.3980f),
                    new NormalizedPoint(0.3220f, 0.4320f),
                    new NormalizedPoint(0.4180f, 0.4580f),
                    new NormalizedPoint(0.5120f, 0.4450f),
                    new NormalizedPoint(0.5950f, 0.4780f),
                    new NormalizedPoint(0.6480f, 0.5450f),
                    new NormalizedPoint(0.7180f, 0.5620f),
                    new NormalizedPoint(0.7850f, 0.5120f),
                    new NormalizedPoint(0.8350f, 0.4750f)
                });

            var lowerBridge = new PrototypePath(
                new ContentId("path.south-01.niuyang-shuikou.lower"), "下路·水口虹桥径",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.8350f),
                    new NormalizedPoint(0.1050f, 0.8050f),
                    new NormalizedPoint(0.1980f, 0.7940f),
                    new NormalizedPoint(0.2680f, 0.7340f),
                    new NormalizedPoint(0.3450f, 0.6950f),
                    new NormalizedPoint(0.4550f, 0.7120f),
                    new NormalizedPoint(0.5650f, 0.7220f),
                    new NormalizedPoint(0.6480f, 0.6820f),
                    new NormalizedPoint(0.6850f, 0.6120f),
                    new NormalizedPoint(0.6480f, 0.5450f),
                    new NormalizedPoint(0.7180f, 0.5620f),
                    new NormalizedPoint(0.7850f, 0.5120f),
                    new NormalizedPoint(0.8350f, 0.4750f)
                });

            var landmarks = new[]
            {
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.niuyang.stele"),
                    BattlefieldLandmarkKind.ZhaoyaoRuneStele,
                    "杻阳镇水古碑",
                    "启碑碎甲 · 55",
                    "耗55灵材唤醒镇水碑：每10秒向石峡桥头震落破甲灵波（碎甲3.5秒并造成42灵伤）",
                    new NormalizedPoint(0.4200f, 0.1150f),
                    goldCost: 55,
                    cooldownTicks: 300,
                    isOneTimePermanent: true,
                    effectRadius: 0.36f,
                    effectPower: 42,
                    bonusGold: 0),
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.niuyang.beacon"),
                    BattlefieldLandmarkKind.SignalBeacon,
                    "水口望澜烽燧",
                    "燃燧扩程 · 55",
                    "耗55灵材永续点燃：全军河洲防御塔射程+9%，即刻获25灵材水运补给",
                    new NormalizedPoint(0.4420f, 0.8350f),
                    goldCost: 55,
                    cooldownTicks: 0,
                    isOneTimePermanent: true,
                    effectRadius: 1.0f,
                    effectPower: 9,
                    bonusGold: 25)
            };

            return new PrototypeLevelDefinition(
                new ContentId("level.south-01.niuyang-shuikou"),
                "杻阳水口",
                "怪水出杻阳之山而东流注于宪翼之水。失名重甲甲魈列阵踏桥而来，须据河心翠洲以灵枢破其玄甲。",
                startingGold: 340,
                startingLives: 20,
                paths: new[] { upperBridge, lowerBridge },
                buildSites: new[]
                {
                    new NormalizedPoint(0.4880f, 0.3120f),
                    new NormalizedPoint(0.6180f, 0.3980f),
                    new NormalizedPoint(0.3320f, 0.5080f),
                    new NormalizedPoint(0.4850f, 0.5080f),
                    new NormalizedPoint(0.2540f, 0.6350f),
                    new NormalizedPoint(0.4050f, 0.6380f),
                    new NormalizedPoint(0.5620f, 0.6380f),
                    new NormalizedPoint(0.7420f, 0.6380f)
                },
                waves: new[]
                {
                    new WaveDefinition("一·涉水墨踪", new[]
                    {
                        Spawn(EnemyArchetype.MoKui, 0, 0), Spawn(EnemyArchetype.MoKui, 18, 0),
                        Spawn(EnemyArchetype.MoKui, 18, 0), Spawn(EnemyArchetype.ShanZao, 18, 1),
                        Spawn(EnemyArchetype.MoKui, 18, 0), Spawn(EnemyArchetype.ShanZao, 18, 1),
                        Spawn(EnemyArchetype.MoKui, 18, 0), Spawn(EnemyArchetype.MoKui, 18, 1),
                        Spawn(EnemyArchetype.ShanZao, 18, 1)
                    }, fixedSupply: 26),
                    new WaveDefinition("二·重步试桥", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.MoKui, 18, 0),
                        Spawn(EnemyArchetype.MoKui, 16, 1), Spawn(EnemyArchetype.ShanZao, 16, 1),
                        Spawn(EnemyArchetype.JiaXiao, 28, 0), Spawn(EnemyArchetype.MoKui, 16, 0),
                        Spawn(EnemyArchetype.ShanZao, 16, 1), Spawn(EnemyArchetype.MoKui, 16, 1)
                    }, fixedSupply: 30),
                    new WaveDefinition("三·双桥并进", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 1), Spawn(EnemyArchetype.JiYuan, 16, 0),
                        Spawn(EnemyArchetype.MoKui, 14, 1), Spawn(EnemyArchetype.JiYuan, 16, 0),
                        Spawn(EnemyArchetype.JiaXiao, 26, 1), Spawn(EnemyArchetype.ShanZao, 14, 0),
                        Spawn(EnemyArchetype.JiYuan, 16, 0), Spawn(EnemyArchetype.MoKui, 14, 1),
                        Spawn(EnemyArchetype.ShanZao, 14, 0)
                    }, fixedSupply: 34),
                    new WaveDefinition("四·水雾飞鸦", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 0), Spawn(EnemyArchetype.MoYa, 18, 1),
                        Spawn(EnemyArchetype.JiaXiao, 20, 0), Spawn(EnemyArchetype.MoYa, 18, 0),
                        Spawn(EnemyArchetype.MoYa, 18, 1), Spawn(EnemyArchetype.MoKui, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 22, 1), Spawn(EnemyArchetype.MoYa, 18, 0),
                        Spawn(EnemyArchetype.MoYa, 18, 1)
                    }, fixedSupply: 38),
                    new WaveDefinition("五·玄甲叩关", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 14, 0),
                        Spawn(EnemyArchetype.MoKui, 12, 1), Spawn(EnemyArchetype.ShanZao, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 20, 1), Spawn(EnemyArchetype.JiYuan, 14, 0),
                        Spawn(EnemyArchetype.JiaXiao, 20, 0), Spawn(EnemyArchetype.MoKui, 12, 1),
                        Spawn(EnemyArchetype.ShanZao, 12, 1), Spawn(EnemyArchetype.JiYuan, 14, 0)
                    }, fixedSupply: 42),
                    new WaveDefinition("六·急湍猿影", new[]
                    {
                        Spawn(EnemyArchetype.JiYuan, 0, 1), Spawn(EnemyArchetype.JiYuan, 12, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 1), Spawn(EnemyArchetype.JiYuan, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 20, 0), Spawn(EnemyArchetype.JiYuan, 12, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.ShanZao, 10, 1),
                        Spawn(EnemyArchetype.ShanZao, 10, 1), Spawn(EnemyArchetype.JiYuan, 12, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 1), Spawn(EnemyArchetype.JiaXiao, 20, 1)
                    }, fixedSupply: 44),
                    new WaveDefinition("七·铁锁横洲", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.JiaXiao, 14, 1),
                        Spawn(EnemyArchetype.MoKui, 10, 0), Spawn(EnemyArchetype.MoKui, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 16, 0), Spawn(EnemyArchetype.JiaXiao, 18, 0),
                        Spawn(EnemyArchetype.MoYa, 16, 1), Spawn(EnemyArchetype.ShanZao, 10, 1),
                        Spawn(EnemyArchetype.JiYuan, 12, 0)
                    }, fixedSupply: 48),
                    new WaveDefinition("八·怪水翻墨", new[]
                    {
                        Spawn(EnemyArchetype.MoKui, 0, 0), Spawn(EnemyArchetype.ShanZao, 6, 1),
                        Spawn(EnemyArchetype.MoKui, 6, 0), Spawn(EnemyArchetype.ShanZao, 6, 1),
                        Spawn(EnemyArchetype.MoKui, 6, 0), Spawn(EnemyArchetype.ShanZao, 6, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.JiaXiao, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.MoKui, 6, 0), Spawn(EnemyArchetype.ShanZao, 6, 1),
                        Spawn(EnemyArchetype.JiaXiao, 16, 1)
                    }, fixedSupply: 52),
                    new WaveDefinition("九·重甲遮云", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.MoYa, 12, 0),
                        Spawn(EnemyArchetype.JiaXiao, 12, 1), Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.MoYa, 12, 0),
                        Spawn(EnemyArchetype.JiaXiao, 14, 1), Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 16, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0)
                    }, fixedSupply: 54),
                    new WaveDefinition("十·宪翼安澜", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 10, 0), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 12, 0), Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.JiaXiao, 14, 1),
                        Spawn(EnemyArchetype.ShanZao, 8, 0), Spawn(EnemyArchetype.MoKui, 8, 1),
                        Spawn(EnemyArchetype.MoYa, 12, 0), Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.JiYuan, 10, 1)
                    }, fixedSupply: 58)
                },
                grid: LevelGrid.Continuous,
                backgroundResource: "Art/Battle/bg_niuyang_shuikou_v1",
                tacticalHint: "河心八座石基控扼上下双桥；尽早点燃南岸望澜烽燧扩程，并以司灵贯甲阻击重装甲魈。",
                landmarks: landmarks);
        }

        /// <summary>Fifth battle: Lushu Echo Valley — crimson maples and winding echo canyon testing fast stampede & aerial interception.</summary>
        public static PrototypeLevelDefinition CreateLevelFive()
        {
            var mapleRidge = new PrototypePath(
                new ContentId("path.south-01.lushu-yaogu.north"), "上路·丹枫北岭径",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.2380f),
                    new NormalizedPoint(0.0950f, 0.2750f),
                    new NormalizedPoint(0.1550f, 0.3450f),
                    new NormalizedPoint(0.2450f, 0.3580f),
                    new NormalizedPoint(0.3550f, 0.3380f),
                    new NormalizedPoint(0.4380f, 0.3680f),
                    new NormalizedPoint(0.4550f, 0.4550f),
                    new NormalizedPoint(0.5050f, 0.5150f),
                    new NormalizedPoint(0.6080f, 0.5350f),
                    new NormalizedPoint(0.6780f, 0.5950f),
                    new NormalizedPoint(0.7350f, 0.6120f),
                    new NormalizedPoint(0.7850f, 0.5850f),
                    new NormalizedPoint(0.8320f, 0.5480f)
                });

            var echoValley = new PrototypePath(
                new ContentId("path.south-01.lushu-yaogu.south"), "下路·回音南谷径",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.9050f),
                    new NormalizedPoint(0.1050f, 0.8550f),
                    new NormalizedPoint(0.1480f, 0.7550f),
                    new NormalizedPoint(0.2150f, 0.6880f),
                    new NormalizedPoint(0.3180f, 0.6550f),
                    new NormalizedPoint(0.3950f, 0.6350f),
                    new NormalizedPoint(0.4680f, 0.6680f),
                    new NormalizedPoint(0.4950f, 0.7650f),
                    new NormalizedPoint(0.5680f, 0.8320f),
                    new NormalizedPoint(0.6580f, 0.8050f),
                    new NormalizedPoint(0.7180f, 0.7250f),
                    new NormalizedPoint(0.7320f, 0.6550f),
                    new NormalizedPoint(0.6780f, 0.5950f),
                    new NormalizedPoint(0.7350f, 0.6120f),
                    new NormalizedPoint(0.7850f, 0.5850f),
                    new NormalizedPoint(0.8320f, 0.5480f)
                });

            var landmarks = new[]
            {
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.lushu.bell"),
                    BattlefieldLandmarkKind.BellPavilion,
                    "鹿蜀清谣钟阁",
                    "击钟定音",
                    "免费触发（20秒冷却）：清越钟声回荡丹枫岭，震晕周遭异兽1.3秒并造成36真伤",
                    new NormalizedPoint(0.6180f, 0.1980f),
                    goldCost: 0,
                    cooldownTicks: 600,
                    isOneTimePermanent: false,
                    effectRadius: 0.34f,
                    effectPower: 36,
                    bonusGold: 0),
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.lushu.tree"),
                    BattlefieldLandmarkKind.MiguSacredTree,
                    "丹枫灵榖树",
                    "落叶生金",
                    "免费触发（21秒冷却）：红叶灵风拂过南谷湾，缓速45%、造成35灵伤并获15灵材",
                    new NormalizedPoint(0.4000f, 0.8050f),
                    goldCost: 0,
                    cooldownTicks: 630,
                    isOneTimePermanent: false,
                    effectRadius: 0.28f,
                    effectPower: 35,
                    bonusGold: 15)
            };

            return new PrototypeLevelDefinition(
                new ContentId("level.south-01.lushu-yaogu"),
                "鹿蜀谣谷",
                "杻阳有兽名鹿蜀，其音如谣。谷名遭削后清谣化作惊啸，成群疾猿与山獐借回音掩护疾袭谷口祠堂。",
                startingGold: 350,
                startingLives: 20,
                paths: new[] { mapleRidge, echoValley },
                buildSites: new[]
                {
                    new NormalizedPoint(0.2320f, 0.4320f),
                    new NormalizedPoint(0.3780f, 0.4150f),
                    new NormalizedPoint(0.5380f, 0.4320f),
                    new NormalizedPoint(0.2720f, 0.5780f),
                    new NormalizedPoint(0.4250f, 0.5620f),
                    new NormalizedPoint(0.5750f, 0.5860f),
                    new NormalizedPoint(0.2850f, 0.7280f),
                    new NormalizedPoint(0.5950f, 0.7320f),
                    new NormalizedPoint(0.7880f, 0.6920f)
                },
                waves: new[]
                {
                    new WaveDefinition("一·惊谣初起", new[]
                    {
                        Spawn(EnemyArchetype.ShanZao, 0, 0), Spawn(EnemyArchetype.ShanZao, 15, 1),
                        Spawn(EnemyArchetype.ShanZao, 15, 0), Spawn(EnemyArchetype.MoKui, 15, 1),
                        Spawn(EnemyArchetype.ShanZao, 15, 0), Spawn(EnemyArchetype.MoKui, 15, 1),
                        Spawn(EnemyArchetype.ShanZao, 15, 0), Spawn(EnemyArchetype.ShanZao, 15, 1),
                        Spawn(EnemyArchetype.MoKui, 15, 0), Spawn(EnemyArchetype.ShanZao, 15, 1)
                    }, fixedSupply: 24),
                    new WaveDefinition("二·疾猿越岭", new[]
                    {
                        Spawn(EnemyArchetype.JiYuan, 0, 0), Spawn(EnemyArchetype.ShanZao, 14, 0),
                        Spawn(EnemyArchetype.JiYuan, 16, 1), Spawn(EnemyArchetype.ShanZao, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 16, 0), Spawn(EnemyArchetype.MoKui, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 16, 0), Spawn(EnemyArchetype.JiYuan, 16, 1),
                        Spawn(EnemyArchetype.ShanZao, 14, 0)
                    }, fixedSupply: 28),
                    new WaveDefinition("三·枫林鸦阵", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 0), Spawn(EnemyArchetype.MoYa, 16, 1),
                        Spawn(EnemyArchetype.JiYuan, 14, 0), Spawn(EnemyArchetype.MoYa, 16, 0),
                        Spawn(EnemyArchetype.ShanZao, 14, 1), Spawn(EnemyArchetype.MoYa, 16, 1),
                        Spawn(EnemyArchetype.MoYa, 16, 0), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 16, 1)
                    }, fixedSupply: 32),
                    new WaveDefinition("四·重岩压谷", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 20, 1),
                        Spawn(EnemyArchetype.MoKui, 12, 0), Spawn(EnemyArchetype.ShanZao, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 22, 0), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 22, 1), Spawn(EnemyArchetype.MoKui, 12, 0),
                        Spawn(EnemyArchetype.JiYuan, 14, 0)
                    }, fixedSupply: 36),
                    new WaveDefinition("五·回音奔潮", new[]
                    {
                        Spawn(EnemyArchetype.JiYuan, 0, 0), Spawn(EnemyArchetype.ShanZao, 8, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.ShanZao, 8, 1),
                        Spawn(EnemyArchetype.MoKui, 8, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.ShanZao, 8, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.ShanZao, 8, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0)
                    }, fixedSupply: 38),
                    new WaveDefinition("六·北重南羽", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 14, 0),
                        Spawn(EnemyArchetype.MoYa, 12, 1), Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 18, 0), Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.JiYuan, 12, 1), Spawn(EnemyArchetype.JiaXiao, 18, 0),
                        Spawn(EnemyArchetype.MoYa, 12, 1), Spawn(EnemyArchetype.MoYa, 12, 0),
                        Spawn(EnemyArchetype.JiYuan, 12, 1)
                    }, fixedSupply: 42),
                    new WaveDefinition("七·双谷齐啸", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 1), Spawn(EnemyArchetype.JiYuan, 10, 0),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.JiaXiao, 18, 1),
                        Spawn(EnemyArchetype.ShanZao, 8, 0), Spawn(EnemyArchetype.MoKui, 8, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.JiaXiao, 18, 0),
                        Spawn(EnemyArchetype.JiYuan, 10, 1), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 1), Spawn(EnemyArchetype.JiaXiao, 18, 1)
                    }, fixedSupply: 44),
                    new WaveDefinition("八·赤叶蔽空", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 18, 0), Spawn(EnemyArchetype.MoYa, 12, 0),
                        Spawn(EnemyArchetype.MoYa, 12, 1), Spawn(EnemyArchetype.JiaXiao, 18, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.MoYa, 12, 0),
                        Spawn(EnemyArchetype.MoYa, 12, 1), Spawn(EnemyArchetype.JiYuan, 10, 1)
                    }, fixedSupply: 48),
                    new WaveDefinition("九·踏涧裂石", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.ShanZao, 6, 0), Spawn(EnemyArchetype.MoKui, 6, 1),
                        Spawn(EnemyArchetype.ShanZao, 6, 0), Spawn(EnemyArchetype.MoKui, 6, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.JiaXiao, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 8, 0), Spawn(EnemyArchetype.JiYuan, 8, 1),
                        Spawn(EnemyArchetype.ShanZao, 6, 0), Spawn(EnemyArchetype.MoKui, 6, 1),
                        Spawn(EnemyArchetype.JiaXiao, 16, 0)
                    }, fixedSupply: 50),
                    new WaveDefinition("十·急风骤雨", new[]
                    {
                        Spawn(EnemyArchetype.JiYuan, 0, 0), Spawn(EnemyArchetype.JiYuan, 8, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.JiaXiao, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 8, 0), Spawn(EnemyArchetype.JiYuan, 8, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.ShanZao, 8, 1),
                        Spawn(EnemyArchetype.JiYuan, 8, 0), Spawn(EnemyArchetype.MoYa, 10, 1)
                    }, fixedSupply: 54),
                    new WaveDefinition("十一·清谣归谷", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.JiYuan, 8, 0),
                        Spawn(EnemyArchetype.JiYuan, 8, 1), Spawn(EnemyArchetype.JiaXiao, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 12, 0), Spawn(EnemyArchetype.ShanZao, 6, 0),
                        Spawn(EnemyArchetype.MoKui, 6, 1), Spawn(EnemyArchetype.ShanZao, 6, 0),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 1), Spawn(EnemyArchetype.JiYuan, 8, 0),
                        Spawn(EnemyArchetype.JiYuan, 8, 1)
                    }, fixedSupply: 58)
                },
                grid: LevelGrid.Continuous,
                backgroundResource: "Art/Battle/bg_lushu_yaogu_v1",
                tacticalHint: "北岭短促、南谷迂回；社兵驻守东侧双路交汇口，配合神机连弩或玄冥镇魂控住高速兽潮。",
                landmarks: landmarks);
        }

        /// <summary>Sixth battle: Qingqiu Three-Way Fork — 3 simultaneous incoming lanes converging on the eastern stone pass!</summary>
        public static PrototypeLevelDefinition CreateLevelSix()
        {
            var northFork = new PrototypePath(
                new ContentId("path.south-01.qingqiu-sancha.north"), "上路·古碑北岔",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.1750f),
                    new NormalizedPoint(0.0950f, 0.2150f),
                    new NormalizedPoint(0.1750f, 0.2750f),
                    new NormalizedPoint(0.2850f, 0.2820f),
                    new NormalizedPoint(0.3850f, 0.2450f),
                    new NormalizedPoint(0.4950f, 0.2320f),
                    new NormalizedPoint(0.6150f, 0.2580f),
                    new NormalizedPoint(0.7020f, 0.3250f),
                    new NormalizedPoint(0.7350f, 0.4350f),
                    new NormalizedPoint(0.7820f, 0.5150f),
                    new NormalizedPoint(0.8350f, 0.5020f),
                    new NormalizedPoint(0.8850f, 0.4620f)
                });

            var centerRoad = new PrototypePath(
                new ContentId("path.south-01.qingqiu-sancha.center"), "中路·驿台官道",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.5050f),
                    new NormalizedPoint(0.1150f, 0.5080f),
                    new NormalizedPoint(0.2250f, 0.5020f),
                    new NormalizedPoint(0.3250f, 0.5380f),
                    new NormalizedPoint(0.4350f, 0.5550f),
                    new NormalizedPoint(0.5450f, 0.5050f),
                    new NormalizedPoint(0.6550f, 0.5050f),
                    new NormalizedPoint(0.7350f, 0.5350f),
                    new NormalizedPoint(0.7820f, 0.5150f),
                    new NormalizedPoint(0.8350f, 0.5020f),
                    new NormalizedPoint(0.8850f, 0.4620f)
                });

            var southFork = new PrototypePath(
                new ContentId("path.south-01.qingqiu-sancha.south"), "下路·修竹南岔",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.8550f),
                    new NormalizedPoint(0.1050f, 0.8250f),
                    new NormalizedPoint(0.2050f, 0.7650f),
                    new NormalizedPoint(0.3250f, 0.7550f),
                    new NormalizedPoint(0.4450f, 0.7950f),
                    new NormalizedPoint(0.5650f, 0.8450f),
                    new NormalizedPoint(0.6750f, 0.8150f),
                    new NormalizedPoint(0.7480f, 0.7150f),
                    new NormalizedPoint(0.7850f, 0.5950f),
                    new NormalizedPoint(0.7820f, 0.5150f),
                    new NormalizedPoint(0.8350f, 0.5020f),
                    new NormalizedPoint(0.8850f, 0.4620f)
                });

            var landmarks = new[]
            {
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.sancha.stele"),
                    BattlefieldLandmarkKind.ZhaoyaoRuneStele,
                    "青丘指路古碑",
                    "启碑碎甲 · 60",
                    "耗60灵材唤醒三岔古碑：每9.5秒向北岔重甲敌军震落碎甲灵波（碎甲3.5秒并造成44灵伤）",
                    new NormalizedPoint(0.2920f, 0.1450f),
                    goldCost: 60,
                    cooldownTicks: 285,
                    isOneTimePermanent: true,
                    effectRadius: 0.26f,
                    effectPower: 44,
                    bonusGold: 0),
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.sancha.beacon"),
                    BattlefieldLandmarkKind.SignalBeacon,
                    "三岔望岳烽台",
                    "燃燧扩程 · 60",
                    "耗60灵材永续点燃：三岔全局防御塔射程+10%，即刻获25灵材守关军资",
                    new NormalizedPoint(0.3450f, 0.8480f),
                    goldCost: 60,
                    cooldownTicks: 0,
                    isOneTimePermanent: true,
                    effectRadius: 1.0f,
                    effectPower: 10,
                    bonusGold: 25)
            };

            return new PrototypeLevelDefinition(
                new ContentId("level.south-01.qingqiu-sancha"),
                "青丘三岔",
                "通往青丘神坛的三条古道于此交汇。路碑字迹被讹火烧毁，三路妖潮齐发，唯有居中策应方能守住关隘。",
                startingGold: 380,
                startingLives: 20,
                paths: new[] { northFork, centerRoad, southFork },
                buildSites: new[]
                {
                    new NormalizedPoint(0.2350f, 0.4180f),
                    new NormalizedPoint(0.3880f, 0.3920f),
                    new NormalizedPoint(0.5380f, 0.3480f),
                    new NormalizedPoint(0.6520f, 0.4380f),
                    new NormalizedPoint(0.2400f, 0.6480f),
                    new NormalizedPoint(0.3880f, 0.6120f),
                    new NormalizedPoint(0.5580f, 0.5860f),
                    new NormalizedPoint(0.6720f, 0.6780f),
                    new NormalizedPoint(0.5000f, 0.7320f)
                },
                waves: new[]
                {
                    new WaveDefinition("一·中道试锋", new[]
                    {
                        Spawn(EnemyArchetype.MoKui, 0, 1), Spawn(EnemyArchetype.ShanZao, 16, 1),
                        Spawn(EnemyArchetype.MoKui, 16, 1), Spawn(EnemyArchetype.ShanZao, 16, 1),
                        Spawn(EnemyArchetype.MoKui, 16, 1), Spawn(EnemyArchetype.ShanZao, 16, 1),
                        Spawn(EnemyArchetype.MoKui, 16, 1), Spawn(EnemyArchetype.ShanZao, 16, 1),
                        Spawn(EnemyArchetype.MoKui, 16, 1)
                    }, fixedSupply: 26),
                    new WaveDefinition("二·南北夹击", new[]
                    {
                        Spawn(EnemyArchetype.ShanZao, 0, 0), Spawn(EnemyArchetype.ShanZao, 14, 2),
                        Spawn(EnemyArchetype.MoKui, 14, 1), Spawn(EnemyArchetype.ShanZao, 14, 0),
                        Spawn(EnemyArchetype.ShanZao, 14, 2), Spawn(EnemyArchetype.JiYuan, 16, 1),
                        Spawn(EnemyArchetype.MoKui, 14, 0), Spawn(EnemyArchetype.MoKui, 14, 2),
                        Spawn(EnemyArchetype.JiYuan, 16, 1)
                    }, fixedSupply: 30),
                    new WaveDefinition("三·三岔齐动", new[]
                    {
                        Spawn(EnemyArchetype.JiYuan, 0, 0), Spawn(EnemyArchetype.MoKui, 12, 1),
                        Spawn(EnemyArchetype.JiYuan, 12, 2), Spawn(EnemyArchetype.ShanZao, 12, 0),
                        Spawn(EnemyArchetype.ShanZao, 12, 1), Spawn(EnemyArchetype.ShanZao, 12, 2),
                        Spawn(EnemyArchetype.JiYuan, 14, 1), Spawn(EnemyArchetype.MoKui, 12, 0),
                        Spawn(EnemyArchetype.MoKui, 12, 2), Spawn(EnemyArchetype.JiYuan, 14, 1)
                    }, fixedSupply: 34),
                    new WaveDefinition("四·古碑重甲", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 18, 1),
                        Spawn(EnemyArchetype.MoKui, 12, 2), Spawn(EnemyArchetype.ShanZao, 12, 2),
                        Spawn(EnemyArchetype.JiaXiao, 22, 0), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 22, 2), Spawn(EnemyArchetype.ShanZao, 12, 1)
                    }, fixedSupply: 38),
                    new WaveDefinition("五·三空掠羽", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 2), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 2), Spawn(EnemyArchetype.ShanZao, 12, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 1), Spawn(EnemyArchetype.MoYa, 14, 2)
                    }, fixedSupply: 42),
                    new WaveDefinition("六·中坚破阵", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 1), Spawn(EnemyArchetype.JiaXiao, 12, 1),
                        Spawn(EnemyArchetype.JiYuan, 12, 0), Spawn(EnemyArchetype.JiYuan, 12, 2),
                        Spawn(EnemyArchetype.JiaXiao, 18, 1), Spawn(EnemyArchetype.MoYa, 14, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 2), Spawn(EnemyArchetype.ShanZao, 10, 1),
                        Spawn(EnemyArchetype.ShanZao, 10, 1), Spawn(EnemyArchetype.JiaXiao, 18, 0),
                        Spawn(EnemyArchetype.JiaXiao, 18, 2)
                    }, fixedSupply: 46),
                    new WaveDefinition("七·竹径急潮", new[]
                    {
                        Spawn(EnemyArchetype.ShanZao, 0, 2), Spawn(EnemyArchetype.JiYuan, 8, 2),
                        Spawn(EnemyArchetype.ShanZao, 8, 1), Spawn(EnemyArchetype.JiYuan, 8, 0),
                        Spawn(EnemyArchetype.MoKui, 8, 1), Spawn(EnemyArchetype.MoKui, 8, 2),
                        Spawn(EnemyArchetype.JiaXiao, 16, 0), Spawn(EnemyArchetype.JiaXiao, 16, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 2), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.ShanZao, 8, 2),
                        Spawn(EnemyArchetype.JiYuan, 10, 1)
                    }, fixedSupply: 48),
                    new WaveDefinition("八·三路铁壁", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 10, 2), Spawn(EnemyArchetype.MoKui, 8, 1),
                        Spawn(EnemyArchetype.ShanZao, 8, 0), Spawn(EnemyArchetype.ShanZao, 8, 2),
                        Spawn(EnemyArchetype.JiaXiao, 16, 0), Spawn(EnemyArchetype.JiaXiao, 16, 1),
                        Spawn(EnemyArchetype.JiaXiao, 16, 2), Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.MoYa, 12, 0)
                    }, fixedSupply: 52),
                    new WaveDefinition("九·鸦云压境", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 2), Spawn(EnemyArchetype.JiaXiao, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 2), Spawn(EnemyArchetype.JiYuan, 10, 0),
                        Spawn(EnemyArchetype.JiYuan, 10, 2), Spawn(EnemyArchetype.JiaXiao, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 1), Spawn(EnemyArchetype.MoYa, 10, 0),
                        Spawn(EnemyArchetype.MoYa, 10, 2)
                    }, fixedSupply: 54),
                    new WaveDefinition("十·百兽争关", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 1), Spawn(EnemyArchetype.JiaXiao, 10, 0),
                        Spawn(EnemyArchetype.JiaXiao, 10, 2), Spawn(EnemyArchetype.JiYuan, 8, 1),
                        Spawn(EnemyArchetype.JiYuan, 8, 0), Spawn(EnemyArchetype.JiYuan, 8, 2),
                        Spawn(EnemyArchetype.ShanZao, 6, 1), Spawn(EnemyArchetype.MoKui, 6, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 2),
                        Spawn(EnemyArchetype.JiaXiao, 14, 1), Spawn(EnemyArchetype.JiaXiao, 14, 0),
                        Spawn(EnemyArchetype.JiYuan, 8, 2), Spawn(EnemyArchetype.MoYa, 10, 1)
                    }, fixedSupply: 58),
                    new WaveDefinition("十一·三岔归正", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 8, 1),
                        Spawn(EnemyArchetype.JiaXiao, 8, 2), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 2), Spawn(EnemyArchetype.JiYuan, 8, 0),
                        Spawn(EnemyArchetype.JiYuan, 8, 1), Spawn(EnemyArchetype.JiYuan, 8, 2),
                        Spawn(EnemyArchetype.JiaXiao, 12, 0), Spawn(EnemyArchetype.JiaXiao, 12, 2),
                        Spawn(EnemyArchetype.ShanZao, 6, 1), Spawn(EnemyArchetype.MoKui, 6, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 1), Spawn(EnemyArchetype.JiaXiao, 12, 1)
                    }, fixedSupply: 62)
                },
                grid: LevelGrid.Continuous,
                backgroundResource: "Art/Battle/bg_qingqiu_sancha_v1",
                tacticalHint: "三路汇一之险关！中轴双石基可兼顾三岔，东侧上下咽喉宜立重兵与破甲灵台锁死关门。",
                landmarks: landmarks);
        }

        /// <summary>Seventh battle (South Chapter Finale): Jiuwei Sanctuary — 12-wave showdown culminating in Boss 讹火九尾!</summary>
        public static PrototypeLevelDefinition CreateLevelSeven()
        {
            var northStair = new PrototypePath(
                new ContentId("path.south-01.jiuwei-guiqiu.north"), "上路·北阶云梯",
                new[]
                {
                    new NormalizedPoint(0.0000f, 0.1350f),
                    new NormalizedPoint(0.1050f, 0.1950f),
                    new NormalizedPoint(0.1950f, 0.2750f),
                    new NormalizedPoint(0.2650f, 0.3680f),
                    new NormalizedPoint(0.3650f, 0.4050f),
                    new NormalizedPoint(0.4780f, 0.4180f),
                    new NormalizedPoint(0.5560f, 0.4860f),
                    new NormalizedPoint(0.6280f, 0.5580f),
                    new NormalizedPoint(0.7380f, 0.5950f),
                    new NormalizedPoint(0.7850f, 0.5480f),
                    new NormalizedPoint(0.8220f, 0.4980f)
                });

            var southStair = new PrototypePath(
                new ContentId("path.south-01.jiuwei-guiqiu.south"), "下路·南阶石陛",
                new[]
                {
                    new NormalizedPoint(0.0550f, 0.9550f),
                    new NormalizedPoint(0.1550f, 0.8750f),
                    new NormalizedPoint(0.2420f, 0.7650f),
                    new NormalizedPoint(0.3120f, 0.6880f),
                    new NormalizedPoint(0.4250f, 0.6480f),
                    new NormalizedPoint(0.5480f, 0.6620f),
                    new NormalizedPoint(0.6580f, 0.6480f),
                    new NormalizedPoint(0.7380f, 0.5950f),
                    new NormalizedPoint(0.7850f, 0.5480f),
                    new NormalizedPoint(0.8220f, 0.4980f)
                });

            var landmarks = new[]
            {
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.guiqiu.bell"),
                    BattlefieldLandmarkKind.BellPavilion,
                    "归丘礼乐金钟",
                    "叩钟镇邪",
                    "免费触发（19秒冷却）：礼钟正音震荡神坛，震晕范围异兽并造成42点真伤",
                    new NormalizedPoint(0.4980f, 0.1850f),
                    goldCost: 0,
                    cooldownTicks: 570,
                    isOneTimePermanent: false,
                    effectRadius: 0.34f,
                    effectPower: 42,
                    bonusGold: 0),
                new BattlefieldLandmarkDefinition(
                    new ContentId("landmark.guiqiu.tree"),
                    BattlefieldLandmarkKind.MiguSacredTree,
                    "青丘瑞光神木",
                    "瑞叶赐灵",
                    "免费触发（20秒冷却）：神木金叶涤荡南陛，缓速45%、造成40灵伤并赐18灵材",
                    new NormalizedPoint(0.5380f, 0.7750f),
                    goldCost: 0,
                    cooldownTicks: 600,
                    isOneTimePermanent: false,
                    effectRadius: 0.28f,
                    effectPower: 40,
                    bonusGold: 18)
            };

            return new PrototypeLevelDefinition(
                new ContentId("level.south-01.jiuwei-guiqiu"),
                "九尾归丘",
                "南山卷尾圣坛已在眼前。失名怨墨凝于九尾瑞兽之身化作讹火，守住归丘金阙、以正名朱印涤尽宿墨，南山全卷方得圆满！",
                startingGold: 420,
                startingLives: 20,
                paths: new[] { northStair, southStair },
                buildSites: new[]
                {
                    new NormalizedPoint(0.3820f, 0.3150f),
                    new NormalizedPoint(0.2680f, 0.4650f),
                    new NormalizedPoint(0.4180f, 0.4820f),
                    new NormalizedPoint(0.2220f, 0.6180f),
                    new NormalizedPoint(0.5320f, 0.5820f),
                    new NormalizedPoint(0.6580f, 0.5050f),
                    new NormalizedPoint(0.4020f, 0.7320f),
                    new NormalizedPoint(0.6680f, 0.7220f)
                },
                waves: new[]
                {
                    new WaveDefinition("一·云阶墨涌", new[]
                    {
                        Spawn(EnemyArchetype.MoKui, 0, 0), Spawn(EnemyArchetype.ShanZao, 15, 1),
                        Spawn(EnemyArchetype.MoKui, 15, 0), Spawn(EnemyArchetype.ShanZao, 15, 1),
                        Spawn(EnemyArchetype.MoKui, 15, 0), Spawn(EnemyArchetype.ShanZao, 15, 1),
                        Spawn(EnemyArchetype.MoKui, 15, 0), Spawn(EnemyArchetype.ShanZao, 15, 1),
                        Spawn(EnemyArchetype.JiYuan, 16, 0), Spawn(EnemyArchetype.JiYuan, 16, 1)
                    }, fixedSupply: 28),
                    new WaveDefinition("二·石陛疾风", new[]
                    {
                        Spawn(EnemyArchetype.JiYuan, 0, 0), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.ShanZao, 12, 0), Spawn(EnemyArchetype.ShanZao, 12, 1),
                        Spawn(EnemyArchetype.JiYuan, 14, 0), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.MoKui, 12, 0), Spawn(EnemyArchetype.MoKui, 12, 1),
                        Spawn(EnemyArchetype.JiYuan, 14, 0), Spawn(EnemyArchetype.JiYuan, 14, 1)
                    }, fixedSupply: 32),
                    new WaveDefinition("三·玄甲登坛", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 18, 1),
                        Spawn(EnemyArchetype.MoKui, 12, 0), Spawn(EnemyArchetype.ShanZao, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 20, 0), Spawn(EnemyArchetype.JiaXiao, 20, 1),
                        Spawn(EnemyArchetype.JiYuan, 14, 0), Spawn(EnemyArchetype.JiYuan, 14, 1)
                    }, fixedSupply: 36),
                    new WaveDefinition("四·墨羽遮阙", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 20, 0), Spawn(EnemyArchetype.MoYa, 14, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 1), Spawn(EnemyArchetype.JiaXiao, 20, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.MoYa, 14, 1)
                    }, fixedSupply: 40),
                    new WaveDefinition("五·双阶合围", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 1), Spawn(EnemyArchetype.JiaXiao, 16, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.JiYuan, 10, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 18, 0), Spawn(EnemyArchetype.JiaXiao, 18, 1),
                        Spawn(EnemyArchetype.ShanZao, 10, 0), Spawn(EnemyArchetype.ShanZao, 10, 1)
                    }, fixedSupply: 44),
                    new WaveDefinition("六·讹火前驱", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 12, 0), Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.MoYa, 12, 0), Spawn(EnemyArchetype.ShanZao, 8, 1),
                        Spawn(EnemyArchetype.MoKui, 8, 0), Spawn(EnemyArchetype.ShanZao, 8, 1),
                        Spawn(EnemyArchetype.MoKui, 8, 0), Spawn(EnemyArchetype.JiaXiao, 16, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.JiYuan, 10, 1)
                    }, fixedSupply: 48),
                    new WaveDefinition("七·百猿冲阙", new[]
                    {
                        Spawn(EnemyArchetype.JiYuan, 0, 0), Spawn(EnemyArchetype.JiYuan, 8, 1),
                        Spawn(EnemyArchetype.JiYuan, 8, 0), Spawn(EnemyArchetype.JiYuan, 8, 1),
                        Spawn(EnemyArchetype.ShanZao, 8, 0), Spawn(EnemyArchetype.ShanZao, 8, 1),
                        Spawn(EnemyArchetype.MoYa, 12, 0), Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.JiYuan, 8, 0), Spawn(EnemyArchetype.JiYuan, 8, 1),
                        Spawn(EnemyArchetype.JiaXiao, 16, 0), Spawn(EnemyArchetype.JiaXiao, 16, 1),
                        Spawn(EnemyArchetype.JiYuan, 8, 0), Spawn(EnemyArchetype.JiYuan, 8, 1)
                    }, fixedSupply: 52),
                    new WaveDefinition("八·重岩铁阵", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 10, 0), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 12, 0), Spawn(EnemyArchetype.JiaXiao, 12, 1),
                        Spawn(EnemyArchetype.MoKui, 8, 0), Spawn(EnemyArchetype.MoKui, 8, 1),
                        Spawn(EnemyArchetype.MoYa, 12, 0), Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.JiaXiao, 14, 1)
                    }, fixedSupply: 56),
                    new WaveDefinition("九·暗羽焚云", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.JiaXiao, 14, 0), Spawn(EnemyArchetype.JiaXiao, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.JiYuan, 10, 0), Spawn(EnemyArchetype.JiYuan, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 12, 0), Spawn(EnemyArchetype.MoYa, 12, 1)
                    }, fixedSupply: 58),
                    new WaveDefinition("十·万兽奔坛", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.JiYuan, 8, 0), Spawn(EnemyArchetype.JiYuan, 8, 1),
                        Spawn(EnemyArchetype.ShanZao, 6, 0), Spawn(EnemyArchetype.MoKui, 6, 1),
                        Spawn(EnemyArchetype.ShanZao, 6, 0), Spawn(EnemyArchetype.MoKui, 6, 1),
                        Spawn(EnemyArchetype.JiaXiao, 12, 0), Spawn(EnemyArchetype.JiaXiao, 12, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.JiYuan, 8, 0), Spawn(EnemyArchetype.JiYuan, 8, 1),
                        Spawn(EnemyArchetype.JiaXiao, 12, 0), Spawn(EnemyArchetype.JiaXiao, 12, 1)
                    }, fixedSupply: 62),
                    new WaveDefinition("十一·狐火警世", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiaXiao, 8, 1),
                        Spawn(EnemyArchetype.JiaXiao, 10, 0), Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1),
                        Spawn(EnemyArchetype.JiYuan, 8, 0), Spawn(EnemyArchetype.JiYuan, 8, 1),
                        Spawn(EnemyArchetype.JiaXiao, 12, 0), Spawn(EnemyArchetype.JiaXiao, 12, 1),
                        Spawn(EnemyArchetype.MoYa, 10, 0), Spawn(EnemyArchetype.MoYa, 10, 1)
                    }, fixedSupply: 68),
                    new WaveDefinition("十二·九尾正名", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0),
                        Spawn(EnemyArchetype.JiaXiao, 10, 1),
                        Spawn(EnemyArchetype.MoYa, 12, 0),
                        Spawn(EnemyArchetype.MoYa, 12, 1),
                        Spawn(EnemyArchetype.JiuWei, 24, 0),
                        Spawn(EnemyArchetype.JiYuan, 24, 1),
                        Spawn(EnemyArchetype.ShanZao, 16, 0),
                        Spawn(EnemyArchetype.MoYa, 20, 1),
                        Spawn(EnemyArchetype.JiaXiao, 28, 1),
                        Spawn(EnemyArchetype.MoYa, 18, 0),
                        Spawn(EnemyArchetype.JiYuan, 18, 0)
                    }, fixedSupply: 80)
                },
                grid: LevelGrid.Continuous,
                backgroundResource: "Art/Battle/bg_jiuwei_guiqiu_v1",
                tacticalHint: "第十二波须在山门前击败讹火九尾。九尾越关即告失守。用灵术穿甲集火，留防空火力对付伴飞墨鸦。",
                landmarks: landmarks);
        }

        /// <summary>
        /// Creates the canonical default balance table used to bake
        /// <c>Resources/Content/Balance/balance.default.asset</c> and to seed headless unit tests.
        /// </summary>
        public static TowerSpecializationDefinition CreateDefaultSpecialization(
            TowerArchetype kind,
            TowerSpecializationBranch branch)
        {
            if (branch != TowerSpecializationBranch.BranchA && branch != TowerSpecializationBranch.BranchB)
            {
                throw new ArgumentOutOfRangeException(nameof(branch));
            }

            var isA = branch == TowerSpecializationBranch.BranchA;
            switch (kind)
            {
                case TowerArchetype.JiNu:
                    return isA
                        ? new TowerSpecializationDefinition(
                            TowerArchetype.JiNu, TowerSpecializationBranch.BranchA,
                            "神机连弩阁", "极速散射 · 缚足锁网",
                            specializationCost: 110,
                            damage: 34, range: 0.32f, cooldownTicks: 7, splashRadius: 0f, armorPiercing: 0.25f, slowMultiplier: 1f,
                            guardMaxHealth: 145, guardArmor: 5, guardRespawnDurationTicks: 90,
                            skillKind: TowerSpecializationSkillKind.NetSnare,
                            skillName: "天罗缚足",
                            skillSummary: "8秒冷却：抛射金丝天罗网，空地通捕并缓速70%",
                            skillCooldownTicks: 240, skillPower: 42, skillSecondaryPower: 0,
                            skillRadius: 0.085f, skillDurationTicks: 75, skillControlValue: 0.30f)
                        : new TowerSpecializationDefinition(
                            TowerArchetype.JiNu, TowerSpecializationBranch.BranchB,
                            "破云神臂楼", "超远狙杀 · 贯日斩重",
                            specializationCost: 120,
                            damage: 64, range: 0.38f, cooldownTicks: 15, splashRadius: 0f, armorPiercing: 0.55f, slowMultiplier: 1f,
                            guardMaxHealth: 145, guardArmor: 5, guardRespawnDurationTicks: 90,
                            skillKind: TowerSpecializationSkillKind.SunPiercerBolt,
                            skillName: "贯日神矢",
                            skillSummary: "9秒冷却：锁定最强异兽贯甲重击，残血斩杀并碎甲",
                            skillCooldownTicks: 270, skillPower: 145, skillSecondaryPower: 55,
                            skillRadius: 0.38f, skillDurationTicks: 90, skillControlValue: 0.45f);

                case TowerArchetype.SuiHuo:
                    return isA
                        ? new TowerSpecializationDefinition(
                            TowerArchetype.SuiHuo, TowerSpecializationBranch.BranchA,
                            "赤焰丹鼎台", "炼狱火海 · 持续灼烧",
                            specializationCost: 130,
                            damage: 86, range: 0.29f, cooldownTicks: 22, splashRadius: 0.240f, armorPiercing: 0f, slowMultiplier: 1f,
                            guardMaxHealth: 145, guardArmor: 5, guardRespawnDurationTicks: 90,
                            skillKind: TowerSpecializationSkillKind.BlazingMire,
                            skillName: "流火焚原",
                            skillSummary: "9秒冷却：倾泻丹鼎烈焰轰击群怪，持续真伤灼烧4秒",
                            skillCooldownTicks: 270, skillPower: 65, skillSecondaryPower: 9,
                            skillRadius: 0.220f, skillDurationTicks: 120, skillControlValue: 0.75f)
                        : new TowerSpecializationDefinition(
                            TowerArchetype.SuiHuo, TowerSpecializationBranch.BranchB,
                            "震天雷火铳", "破甲重炮 · 震地眩晕",
                            specializationCost: 135,
                            damage: 108, range: 0.30f, cooldownTicks: 26, splashRadius: 0.220f, armorPiercing: 0.35f, slowMultiplier: 1f,
                            guardMaxHealth: 145, guardArmor: 5, guardRespawnDurationTicks: 90,
                            skillKind: TowerSpecializationSkillKind.ThunderQuake,
                            skillName: "雷霆震地",
                            skillSummary: "10秒冷却：重炮轰塌山径，范围重创并震晕陆行异兽",
                            skillCooldownTicks: 300, skillPower: 96, skillSecondaryPower: 0,
                            skillRadius: 0.210f, skillDurationTicks: 48, skillControlValue: 0f);

                case TowerArchetype.SiLing:
                    return isA
                        ? new TowerSpecializationDefinition(
                            TowerArchetype.SiLing, TowerSpecializationBranch.BranchA,
                            "太虚破妄坛", "九霄雷链 · 群体碎甲",
                            specializationCost: 130,
                            damage: 74, range: 0.31f, cooldownTicks: 21, splashRadius: 0f, armorPiercing: 1f, slowMultiplier: 0.76f,
                            guardMaxHealth: 145, guardArmor: 5, guardRespawnDurationTicks: 90,
                            skillKind: TowerSpecializationSkillKind.ArcaneChain,
                            skillName: "九霄雷链",
                            skillSummary: "8秒冷却：灵雷弹射4名敌军，造成真伤并彻底碎甲4秒",
                            skillCooldownTicks: 240, skillPower: 78, skillSecondaryPower: 4,
                            skillRadius: 0.190f, skillDurationTicks: 120, skillControlValue: 1f)
                        : new TowerSpecializationDefinition(
                            TowerArchetype.SiLing, TowerSpecializationBranch.BranchB,
                            "玄冥镇魂阁", "寒魄凝滞 · 归墟退敌",
                            specializationCost: 125,
                            damage: 64, range: 0.32f, cooldownTicks: 19, splashRadius: 0f, armorPiercing: 1f, slowMultiplier: 0.65f,
                            guardMaxHealth: 145, guardArmor: 5, guardRespawnDurationTicks: 90,
                            skillKind: TowerSpecializationSkillKind.ChronoVortex,
                            skillName: "归墟回风",
                            skillSummary: "9.5秒冷却：张开归墟法印，将范围敌军卷退回山道上游",
                            skillCooldownTicks: 285, skillPower: 56, skillSecondaryPower: 0,
                            skillRadius: 0.160f, skillDurationTicks: 75, skillControlValue: 0.085f);

                case TowerArchetype.SheBing:
                    return isA
                        ? new TowerSpecializationDefinition(
                            TowerArchetype.SheBing, TowerSpecializationBranch.BranchA,
                            "虎贲镇岳府", "玄甲重卫 · 金钟回春",
                            specializationCost: 115,
                            damage: 24, range: 0.25f, cooldownTicks: 18, splashRadius: 0.060f, armorPiercing: 0.30f, slowMultiplier: 0.45f,
                            guardMaxHealth: 235, guardArmor: 10, guardRespawnDurationTicks: 72,
                            skillKind: TowerSpecializationSkillKind.AegiswardDrum,
                            skillName: "镇岳金钟",
                            skillSummary: "8秒冷却：擂鼓回血+85、护甲+6，并震伤接战群敌",
                            skillCooldownTicks: 240, skillPower: 85, skillSecondaryPower: 38,
                            skillRadius: 0.095f, skillDurationTicks: 120, skillControlValue: 6f)
                        : new TowerSpecializationDefinition(
                            TowerArchetype.SheBing, TowerSpecializationBranch.BranchB,
                            "飞羽游弈营", "迅捷游侠 · 对空飞戟",
                            specializationCost: 115,
                            damage: 32, range: 0.28f, cooldownTicks: 14, splashRadius: 0.055f, armorPiercing: 0.55f, slowMultiplier: 0.45f,
                            guardMaxHealth: 175, guardArmor: 6, guardRespawnDurationTicks: 54,
                            skillKind: TowerSpecializationSkillKind.FalconJavelinVolley,
                            skillName: "惊鸿裂甲戟",
                            skillSummary: "6.5秒冷却：全队齐射破甲飞戟，可远程猎杀空中墨鸦",
                            skillCooldownTicks: 195, skillPower: 58, skillSecondaryPower: 3,
                            skillRadius: 0.270f, skillDurationTicks: 90, skillControlValue: 1f);

                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static BalanceTable CreateDefaultBalanceTable()
        {
            var towers = new[]
            {
                new TowerBalanceEntry(
                    new TowerDefinition(TowerArchetype.JiNu, "机弩台", 80, 0.26f, 14, 12, 0f, 0.10f, 1f),
                    new[]
                    {
                        new TowerLevelStats(1, 14, 0.26f, 12, 0f, 0.10f, 1f, 45),
                        new TowerLevelStats(2, 21, 0.28f, 11, 0f, 0.15f, 1f, 70),
                        new TowerLevelStats(3, 30, 0.30f, 10, 0f, 0.20f, 1f, 0)
                    },
                    CreateDefaultSpecialization(TowerArchetype.JiNu, TowerSpecializationBranch.BranchA),
                    CreateDefaultSpecialization(TowerArchetype.JiNu, TowerSpecializationBranch.BranchB)),
                new TowerBalanceEntry(
                    new TowerDefinition(TowerArchetype.SuiHuo, "燧火台", 100, 0.23f, 34, 26, 0.160f, 0f, 1f),
                    new[]
                    {
                        new TowerLevelStats(1, 34, 0.23f, 26, 0.160f, 0f, 1f, 55),
                        new TowerLevelStats(2, 50, 0.25f, 25, 0.185f, 0f, 1f, 90),
                        new TowerLevelStats(3, 70, 0.27f, 24, 0.210f, 0f, 1f, 0)
                    },
                    CreateDefaultSpecialization(TowerArchetype.SuiHuo, TowerSpecializationBranch.BranchA),
                    CreateDefaultSpecialization(TowerArchetype.SuiHuo, TowerSpecializationBranch.BranchB)),
                new TowerBalanceEntry(
                    new TowerDefinition(TowerArchetype.SiLing, "司灵台", 110, 0.24f, 26, 27, 0f, 1f, 0.82f),
                    new[]
                    {
                        new TowerLevelStats(1, 26, 0.24f, 27, 0f, 1f, 0.82f, 60),
                        new TowerLevelStats(2, 40, 0.26f, 25, 0f, 1f, 0.80f, 95),
                        new TowerLevelStats(3, 56, 0.28f, 23, 0f, 1f, 0.78f, 0)
                    },
                    CreateDefaultSpecialization(TowerArchetype.SiLing, TowerSpecializationBranch.BranchA),
                    CreateDefaultSpecialization(TowerArchetype.SiLing, TowerSpecializationBranch.BranchB)),
                new TowerBalanceEntry(
                    new TowerDefinition(TowerArchetype.SheBing, "社兵营", 70, 0.20f, 8, 20, 0.035f, 0.15f, 0.55f),
                    new[]
                    {
                        new TowerLevelStats(1, 8, 0.20f, 20, 0.035f, 0.15f, 0.55f, 40),
                        new TowerLevelStats(2, 13, 0.22f, 19, 0.045f, 0.20f, 0.50f, 65),
                        new TowerLevelStats(3, 19, 0.24f, 18, 0.055f, 0.25f, 0.45f, 0)
                    },
                    CreateDefaultSpecialization(TowerArchetype.SheBing, TowerSpecializationBranch.BranchA),
                    CreateDefaultSpecialization(TowerArchetype.SheBing, TowerSpecializationBranch.BranchB))
            };

            var guardTiers = new[]
            {
                new GuardLevelStats(1, 70, 0, 120),
                new GuardLevelStats(2, 105, 2, 105),
                new GuardLevelStats(3, 145, 5, 90)
            };

            var enemies = new[]
            {
                new EnemyDefinition(EnemyArchetype.MoKui, "墨傀", 55, 0.0028f, 0, 9, 1, 5),
                new EnemyDefinition(EnemyArchetype.JiYuan, "疾猿", 70, 0.0048f, 4, 14, 1, 5),
                new EnemyDefinition(EnemyArchetype.JiaXiao, "甲魈", 300, 0.00195f, 40, 32, 3, 12),
                new EnemyDefinition(EnemyArchetype.ShanZao, "山獐", 60, 0.00335f, 0, 8, 1, 5),
                new EnemyDefinition(EnemyArchetype.MoYa, "墨鸦", 40, 0.0042f, 0, 9, 1, 5),
                new EnemyDefinition(EnemyArchetype.JiuWei, "讹火九尾", 1750, 0.00142f, 26, 180, 10, 20)
            };

            return new BalanceTable(
                new ContentId("balance.default"),
                "南山默认数值表",
                towers,
                guardTiers,
                enemies,
                sellRefundRatio: 0.70f,
                earlyWaveMinBonus: 4,
                earlyWaveMaxBonus: 18,
                earlyWavePerEnemyBonus: 2);
        }

        /// <summary>
        /// First-chapter catalogue for the campaign map. The first two nodes are playable
        /// in this build; the rest are previews that must never fabricate empty
        /// paths or fake waves.
        /// </summary>
        public static CampaignChapterDefinition CreateSouthChapterCatalog()
        {
            return new CampaignChapterDefinition(
                new ContentId("chapter.south-01"),
                "第一章 · 南山",
                "青丘失字",
                new[]
                {
                    // Anchor positions are the hand-drawn landmarks on the painted map:
                    // the gateway, grassy slope, ancient tree, mountain water gap, valley,
                    // three-way fork and the misty pavilion hill.
                    new CampaignNodeDefinition(new ContentId("level.south-01.juanjiao-yi"), "卷角驿",
                        new NormalizedPoint(0.224f, 0.785f), order: 1, isPlayable: true),
                    new CampaignNodeDefinition(new ContentId("level.south-01.zhaoyao-caopo"), "招摇草坡",
                        new NormalizedPoint(0.218f, 0.455f), order: 2, isPlayable: true),
                    new CampaignNodeDefinition(new ContentId("level.south-01.migu-lin"), "迷榖林",
                        new NormalizedPoint(0.463f, 0.595f), order: 3, isPlayable: true),
                    new CampaignNodeDefinition(new ContentId("level.south-01.niuyang-shuikou"), "杻阳水口",
                        new NormalizedPoint(0.553f, 0.348f), order: 4, isPlayable: true),
                    new CampaignNodeDefinition(new ContentId("level.south-01.lushu-yaogu"), "鹿蜀谣谷",
                        new NormalizedPoint(0.708f, 0.768f), order: 5, isPlayable: true),
                    new CampaignNodeDefinition(new ContentId("level.south-01.qingqiu-sancha"), "青丘三岔",
                        new NormalizedPoint(0.768f, 0.502f), order: 6, isPlayable: true),
                    new CampaignNodeDefinition(new ContentId("level.south-01.jiuwei-guiqiu"), "九尾归丘",
                        new NormalizedPoint(0.824f, 0.192f), order: 7, isPlayable: true)
                });
        }

        /// <summary>
        /// Returns the authored battle for a level id, or false when the current build
        /// offers no playable content for it. Player unlock state is checked by the flow.
        /// </summary>
        public static bool TryCreateLevel(ContentId levelId, out PrototypeLevelDefinition level)
        {
            if (levelId == new ContentId("level.south-01.juanjiao-yi"))
            {
                level = CreateLevelOne();
                return true;
            }

            if (levelId == new ContentId("level.south-01.zhaoyao-caopo"))
            {
                level = CreateLevelTwo();
                return true;
            }

            if (levelId == new ContentId("level.south-01.migu-lin"))
            {
                level = CreateLevelThree();
                return true;
            }

            if (levelId == new ContentId("level.south-01.niuyang-shuikou"))
            {
                level = CreateLevelFour();
                return true;
            }

            if (levelId == new ContentId("level.south-01.lushu-yaogu"))
            {
                level = CreateLevelFive();
                return true;
            }

            if (levelId == new ContentId("level.south-01.qingqiu-sancha"))
            {
                level = CreateLevelSix();
                return true;
            }

            if (levelId == new ContentId("level.south-01.jiuwei-guiqiu"))
            {
                level = CreateLevelSeven();
                return true;
            }

            level = null;
            return false;
        }

        public static string GetCampaignLevelTitle(ContentId levelId)
        {
            foreach (var node in CreateSouthChapterCatalog().Nodes)
            {
                if (node.LevelId == levelId)
                    return $"第{node.Order}关 · {node.DisplayName}";
            }
            return levelId.Value;
        }

        public static TowerDefinition GetTowerDefinition(TowerArchetype kind) =>
            DefaultBalance.GetTowerDefinition(kind);

        /// <summary>
        /// The three-tier linear upgrade curve for one tower role. Level one must always
        /// mirror <see cref="GetTowerDefinition"/> so UI and role tests stay consistent;
        /// the contract is enforced by an EditMode test.
        /// </summary>
        public static TowerLevelStats GetTowerStats(TowerArchetype kind, int level) =>
            DefaultBalance.GetTowerStats(kind, level);

        public static TowerSpecializationDefinition GetTowerSpecialization(TowerArchetype kind, TowerSpecializationBranch branch) =>
            DefaultBalance.GetTowerSpecialization(kind, branch);

        public static GuardLevelStats GetGuardStats(int level) =>
            DefaultBalance.GetGuardStats(level);

        public static EnemyDefinition GetEnemyDefinition(EnemyArchetype kind) =>
            DefaultBalance.GetEnemyDefinition(kind);

        private static EnemySpawnDefinition[] Repeated(EnemyArchetype kind, int count, int intervalTicks, int pathIndex = 0)
        {
            var spawns = new EnemySpawnDefinition[count];
            for (var index = 0; index < spawns.Length; index++)
            {
                spawns[index] = Spawn(kind, index == 0 ? 0 : intervalTicks, pathIndex);
            }

            return spawns;
        }

        private static EnemySpawnDefinition Spawn(EnemyArchetype kind, int delayTicks, int pathIndex = 0) =>
            new EnemySpawnDefinition(kind, delayTicks, pathIndex);
    }
}
