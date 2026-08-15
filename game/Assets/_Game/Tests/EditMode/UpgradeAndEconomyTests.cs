using System;
using System.Collections.Generic;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;

namespace ShanhaiTD.Tests.EditMode
{
    public sealed class UpgradeAndEconomyTests
    {
        [Test]
        public void Upgrade_IncreasesLevelAndDeductsTheUpgradeCost()
        {
            var cost = PrototypeBattle.GetTowerCost(TowerArchetype.JiNu);
            var upgradeCost = PrototypeContent.GetTowerStats(TowerArchetype.JiNu, 1).UpgradeCost;
            var battle = new PrototypeBattle(CreateLevel(startingGold: cost + upgradeCost));
            Assert.That(battle.TryBuildTower(0, TowerArchetype.JiNu), Is.True);
            var goldAfterBuild = battle.Gold;

            Assert.That(battle.TryUpgradeTower(0), Is.True);
            Assert.That(battle.Gold, Is.EqualTo(goldAfterBuild - upgradeCost));
            Assert.That(battle.Towers[0].Level, Is.EqualTo(2));
            Assert.That(battle.Towers[0].TotalInvested, Is.EqualTo(cost + upgradeCost));
        }

        [Test]
        public void Upgrade_CurveIsStrictlyStrongerAtEachTier()
        {
            var first = PrototypeContent.GetTowerStats(TowerArchetype.JiNu, 1);
            var second = PrototypeContent.GetTowerStats(TowerArchetype.JiNu, 2);
            var third = PrototypeContent.GetTowerStats(TowerArchetype.JiNu, 3);

            Assert.That(second.Damage, Is.GreaterThan(first.Damage));
            Assert.That(third.Damage, Is.GreaterThan(second.Damage));
            Assert.That(second.CooldownTicks, Is.LessThanOrEqualTo(first.CooldownTicks));
        }

        [Test]
        public void Upgrade_RejectsEmptySitesInvalidIndicesAndMaxLevel()
        {
            var battle = new PrototypeBattle(CreateLevel(startingGold: 9999));

            Assert.That(battle.TryUpgradeTower(0), Is.False, "An empty site cannot be upgraded.");
            Assert.That(battle.TryUpgradeTower(-1), Is.False);
            Assert.That(battle.TryUpgradeTower(99), Is.False);

            Assert.That(battle.TryBuildTower(0, TowerArchetype.JiNu), Is.True);
            for (var level = 1; level < PrototypeBattle.MaxTowerLevel; level++)
            {
                Assert.That(battle.TryUpgradeTower(0), Is.True, $"Upgrade to tier {level + 1}");
            }

            Assert.That(battle.Towers[0].Level, Is.EqualTo(PrototypeBattle.MaxTowerLevel));
            Assert.That(battle.TryUpgradeTower(0), Is.False, "A max-level tower cannot be upgraded.");
        }

        [Test]
        public void Upgrade_RejectedWhenGoldIsInsufficient()
        {
            var buildCost = PrototypeBattle.GetTowerCost(TowerArchetype.JiNu);
            var battle = new PrototypeBattle(CreateLevel(startingGold: buildCost));
            battle.TryBuildTower(0, TowerArchetype.JiNu);
            Assert.That(battle.Gold, Is.Zero);

            Assert.That(battle.TryUpgradeTower(0), Is.False);
            Assert.That(battle.Gold, Is.Zero, "A rejected upgrade must not spend gold.");
        }

        [Test]
        public void TowerStats_LevelOneAlwaysMatchesTheTowerDefinition()
        {
            foreach (TowerArchetype kind in Enum.GetValues(typeof(TowerArchetype)))
            {
                var definition = PrototypeContent.GetTowerDefinition(kind);
                var stats = PrototypeContent.GetTowerStats(kind, 1);

                Assert.That(stats.Damage, Is.EqualTo(definition.Damage), $"{kind} damage");
                Assert.That(stats.Range, Is.EqualTo(definition.Range), $"{kind} range");
                Assert.That(stats.CooldownTicks, Is.EqualTo(definition.CooldownTicks), $"{kind} cooldown");
                Assert.That(stats.SplashRadius, Is.EqualTo(definition.SplashRadius), $"{kind} splash");
                Assert.That(stats.ArmorPiercing, Is.EqualTo(definition.ArmorPiercing), $"{kind} pierce");
                Assert.That(stats.SlowMultiplier, Is.EqualTo(definition.SlowMultiplier), $"{kind} slow");
            }
        }

        [Test]
        public void TowerStats_RejectInvalidLevelsAndKinds()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PrototypeContent.GetTowerStats(TowerArchetype.JiNu, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => PrototypeContent.GetTowerStats(TowerArchetype.JiNu, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => PrototypeContent.GetTowerStats((TowerArchetype)999, 1));
        }

        [Test]
        public void Sell_RefundsSeventyPercentOfTheBuildCost()
        {
            var buildCost = PrototypeBattle.GetTowerCost(TowerArchetype.JiNu);
            var battle = new PrototypeBattle(CreateLevel(startingGold: buildCost * 10));
            Assert.That(battle.TryBuildTower(0, TowerArchetype.JiNu), Is.True);
            var goldBefore = battle.Gold;
            var expectedRefund = (int)(buildCost * 0.7);

            var refund = battle.SellTower(0);

            Assert.That(refund, Is.EqualTo(expectedRefund));
            Assert.That(battle.Gold, Is.EqualTo(goldBefore + expectedRefund));
            Assert.That(battle.Towers.Count, Is.Zero, "Selling must remove the tower.");
        }

