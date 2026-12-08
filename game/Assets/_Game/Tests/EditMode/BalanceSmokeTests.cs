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
        public void FullLineup_ClearsTheLevel()
        {
            var battle = RunLineup(new[] { TowerArchetype.SiLing, TowerArchetype.SuiHuo, TowerArchetype.JiNu, TowerArchetype.SheBing });

            Assert.That(battle.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory), "A full lineup must clear the level.");
            // Recalibrated for the dual-route diorama: competent play may hold a perfect
            // sheet, but anything below twelve fortitude means the level overshoots P0.
            Assert.That(battle.Lives, Is.InRange(12, 20), "A full lineup should win without near-defeat strain.");
        }

        [Test]
        public void ThreeTowerLineups_AreAlsoWinnable_ButStrained()
        {
            // At least two distinct lineups must clear the level; these omit one role each
            // to prove the level is not a single-solution puzzle — and each omission must
            // cost real fortitude, so no role is interchangeable.
            var full = RunLineup(new[] { TowerArchetype.SiLing, TowerArchetype.SuiHuo, TowerArchetype.JiNu, TowerArchetype.SheBing });
            var noPierce = RunLineup(new[] { TowerArchetype.JiNu, TowerArchetype.SuiHuo, TowerArchetype.SheBing });
            var noSplash = RunLineup(new[] { TowerArchetype.SiLing, TowerArchetype.JiNu, TowerArchetype.SheBing });

            Assert.That(noPierce.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory),
                "A lineup without the mystic tower should still clear, if more strained.");
            Assert.That(noSplash.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory),
                "A lineup without splash should still clear.");

            Assert.That(noPierce.Lives, Is.LessThanOrEqualTo(full.Lives - 4),
                "Dropping armor piercing must measurably increase leaks.");
            Assert.That(noSplash.Lives, Is.LessThanOrEqualTo(full.Lives - 4),
                "Dropping ground splash must measurably increase leaks.");
        }

        [Test]
        public void LevelTwo_FullLineupClears_ThreeTowersStrained_AndSingleRoleDefeats()
        {
            var full = RunLevelLineup(PrototypeContent.CreateLevelTwo(),
                new[] { TowerArchetype.SiLing, TowerArchetype.JiNu, TowerArchetype.SuiHuo, TowerArchetype.SheBing },
                earlyRouteIndex: 1);
            var noPierce = RunLevelLineup(PrototypeContent.CreateLevelTwo(),
                new[] { TowerArchetype.JiNu, TowerArchetype.SuiHuo, TowerArchetype.SheBing },
                earlyRouteIndex: 1);
            var noAntiAir = RunLevelLineup(PrototypeContent.CreateLevelTwo(),
                new[] { TowerArchetype.SuiHuo, TowerArchetype.SheBing },
                earlyRouteIndex: 1);
            var singleRole = RunLevelLineup(PrototypeContent.CreateLevelTwo(),
                new[] { TowerArchetype.JiNu },
                earlyRouteIndex: 1);

            Assert.That(full.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory));
            Assert.That(full.Lives, Is.InRange(12, 20));
            Assert.That(noPierce.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory));
            Assert.That(noPierce.Lives, Is.LessThanOrEqualTo(full.Lives - 4));
            Assert.That(noAntiAir.Outcome, Is.EqualTo(PrototypeBattleOutcome.Defeat),
                "Ground-only defences must fail against flying MoYa waves on Zhaoyao Slope.");
            Assert.That(singleRole.Outcome, Is.EqualTo(PrototypeBattleOutcome.Defeat));
        }

        [Test]
        public void SingleTowerLineup_Defeats()
        {
            var jiNuOnly = RunLineup(new[] { TowerArchetype.JiNu });

            Assert.That(jiNuOnly.Outcome, Is.EqualTo(PrototypeBattleOutcome.Defeat),
                "One tower role alone must not be able to hold every wave.");
        }

        private static PrototypeBattle RunLineup(TowerArchetype[] buildOrder) =>
            RunLevelLineup(PrototypeContent.CreateLevelOne(), buildOrder, earlyRouteIndex: 0);

        private static PrototypeBattle RunLevelLineup(
            PrototypeLevelDefinition level,
            TowerArchetype[] buildOrder,
            int earlyRouteIndex)
        {
            var battle = new PrototypeBattle(level, seed: Seed);
            // Two towers per role so both routes are covered; a single tower per role
            // cannot defend the split roads.
            var commander = new Commander(battle, buildOrder, buildOrder, copiesPerKind: 2, earlyRouteIndex: earlyRouteIndex);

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

        internal sealed class Commander
        {
            private readonly PrototypeBattle _battle;
            private readonly TowerArchetype[] _buildOrder;
            private readonly TowerArchetype[] _upgradePriority;
            private readonly int _copiesPerKind;
            private readonly int _earlyRouteIndex;

            public Commander(PrototypeBattle battle, TowerArchetype[] buildOrder, TowerArchetype[] upgradePriority, int copiesPerKind = 1, int earlyRouteIndex = 0)
            {
                _battle = battle;
                _buildOrder = buildOrder;
                _upgradePriority = upgradePriority;
                _copiesPerKind = copiesPerKind;
                _earlyRouteIndex = earlyRouteIndex;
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

            // Placement mirrors how a player reacts to what the battle shows:
            // waves 1-3 travel the south route only (hold that entry), wave 5 onward
            // splits across both routes (consolidate the shared gate approach, then
            // reinforce the north line before the split arrives).
            private int FindEmptySite()
            {
                var wave = _battle.CurrentWaveNumber;
                var gate = _battle.Level.Paths[0].Points[_battle.Level.Paths[0].Points.Count - 1];

                var best = -1;
                var bestScore = float.MinValue;
                for (var site = 0; site < _battle.Level.BuildSites.Count; site++)
                {
                    if (IsOccupied(site))
                    {
                        continue;
                    }

                    float score;
                    if (wave <= 3)
                    {
                        // Early waves: hold the southern entry, prefer pads nearer the
                        // gate so early towers stay useful once routes merge.
                        var holdsSouth = NearestRoute(site) == _earlyRouteIndex ? 10f : 0f;
                        score = holdsSouth - DistanceToGate(site, gate) * 0.1f;
                    }
                    else if (wave == 4)
                    {
                        // Just before the split: consolidate on the shared approach.
                        score = -DistanceToGate(site, gate) * 10f + NearestTowerDistance(site) * 0.01f;
                    }
                    else
                    {
                        // Split waves: reinforce the north line, spread within it.
                        var holdsNorth = NearestRoute(site) == (1 - _earlyRouteIndex) ? 10f : 0f;
                        score = holdsNorth + NearestTowerDistance(site) * 0.01f;
                    }

                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = site;
                    }
                }

                return best;
            }

            private float DistanceToGate(int site, NormalizedPoint gate)
            {
                var point = _battle.Level.BuildSites[site];
                var deltaX = (double)gate.X - point.X;
                var deltaY = (double)gate.Y - point.Y;
                return (float)Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));
            }

            private bool IsOccupied(int site)
            {
                for (var i = 0; i < _battle.Towers.Count; i++)
                {
                    if (_battle.Towers[i].SiteIndex == site)
                    {
                        return true;
                    }
                }

                return false;
            }

            /// <summary>Index of the route whose sampled points come nearest to this pad.</summary>
            private int NearestRoute(int site)
            {
                var point = _battle.Level.BuildSites[site];
                var bestRoute = 0;
                var bestDistance = float.MaxValue;
                for (var pathIndex = 0; pathIndex < _battle.Level.Paths.Count; pathIndex++)
                {
                    var points = _battle.Level.Paths[pathIndex].Points;
                    for (var pointIndex = 0; pointIndex < points.Count; pointIndex++)
                    {
                        var deltaX = (double)points[pointIndex].X - point.X;
                        var deltaY = (double)points[pointIndex].Y - point.Y;
                        var distance = (float)Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            bestRoute = pathIndex;
                        }
                    }
                }

                return bestRoute;
            }

            private float NearestTowerDistance(int site)
            {
                const float noTowers = 999f;
                if (_battle.Towers.Count == 0)
                {
                    return noTowers;
                }

                var point = _battle.Level.BuildSites[site];
                var nearest = float.MaxValue;
                for (var i = 0; i < _battle.Towers.Count; i++)
                {
                    var towerPoint = _battle.Level.BuildSites[_battle.Towers[i].SiteIndex];
                    var deltaX = (double)towerPoint.X - point.X;
                    var deltaY = (double)towerPoint.Y - point.Y;
                    var distance = (float)Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));
                    if (distance < nearest)
                    {
                        nearest = distance;
                    }
                }

                return nearest;
            }
        }
    }
}
