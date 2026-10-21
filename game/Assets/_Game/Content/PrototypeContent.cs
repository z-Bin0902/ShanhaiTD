using System;

namespace ShanhaiTD.Content
{
    /// <summary>Authored battles and the South chapter catalogue.</summary>
    public static class PrototypeContent
    {
        public static PrototypeLevelDefinition CreateLevelOne()
        {
            // 主路（南线）：由溪桥入卷，沿水岸绕行后在山门前与北线汇合。
            // 所有点位按 bg_juanjiao_v2 画中道路采样；终点即山门拱门，妖物到门即漏。
            var mainPath = new PrototypePath(
                new ContentId("path.south-01.juanjiao-yi.main"),
                "山道南线",
                new[]
                {
                    new NormalizedPoint(0.00f, 0.820f),
                    new NormalizedPoint(0.07f, 0.825f),
                    new NormalizedPoint(0.14f, 0.800f),
                    new NormalizedPoint(0.21f, 0.770f),
                    new NormalizedPoint(0.27f, 0.720f),
                    new NormalizedPoint(0.34f, 0.690f),
                    new NormalizedPoint(0.42f, 0.675f),
                    new NormalizedPoint(0.50f, 0.690f),
                    new NormalizedPoint(0.56f, 0.705f),
                    new NormalizedPoint(0.61f, 0.66f),
                    new NormalizedPoint(0.65f, 0.600f),
                    new NormalizedPoint(0.69f, 0.570f),
                    new NormalizedPoint(0.73f, 0.540f),
                    new NormalizedPoint(0.79f, 0.560f),
                    new NormalizedPoint(0.85f, 0.510f),
                    new NormalizedPoint(0.89f, 0.445f)
                });

            // 副路（北线）：沿画中上路的山墙与竹林绕行，中央岩台下坡后与南线共用尾段。
            var sidePath = new PrototypePath(
                new ContentId("path.south-01.juanjiao-yi.side"),
                "山径北线",
                new[]
                {
                    new NormalizedPoint(0.00f, 0.215f),
                    new NormalizedPoint(0.06f, 0.235f),
                    new NormalizedPoint(0.12f, 0.300f),
                    new NormalizedPoint(0.18f, 0.360f),
                    new NormalizedPoint(0.24f, 0.340f),
                    new NormalizedPoint(0.29f, 0.265f),
                    new NormalizedPoint(0.34f, 0.235f),
                    new NormalizedPoint(0.40f, 0.255f),
                    new NormalizedPoint(0.45f, 0.300f),
                    new NormalizedPoint(0.49f, 0.355f),
                    new NormalizedPoint(0.52f, 0.390f),
                    new NormalizedPoint(0.55f, 0.430f),
                    new NormalizedPoint(0.58f, 0.445f),
                    new NormalizedPoint(0.62f, 0.470f),
                    new NormalizedPoint(0.66f, 0.500f),
                    new NormalizedPoint(0.69f, 0.530f),
                    new NormalizedPoint(0.73f, 0.540f),
                    new NormalizedPoint(0.79f, 0.560f),
                    new NormalizedPoint(0.85f, 0.510f),
                    new NormalizedPoint(0.89f, 0.445f)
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
                    // 与 bg_juanjiao_v2 手绘石台逐一对应（程序化圆斑检测 + 人工目检校准，
                    // 检测过程见 artifacts/pad-final2.png）。坐标保留为连续画布值，避免
                    // 64x36 栅格把基座吸附到石台边缘。道路上的 (0.371, 0.237) 已排除。
                    new NormalizedPoint(0.271f, 0.197f),
                    new NormalizedPoint(0.4438f, 0.2253f),
                    new NormalizedPoint(0.2237f, 0.2742f),
                    new NormalizedPoint(0.5269f, 0.3188f),
                    new NormalizedPoint(0.6471f, 0.3613f),
                    new NormalizedPoint(0.7566f, 0.3996f),
                    new NormalizedPoint(0.2542f, 0.4091f),
                    new NormalizedPoint(0.5407f, 0.4761f),
                    new NormalizedPoint(0.7249f, 0.4963f),
                    new NormalizedPoint(0.3457f, 0.5877f),
                    new NormalizedPoint(0.8475f, 0.5962f),
                    new NormalizedPoint(0.1292f, 0.6961f),
                    // 下半幅另外五座离路石台。此前底图画出了石台却没有 BuildSite
                    // 索引，因此玩家能看到塔位但无法点击或建造。
                    new NormalizedPoint(0.4940f, 0.6312f),
                    new NormalizedPoint(0.7081f, 0.6408f),
                    new NormalizedPoint(0.3828f, 0.7396f),
                    new NormalizedPoint(0.6089f, 0.7439f),
                    new NormalizedPoint(0.2028f, 0.8278f)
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
                },
                // The hidden grid remains available for authored blockers and lookup, but
                // this painted map must keep its pixel-calibrated continuous coordinates.
                grid: LevelGrid.Continuous,
                backgroundResource: "Art/Battle/bg_juanjiao_v3",
                tacticalHint: "守住山门；机弩对空、司灵破甲、燧火清群、社兵拦截。");
        }

