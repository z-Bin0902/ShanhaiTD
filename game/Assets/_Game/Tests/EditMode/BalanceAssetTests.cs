using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Content.Authoring;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShanhaiTD.Tests.EditMode
{
    public sealed class BalanceAssetTests
    {
        [Test]
        public void CopyFromThenToDefinition_PreservesAllTowersGuardsEnemiesAndEconomy()
        {
            var source = PrototypeContent.CreateDefaultBalanceTable();
            var asset = ScriptableObject.CreateInstance<BalanceAsset>();
            try
            {
                asset.CopyFrom(source);
                var roundTrip = asset.ToDefinition();

                Assert.That(roundTrip.Id, Is.EqualTo(source.Id));
                Assert.That(roundTrip.DisplayName, Is.EqualTo(source.DisplayName));
                Assert.That(roundTrip.SellRefundRatio, Is.EqualTo(source.SellRefundRatio).Within(1e-5f));
                Assert.That(roundTrip.EarlyWaveMinBonus, Is.EqualTo(source.EarlyWaveMinBonus));
                Assert.That(roundTrip.EarlyWaveMaxBonus, Is.EqualTo(source.EarlyWaveMaxBonus));
                Assert.That(roundTrip.EarlyWavePerEnemyBonus, Is.EqualTo(source.EarlyWavePerEnemyBonus));

                foreach (TowerArchetype kind in System.Enum.GetValues(typeof(TowerArchetype)))
                {
                    var expectedDef = source.GetTowerDefinition(kind);
                    var actualDef = roundTrip.GetTowerDefinition(kind);
                    Assert.That(actualDef.DisplayName, Is.EqualTo(expectedDef.DisplayName));
                    Assert.That(actualDef.Cost, Is.EqualTo(expectedDef.Cost));

                    for (var level = 1; level <= 3; level++)
                    {
                        var expectedTier = source.GetTowerStats(kind, level);
                        var actualTier = roundTrip.GetTowerStats(kind, level);
                        Assert.That(actualTier.Damage, Is.EqualTo(expectedTier.Damage));
                        Assert.That(actualTier.Range, Is.EqualTo(expectedTier.Range).Within(1e-5f));
                        Assert.That(actualTier.CooldownTicks, Is.EqualTo(expectedTier.CooldownTicks));
                        Assert.That(actualTier.SplashRadius, Is.EqualTo(expectedTier.SplashRadius).Within(1e-5f));
                        Assert.That(actualTier.ArmorPiercing, Is.EqualTo(expectedTier.ArmorPiercing).Within(1e-5f));
                        Assert.That(actualTier.SlowMultiplier, Is.EqualTo(expectedTier.SlowMultiplier).Within(1e-5f));
                        Assert.That(actualTier.UpgradeCost, Is.EqualTo(expectedTier.UpgradeCost));
                    }

                    foreach (var branch in new[] { TowerSpecializationBranch.BranchA, TowerSpecializationBranch.BranchB })
                    {
                        var expectedSpec = source.GetTowerSpecialization(kind, branch);
                        var actualSpec = roundTrip.GetTowerSpecialization(kind, branch);
                        Assert.That(actualSpec.DisplayName, Is.EqualTo(expectedSpec.DisplayName));
                        Assert.That(actualSpec.SpecializationCost, Is.EqualTo(expectedSpec.SpecializationCost));
                        Assert.That(actualSpec.Damage, Is.EqualTo(expectedSpec.Damage));
                        Assert.That(actualSpec.Range, Is.EqualTo(expectedSpec.Range).Within(1e-5f));
                        Assert.That(actualSpec.SkillKind, Is.EqualTo(expectedSpec.SkillKind));
                        Assert.That(actualSpec.SkillName, Is.EqualTo(expectedSpec.SkillName));
                        Assert.That(actualSpec.SkillCooldownTicks, Is.EqualTo(expectedSpec.SkillCooldownTicks));
                        Assert.That(actualSpec.SkillPower, Is.EqualTo(expectedSpec.SkillPower));
                    }
                }

                for (var level = 1; level <= 3; level++)
                {
                    var expectedGuard = source.GetGuardStats(level);
                    var actualGuard = roundTrip.GetGuardStats(level);
                    Assert.That(actualGuard.MaxHealth, Is.EqualTo(expectedGuard.MaxHealth));
                    Assert.That(actualGuard.Armor, Is.EqualTo(expectedGuard.Armor));
                    Assert.That(actualGuard.RespawnDurationTicks, Is.EqualTo(expectedGuard.RespawnDurationTicks));
                }

                foreach (EnemyArchetype kind in System.Enum.GetValues(typeof(EnemyArchetype)))
                {
                    var expectedEnemy = source.GetEnemyDefinition(kind);
                    var actualEnemy = roundTrip.GetEnemyDefinition(kind);
                    Assert.That(actualEnemy.DisplayName, Is.EqualTo(expectedEnemy.DisplayName));
                    Assert.That(actualEnemy.MaxHealth, Is.EqualTo(expectedEnemy.MaxHealth));
                    Assert.That(actualEnemy.SpeedPerTick, Is.EqualTo(expectedEnemy.SpeedPerTick).Within(1e-6f));
                    Assert.That(actualEnemy.Armor, Is.EqualTo(expectedEnemy.Armor));
                    Assert.That(actualEnemy.Bounty, Is.EqualTo(expectedEnemy.Bounty));
                    Assert.That(actualEnemy.LeakDamage, Is.EqualTo(expectedEnemy.LeakDamage));
                    Assert.That(actualEnemy.MeleeDamage, Is.EqualTo(expectedEnemy.MeleeDamage));
                }

                Assert.That(ContentValidator.ValidateBalance(roundTrip), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void BakedDefaultBalance_LoadsFromResourcesAndPassesValidation()
        {
            var loaded = LevelCatalog.TryCreateDefaultBalance(out var balance);

            Assert.That(loaded, Is.True, "Resources/Content/Balance/balance.default.asset must load.");
            Assert.That(balance, Is.Not.Null);
            Assert.That(balance.Id.Value, Is.EqualTo(LevelCatalog.DefaultBalanceId));
            Assert.That(ContentValidator.ValidateBalance(balance), Is.Empty);

            LogAssert.Expect(LogType.Error, new Regex("Missing balance asset"));
            Assert.That(LevelCatalog.TryCreateBalance(new ContentId("balance.missing"), out _), Is.False);
        }

        [Test]
        public void CustomBalanceTable_DrivesSimulationWithoutTouchingCode()
        {
            var def = BalanceTable.Default;
            var customTowers = new[]
            {
                new TowerBalanceEntry(
                    new TowerDefinition(TowerArchetype.JiNu, "机弩台", 50, 0.32f, 99, 5, 0f, 0.5f, 1f),
                    new[]
                    {
                        new TowerLevelStats(1, 99, 0.32f, 5, 0f, 0.5f, 1f, 30),
                        new TowerLevelStats(2, 140, 0.34f, 5, 0f, 0.6f, 1f, 45),
                        new TowerLevelStats(3, 190, 0.36f, 4, 0f, 0.7f, 1f, 0)
                    }),
                def.GetTowerEntry(TowerArchetype.SuiHuo),
                def.GetTowerEntry(TowerArchetype.SiLing),
                def.GetTowerEntry(TowerArchetype.SheBing)
            };
            var customGuards = new[]
            {
                new GuardLevelStats(1, 220, 8, 60),
                new GuardLevelStats(2, 280, 12, 50),
                new GuardLevelStats(3, 350, 16, 40)
            };
            var customBalance = new BalanceTable(
                new ContentId("balance.custom-test"),
                "测试数值表",
                customTowers,
                customGuards,
                def.Enemies,
                sellRefundRatio: 0.80f,
                earlyWaveMinBonus: 10,
                earlyWaveMaxBonus: 30,
                earlyWavePerEnemyBonus: 5);

            var level = PrototypeContent.CreateLevelOne();
            var battle = new PrototypeBattle(level, seed: 1u, balance: customBalance);

            Assert.That(battle.TryBuildTower(0, TowerArchetype.JiNu), Is.True);
            Assert.That(battle.Gold, Is.EqualTo(level.StartingGold - 50));
            Assert.That(battle.SellTower(0), Is.EqualTo(40));

            Assert.That(battle.TryBuildTower(1, TowerArchetype.SheBing), Is.True);
            Assert.That(battle.Guards[0].MaxHealth, Is.EqualTo(220));
            Assert.That(battle.Guards[0].Armor, Is.EqualTo(8));
        }

        [Test]
        public void LivingEnemiesAndZeroGcEventDrain_StayConsistentWithFullSnapshot()
        {
            var level = new PrototypeLevelDefinition(
                new ContentId("level.test.hotpath"),
                "热路径测试",
                "验证存活索引与零分配事件消费。",
                startingGold: 300,
                startingLives: 10,
                path: new[]
                {
                    new NormalizedPoint(0.10f, 0.50f),
                    new NormalizedPoint(0.90f, 0.50f)
                },
                buildSites: new[] { new NormalizedPoint(0.20f, 0.45f) },
                waves: new[]
                {
                    new WaveDefinition("一", new[]
                    {
                        new EnemySpawnDefinition(EnemyArchetype.MoKui, 0),
                        new EnemySpawnDefinition(EnemyArchetype.MoKui, 10)
                    })
                });

            var battle = new PrototypeBattle(level);
            Assert.That(battle.TryBuildTower(0, TowerArchetype.SiLing), Is.True);
            Assert.That(battle.TryUpgradeTower(0), Is.True);
            Assert.That(battle.TryStartNextWave(), Is.True);

            var buffer = new List<PrototypeCombatEvent>(16);
            var totalDrained = 0;
            for (var tick = 0; tick < 400 && battle.Outcome == PrototypeBattleOutcome.InProgress; tick++)
            {
                battle.Tick();
                totalDrained += battle.ConsumeCombatEvents(buffer);
                Assert.That(battle.CombatEvents.Count, Is.Zero);

                var expectedAlive = 0;
                for (var i = 0; i < battle.Enemies.Count; i++)
                {
                    var enemy = battle.Enemies[i];
                    Assert.That(battle.FindEnemyById(enemy.Id), Is.SameAs(enemy));
                    if (enemy.IsAlive) expectedAlive++;
                }

                Assert.That(battle.LivingEnemyCount, Is.EqualTo(expectedAlive));
            }

            Assert.That(totalDrained, Is.GreaterThan(0));
            Assert.That(battle.LivingEnemyCount, Is.Zero);
            Assert.That(battle.Enemies.Count, Is.EqualTo(2));
        }
    }
}
