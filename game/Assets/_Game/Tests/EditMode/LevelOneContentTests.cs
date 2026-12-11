using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShanhaiTD.Content;

namespace ShanhaiTD.Tests.EditMode
{
    public sealed class LevelOneContentTests
    {
        [Test]
        public void NormalizedPoint_RejectsCoordinatesOutsideLevelSpace()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NormalizedPoint(-0.001f, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NormalizedPoint(0.5f, 1.001f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NormalizedPoint(float.NaN, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NormalizedPoint(0.5f, float.PositiveInfinity));
            Assert.DoesNotThrow(() => new NormalizedPoint(0f, 1f));
        }

        [Test]
        public void CombatDefinitions_RejectInvalidValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new TowerDefinition(TowerArchetype.JiNu, "机弩", 0, 0.2f, 10, 15, 0f, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new TowerDefinition(TowerArchetype.JiNu, "机弩", 80, 0.2f, 10, 0, 0f, 0f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new TowerDefinition(TowerArchetype.JiNu, "机弩", 80, 0.2f, 10, 15, 0f, 0f, 1.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new EnemyDefinition(EnemyArchetype.MoKui, "墨傀", 0, 0.003f, 0, 5, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new EnemyDefinition(EnemyArchetype.MoKui, "墨傀", 10, float.NaN, 0, 5, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new EnemySpawnDefinition(EnemyArchetype.MoKui, -1));
        }

        [Test]
        public void Wave_RejectsMissingOrEmptySpawns()
        {
            Assert.Throws<ArgumentNullException>(() => new WaveDefinition("测试波", null));
            Assert.Throws<ArgumentException>(() =>
                new WaveDefinition("测试波", Array.Empty<EnemySpawnDefinition>()));
        }

        [Test]
        public void Level_RejectsInvalidRequiredData()
        {
            var point = new[] { new NormalizedPoint(0f, 0f), new NormalizedPoint(1f, 1f) };
            var sites = new[] { new NormalizedPoint(0.5f, 0.5f) };
            var waves = new[]
            {
                new WaveDefinition("测试波", new[] { new EnemySpawnDefinition(EnemyArchetype.MoKui, 0) })
            };

            Assert.Throws<ArgumentException>(() =>
                new PrototypeLevelDefinition(ContentId.None, "关卡", "故事", 100, 20, point, sites, waves));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new PrototypeLevelDefinition(new ContentId("test"), "关卡", "故事", -1, 20, point, sites, waves));
            Assert.Throws<ArgumentException>(() =>
                new PrototypeLevelDefinition(new ContentId("test"), "关卡", "故事", 100, 20, point.Take(1), sites, waves));
            Assert.Throws<ArgumentException>(() =>
                new PrototypeLevelDefinition(new ContentId("test"), "关卡", "故事", 100, 20, point, sites, new WaveDefinition[] { null }));
        }

        [Test]
        public void Wave_DefensivelyCopiesSpawnInput()
        {
            var source = new List<EnemySpawnDefinition>
            {
                new EnemySpawnDefinition(EnemyArchetype.MoKui, 0)
            };
            var wave = new WaveDefinition("测试波", source);

            source[0] = new EnemySpawnDefinition(EnemyArchetype.JiaXiao, 99);
            source.Add(new EnemySpawnDefinition(EnemyArchetype.JiYuan, 1));

            Assert.That(wave.Spawns.Count, Is.EqualTo(1));
            Assert.That(wave.Spawns[0].Kind, Is.EqualTo(EnemyArchetype.MoKui));
            Assert.That(wave.Spawns[0].DelayTicks, Is.Zero);
            Assert.Throws<NotSupportedException>(() =>
                ((IList<EnemySpawnDefinition>)wave.Spawns).Add(new EnemySpawnDefinition(EnemyArchetype.MoKui, 0)));
        }

        [Test]
        public void Level_DefensivelyCopiesAllCollectionInputs()
        {
            var path = new List<NormalizedPoint>
            {
                new NormalizedPoint(0f, 0f),
                new NormalizedPoint(1f, 1f)
            };
            var sites = new List<NormalizedPoint> { new NormalizedPoint(0.25f, 0.75f) };
            var waves = new List<WaveDefinition>
            {
                new WaveDefinition("测试波", new[] { new EnemySpawnDefinition(EnemyArchetype.MoKui, 0) })
            };
            var level = new PrototypeLevelDefinition(
                new ContentId("test.level"), "测试关", "测试故事", 100, 10, path, sites, waves);

            path[0] = new NormalizedPoint(0.5f, 0.5f);
            sites.Clear();
            waves.Clear();

            Assert.That(level.Path[0], Is.EqualTo(new NormalizedPoint(0f, 0f)));
            Assert.That(level.BuildSites.Count, Is.EqualTo(1));
            Assert.That(level.Waves.Count, Is.EqualTo(1));
            Assert.Throws<NotSupportedException>(() =>
                ((IList<NormalizedPoint>)level.Path).Add(new NormalizedPoint(0.2f, 0.2f)));
        }

        [Test]
        public void LevelOne_HasStableIdentityAndExpectedShape()
        {
            var level = PrototypeContent.CreateLevelOne();

            Assert.That(level.Id.Value, Is.EqualTo("level.south-01.juanjiao-yi"));
            Assert.That(level.DisplayName, Is.EqualTo("卷角驿"));
            Assert.That(level.StoryLine, Does.Contain("空白"));
            Assert.That(level.StartingLives, Is.EqualTo(20));
            Assert.That(level.Paths.All(path => path.Points.Count >= 10), Is.True);
            Assert.That(level.BuildSites.Count, Is.EqualTo(9));
            Assert.That(level.Grid.Columns, Is.EqualTo(64));
            Assert.That(level.Grid.Rows, Is.EqualTo(36));
            Assert.That(level.Grid.SnapCoordinates, Is.False,
                "Pixel-calibrated road and pad coordinates must not be moved by the coarse logical grid.");
            Assert.That(level.Paths.Count, Is.EqualTo(2));
            Assert.That(level.Waves.Count, Is.EqualTo(10));
            Assert.That(level.Paths.All(path => path.Points.First().X < 0.1f), Is.True);
            // Both routes end inside the painted Song-dynasty stone gate arch (~0.800, 0.456), not past it.
            Assert.That(level.Paths.All(path => path.Points.Last().X >= 0.79f), Is.True);
            Assert.That(Math.Abs(level.Paths[0].Points.First().Y - level.Paths[1].Points.First().Y),
                Is.GreaterThan(0.3f), "两条路线应从不同入口形成分路压力。 ");
            Assert.That(level.Paths[0].Points.Last(), Is.EqualTo(level.Paths[1].Points.Last()),
                "两条路线应在卷角驿山门前汇流。 ");
            Assert.That(level.Paths[0].Points, Does.Contain(new NormalizedPoint(0.4980f, 0.7780f)),
                "南线必须沿溪桥后的下方道路转弯，不能穿过中央草地。 ");
            Assert.That(level.Paths[1].Points, Does.Contain(new NormalizedPoint(0.3650f, 0.1800f)),
                "北线必须沿上方残垣道路中心行进。 ");
            var sharedTail = level.Paths[0].Points.Skip(level.Paths[0].Points.Count - 4).ToArray();
            Assert.That(level.Paths[1].Points.Skip(level.Paths[1].Points.Count - 4), Is.EqualTo(sharedTail),
                "两路在汇流后必须严格共用同一段山门中心线。 ");
            Assert.That(level.BuildSites.Contains(new NormalizedPoint(0.3708f, 0.2359f)), Is.False,
                "道路中心不能成为塔位。 ");
            Assert.That(level.BuildSites, Does.Contain(new NormalizedPoint(0.2320f, 0.3180f)));
            Assert.That(level.BuildSites, Does.Contain(new NormalizedPoint(0.4040f, 0.3040f)));
            Assert.That(level.BuildSites, Does.Contain(new NormalizedPoint(0.3980f, 0.6620f)));
            Assert.That(level.BuildSites, Does.Contain(new NormalizedPoint(0.6678f, 0.5818f)));
            Assert.That(level.Landmarks.Count, Is.EqualTo(2));
        }

        [Test]
        public void LevelOne_StartsWithEnoughGoldForAtLeastTwoTowers()
        {
            var level = PrototypeContent.CreateLevelOne();
            var costs = Enum.GetValues(typeof(TowerArchetype))
                .Cast<TowerArchetype>()
                .Select(kind => PrototypeContent.GetTowerDefinition(kind).Cost)
                .OrderBy(cost => cost)
                .ToArray();

            Assert.That(level.StartingGold, Is.GreaterThanOrEqualTo(costs[0] + costs[1]));
        }

        [Test]
        public void TowerRoles_AreNumericallyDistinct()
        {
            var jiNu = PrototypeContent.GetTowerDefinition(TowerArchetype.JiNu);
            var suiHuo = PrototypeContent.GetTowerDefinition(TowerArchetype.SuiHuo);
            var siLing = PrototypeContent.GetTowerDefinition(TowerArchetype.SiLing);
            var sheBing = PrototypeContent.GetTowerDefinition(TowerArchetype.SheBing);

            Assert.That(jiNu.CooldownTicks, Is.LessThan(suiHuo.CooldownTicks), "机弩应当是快速单体输出。 ");
            Assert.That(suiHuo.SplashRadius, Is.GreaterThan(jiNu.SplashRadius), "燧火应当负责范围伤害。 ");
            Assert.That(siLing.ArmorPiercing, Is.EqualTo(1f), "司灵应当克制重甲。 ");
            Assert.That(sheBing.SlowMultiplier, Is.LessThan(0.7f), "社兵应当提供强控制。 ");
        }

        [Test]
        public void EnemyRoles_ContainSwarmFastAndArmoredCounters()
        {
            var swarm = PrototypeContent.GetEnemyDefinition(EnemyArchetype.MoKui);
            var fast = PrototypeContent.GetEnemyDefinition(EnemyArchetype.JiYuan);
            var armored = PrototypeContent.GetEnemyDefinition(EnemyArchetype.JiaXiao);

            Assert.That(swarm.MaxHealth, Is.LessThan(fast.MaxHealth));
            Assert.That(fast.SpeedPerTick, Is.GreaterThan(swarm.SpeedPerTick * 1.5f));
            Assert.That(armored.Armor, Is.GreaterThan(fast.Armor * 3));
            Assert.That(armored.MaxHealth, Is.GreaterThan(fast.MaxHealth * 3));
            Assert.That(armored.LeakDamage, Is.GreaterThan(swarm.LeakDamage));
        }

        [Test]
        public void LevelOne_UsesBothRoutesAcrossTheWaveSchedule()
        {
            var level = PrototypeContent.CreateLevelOne();
            var pathsUsed = level.Waves
                .SelectMany(wave => wave.Spawns)
                .Select(spawn => spawn.PathIndex)
                .Distinct()
                .ToList();

            Assert.That(level.Paths.Count, Is.EqualTo(2));
            Assert.That(pathsUsed, Is.EquivalentTo(new[] { 0, 1 }),
                "The wave schedule must send enemies down both routes.");
            Assert.That(level.Waves.All(wave => wave.Spawns.All(spawn => spawn.PathIndex < level.Paths.Count)), Is.True);
        }

        [Test]
        public void LevelOne_WaveScheduleFitsAThirtyHertzTwoMinuteSlice()
        {
            var level = PrototypeContent.CreateLevelOne();
            var spawnDelayTicks = level.Waves.Sum(wave => wave.Spawns.Sum(spawn => spawn.DelayTicks));
            var kindsSeen = level.Waves.SelectMany(wave => wave.Spawns).Select(spawn => spawn.Kind).Distinct();

            Assert.That(spawnDelayTicks, Is.LessThan(30 * 120), "刷怪总窗口应控制在两分钟内，给清场留出时间。 ");
            Assert.That(level.Waves.All(wave => wave.Spawns[0].DelayTicks == 0), Is.True);
            var regularKinds = Enum.GetValues(typeof(EnemyArchetype)).Cast<EnemyArchetype>().Where(k => k != EnemyArchetype.JiuWei).ToArray();
            Assert.That(kindsSeen, Is.EquivalentTo(regularKinds), "Opening stage introduces all 5 regular beasts while reserving Boss JiuWei for Stage 7.");
            Assert.That(level.Waves.Last().Spawns.Count, Is.GreaterThan(level.Waves.First().Spawns.Count));
            Assert.That(level.Waves.All(wave => wave.FixedSupply >= 0), Is.True);
        }

        [Test]
        public void LevelOne_AndLevelTwo_ShareUnifiedArtConventionAndSpaciousTwelvePedestalLayout()
        {
            var levelOne = PrototypeContent.CreateLevelOne();
            var levelTwo = PrototypeContent.CreateLevelTwo();

            Assert.That(levelOne.BackgroundResource, Is.EqualTo("Art/Battle/bg_juanjiao_v3"));
            Assert.That(levelTwo.BackgroundResource, Is.EqualTo("Art/Battle/bg_zhaoyao_caopo_p16"));
            Assert.That(levelOne.BuildSites.Count, Is.EqualTo(9));
            Assert.That(levelTwo.BuildSites.Count, Is.EqualTo(9));

            for (var i = 0; i < levelOne.BuildSites.Count; i++)
            {
                for (var j = i + 1; j < levelOne.BuildSites.Count; j++)
                {
                    var dx = levelOne.BuildSites[i].X - levelOne.BuildSites[j].X;
                    var dy = levelOne.BuildSites[i].Y - levelOne.BuildSites[j].Y;
                    var dist = Math.Sqrt((dx * dx) + (dy * dy));
                    Assert.That(dist, Is.GreaterThanOrEqualTo(0.145d),
                        $"Build sites {i} and {j} must maintain spacious clearance so upgraded Lv.3 towers never crowd.");
                }
            }
        }

        [Test]
        public void AllEighteenBuildSites_SitStrictlyInside20By9SafeCore_WithFullLv4RoofHeadroom()
        {
            var levels = new[] { PrototypeContent.CreateLevelOne(), PrototypeContent.CreateLevelTwo() };
            foreach (var level in levels)
            {
                Assert.That(level.BuildSites.Count, Is.EqualTo(9));
                for (var i = 0; i < level.BuildSites.Count; i++)
                {
                    var pt = level.BuildSites[i];
                    Assert.That(pt.X, Is.InRange(0.220f, 0.675f),
                        $"{level.Id} site[{i}] X={pt.X:F4} must stay clear of horizontal edges & HUD docks.");
                    Assert.That(pt.Y, Is.InRange(0.300f, 0.735f),
                        $"{level.Id} site[{i}] Y={pt.Y:F4} must keep Lv.4 roofs below TopHudBar and pads inside 20:9 crop.");

                    for (var j = i + 1; j < level.BuildSites.Count; j++)
                    {
                        var other = level.BuildSites[j];
                        var dist = Math.Sqrt(((pt.X - other.X) * (pt.X - other.X)) + ((pt.Y - other.Y) * (pt.Y - other.Y)));
                        Assert.That(dist, Is.GreaterThanOrEqualTo(0.145d),
                            $"{level.Id} sites {i} and {j} must maintain >=0.145 normalized clearance.");
                    }
                }
            }
        }


        [Test]
        public void AllSevenSouthStages_Enforce20By9SafeBounds_SpaciousClearance_ThreeLaneCrossroads_AndFinaleBoss()
        {
            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            Assert.That(chapter.Nodes.Count, Is.EqualTo(7));

            var totalSites = 0;
            for (var n = 0; n < chapter.Nodes.Count; n++)
            {
                var node = chapter.Nodes[n];
                Assert.That(PrototypeContent.TryCreateLevel(node.LevelId, out var level), Is.True, node.LevelId.Value);
                Assert.That(ContentValidator.Validate(level), Is.Empty, node.LevelId.Value);
                Assert.That(level.BuildSites.Count, Is.InRange(8, 9), node.LevelId.Value);
                Assert.That(level.Landmarks.Count, Is.EqualTo(2), node.LevelId.Value);
                totalSites += level.BuildSites.Count;

                for (var i = 0; i < level.BuildSites.Count; i++)
                {
                    var pt = level.BuildSites[i];
                    Assert.That(pt.X, Is.InRange(0.220f, 0.790f), $"{level.Id} site[{i}] X");
                    Assert.That(pt.Y, Is.InRange(0.300f, 0.735f), $"{level.Id} site[{i}] Y");
                    var minRoadDist = double.MaxValue;
                    for (var p = 0; p < level.Paths.Count; p++)
                    {
                        var rpts = level.Paths[p].Points;
                        for (var k = 1; k < rpts.Count; k++)
                        {
                            var a = rpts[k - 1];
                            var b = rpts[k];
                            var abx = b.X - a.X;
                            var aby = b.Y - a.Y;
                            var len2 = (abx * abx) + (aby * aby);
                            var t = len2 > 1e-8 ? Math.Max(0d, Math.Min(1d, (((pt.X - a.X) * abx) + ((pt.Y - a.Y) * aby)) / len2)) : 0d;
                            var px = a.X + (abx * t);
                            var py = a.Y + (aby * t);
                            var segD = Math.Sqrt(((pt.X - px) * (pt.X - px)) + ((pt.Y - py) * (pt.Y - py)));
                            if (segD < minRoadDist) minRoadDist = segD;
                        }
                    }
                    Assert.That(minRoadDist, Is.InRange(0.048d, 0.235d),
                        $"{level.Id} site[{i}] minRoadDist={minRoadDist:F4} must never overlap road (<0.048) or exceed barracks reach (>0.235).");
                    for (var j = i + 1; j < level.BuildSites.Count; j++)
                    {
                        var other = level.BuildSites[j];
                        var dist = Math.Sqrt(((pt.X - other.X) * (pt.X - other.X)) + ((pt.Y - other.Y) * (pt.Y - other.Y)));
                        Assert.That(dist, Is.GreaterThanOrEqualTo(0.145d), $"{level.Id} sites {i},{j}");
                    }
                }
            }

            Assert.That(totalSites, Is.EqualTo(61));
            var stage6 = PrototypeContent.CreateLevelSix();
            Assert.That(stage6.Paths.Count, Is.EqualTo(3), "Qingqiu Crossroads must feature 3 converging lanes.");
            var stage7 = PrototypeContent.CreateLevelSeven();
            Assert.That(stage7.Waves.Count, Is.EqualTo(12), "Jiuwei Sanctuary finale must feature 12 waves.");
            Assert.That(stage7.Waves[stage7.Waves.Count - 1].Spawns.Any(s => s.Kind == EnemyArchetype.JiuWei), Is.True,
                "Stage 7 final wave must spawn Finale Boss JiuWei.");
        }

        [Test]
        public void UnknownArchetypes_AreRejectedByContentLookup()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                PrototypeContent.GetTowerDefinition((TowerArchetype)999));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                PrototypeContent.GetEnemyDefinition((EnemyArchetype)999));
        }
    }
}
