using System;

namespace ShanhaiTD.Content
{
    /// <summary>Authored data for the first playable tower-defense slice.</summary>
    public static class PrototypeContent
    {
        public static PrototypeLevelDefinition CreateLevelOne()
        {
            // 主路（南线）：山道中段，大部分波次走此路。
            var mainPath = new PrototypePath(
                new ContentId("path.south-01.juanjiao-yi.main"),
                "山道南线",
                new[]
                {
                    new NormalizedPoint(0.02f, 0.72f),
                    new NormalizedPoint(0.12f, 0.70f),
                    new NormalizedPoint(0.20f, 0.56f),
                    new NormalizedPoint(0.29f, 0.34f),
                    new NormalizedPoint(0.41f, 0.31f),
                    new NormalizedPoint(0.50f, 0.49f),
                    new NormalizedPoint(0.58f, 0.72f),
                    new NormalizedPoint(0.70f, 0.74f),
                    new NormalizedPoint(0.78f, 0.58f),
                    new NormalizedPoint(0.77f, 0.36f),
                    new NormalizedPoint(0.88f, 0.27f),
                    new NormalizedPoint(0.98f, 0.32f)
                });

            // 副路（北线）：绕过山腰，从中段汇入主路；部分波次从两条路同时进卷。
            var sidePath = new PrototypePath(
                new ContentId("path.south-01.juanjiao-yi.side"),
                "山径北线",
                new[]
                {
                    new NormalizedPoint(0.02f, 0.90f),
                    new NormalizedPoint(0.18f, 0.88f),
                    new NormalizedPoint(0.32f, 0.92f),
                    new NormalizedPoint(0.48f, 0.90f),
                    new NormalizedPoint(0.60f, 0.88f),
                    new NormalizedPoint(0.72f, 0.86f),
                    new NormalizedPoint(0.82f, 0.66f),
                    new NormalizedPoint(0.80f, 0.44f),
                    new NormalizedPoint(0.88f, 0.27f),
                    new NormalizedPoint(0.98f, 0.32f)
                });

            return new PrototypeLevelDefinition(
                new ContentId("level.south-01.juanjiao-yi"),
                "卷角驿",
                "卷上此处一片空白，驿道旁却炊烟未绝。先守住残卷，再查明是谁抹去了村名。",
                startingGold: 300,
                startingLives: 20,
                paths: new[] { mainPath, sidePath },
                buildSites: new[]
                {
                    // 主线与副线交汇的山口。
                    new NormalizedPoint(0.15f, 0.49f),
                    new NormalizedPoint(0.28f, 0.18f),
                    new NormalizedPoint(0.42f, 0.57f),
                    // 副线北段沿岸。
                    new NormalizedPoint(0.26f, 0.78f),
                    new NormalizedPoint(0.46f, 0.76f),
                    new NormalizedPoint(0.66f, 0.74f),
                    // 主线后半段与汇合点。
                    new NormalizedPoint(0.57f, 0.88f),
                    new NormalizedPoint(0.68f, 0.47f),
                    new NormalizedPoint(0.86f, 0.16f),
                    // 出口前的收口。
                    new NormalizedPoint(0.76f, 0.60f)
                },
                waves: new[]
                {
                    // 教学：墨傀数量与行进节奏，训练第一座塔与开波。
                    new WaveDefinition(
                        "一·墨影试路",
                        Repeated(EnemyArchetype.MoKui, count: 10, intervalTicks: 20),
                        fixedSupply: 18),
                    // 验证：普通山獐与墨傀混编，检验已有塔的压制。
                    new WaveDefinition(
                        "二·山獐踏径",
                        new[]
                        {
                            Spawn(EnemyArchetype.ShanZao, 0),
                            Spawn(EnemyArchetype.MoKui, 12),
                            Spawn(EnemyArchetype.ShanZao, 12),
                            Spawn(EnemyArchetype.MoKui, 12),
                            Spawn(EnemyArchetype.ShanZao, 12),
                            Spawn(EnemyArchetype.MoKui, 12),
                            Spawn(EnemyArchetype.ShanZao, 16),
                            Spawn(EnemyArchetype.MoKui, 14),
                            Spawn(EnemyArchetype.ShanZao, 16)
                        },
                        fixedSupply: 22),
                    // 组合：疾猿穿插，考验射程与拦截的取舍。
                    new WaveDefinition(
                        "三·疾猿穿驿",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiYuan, 0),
                            Spawn(EnemyArchetype.MoKui, 18),
                            Spawn(EnemyArchetype.JiYuan, 18),
                            Spawn(EnemyArchetype.MoKui, 16),
                            Spawn(EnemyArchetype.ShanZao, 14),
                            Spawn(EnemyArchetype.JiYuan, 16),
                            Spawn(EnemyArchetype.MoKui, 14),
                            Spawn(EnemyArchetype.JiYuan, 16),
                            Spawn(EnemyArchetype.ShanZao, 14),
                            Spawn(EnemyArchetype.JiYuan, 18)
                        },
                        fixedSupply: 26),
                    // 组合：甲魈登场，物理火力开始刮痧，考验升级与破甲。
                    new WaveDefinition(
                        "四·甲魈压阵",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0),
                            Spawn(EnemyArchetype.MoKui, 20),
                            Spawn(EnemyArchetype.MoKui, 14),
                            Spawn(EnemyArchetype.JiaXiao, 30),
                            Spawn(EnemyArchetype.JiYuan, 16),
                            Spawn(EnemyArchetype.JiYuan, 16),
                            Spawn(EnemyArchetype.JiaXiao, 32),
                            Spawn(EnemyArchetype.ShanZao, 16),
                            Spawn(EnemyArchetype.ShanZao, 16)
                        },
                        fixedSupply: 30),
                    // 新机制：墨鸦飞掠，考验对空判断与火力分配；墨鸦分走南北两线。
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
                    // 组合验证：重甲与飞行混合，迫使阵型兼顾两类目标。
                    new WaveDefinition(
                        "六·甲羽合围",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0),
                            Spawn(EnemyArchetype.MoYa, 16),
                            Spawn(EnemyArchetype.MoYa, 16),
                            Spawn(EnemyArchetype.JiaXiao, 34),
                            Spawn(EnemyArchetype.MoKui, 16),
                            Spawn(EnemyArchetype.MoYa, 18),
                            Spawn(EnemyArchetype.JiYuan, 18),
                            Spawn(EnemyArchetype.JiaXiao, 36),
                            Spawn(EnemyArchetype.MoYa, 16),
                            Spawn(EnemyArchetype.ShanZao, 14)
                        },
                        fixedSupply: 34),
                    // 扭转：快攻压制，间隔收紧，两条路同时入卷。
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
                    // 压力组合：甲魈 + 密集，考验范围火力与单体重甲的处理。
                    new WaveDefinition(
                        "八·重甲合围",
                        new[]
                        {
                            Spawn(EnemyArchetype.JiaXiao, 0),
                            Spawn(EnemyArchetype.MoKui, 14),
                            Spawn(EnemyArchetype.MoKui, 14),
                            Spawn(EnemyArchetype.MoKui, 14),
                            Spawn(EnemyArchetype.JiaXiao, 36),
                            Spawn(EnemyArchetype.ShanZao, 12),
                            Spawn(EnemyArchetype.ShanZao, 12),
                            Spawn(EnemyArchetype.JiaXiao, 36),
                            Spawn(EnemyArchetype.MoKui, 12),
                            Spawn(EnemyArchetype.MoKui, 12),
                            Spawn(EnemyArchetype.JiYuan, 16),
                            Spawn(EnemyArchetype.MoKui, 12)
                        },
                        fixedSupply: 42),
                    // 全面混合：四类敌人同场，南北两线交替入卷，检验防线闭环。
                    new WaveDefinition(
                        "九·四路同卷",
                        new[]
                        {
                            Spawn(EnemyArchetype.MoYa, 0, 0),
                            Spawn(EnemyArchetype.MoKui, 12, 1),
                            Spawn(EnemyArchetype.JiYuan, 12, 0),
                            Spawn(EnemyArchetype.MoYa, 16, 1),
                            Spawn(EnemyArchetype.ShanZao, 12, 0),
                            Spawn(EnemyArchetype.MoKui, 12, 1),
                            Spawn(EnemyArchetype.JiaXiao, 26, 0),
                            Spawn(EnemyArchetype.MoYa, 16, 1),
                            Spawn(EnemyArchetype.JiYuan, 14, 0),
                            Spawn(EnemyArchetype.ShanZao, 12, 1),
                            Spawn(EnemyArchetype.MoKui, 12, 0),
                            Spawn(EnemyArchetype.JiaXiao, 30, 1),
                            Spawn(EnemyArchetype.MoYa, 16, 0),
                            Spawn(EnemyArchetype.JiYuan, 14, 1),
                            Spawn(EnemyArchetype.MoKui, 12, 0)
                        },
                        fixedSupply: 46),
                    // 考试：最终波次整合全部机制，任何单一塔职都无法独自守住。
                    new WaveDefinition(
                        "十·残卷终试",
                        new[]
                        {
                            Spawn(EnemyArchetype.MoKui, 0, 0),
                            Spawn(EnemyArchetype.MoKui, 12, 1),
                            Spawn(EnemyArchetype.JiaXiao, 14, 0),
                            Spawn(EnemyArchetype.MoKui, 12, 1),
                            Spawn(EnemyArchetype.MoYa, 16, 0),
                            Spawn(EnemyArchetype.ShanZao, 12, 1),
                            Spawn(EnemyArchetype.JiYuan, 12, 0),
                            Spawn(EnemyArchetype.MoYa, 16, 1),
                            Spawn(EnemyArchetype.MoKui, 10, 0),
                            Spawn(EnemyArchetype.JiaXiao, 24, 1),
                            Spawn(EnemyArchetype.MoYa, 14, 0),
                            Spawn(EnemyArchetype.JiYuan, 12, 1),
                            Spawn(EnemyArchetype.ShanZao, 10, 0),
                            Spawn(EnemyArchetype.MoKui, 10, 1),
                            Spawn(EnemyArchetype.MoYa, 14, 0),
                            Spawn(EnemyArchetype.JiaXiao, 26, 1),
                            Spawn(EnemyArchetype.JiYuan, 12, 0),
                            Spawn(EnemyArchetype.MoKui, 10, 1),
                            Spawn(EnemyArchetype.MoYa, 14, 0),
                            Spawn(EnemyArchetype.JiYuan, 12, 1)
                        },
                        fixedSupply: 50)
                });
        }

        /// <summary>
        /// First-chapter catalogue for the campaign map. Only the first node is playable
        /// in this build; the rest are locked previews that must never fabricate empty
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
                    new CampaignNodeDefinition(new ContentId("level.south-01.juanjiao-yi"), "卷角驿",
                        new NormalizedPoint(0.10f, 0.66f), order: 1, isPlayable: true),
                    new CampaignNodeDefinition(new ContentId("level.south-01.zhaoyao-caopo"), "招摇草坡",
                        new NormalizedPoint(0.30f, 0.66f), order: 2, isPlayable: false),
                    new CampaignNodeDefinition(new ContentId("level.south-01.migu-lin"), "迷榖林",
                        new NormalizedPoint(0.50f, 0.66f), order: 3, isPlayable: false),
                    new CampaignNodeDefinition(new ContentId("level.south-01.niuyang-shuikou"), "杻阳水口",
                        new NormalizedPoint(0.40f, 0.42f), order: 4, isPlayable: false),
                    new CampaignNodeDefinition(new ContentId("level.south-01.lushu-yaogu"), "鹿蜀谣谷",
                        new NormalizedPoint(0.60f, 0.42f), order: 5, isPlayable: false),
                    new CampaignNodeDefinition(new ContentId("level.south-01.qingqiu-sancha"), "青丘三岔",
                        new NormalizedPoint(0.74f, 0.28f), order: 6, isPlayable: false),
                    new CampaignNodeDefinition(new ContentId("level.south-01.jiuwei-guiqiu"), "九尾归丘",
                        new NormalizedPoint(0.90f, 0.28f), order: 7, isPlayable: false)
                });
        }

        /// <summary>
        /// Returns the authored battle for a level id, or false when the current build
        /// offers no playable content for it. Locked catalogue nodes always fail here.
        /// </summary>
        public static bool TryCreateLevel(ContentId levelId, out PrototypeLevelDefinition level)
        {
            if (levelId == new ContentId("level.south-01.juanjiao-yi"))
            {
                level = CreateLevelOne();
                return true;
            }

            level = null;
            return false;
        }

        public static TowerDefinition GetTowerDefinition(TowerArchetype kind)
        {
            switch (kind)
            {
                case TowerArchetype.JiNu:
                    return new TowerDefinition(kind, "机弩台", 80, 0.26f, 14, 12, 0f, 0.10f, 1f);
                case TowerArchetype.SuiHuo:
                    return new TowerDefinition(kind, "燧火台", 100, 0.23f, 34, 30, 0.120f, 0f, 1f);
                case TowerArchetype.SiLing:
                    return new TowerDefinition(kind, "司灵台", 110, 0.24f, 26, 27, 0f, 1f, 0.82f);
                case TowerArchetype.SheBing:
                    return new TowerDefinition(kind, "社兵营", 70, 0.20f, 8, 20, 0.035f, 0.15f, 0.55f);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>
        /// The three-tier linear upgrade curve for one tower role. Level one must always
        /// mirror <see cref="GetTowerDefinition"/> so UI and role tests stay consistent;
        /// the contract is enforced by an EditMode test.
        /// </summary>
        public static TowerLevelStats GetTowerStats(TowerArchetype kind, int level)
        {
            switch (kind)
            {
                case TowerArchetype.JiNu:
                    switch (level)
                    {
                        case 1: return new TowerLevelStats(1, 14, 0.26f, 12, 0f, 0.10f, 1f, 45);
                        case 2: return new TowerLevelStats(2, 21, 0.28f, 11, 0f, 0.15f, 1f, 70);
                        case 3: return new TowerLevelStats(3, 30, 0.30f, 10, 0f, 0.20f, 1f, 0);
                        default: throw new ArgumentOutOfRangeException(nameof(level));
                    }
                case TowerArchetype.SuiHuo:
                    switch (level)
                    {
                        case 1: return new TowerLevelStats(1, 34, 0.23f, 30, 0.120f, 0f, 1f, 55);
                        case 2: return new TowerLevelStats(2, 50, 0.25f, 28, 0.140f, 0f, 1f, 90);
                        case 3: return new TowerLevelStats(3, 70, 0.27f, 26, 0.160f, 0f, 1f, 0);
                        default: throw new ArgumentOutOfRangeException(nameof(level));
                    }
                case TowerArchetype.SiLing:
                    switch (level)
                    {
                        case 1: return new TowerLevelStats(1, 26, 0.24f, 27, 0f, 1f, 0.82f, 60);
                        case 2: return new TowerLevelStats(2, 40, 0.26f, 25, 0f, 1f, 0.80f, 95);
                        case 3: return new TowerLevelStats(3, 56, 0.28f, 23, 0f, 1f, 0.78f, 0);
                        default: throw new ArgumentOutOfRangeException(nameof(level));
                    }
                case TowerArchetype.SheBing:
                    switch (level)
                    {
                        case 1: return new TowerLevelStats(1, 8, 0.20f, 20, 0.035f, 0.15f, 0.55f, 40);
                        case 2: return new TowerLevelStats(2, 13, 0.22f, 19, 0.045f, 0.20f, 0.50f, 65);
                        case 3: return new TowerLevelStats(3, 19, 0.24f, 18, 0.055f, 0.25f, 0.45f, 0);
                        default: throw new ArgumentOutOfRangeException(nameof(level));
                    }
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static EnemyDefinition GetEnemyDefinition(EnemyArchetype kind)
        {
            switch (kind)
            {
                case EnemyArchetype.MoKui:
                    return new EnemyDefinition(kind, "墨傀", 55, 0.0032f, 0, 9, 1);
                case EnemyArchetype.JiYuan:
                    return new EnemyDefinition(kind, "疾猿", 70, 0.0055f, 4, 14, 1);
                case EnemyArchetype.JiaXiao:
                    return new EnemyDefinition(kind, "甲魈", 300, 0.0022f, 40, 32, 3);
                case EnemyArchetype.ShanZao:
                    return new EnemyDefinition(kind, "山獐", 60, 0.0038f, 0, 8, 1);
                case EnemyArchetype.MoYa:
                    return new EnemyDefinition(kind, "墨鸦", 40, 0.0048f, 0, 9, 1);
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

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
