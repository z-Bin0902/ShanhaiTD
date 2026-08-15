using System;
using System.Collections.Generic;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;

namespace ShanhaiTD.Tests.EditMode
{
    public sealed class PrototypeBattleTests
    {
        [Test]
        public void BuildingTower_DeductsCostAndRejectsIllegalBuilds()
        {
            var cost = PrototypeBattle.GetTowerCost(TowerArchetype.JiNu);
            var battle = new PrototypeBattle(CreateLevel(startingGold: cost));

            Assert.That(battle.TryBuildTower(0, TowerArchetype.JiNu), Is.True);
            Assert.That(battle.Gold, Is.Zero);
            Assert.That(battle.Towers.Count, Is.EqualTo(1));
            Assert.That(battle.TryBuildTower(0, TowerArchetype.SheBing), Is.False, "A site can hold only one tower.");
            Assert.That(battle.TryBuildTower(1, TowerArchetype.SheBing), Is.False, "The remaining gold is insufficient.");
            Assert.That(battle.TryBuildTower(-1, TowerArchetype.JiNu), Is.False);
            Assert.That(battle.TryBuildTower(99, TowerArchetype.JiNu), Is.False);
            Assert.That(battle.TryBuildTower(1, (TowerArchetype)999), Is.False);
        }

        [TestCase(TowerArchetype.JiNu)]
        [TestCase(TowerArchetype.SuiHuo)]
        [TestCase(TowerArchetype.SiLing)]
        [TestCase(TowerArchetype.SheBing)]
        public void EveryTowerArchetype_HasAnImmediateCombatEffect(TowerArchetype kind)
        {
            var battle = new PrototypeBattle(CreateLevel(
                startingGold: PrototypeBattle.GetTowerCost(kind),
                spawns: new[] { Spawn(EnemyArchetype.MoKui, 0) }));
            Assert.That(battle.TryBuildTower(0, kind), Is.True);
            Assert.That(battle.TryStartNextWave(), Is.True);

            battle.Tick();

            Assert.That(battle.Enemies.Count, Is.EqualTo(1));
            Assert.That(battle.Enemies[0].Health, Is.LessThan(battle.Enemies[0].MaxHealth));
        }

        [Test]
        public void SuiHuo_DamagesAClusterRatherThanOnlyItsPrimaryTarget()
        {
            var battle = new PrototypeBattle(CreateLevel(
                startingGold: PrototypeBattle.GetTowerCost(TowerArchetype.SuiHuo),
                spawns: new[]
                {
                    Spawn(EnemyArchetype.MoKui, 0),
                    Spawn(EnemyArchetype.MoKui, 0)
                }));
            battle.TryBuildTower(0, TowerArchetype.SuiHuo);
            battle.TryStartNextWave();

            battle.Tick();

            Assert.That(battle.Enemies.Count, Is.EqualTo(2));
            Assert.That(battle.Enemies[0].Health, Is.LessThan(battle.Enemies[0].MaxHealth));
            Assert.That(battle.Enemies[1].Health, Is.LessThan(battle.Enemies[1].MaxHealth));
        }

        [Test]
        public void SiLing_PenetratesHeavyArmorBetterThanJiNu()
        {
            var jiNu = CreateSingleTowerBattle(TowerArchetype.JiNu, EnemyArchetype.JiaXiao);
            var siLing = CreateSingleTowerBattle(TowerArchetype.SiLing, EnemyArchetype.JiaXiao);

            jiNu.Tick();
            siLing.Tick();

            Assert.That(siLing.Enemies[0].Health, Is.LessThan(jiNu.Enemies[0].Health));
        }

        [Test]
        public void SheBing_SlowsEveryEnemyInsideItsRange()
        {
            var level = CreateLevel(
                startingGold: PrototypeBattle.GetTowerCost(TowerArchetype.SheBing),
                spawns: new[] { Spawn(EnemyArchetype.MoKui, 0) });
            var normal = new PrototypeBattle(level);
            var slowed = new PrototypeBattle(level);
            slowed.TryBuildTower(0, TowerArchetype.SheBing);
            normal.TryStartNextWave();
            slowed.TryStartNextWave();

            normal.Tick();
            slowed.Tick();

            Assert.That(slowed.Enemies[0].PathProgress, Is.LessThan(normal.Enemies[0].PathProgress));
        }

        [Test]
        public void Wave_RespectsSpawnDelaysAndLeakedEnemiesDeductLives()
        {
            var battle = new PrototypeBattle(CreateLevel(
                startingLives: 10,
                spawns: new[]
                {
                    Spawn(EnemyArchetype.MoKui, 0),
                    Spawn(EnemyArchetype.MoKui, 2)
                }));
            battle.TryStartNextWave();

            battle.Tick();
            Assert.That(battle.Enemies.Count, Is.EqualTo(1));
            battle.Tick();
            Assert.That(battle.Enemies.Count, Is.EqualTo(1), "The delayed spawn must not arrive immediately.");

            RunUntilFinished(battle);

            Assert.That(battle.Enemies.Count, Is.EqualTo(2));
            Assert.That(battle.Lives, Is.EqualTo(8));
            Assert.That(battle.IsWaveActive, Is.False);
            Assert.That(battle.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory));
        }

