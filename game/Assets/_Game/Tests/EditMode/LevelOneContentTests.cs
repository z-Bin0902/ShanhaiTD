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
            Assert.That(level.Path.Count, Is.GreaterThanOrEqualTo(10));
            Assert.That(level.BuildSites.Count, Is.EqualTo(10));
            Assert.That(level.Paths.Count, Is.EqualTo(2));
            Assert.That(level.Waves.Count, Is.EqualTo(10));
            Assert.That(level.Path.First().X, Is.LessThan(0.1f));
            Assert.That(level.Path.Last().X, Is.GreaterThan(0.9f));
            Assert.That(level.Path.Select(point => point.Y).Max() - level.Path.Select(point => point.Y).Min(),
                Is.GreaterThan(0.4f));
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
            Assert.That(kindsSeen, Is.EquivalentTo(Enum.GetValues(typeof(EnemyArchetype))));
            Assert.That(level.Waves.Last().Spawns.Count, Is.GreaterThan(level.Waves.First().Spawns.Count));
            Assert.That(level.Waves.All(wave => wave.FixedSupply >= 0), Is.True);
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
