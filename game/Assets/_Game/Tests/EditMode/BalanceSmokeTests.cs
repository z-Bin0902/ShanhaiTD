using System;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;

namespace ShanhaiTD.Tests.EditMode
{
    /// <summary>
    /// Golden-scenario balance smoke. Runs the ten-wave level headless with fixed seeds
    /// and scripted lineups to catch economy or role regressions: the level must be
    /// beatable by more than one lineup, and a single-tower lineup must fail. Tower-role
    /// differentiation itself is covered by the focused unit tests (armor piercing, splash,
    /// slow); these tests pin the whole-level economy to a sane difficulty band.
    /// </summary>
    public sealed class BalanceSmokeTests
    {
        private const uint Seed = 0x51A7u;

        [Test]
        public void FullLineup_ClearsTheLevelWithChallenge()
        {
            var battle = RunLineup(new[] { TowerArchetype.SiLing, TowerArchetype.SuiHuo, TowerArchetype.JiNu, TowerArchetype.SheBing });

            Assert.That(battle.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory), "A full lineup must clear the level.");
            // Full completion is 20 fortitude; a beatable level should not be a blowout.
            Assert.That(battle.Lives, Is.InRange(10, 18), "A full lineup should win with meaningful challenge.");
        }

        [Test]
        public void ThreeTowerLineups_AreAlsoWinnable()
        {
            // At least two distinct lineups must clear the level; these omit one role each
            // to prove the level is not a single-solution puzzle.
            var noPierce = RunLineup(new[] { TowerArchetype.JiNu, TowerArchetype.SuiHuo, TowerArchetype.SheBing });
            var noSplash = RunLineup(new[] { TowerArchetype.SiLing, TowerArchetype.JiNu, TowerArchetype.SheBing });

            Assert.That(noPierce.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory),
                "A lineup without the mystic tower should still clear, if more strained.");
            Assert.That(noSplash.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory),
                "A lineup without splash should still clear.");
        }

        [Test]
        public void SingleTowerLineup_Defeats()
        {
            var jiNuOnly = RunLineup(new[] { TowerArchetype.JiNu });

            Assert.That(jiNuOnly.Outcome, Is.EqualTo(PrototypeBattleOutcome.Defeat),
                "One tower role alone must not be able to hold every wave.");
        }

        private static PrototypeBattle RunLineup(TowerArchetype[] buildOrder)
        {
            var battle = new PrototypeBattle(PrototypeContent.CreateLevelOne(), seed: Seed);
            // Two towers per role so both routes are covered; a single tower per role
            // cannot defend the split roads.
            var commander = new Commander(battle, buildOrder, buildOrder, copiesPerKind: 2);

            var guard = 0;
            while (battle.Outcome == PrototypeBattleOutcome.InProgress && guard < 200000)
            {
                if (battle.CanStartWave)
                {
                    commander.SpendAll();
                    battle.TryStartNextWave();
                }

                battle.Tick();
                guard++;
            }

            Assert.That(guard, Is.LessThan(200000), "The battle must not softlock.");
            Assert.That(battle.Outcome, Is.Not.EqualTo(PrototypeBattleOutcome.InProgress));
            return battle;
        }

        private sealed class Commander
        {
            private readonly PrototypeBattle _battle;
            private readonly TowerArchetype[] _buildOrder;
            private readonly TowerArchetype[] _upgradePriority;
            private readonly int _copiesPerKind;

            public Commander(PrototypeBattle battle, TowerArchetype[] buildOrder, TowerArchetype[] upgradePriority, int copiesPerKind = 1)
            {
                _battle = battle;
                _buildOrder = buildOrder;
                _upgradePriority = upgradePriority;
                _copiesPerKind = copiesPerKind;
            }

            public void SpendAll()
            {
                while (SpendOnce())
                {
                }
            }

            private bool SpendOnce()
            {
                // Build each role the requested number of times, spread across empty sites
                // so both routes are covered.
                for (var i = 0; i < _buildOrder.Length; i++)
                {
                    var kind = _buildOrder[i];
                    var copies = CountTowersOfKind(kind);
                    if (copies >= _copiesPerKind)
                    {
                        continue;
                    }

                    var cost = PrototypeBattle.GetTowerCost(kind);
                    if (_battle.Gold >= cost)
                    {
                        var site = FindEmptySite();
                        if (site >= 0 && _battle.TryBuildTower(site, kind))
                        {
                            return true;
                        }
                    }
                }

                // Upgrade existing towers in priority order.
                for (var i = 0; i < _upgradePriority.Length; i++)
                {
                    var kind = _upgradePriority[i];
                    for (var t = 0; t < _battle.Towers.Count; t++)
                    {
                        var tower = _battle.Towers[t];
                        if (tower.Kind != kind || tower.Level >= PrototypeBattle.MaxTowerLevel)
                        {
                            continue;
                        }

                        var cost = PrototypeContent.GetTowerStats(kind, tower.Level).UpgradeCost;
                        if (_battle.Gold >= cost && _battle.TryUpgradeTower(tower.SiteIndex))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }

            private int CountTowersOfKind(TowerArchetype kind)
            {
                var count = 0;
                for (var i = 0; i < _battle.Towers.Count; i++)
                {
                    if (_battle.Towers[i].Kind == kind)
                    {
                        count++;
                    }
                }

                return count;
            }

            private int FindEmptySite()
            {
                for (var site = 0; site < _battle.Level.BuildSites.Count; site++)
                {
                    var occupied = false;
                    for (var i = 0; i < _battle.Towers.Count; i++)
                    {
                        if (_battle.Towers[i].SiteIndex == site)
                        {
                            occupied = true;
                            break;
                        }
                    }

                    if (!occupied)
                    {
                        return site;
                    }
                }

                return -1;
            }
        }
    }
}