        [Test]
        public void KillingEnemy_AwardsItsBountyAndCompletesTheFinalWave()
        {
            var towerCost = PrototypeBattle.GetTowerCost(TowerArchetype.JiNu);
            var battle = new PrototypeBattle(CreateLevel(
                startingGold: towerCost,
                spawns: new[] { Spawn(EnemyArchetype.MoKui, 0) }));
            battle.TryBuildTower(0, TowerArchetype.JiNu);
            battle.TryStartNextWave();

            RunUntilFinished(battle);

            Assert.That(battle.Enemies[0].Health, Is.Zero);
            Assert.That(battle.Enemies[0].IsAlive, Is.False);
            Assert.That(battle.Gold, Is.EqualTo(PrototypeContent.GetEnemyDefinition(EnemyArchetype.MoKui).Bounty));
            Assert.That(battle.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory));
        }

        [Test]
        public void ReachingZeroLives_ImmediatelyDefeatsTheBattle()
        {
            var battle = new PrototypeBattle(CreateLevel(
                startingLives: 1,
                spawns: new[] { Spawn(EnemyArchetype.MoKui, 0) }));
            battle.TryStartNextWave();

            RunUntilFinished(battle);

            Assert.That(battle.Lives, Is.Zero);
            Assert.That(battle.Outcome, Is.EqualTo(PrototypeBattleOutcome.Defeat));
            Assert.That(battle.CanStartWave, Is.False);
        }

        [Test]
        public void SameSeedAndCommands_ReplayToAnIdenticalStateOnEveryTick()
        {
            var level = CreateLevel(
                startingGold: 500,
                startingLives: 10,
                spawns: new[]
                {
                    Spawn(EnemyArchetype.MoKui, 0),
                    Spawn(EnemyArchetype.JiYuan, 3),
                    Spawn(EnemyArchetype.JiaXiao, 5)
                });
            var first = new PrototypeBattle(level, seed: 0xC0FFEEu);
            var second = new PrototypeBattle(level, seed: 0xC0FFEEu);
            Assert.That(first.TryBuildTower(0, TowerArchetype.SiLing), Is.EqualTo(second.TryBuildTower(0, TowerArchetype.SiLing)));
            Assert.That(first.TryBuildTower(1, TowerArchetype.JiNu), Is.EqualTo(second.TryBuildTower(1, TowerArchetype.JiNu)));
            Assert.That(first.TryStartNextWave(), Is.EqualTo(second.TryStartNextWave()));

            for (var tick = 0; tick < 500; tick++)
            {
                first.Tick();
                second.Tick();
                AssertEquivalent(first, second);
            }
        }

        private static PrototypeBattle CreateSingleTowerBattle(TowerArchetype tower, EnemyArchetype enemy)
        {
            var battle = new PrototypeBattle(CreateLevel(
                startingGold: PrototypeBattle.GetTowerCost(tower),
                spawns: new[] { Spawn(enemy, 0) }));
            battle.TryBuildTower(0, tower);
            battle.TryStartNextWave();
            return battle;
        }

        private static PrototypeLevelDefinition CreateLevel(
            int startingGold = 0,
            int startingLives = 5,
            IEnumerable<EnemySpawnDefinition> spawns = null)
        {
            return new PrototypeLevelDefinition(
                new ContentId("test.prototype-battle"),
                "Test Pass",
                "A deterministic fixture.",
                startingGold,
                startingLives,
                new[]
                {
                    new NormalizedPoint(0f, 0.5f),
                    new NormalizedPoint(0.5f, 0.5f),
                    new NormalizedPoint(0.5f, 1f)
                },
                new[]
                {
                    new NormalizedPoint(0f, 0.5f),
                    new NormalizedPoint(0.1f, 0.5f)
                },
                new[]
                {
                    new WaveDefinition(
                        "Test Wave",
                        spawns ?? new[] { Spawn(EnemyArchetype.MoKui, 0) })
                });
        }

        private static EnemySpawnDefinition Spawn(EnemyArchetype kind, int delayTicks) =>
            new EnemySpawnDefinition(kind, delayTicks);

        private static void RunUntilFinished(PrototypeBattle battle)
        {
            for (var tick = 0; tick < 2000 && battle.Outcome == PrototypeBattleOutcome.InProgress; tick++)
            {
                battle.Tick();
            }

            Assert.That(battle.Outcome, Is.Not.EqualTo(PrototypeBattleOutcome.InProgress), "Fixture exceeded its tick budget.");
        }

        private static void AssertEquivalent(PrototypeBattle first, PrototypeBattle second)
        {
            Assert.That(first.Gold, Is.EqualTo(second.Gold));
            Assert.That(first.Lives, Is.EqualTo(second.Lives));
            Assert.That(first.CurrentWaveNumber, Is.EqualTo(second.CurrentWaveNumber));
            Assert.That(first.IsWaveActive, Is.EqualTo(second.IsWaveActive));
            Assert.That(first.Outcome, Is.EqualTo(second.Outcome));
            Assert.That(first.Enemies.Count, Is.EqualTo(second.Enemies.Count));
            Assert.That(first.Towers.Count, Is.EqualTo(second.Towers.Count));

            for (var index = 0; index < first.Enemies.Count; index++)
            {
                Assert.That(first.Enemies[index].Id, Is.EqualTo(second.Enemies[index].Id));
                Assert.That(first.Enemies[index].Kind, Is.EqualTo(second.Enemies[index].Kind));
                Assert.That(first.Enemies[index].PathProgress, Is.EqualTo(second.Enemies[index].PathProgress));
                Assert.That(first.Enemies[index].Health, Is.EqualTo(second.Enemies[index].Health));
                Assert.That(first.Enemies[index].IsAlive, Is.EqualTo(second.Enemies[index].IsAlive));
            }

            for (var index = 0; index < first.Towers.Count; index++)
            {
                Assert.That(first.Towers[index].SiteIndex, Is.EqualTo(second.Towers[index].SiteIndex));
                Assert.That(first.Towers[index].Kind, Is.EqualTo(second.Towers[index].Kind));
                Assert.That(first.Towers[index].CooldownRemainingTicks, Is.EqualTo(second.Towers[index].CooldownRemainingTicks));
            }
        }
    }
}
