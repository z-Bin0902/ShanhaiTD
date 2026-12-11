using System;
using System.Collections.Generic;
using System.Linq;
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
        public void SheBing_FieldsThreeGuardsThatBlockThreeGroundEnemies()
        {
            var level = CreateLevel(
                startingGold: PrototypeBattle.GetTowerCost(TowerArchetype.SheBing),
                spawns: new[]
                {
                    Spawn(EnemyArchetype.MoKui, 0),
                    Spawn(EnemyArchetype.MoKui, 0),
                    Spawn(EnemyArchetype.MoKui, 0),
                    Spawn(EnemyArchetype.MoKui, 0)
                });
            var normal = new PrototypeBattle(level);
            var defended = new PrototypeBattle(level);
            defended.TryBuildTower(0, TowerArchetype.SheBing);
            normal.TryStartNextWave();
            defended.TryStartNextWave();

            normal.Tick();
            defended.Tick();

            Assert.That(defended.Guards.Count, Is.EqualTo(PrototypeBattle.GuardsPerBarracks));
            Assert.That(defended.Guards.Select(guard => guard.Id).Distinct().Count(), Is.EqualTo(3));
            Assert.That(defended.Guards.Select(guard => guard.SlotIndex), Is.EquivalentTo(new[] { 0, 1, 2 }));
            Assert.That(defended.Guards.Select(guard => guard.RallyPosition).Distinct().Count(), Is.EqualTo(3));
            Assert.That(defended.Guards.Count(guard => guard.IsEngaged), Is.EqualTo(3));
            Assert.That(defended.Enemies.Count(enemy => enemy.PathProgress == 0f), Is.EqualTo(3),
                "Each guard blocks one ground enemy at its contact point.");
            Assert.That(defended.Enemies.Count(enemy => enemy.PathProgress > 0f), Is.EqualTo(1),
                "A fourth enemy must pass when all three guards are occupied.");
            Assert.That(normal.Enemies.All(enemy => enemy.PathProgress > 0f), Is.True);
            Assert.That(defended.Enemies.Take(3).All(enemy => enemy.Health < enemy.MaxHealth), Is.True);
        }

        [Test]
        public void SheBing_DoesNotBlockFlyingMoYa()
        {
            var battle = new PrototypeBattle(CreateLevel(
                startingGold: PrototypeBattle.GetTowerCost(TowerArchetype.SheBing),
                spawns: new[] { Spawn(EnemyArchetype.MoYa, 0) }));
            battle.TryBuildTower(0, TowerArchetype.SheBing);
            battle.TryStartNextWave();

            battle.Tick();

            Assert.That(battle.Guards.All(guard => !guard.IsEngaged), Is.True);
            Assert.That(battle.Enemies[0].PathProgress, Is.GreaterThan(0f));
            Assert.That(battle.Enemies[0].Health, Is.EqualTo(battle.Enemies[0].MaxHealth));
        }

        [Test]
        public void SheBing_UpgradePreservesGuardsAndSellingRemovesThem()
        {
            var buildCost = PrototypeBattle.GetTowerCost(TowerArchetype.SheBing);
            var upgradeCost = PrototypeContent.GetTowerStats(TowerArchetype.SheBing, 1).UpgradeCost;
            var battle = new PrototypeBattle(CreateLevel(startingGold: buildCost + upgradeCost));
            Assert.That(battle.TryBuildTower(0, TowerArchetype.SheBing), Is.True);
            var originalIds = battle.Guards.Select(guard => guard.Id).ToArray();
            var originalRally = battle.Guards.Select(guard => guard.RallyPosition).ToArray();
            var originalHealth = battle.Guards[0].MaxHealth;
            var originalDamage = battle.Guards[0].AttackDamage;

            Assert.That(battle.TryUpgradeTower(0), Is.True);

            Assert.That(battle.Guards.Select(guard => guard.Id), Is.EqualTo(originalIds));
            Assert.That(battle.Guards.Select(guard => guard.RallyPosition), Is.EqualTo(originalRally));
            Assert.That(battle.Guards.All(guard => guard.Level == 2), Is.True);
            Assert.That(battle.Guards[0].MaxHealth, Is.GreaterThan(originalHealth));
            Assert.That(battle.Guards[0].AttackDamage, Is.GreaterThan(originalDamage));

            Assert.That(battle.SellTower(0), Is.GreaterThanOrEqualTo(0));
            Assert.That(battle.Guards, Is.Empty);
        }

        [Test]
        public void SheBing_FallenGuardRespawnsOnTheSameStableStateObject()
        {
            var battle = new PrototypeBattle(CreateLevel(
                startingGold: PrototypeBattle.GetTowerCost(TowerArchetype.SheBing),
                spawns: new[] { Spawn(EnemyArchetype.JiaXiao, 0) }));
            battle.TryBuildTower(0, TowerArchetype.SheBing);
            battle.TryStartNextWave();
            battle.Tick();
            var guard = battle.Guards.Single(candidate => candidate.IsEngaged);
            var guardId = guard.Id;

            for (var tick = 0; tick < 400 && guard.IsAlive; tick++)
            {
                battle.Tick();
            }

            Assert.That(guard.IsAlive, Is.False, "A heavy enemy should eventually defeat its blocker.");
            Assert.That(guard.RespawnRemainingTicks, Is.GreaterThan(0));
            var respawnTicks = guard.RespawnRemainingTicks;
            for (var tick = 0; tick < respawnTicks; tick++)
            {
                battle.Tick();
            }

            Assert.That(guard.IsAlive, Is.True);
            Assert.That(guard.Health, Is.EqualTo(guard.MaxHealth));
            Assert.That(guard.Id, Is.EqualTo(guardId));
            Assert.That(battle.Guards.Single(candidate => candidate.Id == guardId), Is.SameAs(guard));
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
        public void CombatEvents_TowerFireHitAndDeathStayOrderedUntilExplicitlyConsumed()
        {
            var battle = new PrototypeBattle(CreateLevel(
                startingGold: PrototypeBattle.GetTowerCost(TowerArchetype.JiNu),
                spawns: new[] { Spawn(EnemyArchetype.MoKui, 0) }));
            Assert.That(battle.TryBuildTower(0, TowerArchetype.JiNu), Is.True);
            Assert.That(battle.TryStartNextWave(), Is.True);

            battle.Tick();

            Assert.That(
                battle.CombatEvents.Select(combatEvent => combatEvent.Kind),
                Is.EqualTo(new[]
                {
                    PrototypeCombatEventKind.TowerFired,
                    PrototypeCombatEventKind.EnemyHit
                }));
            var fired = battle.CombatEvents[0];
            Assert.That(fired.TickNumber, Is.EqualTo(1));
            Assert.That(fired.TowerSiteIndex, Is.Zero);
            Assert.That(fired.TowerKind, Is.EqualTo(TowerArchetype.JiNu));
            Assert.That(fired.TargetEntityId, Is.EqualTo(battle.Enemies[0].Id));
            Assert.That(fired.SourcePosition, Is.EqualTo(battle.Level.BuildSites[0]));
            Assert.That(fired.Damage, Is.GreaterThan(0));
            Assert.That(fired.Range, Is.EqualTo(PrototypeContent.GetTowerStats(TowerArchetype.JiNu, 1).Range));

            battle.Tick();
            Assert.That(battle.CombatEvents.Count, Is.EqualTo(2), "Tick must not discard unconsumed events.");
            battle.ClearCombatEvents();
            Assert.That(battle.CombatEvents, Is.Empty);

            while (battle.Enemies[0].IsAlive)
            {
                battle.Tick();
            }

            var pending = battle.CombatEvents.ToArray();
            Assert.That(pending.Length, Is.GreaterThanOrEqualTo(3));
            Assert.That(
                pending.Skip(pending.Length - 3).Select(combatEvent => combatEvent.Kind),
                Is.EqualTo(new[]
                {
                    PrototypeCombatEventKind.TowerFired,
                    PrototypeCombatEventKind.EnemyHit,
                    PrototypeCombatEventKind.EnemyDied
                }));
            Assert.That(pending[pending.Length - 1].TargetEntityId, Is.EqualTo(battle.Enemies[0].Id));

            var consumed = battle.ConsumeCombatEvents();

            Assert.That(consumed, Is.EqualTo(pending));
            Assert.That(battle.CombatEvents, Is.Empty);
        }

        [Test]
        public void CombatEvents_SoldierExchangeReportsAttacksHitsAndSoldierDeathInOrder()
        {
            var battle = new PrototypeBattle(CreateLevel(
                startingGold: PrototypeBattle.GetTowerCost(TowerArchetype.SheBing),
                spawns: new[] { Spawn(EnemyArchetype.JiaXiao, 0) }));
            Assert.That(battle.TryBuildTower(0, TowerArchetype.SheBing), Is.True);
            Assert.That(battle.TryStartNextWave(), Is.True);

            battle.Tick();

            var guard = battle.Guards.Single(candidate => candidate.IsEngaged);
            var enemy = battle.Enemies.Single();
            Assert.That(
                battle.CombatEvents.Select(combatEvent => combatEvent.Kind),
                Is.EqualTo(new[]
                {
                    PrototypeCombatEventKind.SoldierAttacked,
                    PrototypeCombatEventKind.EnemyHit,
                    PrototypeCombatEventKind.EnemyCounterattacked,
                    PrototypeCombatEventKind.SoldierHit
                }));
            Assert.That(battle.CombatEvents[0].SourceEntityId, Is.EqualTo(guard.Id));
            Assert.That(battle.CombatEvents[0].TargetEntityId, Is.EqualTo(enemy.Id));
            Assert.That(battle.CombatEvents[2].SourceEntityId, Is.EqualTo(enemy.Id));
            Assert.That(battle.CombatEvents[2].TargetEntityId, Is.EqualTo(guard.Id));
            battle.ClearCombatEvents();

            for (var tick = 0; tick < 400 && guard.IsAlive; tick++)
            {
                battle.Tick();
            }

            Assert.That(guard.IsAlive, Is.False);
            var pending = battle.CombatEvents.ToArray();
            Assert.That(pending.Length, Is.GreaterThanOrEqualTo(3));
            var deathEventIndex = Array.FindIndex(
                pending,
                combatEvent => combatEvent.Kind == PrototypeCombatEventKind.SoldierDied
                    && combatEvent.TargetEntityId == guard.Id);
            Assert.That(deathEventIndex, Is.GreaterThanOrEqualTo(2));
            Assert.That(
                pending.Skip(deathEventIndex - 2).Take(3).Select(combatEvent => combatEvent.Kind),
                Is.EqualTo(new[]
                {
                    PrototypeCombatEventKind.EnemyCounterattacked,
                    PrototypeCombatEventKind.SoldierHit,
                    PrototypeCombatEventKind.SoldierDied
                }));
            Assert.That(pending[deathEventIndex].TargetPosition, Is.EqualTo(pending[deathEventIndex - 1].TargetPosition));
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
            Assert.That(first.TryBuildTower(1, TowerArchetype.SheBing),
                Is.EqualTo(second.TryBuildTower(1, TowerArchetype.SheBing)));
            Assert.That(first.TryStartNextWave(), Is.EqualTo(second.TryStartNextWave()));

            for (var tick = 0; tick < 500; tick++)
            {
                first.Tick();
                second.Tick();
                AssertEquivalent(first, second);
            }
        }

        [TestCase(TowerArchetype.JiNu)]
        [TestCase(TowerArchetype.SuiHuo)]
        [TestCase(TowerArchetype.SiLing)]
        public void DifferentLengthRoutes_TargetLeastRemainingDistanceNotHighestPercentage(TowerArchetype kind)
        {
            var battle = new PrototypeBattle(new PrototypeLevelDefinition(
                new ContentId("test.exit-priority"), "Routes", "Different route lengths.", 1000, 20,
                new[]
                {
                    new PrototypePath(new ContentId("test.short"), "Short",
                        new[] { new NormalizedPoint(0.6f, 0.5f), new NormalizedPoint(1f, 0.5f) }),
                    new PrototypePath(new ContentId("test.long"), "Long",
                        new[] { new NormalizedPoint(0.4f, 0.5f), new NormalizedPoint(1f, 0.5f) })
                },
                new[] { new NormalizedPoint(0.86f, 0.5f) },
                new[] { new WaveDefinition("Wave", new[] {
                    new EnemySpawnDefinition(EnemyArchetype.MoKui, 0, 1),
                    new EnemySpawnDefinition(EnemyArchetype.MoKui, 45, 0) }) },
                LevelGrid.Continuous));
            battle.TryStartNextWave();
            for (var tick = 0; tick < 100; tick++) battle.Tick();

            var onLongRoute = battle.Enemies.Single(enemy => enemy.PathIndex == 1);
            var onShortRoute = battle.Enemies.Single(enemy => enemy.PathIndex == 0);
            Assert.That(onLongRoute.PathProgress, Is.GreaterThan(onShortRoute.PathProgress));
            Assert.That((1 - onShortRoute.PathProgress) * 0.4,
                Is.LessThan((1 - onLongRoute.PathProgress) * 0.6));
            Assert.That(battle.TryBuildTower(0, kind), Is.True);
            battle.ClearCombatEvents();
            battle.Tick();

            var shot = battle.CombatEvents.Single(cue => cue.Kind == PrototypeCombatEventKind.TowerFired);
            Assert.That(shot.TargetEntityId, Is.EqualTo(onShortRoute.Id),
                "Both targets are in range; the one closer to the shared exit must take priority.");
        }

        [Test]
        public void EqualRemainingDistance_TargetsLowerEntityIdDeterministically()
        {
            var battle = new PrototypeBattle(CreateLevel(startingGold: 80,
                spawns: new[] { Spawn(EnemyArchetype.MoKui, 0), Spawn(EnemyArchetype.MoKui, 0) }));
            battle.TryStartNextWave();
            battle.Tick();
            Assert.That(battle.Enemies[0].PathProgress, Is.EqualTo(battle.Enemies[1].PathProgress));
            battle.TryBuildTower(0, TowerArchetype.JiNu);
            battle.ClearCombatEvents();
            battle.Tick();

            var shot = battle.CombatEvents.Single(cue => cue.Kind == PrototypeCombatEventKind.TowerFired);
            Assert.That(shot.TargetEntityId, Is.EqualTo(battle.Enemies[0].Id));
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
            Assert.That(first.Guards.Count, Is.EqualTo(second.Guards.Count));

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

            for (var index = 0; index < first.Guards.Count; index++)
            {
                Assert.That(first.Guards[index].Id, Is.EqualTo(second.Guards[index].Id));
                Assert.That(first.Guards[index].SiteIndex, Is.EqualTo(second.Guards[index].SiteIndex));
                Assert.That(first.Guards[index].SlotIndex, Is.EqualTo(second.Guards[index].SlotIndex));
                Assert.That(first.Guards[index].Level, Is.EqualTo(second.Guards[index].Level));
                Assert.That(first.Guards[index].PathIndex, Is.EqualTo(second.Guards[index].PathIndex));
                Assert.That(first.Guards[index].RallyPathProgress, Is.EqualTo(second.Guards[index].RallyPathProgress));
                Assert.That(first.Guards[index].RallyPosition, Is.EqualTo(second.Guards[index].RallyPosition));
                Assert.That(first.Guards[index].Position, Is.EqualTo(second.Guards[index].Position));
                Assert.That(first.Guards[index].Health, Is.EqualTo(second.Guards[index].Health));
                Assert.That(first.Guards[index].MaxHealth, Is.EqualTo(second.Guards[index].MaxHealth));
                Assert.That(first.Guards[index].IsAlive, Is.EqualTo(second.Guards[index].IsAlive));
                Assert.That(first.Guards[index].IsEngaged, Is.EqualTo(second.Guards[index].IsEngaged));
                Assert.That(first.Guards[index].RespawnRemainingTicks,
                    Is.EqualTo(second.Guards[index].RespawnRemainingTicks));
                Assert.That(first.Guards[index].TargetEnemyId, Is.EqualTo(second.Guards[index].TargetEnemyId));
                Assert.That(first.Guards[index].AttackCooldownRemainingTicks,
                    Is.EqualTo(second.Guards[index].AttackCooldownRemainingTicks));
            }
        }

        [Test]
        public void SuiHuo_DoesNotTargetOrSplashFlyingMoYa()
        {
            var level = new PrototypeLevelDefinition(
                new ContentId("test.suihuo-no-air"), "Test", "Test",
                startingGold: 300, startingLives: 20,
                path: new[] { new NormalizedPoint(0.1f, 0.5f), new NormalizedPoint(0.9f, 0.5f) },
                buildSites: new[] { new NormalizedPoint(0.4f, 0.45f) },
                waves: new[] { new WaveDefinition("Air", new[] { new EnemySpawnDefinition(EnemyArchetype.MoYa, 0) }) });
            var battle = new PrototypeBattle(level);
            Assert.That(battle.TryBuildTower(0, TowerArchetype.SuiHuo), Is.True);
            Assert.That(battle.TryStartNextWave(), Is.True);
            for (var tick = 0; tick < 60; tick++) battle.Tick();

            Assert.That(battle.Enemies[0].Health, Is.EqualTo(battle.Enemies[0].MaxHealth),
                "Ground fire-pit artillery must not damage flying MoYa.");
        }

        [Test]
        public void SheBing_TrySetRallyPoint_MovesGuardsWithinRadiusAndRejectsFarPoints()
        {
            var level = new PrototypeLevelDefinition(
                new ContentId("test.rally"), "Test", "Test",
                startingGold: 300, startingLives: 20,
                path: new[] { new NormalizedPoint(0.1f, 0.5f), new NormalizedPoint(0.9f, 0.5f) },
                buildSites: new[] { new NormalizedPoint(0.4f, 0.44f) },
                waves: new[] { new WaveDefinition("W1", new[] { new EnemySpawnDefinition(EnemyArchetype.MoKui, 0) }) });
            var battle = new PrototypeBattle(level);
            Assert.That(battle.TryBuildTower(0, TowerArchetype.SheBing), Is.True);
            var originalX = battle.Guards[0].RallyPosition.X;

            Assert.That(battle.TrySetRallyPoint(0, new NormalizedPoint(0.52f, 0.50f)), Is.True);
            Assert.That(battle.Guards[0].RallyPosition.X, Is.GreaterThan(originalX + 0.08f));
            Assert.That(battle.TrySetRallyPoint(0, new NormalizedPoint(0.88f, 0.50f)), Is.False,
                "Rally points outside command radius must be rejected.");
        }

        [Test]
        public void DistantRally_GuardsMarchBeforeTheyCanAttackOrBlock()
        {
            var entry = new NormalizedPoint(0.30f, 0.5f);
            var tower = new NormalizedPoint(0.51f, 0.5f);
            var level = new PrototypeLevelDefinition(new ContentId("test.guard-march"), "Test", "Test", 300, 20,
                new[] { entry, new NormalizedPoint(0.9f, 0.5f) }, new[] { tower },
                new[] { new WaveDefinition("Wave", new[] { Spawn(EnemyArchetype.JiaXiao, 0) }) });
            var battle = new PrototypeBattle(level);
            Assert.That(battle.TryBuildTower(0, TowerArchetype.SheBing), Is.True);
            Assert.That(battle.TrySetRallyPoint(0, entry), Is.True);
            var first = battle.Guards[0];
            Assert.That(first.Position, Is.EqualTo(tower));
            Assert.That(battle.TryStartNextWave(), Is.True);
            battle.Tick();
            var enemy = battle.Enemies.Single();
            Assert.That(first.PreviousPosition, Is.EqualTo(tower));
            Assert.That(first.Position.X, Is.InRange(entry.X + 0.1f, tower.X - 0.001f));
            Assert.That(battle.Guards.Any(g => g.IsEngaged), Is.False);
            Assert.That(enemy.Health, Is.EqualTo(enemy.MaxHealth));
            Assert.That(enemy.PathProgress, Is.GreaterThan(0f));

            for (var tick = 0; tick < 40 && !first.IsEngaged; tick++) battle.Tick();
            Assert.That(first.IsEngaged, Is.True);
            Assert.That(enemy.Health, Is.LessThan(enemy.MaxHealth));
            var blockedAt = enemy.PathProgress;
            battle.Tick();
            Assert.That(enemy.PathProgress, Is.EqualTo(blockedAt));
            var beforeRecall = first.Position;
            Assert.That(battle.TrySetRallyPoint(0, tower), Is.True);
            Assert.That(first.Position, Is.EqualTo(beforeRecall));
            Assert.That(first.IsEngaged, Is.False);
            battle.Tick();
            Assert.That(enemy.PathProgress, Is.GreaterThan(blockedAt));
        }

        [Test]
        public void TryCallWaveEarly_AwardsBonusGoldAndAdvancesWaveOnceSpawnsFinish()
        {
            var level = new PrototypeLevelDefinition(
                new ContentId("test.early-wave"), "Test", "Test",
                startingGold: 100, startingLives: 20,
                path: new[] { new NormalizedPoint(0.05f, 0.5f), new NormalizedPoint(0.95f, 0.5f) },
                buildSites: new[] { new NormalizedPoint(0.5f, 0.4f) },
                waves: new[]
                {
                    new WaveDefinition("W1", new[] { new EnemySpawnDefinition(EnemyArchetype.JiaXiao, 0) }, fixedSupply: 20),
                    new WaveDefinition("W2", new[] { new EnemySpawnDefinition(EnemyArchetype.MoKui, 0) }, fixedSupply: 20)
                });
            var battle = new PrototypeBattle(level);
            Assert.That(battle.TryStartNextWave(), Is.True);
            battle.Tick();

            Assert.That(battle.CanCallWaveEarly, Is.True);
            var goldBefore = battle.Gold;
            Assert.That(battle.TryCallWaveEarly(out var bonus), Is.True);
            Assert.That(bonus, Is.GreaterThanOrEqualTo(4));
            Assert.That(battle.Gold, Is.EqualTo(goldBefore + 20 + bonus));
            Assert.That(battle.CurrentWaveNumber, Is.EqualTo(2));
        }

        [Test]
        public void SkyfireSeal_HitsGroundAndFlyingEnemies_SundersArmor_AwardsBounty_AndEnforcesCooldown()
        {
            var level = new PrototypeLevelDefinition(
                new ContentId("test.skyfire"), "Test", "Test",
                startingGold: 300, startingLives: 20,
                path: new[] { new NormalizedPoint(0.1f, 0.5f), new NormalizedPoint(0.9f, 0.5f) },
                buildSites: new[] { new NormalizedPoint(0.25f, 0.44f) },
                waves: new[]
                {
                    new WaveDefinition("Mixed", new[]
                    {
                        new EnemySpawnDefinition(EnemyArchetype.MoYa, 0),
                        new EnemySpawnDefinition(EnemyArchetype.JiaXiao, 0)
                    }),
                    new WaveDefinition("Followup", new[] { new EnemySpawnDefinition(EnemyArchetype.MoKui, 0) })
                });
            var battle = new PrototypeBattle(level);
            Assert.That(battle.CanCastSkill(PrototypeActiveSkillKind.SkyfireSeal), Is.True);
            Assert.That(battle.TryStartNextWave(), Is.True);
            battle.Tick();

            var flying = battle.Enemies[0];
            var heavy = battle.Enemies[1];
            var goldBefore = battle.Gold;
            var hitCount = 0;
            Assert.That(battle.TryCastSkyfire(new NormalizedPoint(0.11f, 0.50f), out hitCount), Is.True);
            Assert.That(hitCount, Is.EqualTo(2), "Skyfire Seal must hit both flying MoYa and ground JiaXiao.");
            Assert.That(flying.IsAlive, Is.False, "Flying MoYa should be slain by direct Skyfire strike.");
            Assert.That(battle.Gold, Is.GreaterThan(goldBefore), "Skyfire kill must award enemy bounty immediately.");
            Assert.That(heavy.IsAlive, Is.True);
            Assert.That(heavy.IsArmorSundered, Is.True, "Surviving heavy JiaXiao must have sundered armor.");
            Assert.That(heavy.EffectiveArmor, Is.Zero);
            Assert.That(battle.CanCastSkill(PrototypeActiveSkillKind.SkyfireSeal), Is.False);
            Assert.That(battle.SkyfireCooldownRemainingTicks, Is.EqualTo(PrototypeBattle.SkyfireCooldownTicks));

            var ignoredHits = 0;
            Assert.That(battle.TryCastSkyfire(new NormalizedPoint(0.11f, 0.50f), out ignoredHits), Is.False,
                "Skyfire must reject casts while on cooldown.");

            // Build JiNu crossbow and verify sundered JiaXiao takes full unmitigated arrow damage.
            Assert.That(battle.TryBuildTower(0, TowerArchetype.JiNu), Is.True);
            var healthBeforeArrow = heavy.Health;
            battle.Tick();
            var jiNuBaseDamage = battle.Balance.GetTowerStats(TowerArchetype.JiNu, 1).Damage;
            Assert.That(healthBeforeArrow - heavy.Health, Is.EqualTo(jiNuBaseDamage),
                "Sundered armor must allow JiNu arrows to deal full unmitigated damage.");

            for (var tick = 0; tick < PrototypeBattle.SkyfireCooldownTicks; tick++)
            {
                battle.Tick();
            }
            Assert.That(battle.SkyfireCooldownRemainingTicks, Is.Zero);
        }

        [Test]
        public void MilitiaCall_SnapsToRoad_InterceptsGroundEnemies_RejectsFarPoints_AndExpiresCleanly()
        {
            var level = new PrototypeLevelDefinition(
                new ContentId("test.militia"), "Test", "Test",
                startingGold: 100, startingLives: 20,
                path: new[] { new NormalizedPoint(0.1f, 0.5f), new NormalizedPoint(0.9f, 0.5f) },
                buildSites: new[] { new NormalizedPoint(0.5f, 0.2f) },
                waves: new[]
                {
                    new WaveDefinition("Ground", new[] { new EnemySpawnDefinition(EnemyArchetype.MoKui, 0) }),
                    new WaveDefinition("Followup", new[] { new EnemySpawnDefinition(EnemyArchetype.MoKui, 0) })
                });
            var battle = new PrototypeBattle(level);

            NormalizedPoint rejectedSnap;
            Assert.That(battle.TrySummonMilitia(new NormalizedPoint(0.5f, 0.02f), out rejectedSnap), Is.False,
                "Tapping far outside MaxMilitiaSnapRadius must reject without spending cooldown.");
            Assert.That(battle.CanCastSkill(PrototypeActiveSkillKind.MilitiaCall), Is.True);

            NormalizedPoint snappedPoint;
            Assert.That(battle.TrySummonMilitia(new NormalizedPoint(0.22f, 0.56f), out snappedPoint), Is.True);
            Assert.That(snappedPoint.Y, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(battle.Guards.Count, Is.EqualTo(PrototypeBattle.MilitiaCount));
            Assert.That(battle.Guards[0].IsSummonedMilitia, Is.True);
            Assert.That(battle.Guards[0].RemainingLifetimeTicks, Is.EqualTo(PrototypeBattle.MilitiaLifetimeTicks));
            Assert.That(battle.CanCastSkill(PrototypeActiveSkillKind.MilitiaCall), Is.False);

            Assert.That(battle.TryStartNextWave(), Is.True);
            var engagedAnyTick = false;
            for (var tick = 0; tick < 80; tick++)
            {
                battle.Tick();
                for (var g = 0; g < battle.Guards.Count; g++)
                {
                    if (battle.Guards[g].IsEngaged)
                    {
                        engagedAnyTick = true;
                    }
                }
            }
            Assert.That(engagedAnyTick, Is.True, "Summoned militia must intercept approaching ground enemies.");

            for (var tick = 0; tick < PrototypeBattle.MilitiaLifetimeTicks + 5; tick++)
            {
                battle.Tick();
            }
            Assert.That(battle.Guards.Count, Is.Zero,
                "Temporary militia must expire permanently after MilitiaLifetimeTicks without respawning.");
        }

        [Test]
        public void SiLing_MarksPiercingHitWithoutLoweringOtherAttackersEffectiveArmor()
        {
            var level = new PrototypeLevelDefinition(
                new ContentId("test.siling-mark"), "Test", "Test",
                startingGold: 300, startingLives: 20,
                path: new[] { new NormalizedPoint(0.1f, 0.5f), new NormalizedPoint(0.9f, 0.5f) },
                buildSites: new[] { new NormalizedPoint(0.18f, 0.45f), new NormalizedPoint(0.19f, 0.45f) },
                waves: new[]
                {
                    new WaveDefinition("Heavy", new[] { new EnemySpawnDefinition(EnemyArchetype.JiaXiao, 0) })
                });
            var battle = new PrototypeBattle(level);
            Assert.That(battle.TryBuildTower(0, TowerArchetype.SiLing), Is.True);
            Assert.That(battle.TryStartNextWave(), Is.True);
            battle.Tick();

            var heavy = battle.Enemies[0];
            Assert.That(heavy.HasArmorPierceMark, Is.True);
            Assert.That(heavy.EffectiveArmor, Is.EqualTo(battle.Balance.GetEnemyDefinition(heavy.Kind).Armor));
            Assert.That(heavy.IsArmorSundered, Is.False, "SiLing mark must not alter passive armor math for other towers.");
            var health = heavy.Health;
            Assert.That(battle.TryBuildTower(1, TowerArchetype.JiNu), Is.True);
            battle.Tick();
            Assert.That(health - heavy.Health, Is.EqualTo(1), "Piercing a heavy enemy leaves its armor intact for arrows.");
            Assert.That(battle.TryCastSkyfire(new NormalizedPoint(0.11f, 0.5f), out _), Is.True);
            Assert.That(heavy.EffectiveArmor, Is.Zero);
        }
        [Test]
        public void LevelOne_InteractiveLandmarks_BellStunsAndDamages_BeaconBoostsGlobalRangeAndAwardsGold()
        {
            var levelOne = PrototypeContent.CreateLevelOne();
            Assert.That(levelOne.Landmarks.Count, Is.EqualTo(2));
            Assert.That(levelOne.Landmarks[0].Kind, Is.EqualTo(BattlefieldLandmarkKind.BellPavilion));
            Assert.That(levelOne.Landmarks[1].Kind, Is.EqualTo(BattlefieldLandmarkKind.SignalBeacon));

            var bellPos = levelOne.Landmarks[0].Position;
            var testLevel = new PrototypeLevelDefinition(
                new ContentId("test.p25.landmarks.l1"), "TestL1", "Story",
                startingGold: 300, startingLives: 20,
                paths: new[] { new PrototypePath(new ContentId("p.bell"), "BellPath", new[] { bellPos, new NormalizedPoint(0.88f, 0.48f) }) },
                buildSites: new[] { new NormalizedPoint(0.35f, 0.75f) },
                waves: new[] { new WaveDefinition("W1", new[] { new EnemySpawnDefinition(EnemyArchetype.JiaXiao, 0) }) },
                landmarks: levelOne.Landmarks);

            var battle = new PrototypeBattle(testLevel);
            Assert.That(battle.TryBuildTower(0, TowerArchetype.JiNu), Is.True);
            var tower = battle.Towers[0];
            var baseRange = battle.GetEffectiveTowerStats(tower).Range;

            Assert.That(battle.TryStartNextWave(), Is.True);
            battle.Tick();
            var enemy = battle.Enemies[0];
            var hpBefore = enemy.Health;

            // Trigger BellPavilion (free, 660 ticks CD, stun + 32 true damage)
            Assert.That(battle.TryInteractLandmark(0), Is.True);
            Assert.That(enemy.IsStunned, Is.True, "BellPavilion must stun enemies within sonic radius.");
            Assert.That(enemy.Health, Is.EqualTo(hpBefore - 32));
            Assert.That(battle.TryInteractLandmark(0), Is.False, "BellPavilion must respect cooldown before re-ringing.");

            // Trigger SignalBeacon (costs 55 gold, awards +20 scout gold, permanently boosts global tower range +8%)
            var goldBeforeBeacon = battle.Gold;
            Assert.That(battle.TryInteractLandmark(1), Is.True);
            Assert.That(battle.Gold, Is.EqualTo(goldBeforeBeacon - 55 + 20));
            Assert.That(battle.GlobalRangeMultiplier, Is.EqualTo(1.08f).Within(0.0001f));
            Assert.That(battle.GetEffectiveTowerStats(tower).Range, Is.EqualTo(baseRange * 1.08f).Within(0.0005f));
            Assert.That(battle.TryInteractLandmark(1), Is.False, "Permanent SignalBeacon cannot be purchased twice.");
        }

        [Test]
        public void LevelTwo_InteractiveLandmarks_MiguTreeSlowsAndGrantsGold_RuneSteleAutoPulsesArmorSunder()
        {
            var levelTwo = PrototypeContent.CreateLevelTwo();
            Assert.That(levelTwo.Landmarks.Count, Is.EqualTo(2));
            Assert.That(levelTwo.Landmarks[0].Kind, Is.EqualTo(BattlefieldLandmarkKind.MiguSacredTree));
            Assert.That(levelTwo.Landmarks[1].Kind, Is.EqualTo(BattlefieldLandmarkKind.ZhaoyaoRuneStele));

            var miguPos = levelTwo.Landmarks[0].Position;
            var stelePos = levelTwo.Landmarks[1].Position;
            var testLevel = new PrototypeLevelDefinition(
                new ContentId("test.p25.landmarks.l2"), "TestL2", "Story",
                startingGold: 360, startingLives: 20,
                paths: new[]
                {
                    new PrototypePath(new ContentId("p.migu"), "MiguPath", new[] { miguPos, new NormalizedPoint(0.90f, 0.50f) }),
                    new PrototypePath(new ContentId("p.stele"), "StelePath", new[] { stelePos, new NormalizedPoint(0.90f, 0.50f) })
                },
                buildSites: new[] { new NormalizedPoint(0.25f, 0.79f) },
                waves: new[]
                {
                    new WaveDefinition("W1", new[]
                    {
                        new EnemySpawnDefinition(EnemyArchetype.JiYuan, 0, 0),
                        new EnemySpawnDefinition(EnemyArchetype.JiaXiao, 310, 1)
                    })
                },
                landmarks: levelTwo.Landmarks);

            var battle = new PrototypeBattle(testLevel);
            Assert.That(battle.TryStartNextWave(), Is.True);
            battle.Tick();

            var runner = battle.Enemies[0];
            var goldBefore = battle.Gold;
            Assert.That(battle.TryInteractLandmark(0), Is.True);
            Assert.That(battle.Gold, Is.EqualTo(goldBefore + 12));
            Assert.That(runner.IsSlowed, Is.True, "MiguSacredTree leaf storm must slow enemies in radius.");

            // Awaken ZhaoyaoRuneStele (costs 60 gold); after 300 ticks cooldown expires, incoming JiaXiao triggers auto-pulse!
            Assert.That(battle.TryInteractLandmark(1), Is.True);
            Assert.That(battle.Landmarks[1].IsActivated, Is.True);

            var sawAutoSunder = false;
            for (var t = 0; t < 340; t++)
            {
                battle.Tick();
                for (var e = 0; e < battle.Enemies.Count; e++)
                {
                    if (battle.Enemies[e].Kind == EnemyArchetype.JiaXiao && battle.Enemies[e].IsArmorSundered)
                    {
                        sawAutoSunder = true;
                    }
                }
            }

            Assert.That(sawAutoSunder, Is.True, "Awakened ZhaoyaoRuneStele must automatically pulse and sunder armored enemies.");
        }
    }
}