        [Test]
        public void Sell_AfterUpgradeRefundsTheTotalInvested()
        {
            var battle = new PrototypeBattle(CreateLevel(startingGold: 9999));
            battle.TryBuildTower(0, TowerArchetype.JiNu);
            battle.TryUpgradeTower(0);
            var tower = battle.Towers[0];
            var expectedRefund = (int)(tower.TotalInvested * 0.7);
            var goldBefore = battle.Gold;

            Assert.That(battle.SellTower(0), Is.EqualTo(expectedRefund));
            Assert.That(battle.Gold, Is.EqualTo(goldBefore + expectedRefund));
            Assert.That(battle.Towers.Count, Is.Zero);
        }

        [Test]
        public void Sell_OnEmptyOrInvalidSitesReturnsMinusOne()
        {
            var battle = new PrototypeBattle(CreateLevel(startingGold: 100));

            Assert.That(battle.SellTower(0), Is.EqualTo(-1));
            Assert.That(battle.SellTower(-1), Is.EqualTo(-1));
            Assert.That(battle.SellTower(99), Is.EqualTo(-1));
        }

        [Test]
        public void Gold_NeverGoesNegativeAcrossBuildUpgradeSellCycles()
        {
            var battle = new PrototypeBattle(CreateLevel(startingGold: 9999));

            for (var site = 0; site < battle.Level.BuildSites.Count; site++)
            {
                Assert.That(battle.TryBuildTower(site, TowerArchetype.SuiHuo), Is.True);
                for (var level = 1; level < PrototypeBattle.MaxTowerLevel; level++)
                {
                    Assert.That(battle.TryUpgradeTower(site), Is.True);
                }

                Assert.That(battle.SellTower(site), Is.GreaterThanOrEqualTo(0));
                Assert.That(battle.Gold, Is.GreaterThanOrEqualTo(0), "Gold must never go negative.");
            }
        }

        [Test]
        public void AllFiveEnemyArchetypes_CanSpawnAndLeak()
        {
            foreach (EnemyArchetype kind in Enum.GetValues(typeof(EnemyArchetype)))
            {
                var level = CreateLevel(startingLives: 10, spawns: new[] { Spawn(kind, 0) });
                var battle = new PrototypeBattle(level);
                Assert.That(battle.TryStartNextWave(), Is.True);

                RunUntilFinished(battle);

                Assert.That(battle.Enemies.Count, Is.EqualTo(1), $"{kind} should have spawned.");
                Assert.That(battle.Enemies[0].IsAlive, Is.False, $"{kind} should have leaked.");
                Assert.That(battle.Lives, Is.EqualTo(10 - PrototypeContent.GetEnemyDefinition(kind).LeakDamage));
            }
        }

        [Test]
        public void TenWaveLevel_CompletesWithoutSoftlock()
        {
            // The point of this test is that the ten-wave content always reaches a final
            // outcome instead of hanging: with no towers the battle legitimately ends in an
            // early defeat, and the wave schedule itself must not stall the simulation.
            var battle = new PrototypeBattle(PrototypeContent.CreateLevelOne(), seed: 42u);
            var guard = 0;

            while (battle.Outcome == PrototypeBattleOutcome.InProgress && guard < 60_000)
            {
                if (battle.CanStartWave)
                {
                    Assert.That(battle.TryStartNextWave(), Is.True);
                }

                battle.Tick();
                guard++;
            }

            Assert.That(battle.Outcome, Is.Not.EqualTo(PrototypeBattleOutcome.InProgress),
                "The ten-wave level must reach a final outcome.");
            Assert.That(guard, Is.LessThan(60_000), "The battle must not softlock.");
            Assert.That(battle.CurrentWaveNumber, Is.GreaterThanOrEqualTo(2),
                "The wave schedule must progress past the opening waves before a towerless defeat.");
        }

        [Test]
        public void WaveCompletion_GrantsItsFixedSupply()
        {
            var buildCost = PrototypeBattle.GetTowerCost(TowerArchetype.JiNu);
            var battle = new PrototypeBattle(CreateLevel(startingGold: buildCost));
            Assert.That(battle.TryBuildTower(0, TowerArchetype.JiNu), Is.True);
            Assert.That(battle.TryStartNextWave(), Is.True);
            Assert.That(battle.Gold, Is.Zero);

            RunUntilFinished(battle);

            var bounty = PrototypeContent.GetEnemyDefinition(EnemyArchetype.MoKui).Bounty;
            Assert.That(battle.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory));
            Assert.That(battle.Gold, Is.EqualTo(bounty + FixedSupply), "Wave clear must grant bounty plus fixed supply.");
        }

        private const int FixedSupply = 15;

        private static PrototypeLevelDefinition CreateLevel(
            int startingGold = 0,
            int startingLives = 5,
            IEnumerable<EnemySpawnDefinition> spawns = null)
        {
            return new PrototypeLevelDefinition(
                new ContentId("test.upgrade-economy"),
                "Test Upgrade",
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
                        spawns ?? new[] { Spawn(EnemyArchetype.MoKui, 0) },
                        fixedSupply: FixedSupply)
                });
        }

        private static EnemySpawnDefinition Spawn(EnemyArchetype kind, int delayTicks) =>
            new EnemySpawnDefinition(kind, delayTicks);

        private static void RunUntilFinished(PrototypeBattle battle)
        {
            for (var tick = 0; tick < 4000 && battle.Outcome == PrototypeBattleOutcome.InProgress; tick++)
            {
                battle.Tick();
            }

            Assert.That(battle.Outcome, Is.Not.EqualTo(PrototypeBattleOutcome.InProgress), "Fixture exceeded its tick budget.");
        }
    }
}