        /// <summary>Second battle: a winding ridge and a short grassy trail share a late choke.</summary>
        public static PrototypeLevelDefinition CreateLevelTwo()
        {
            var ridge = new PrototypePath(
                new ContentId("path.south-01.zhaoyao-caopo.ridge"), "上路·石脊长径",
                new[]
                {
                    new NormalizedPoint(0.03f, 0.27f),
                    new NormalizedPoint(0.19f, 0.27f),
                    new NormalizedPoint(0.30f, 0.20f),
                    new NormalizedPoint(0.48f, 0.20f),
                    new NormalizedPoint(0.54f, 0.32f),
                    new NormalizedPoint(0.44f, 0.43f),
                    new NormalizedPoint(0.49f, 0.53f),
                    new NormalizedPoint(0.63f, 0.52f),
                    new NormalizedPoint(0.71f, 0.41f),
                    new NormalizedPoint(0.80f, 0.45f),
                    new NormalizedPoint(0.79f, 0.59f),
                    new NormalizedPoint(0.88f, 0.57f),
                    new NormalizedPoint(0.95f, 0.49f)
                });
            var trail = new PrototypePath(
                new ContentId("path.south-01.zhaoyao-caopo.trail"), "下路·草坡短径",
                new[]
                {
                    new NormalizedPoint(0.03f, 0.77f),
                    new NormalizedPoint(0.20f, 0.77f),
                    new NormalizedPoint(0.32f, 0.66f),
                    new NormalizedPoint(0.45f, 0.68f),
                    new NormalizedPoint(0.56f, 0.76f),
                    new NormalizedPoint(0.68f, 0.72f),
                    new NormalizedPoint(0.79f, 0.59f),
                    new NormalizedPoint(0.88f, 0.57f),
                    new NormalizedPoint(0.95f, 0.49f)
                });

            return new PrototypeLevelDefinition(
                new ContentId("level.south-01.zhaoyao-caopo"), "招摇草坡",
                "村民循草坡短径撤往迷榖林，官图却将此路抹去。岑青留下一行校记：路仍有人行，不能只信卷上墨线。",
                startingGold: 320, startingLives: 20,
                paths: new[] { ridge, trail },
                buildSites: new[]
                {
                    new NormalizedPoint(0.19f, 0.38f),
                    new NormalizedPoint(0.32f, 0.31f),
                    new NormalizedPoint(0.47f, 0.32f),
                    new NormalizedPoint(0.62f, 0.34f),
                    new NormalizedPoint(0.55f, 0.43f),
                    new NormalizedPoint(0.72f, 0.51f),
                    new NormalizedPoint(0.19f, 0.64f),
                    new NormalizedPoint(0.35f, 0.77f),
                    new NormalizedPoint(0.45f, 0.59f),
                    new NormalizedPoint(0.59f, 0.64f),
                    new NormalizedPoint(0.74f, 0.77f),
                    new NormalizedPoint(0.86f, 0.70f)
                },
                waves: new[]
                {
                    new WaveDefinition("一·草间足迹",
                        Repeated(EnemyArchetype.ShanZao, 8, 26, 1), fixedSupply: 24),
                    new WaveDefinition("二·石脊墨影", new[]
                    {
                        Spawn(EnemyArchetype.MoKui, 0, 0), Spawn(EnemyArchetype.MoKui, 16, 0),
                        Spawn(EnemyArchetype.MoKui, 16, 0), Spawn(EnemyArchetype.MoKui, 16, 0),
                        Spawn(EnemyArchetype.ShanZao, 18, 1), Spawn(EnemyArchetype.MoKui, 14, 0),
                        Spawn(EnemyArchetype.ShanZao, 18, 1), Spawn(EnemyArchetype.MoKui, 14, 0),
                        Spawn(EnemyArchetype.MoKui, 16, 0), Spawn(EnemyArchetype.MoKui, 16, 0)
                    }, fixedSupply: 28),
                    new WaveDefinition("三·短径急行", new[]
                    {
                        Spawn(EnemyArchetype.JiYuan, 0, 1), Spawn(EnemyArchetype.ShanZao, 20, 1),
                        Spawn(EnemyArchetype.JiYuan, 20, 1), Spawn(EnemyArchetype.ShanZao, 18, 1),
                        Spawn(EnemyArchetype.MoKui, 18, 0), Spawn(EnemyArchetype.JiYuan, 18, 1),
                        Spawn(EnemyArchetype.MoKui, 16, 0), Spawn(EnemyArchetype.JiYuan, 20, 1),
                        Spawn(EnemyArchetype.ShanZao, 18, 1), Spawn(EnemyArchetype.JiYuan, 20, 1)
                    }, fixedSupply: 32),
                    new WaveDefinition("四·甲过石脊", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.MoKui, 18, 0),
                        Spawn(EnemyArchetype.MoKui, 16, 0), Spawn(EnemyArchetype.JiaXiao, 30, 0),
                        Spawn(EnemyArchetype.ShanZao, 18, 1), Spawn(EnemyArchetype.JiYuan, 18, 1),
                        Spawn(EnemyArchetype.JiaXiao, 30, 0), Spawn(EnemyArchetype.MoKui, 16, 0),
                        Spawn(EnemyArchetype.ShanZao, 18, 1), Spawn(EnemyArchetype.MoKui, 16, 0)
                    }, fixedSupply: 34),
                    new WaveDefinition("五·鸦越草坡", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 1), Spawn(EnemyArchetype.MoYa, 18, 1),
                        Spawn(EnemyArchetype.MoKui, 14, 0), Spawn(EnemyArchetype.MoYa, 18, 0),
                        Spawn(EnemyArchetype.JiYuan, 16, 1), Spawn(EnemyArchetype.MoYa, 18, 1),
                        Spawn(EnemyArchetype.MoYa, 18, 0), Spawn(EnemyArchetype.ShanZao, 16, 1),
                        Spawn(EnemyArchetype.MoYa, 18, 1), Spawn(EnemyArchetype.MoYa, 18, 0),
                        Spawn(EnemyArchetype.JiYuan, 16, 1), Spawn(EnemyArchetype.MoYa, 18, 1)
                    }, fixedSupply: 36),
                    new WaveDefinition("六·上重下疾", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.JiYuan, 16, 1),
                        Spawn(EnemyArchetype.ShanZao, 14, 1), Spawn(EnemyArchetype.MoKui, 14, 0),
                        Spawn(EnemyArchetype.JiaXiao, 26, 0), Spawn(EnemyArchetype.JiYuan, 16, 1),
                        Spawn(EnemyArchetype.JiYuan, 16, 1), Spawn(EnemyArchetype.MoKui, 14, 0),
                        Spawn(EnemyArchetype.JiaXiao, 26, 0), Spawn(EnemyArchetype.ShanZao, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 16, 1), Spawn(EnemyArchetype.MoKui, 14, 0),
                        Spawn(EnemyArchetype.JiYuan, 16, 1), Spawn(EnemyArchetype.ShanZao, 14, 1)
                    }, fixedSupply: 40),
                    // Reverse the roles: blindly following the previous wave's layout is risky.
                    new WaveDefinition("七·墨潮换径", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 1), Spawn(EnemyArchetype.JiYuan, 16, 0),
                        Spawn(EnemyArchetype.MoKui, 14, 1), Spawn(EnemyArchetype.MoYa, 18, 0),
                        Spawn(EnemyArchetype.JiaXiao, 26, 1), Spawn(EnemyArchetype.JiYuan, 16, 0),
                        Spawn(EnemyArchetype.JiYuan, 16, 0), Spawn(EnemyArchetype.MoKui, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 26, 1), Spawn(EnemyArchetype.MoYa, 18, 0),
                        Spawn(EnemyArchetype.JiYuan, 16, 0), Spawn(EnemyArchetype.MoKui, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 18, 0), Spawn(EnemyArchetype.ShanZao, 14, 1)
                    }, fixedSupply: 44),
                    new WaveDefinition("八·密影合流", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.MoKui, 12, 1),
                        Spawn(EnemyArchetype.MoKui, 12, 0), Spawn(EnemyArchetype.MoKui, 12, 1),
                        Spawn(EnemyArchetype.ShanZao, 12, 0), Spawn(EnemyArchetype.JiaXiao, 24, 1),
                        Spawn(EnemyArchetype.MoKui, 12, 0), Spawn(EnemyArchetype.MoKui, 12, 1),
                        Spawn(EnemyArchetype.ShanZao, 12, 0), Spawn(EnemyArchetype.MoKui, 12, 1),
                        Spawn(EnemyArchetype.JiaXiao, 24, 0), Spawn(EnemyArchetype.MoKui, 12, 1),
                        Spawn(EnemyArchetype.MoKui, 12, 0), Spawn(EnemyArchetype.ShanZao, 12, 1),
                        Spawn(EnemyArchetype.JiYuan, 14, 0), Spawn(EnemyArchetype.MoKui, 12, 1)
                    }, fixedSupply: 46),
                    new WaveDefinition("九·风急羽乱", new[]
                    {
                        Spawn(EnemyArchetype.MoYa, 0, 1), Spawn(EnemyArchetype.JiYuan, 14, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 1), Spawn(EnemyArchetype.JiaXiao, 24, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 1), Spawn(EnemyArchetype.JiYuan, 14, 0),
                        Spawn(EnemyArchetype.JiaXiao, 24, 1), Spawn(EnemyArchetype.MoYa, 14, 0),
                        Spawn(EnemyArchetype.JiYuan, 14, 1), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 14, 0), Spawn(EnemyArchetype.MoYa, 14, 0)
                    }, fixedSupply: 50),
                    new WaveDefinition("十·留路于卷", new[]
                    {
                        Spawn(EnemyArchetype.JiaXiao, 0, 0), Spawn(EnemyArchetype.MoKui, 12, 1),
                        Spawn(EnemyArchetype.MoYa, 14, 0), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 22, 1), Spawn(EnemyArchetype.MoKui, 12, 0),
                        Spawn(EnemyArchetype.ShanZao, 12, 1), Spawn(EnemyArchetype.MoYa, 14, 1),
                        Spawn(EnemyArchetype.JiYuan, 14, 0), Spawn(EnemyArchetype.JiaXiao, 22, 0),
                        Spawn(EnemyArchetype.MoKui, 12, 1), Spawn(EnemyArchetype.MoYa, 14, 0),
                        Spawn(EnemyArchetype.ShanZao, 12, 0), Spawn(EnemyArchetype.JiYuan, 14, 1),
                        Spawn(EnemyArchetype.JiaXiao, 22, 1), Spawn(EnemyArchetype.MoKui, 12, 0),
                        Spawn(EnemyArchetype.MoYa, 14, 1), Spawn(EnemyArchetype.JiYuan, 14, 0),
                        Spawn(EnemyArchetype.MoKui, 12, 1), Spawn(EnemyArchetype.JiYuan, 14, 1)
                    }, fixedSupply: 54)
                },
                grid: LevelGrid.Continuous,
                tacticalHint: "下路短、上路曲折；第七波重甲换至下路，留意波前敌情。");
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
                        new NormalizedPoint(0.253f, 0.825f), order: 1, isPlayable: true),
                    new CampaignNodeDefinition(new ContentId("level.south-01.zhaoyao-caopo"), "招摇草坡",
                        new NormalizedPoint(0.208f, 0.489f), order: 2, isPlayable: true),
                    new CampaignNodeDefinition(new ContentId("level.south-01.migu-lin"), "迷榖林",
                        new NormalizedPoint(0.471f, 0.590f), order: 3, isPlayable: false),
                    new CampaignNodeDefinition(new ContentId("level.south-01.niuyang-shuikou"), "杻阳水口",
                        new NormalizedPoint(0.536f, 0.319f), order: 4, isPlayable: false),
                    new CampaignNodeDefinition(new ContentId("level.south-01.lushu-yaogu"), "鹿蜀谣谷",
                        new NormalizedPoint(0.585f, 0.647f), order: 5, isPlayable: false),
                    new CampaignNodeDefinition(new ContentId("level.south-01.qingqiu-sancha"), "青丘三岔",
                        new NormalizedPoint(0.751f, 0.442f), order: 6, isPlayable: false),
                    new CampaignNodeDefinition(new ContentId("level.south-01.jiuwei-guiqiu"), "九尾归丘",
                        new NormalizedPoint(0.834f, 0.136f), order: 7, isPlayable: false)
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

        public static TowerDefinition GetTowerDefinition(TowerArchetype kind)
        {
            switch (kind)
            {
                case TowerArchetype.JiNu:
                    return new TowerDefinition(kind, "机弩台", 80, 0.26f, 14, 12, 0f, 0.10f, 1f);
                case TowerArchetype.SuiHuo:
                    return new TowerDefinition(kind, "燧火台", 100, 0.23f, 34, 26, 0.160f, 0f, 1f);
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
                        case 1: return new TowerLevelStats(1, 34, 0.23f, 26, 0.160f, 0f, 1f, 55);
                        case 2: return new TowerLevelStats(2, 50, 0.25f, 25, 0.185f, 0f, 1f, 90);
                        case 3: return new TowerLevelStats(3, 70, 0.27f, 24, 0.210f, 0f, 1f, 0);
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
            // The rebuilt diorama uses clearer, less angular roads than the former greybox.
            // Reduce movement speed to offset part of that shorter travel distance while
            // keeping the established relative enemy roles unchanged.
            switch (kind)
            {
                case EnemyArchetype.MoKui:
                    return new EnemyDefinition(kind, "墨傀", 55, 0.0028f, 0, 9, 1);
                case EnemyArchetype.JiYuan:
                    return new EnemyDefinition(kind, "疾猿", 70, 0.0048f, 4, 14, 1);
                case EnemyArchetype.JiaXiao:
                    return new EnemyDefinition(kind, "甲魈", 300, 0.00195f, 40, 32, 3);
                case EnemyArchetype.ShanZao:
                    return new EnemyDefinition(kind, "山獐", 60, 0.00335f, 0, 8, 1);
                case EnemyArchetype.MoYa:
                    return new EnemyDefinition(kind, "墨鸦", 40, 0.0042f, 0, 9, 1);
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
