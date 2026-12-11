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


        [Test]
        public void StagesThreeThroughSeven_FullLineupClears_SingleRoleDefeats_AndAirWavesDemandAntiAir()
        {
            var stages = new[]
            {
                PrototypeContent.CreateLevelThree(),
                PrototypeContent.CreateLevelFour(),
                PrototypeContent.CreateLevelFive(),
                PrototypeContent.CreateLevelSix(),
                PrototypeContent.CreateLevelSeven()
            };
            var fullRoles = new[] { TowerArchetype.SiLing, TowerArchetype.JiNu, TowerArchetype.SuiHuo, TowerArchetype.SheBing };
            var groundOnly = new[] { TowerArchetype.SuiHuo, TowerArchetype.SheBing };
            var singleRole = new[] { TowerArchetype.JiNu };

            for (var i = 0; i < stages.Length; i++)
            {
                var level = stages[i];
                var full = RunAdaptiveStage(level, fullRoles);
                Assert.That(full.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory),
                    $"Mixed 4-tower commander must clear {level.Id} ({level.DisplayName}).");
                Assert.That(full.Lives, Is.InRange(12, 20),
                    $"Mixed commander on {level.DisplayName} should finish with healthy fortitude (got {full.Lives}).");

                var noAntiAir = RunAdaptiveStage(level, groundOnly);
                Assert.That(noAntiAir.Outcome, Is.EqualTo(PrototypeBattleOutcome.Defeat),
                    $"Ground-only lineup without anti-air must fail on {level.DisplayName}.");

                var mono = RunAdaptiveStage(level, singleRole);
                Assert.That(mono.Outcome, Is.EqualTo(PrototypeBattleOutcome.Defeat),
                    $"Single-role lineup must fail on {level.DisplayName}.");
            }
        }

        [Test]
        public void Finale_BossEscapingWithLivesRemainingEndsTheCampaignAttempt()
        {
            var roles = new[] { TowerArchetype.SiLing, TowerArchetype.JiNu, TowerArchetype.SuiHuo, TowerArchetype.SheBing };
            var battle = RunAdaptiveStage(PrototypeContent.CreateLevelSeven(), roles, withdrawFinalWaveAtTick: 150);
            Assert.That(battle.CurrentWaveNumber, Is.EqualTo(12));
            Assert.That(battle.BossEscaped, Is.True);
            Assert.That(battle.Lives, Is.GreaterThan(0));
            Assert.That(battle.Outcome, Is.EqualTo(PrototypeBattleOutcome.Defeat));
        }

        [Test]
        public void FinaleBossJiuWei_TriggersBothDeterministicPhases_SummonsEscorts_AndCapsStun()
        {
            var path = new[]
            {
                new NormalizedPoint(0.10f, 0.50f),
                new NormalizedPoint(0.35f, 0.50f),
                new NormalizedPoint(0.60f, 0.50f),
                new NormalizedPoint(0.90f, 0.50f)
            };
            var sites = new[]
            {
                new NormalizedPoint(0.34f, 0.40f),
                new NormalizedPoint(0.48f, 0.40f),
                new NormalizedPoint(0.42f, 0.60f)
            };
            var bossLevel = new PrototypeLevelDefinition(
                new ContentId("test.boss.jiuwei"),
                "九尾试炼",
                "验证终章首领二阶段确定性技能。",
                startingGold: 1600,
                startingLives: 20,
                path: path,
                buildSites: sites,
                waves: new[]
                {
                    new WaveDefinition("终波", new[] { new EnemySpawnDefinition(EnemyArchetype.JiuWei, 0) }, fixedSupply: 0)
                });

            var battle = new PrototypeBattle(bossLevel, seed: Seed);
            Assert.That(battle.TryBuildTower(0, TowerArchetype.SiLing), Is.True);
            Assert.That(battle.TryUpgradeTower(0), Is.True);
            Assert.That(battle.TryUpgradeTower(0), Is.True);
            Assert.That(battle.TrySpecializeTower(0, TowerSpecializationBranch.BranchB), Is.True);

            Assert.That(battle.TryBuildTower(1, TowerArchetype.SheBing), Is.True);
            Assert.That(battle.TryUpgradeTower(1), Is.True);
            Assert.That(battle.TryUpgradeTower(1), Is.True);
            Assert.That(battle.TrySpecializeTower(1, TowerSpecializationBranch.BranchA), Is.True);

            Assert.That(battle.TryBuildTower(2, TowerArchetype.JiNu), Is.True);
            Assert.That(battle.TryUpgradeTower(2), Is.True);

            Assert.That(battle.TryStartNextWave(), Is.True);

            var sawPhaseOnePulse = false;
            var sawPhaseTwoEnrage = false;
            var events = new System.Collections.Generic.List<PrototypeCombatEvent>(16);

            for (var tick = 0; tick < 2500 && battle.Outcome == PrototypeBattleOutcome.InProgress; tick++)
            {
                battle.Tick();
                var boss = battle.FindActiveBoss();
                if (boss != null)
                {
                    Assert.That(boss.IsBoss, Is.True);
                    Assert.That(boss.StunRemainingTicks, Is.LessThanOrEqualTo(24),
                        "Boss control resistance must cap stun duration to <= 24 ticks.");
                }

                var count = battle.ConsumeCombatEvents(events);
                for (var e = 0; e < count; e++)
                {
                    if (events[e].Kind == PrototypeCombatEventKind.BossSkillTriggered)
                    {
                        if (events[e].TowerSiteIndex == PrototypeBattle.BossPulseEventSiteTag) sawPhaseOnePulse = true;
                        if (events[e].TowerSiteIndex == PrototypeBattle.BossEnrageEventSiteTag) sawPhaseTwoEnrage = true;
                    }
                }
            }

            Assert.That(sawPhaseOnePulse, Is.True, "Boss JiuWei must trigger Phase-1 foxfire pulse.");
            Assert.That(sawPhaseTwoEnrage, Is.True, "Boss JiuWei must trigger <=50% HP Phase-2 nine-tail enrage.");
            Assert.That(battle.Enemies.Count, Is.EqualTo(3), "Phase-2 enrage must summon twin MoYa escorts (1 Boss + 2 MoYa).");
            Assert.That(battle.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory));
        }

        [Test]
        public void ChallengeModes_EnforceOneLifeSixWaves_AndLoneSealLocksLevelFourSpecialization()
        {
            var baseStage = PrototypeContent.CreateLevelOne();
            var baseBalance = PrototypeContent.CreateDefaultBalanceTable();

            PrototypeLevelDefinition ironLevel;
            BalanceTable ironBalance;
            BattleChallengeCatalog.ApplyMode(BattleChallengeMode.IronTrial, baseStage, baseBalance, out ironLevel, out ironBalance);
            Assert.That(ironLevel.ChallengeMode, Is.EqualTo(BattleChallengeMode.IronTrial));
            Assert.That(ironLevel.StartingLives, Is.EqualTo(1));
            Assert.That(ironLevel.Waves.Count, Is.EqualTo(6));
            Assert.That(ironBalance.GetEnemyDefinition(EnemyArchetype.JiaXiao).MaxHealth,
                Is.GreaterThan(baseBalance.GetEnemyDefinition(EnemyArchetype.JiaXiao).MaxHealth));

            PrototypeLevelDefinition loneLevel;
            BalanceTable loneBalance;
            BattleChallengeCatalog.ApplyMode(BattleChallengeMode.LoneSeal, baseStage, baseBalance, out loneLevel, out loneBalance);
            Assert.That(loneLevel.ChallengeMode, Is.EqualTo(BattleChallengeMode.LoneSeal));
            Assert.That(loneLevel.StartingLives, Is.EqualTo(1));
            Assert.That(loneLevel.Waves.Count, Is.EqualTo(6));
            Assert.That(loneLevel.MaxAllowedTowerLevel, Is.EqualTo(3));

            var lockCheck = new PrototypeBattle(
                new PrototypeLevelDefinition(
                    loneLevel.Id, loneLevel.DisplayName, loneLevel.StoryLine, 999, 1,
                    loneLevel.Paths, loneLevel.BuildSites, loneLevel.Waves,
                    loneLevel.Grid, loneLevel.BackgroundResource, loneLevel.TacticalHint, loneLevel.Landmarks,
                    BattleChallengeMode.LoneSeal, maxAllowedTowerLevel: 3),
                seed: Seed,
                balance: loneBalance);
            Assert.That(lockCheck.IsSpecializationAllowed, Is.False);
            Assert.That(lockCheck.TryBuildTower(0, TowerArchetype.SiLing), Is.True);
            Assert.That(lockCheck.TryUpgradeTower(0), Is.True);
            Assert.That(lockCheck.TryUpgradeTower(0), Is.True);
            Assert.That(lockCheck.Towers[0].Level, Is.EqualTo(3));
            Assert.That(lockCheck.TrySpecializeTower(0, TowerSpecializationBranch.BranchA), Is.False,
                "LoneSeal mode must strictly forbid Lv.4 specialization.");

            var fullRoles = new[] { TowerArchetype.SiLing, TowerArchetype.JiNu, TowerArchetype.SuiHuo, TowerArchetype.SheBing };
            var ironRun = RunAdaptiveStage(ironLevel, fullRoles, ironBalance);
            Assert.That(ironRun.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory), "IronTrial must be winnable without leaks.");
            Assert.That(ironRun.Lives, Is.EqualTo(1));

            var loneRun = RunAdaptiveStage(loneLevel, fullRoles, loneBalance);
            Assert.That(loneRun.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory), "LoneSeal must be winnable at Lv.3 cap.");
            Assert.That(loneRun.Lives, Is.EqualTo(1));
        }

        private static PrototypeBattle RunAdaptiveStage(
            PrototypeLevelDefinition level,
            TowerArchetype[] roles,
            BalanceTable balance = null,
            int? withdrawFinalWaveAtTick = null)
        {
            var battle = new PrototypeBattle(level, seed: Seed, balance: balance);
            var guard = 0;
            var branchToggle = 0;
            var finalWaveTicks = 0;
            var withdrawn = false;

            while (battle.Outcome == PrototypeBattleOutcome.InProgress && guard < 260000)
            {
                if (battle.CurrentWaveNumber == battle.TotalWaves && ++finalWaveTicks == withdrawFinalWaveAtTick)
                {
                    withdrawn = true;
                    for (var site = 0; site < level.BuildSites.Count; site++)
                    {
                        battle.SellTower(site);
                    }
                }

                if (battle.CanStartWave)
                {
                    SpendAdaptive(battle, roles, ref branchToggle);
                    battle.TryStartNextWave();
                }
                else if (!withdrawn && (guard % 15) == 0)
                {
                    SpendAdaptive(battle, roles, ref branchToggle);
                    TriggerHelpfulSkills(battle);
                }

                battle.Tick();
                guard++;
            }

            Assert.That(guard, Is.LessThan(260000), $"Stage {level.Id} softlocked.");
            return battle;
        }

        private static void TriggerHelpfulSkills(PrototypeBattle battle)
        {
            if (!rolesAllowSpells) return;
            for (var i = 0; i < battle.Landmarks.Count; i++)
            {
                var lm = battle.Landmarks[i];
                if (lm.Definition.GoldCost == 0 && battle.LivingEnemyCount >= 3)
                {
                    battle.TryInteractLandmark(i);
                }
            }

            if (rolesAllowSpells && battle.LivingEnemyCount > 0)
            {
                PrototypeEnemyState bestTarget = null;
                var bestDanger = -1f;
                for (var i = 0; i < battle.Enemies.Count; i++)
                {
                    var e = battle.Enemies[i];
                    if (!e.IsAlive) continue;
                    var danger = e.PathProgress + (e.IsBoss ? 0.55f : 0f);
                    if (danger > bestDanger)
                    {
                        bestDanger = danger;
                        bestTarget = e;
                    }
                }

                if (bestTarget != null && (bestTarget.PathProgress >= 0.60f || bestTarget.IsBoss))
                {
                    var pos = SampleRoutePoint(battle.Level.Paths[bestTarget.PathIndex].Points, bestTarget.PathProgress);
                    if (battle.CanCastSkill(PrototypeActiveSkillKind.SkyfireSeal))
                    {
                        battle.TryCastSkyfire(pos, out _);
                    }
                    else if (battle.CanCastSkill(PrototypeActiveSkillKind.MilitiaCall) && !bestTarget.IsBoss && bestTarget.PathProgress >= 0.68f)
                    {
                        battle.TrySummonMilitia(pos, out _);
                    }
                }
            }
        }

        private static NormalizedPoint SampleRoutePoint(System.Collections.Generic.IReadOnlyList<NormalizedPoint> pts, float progress)
        {
            if (pts.Count == 1) return pts[0];
            var clamped = Math.Max(0f, Math.Min(1f, progress));
            var total = 0d;
            for (var i = 1; i < pts.Count; i++)
            {
                var dx = pts[i].X - pts[i - 1].X;
                var dy = pts[i].Y - pts[i - 1].Y;
                total += Math.Sqrt(dx * dx + dy * dy);
            }
            var target = total * clamped;
            var acc = 0d;
            for (var i = 1; i < pts.Count; i++)
            {
                var dx = pts[i].X - pts[i - 1].X;
                var dy = pts[i].Y - pts[i - 1].Y;
                var seg = Math.Sqrt(dx * dx + dy * dy);
                if (acc + seg >= target || i == pts.Count - 1)
                {
                    var t = seg > 1e-6 ? (float)((target - acc) / seg) : 0f;
                    return new NormalizedPoint(
                        pts[i - 1].X + (pts[i].X - pts[i - 1].X) * t,
                        pts[i - 1].Y + (pts[i].Y - pts[i - 1].Y) * t);
                }
                acc += seg;
            }
            return pts[pts.Count - 1];
        }

        private static bool rolesAllowSpells = true;

        private static void SpendAdaptive(PrototypeBattle battle, TowerArchetype[] roles, ref int branchToggle)
        {
            // Only cast spells when testing full 4-tower player command; counter-lineup tests
            // (no-anti-air / single-role) test pure tower roster sufficiency without spell bailouts.
            rolesAllowSpells = roles.Length >= 4;

            var progressed = true;
            while (progressed)
            {
                progressed = false;

                // 1) Fill empty build sites balanced across allowed roles, prioritizing multi-lane chokes.
                if (battle.Towers.Count < battle.Level.BuildSites.Count)
                {
                    var nextRole = PickLeastRepresentedRole(battle, roles);
                    if (battle.Gold >= battle.Balance.GetTowerDefinition(nextRole).Cost)
                    {
                        var site = PickBestChokeSite(battle, nextRole);
                        if (site >= 0 && battle.TryBuildTower(site, nextRole))
                        {
                            progressed = true;
                            continue;
                        }
                    }
                }

                // 2) Upgrade Lv.1 -> Lv.2 -> Lv.3 in role priority order.
                for (var targetLv = 1; targetLv <= 2 && !progressed; targetLv++)
                {
                    for (var r = 0; r < roles.Length && !progressed; r++)
                    {
                        for (var t = 0; t < battle.Towers.Count; t++)
                        {
                            var tower = battle.Towers[t];
                            if (tower.Kind != roles[r] || tower.Level != targetLv) continue;
                            var cost = battle.Balance.GetTowerStats(tower.Kind, tower.Level).UpgradeCost;
                            if (cost > 0 && battle.Gold >= cost && battle.TryUpgradeTower(tower.SiteIndex))
                            {
                                progressed = true;
                                break;
                            }
                        }
                    }
                }

                // 3) Specialize Lv.3 -> Lv.4 when mode allows it.
                if (!progressed && battle.IsSpecializationAllowed)
                {
                    for (var r = 0; r < roles.Length && !progressed; r++)
                    {
                        for (var t = 0; t < battle.Towers.Count; t++)
                        {
                            var tower = battle.Towers[t];
                            if (tower.Kind != roles[r] || tower.Level != 3) continue;
                            var branch = (branchToggle % 2 == 0)
                                ? TowerSpecializationBranch.BranchA
                                : TowerSpecializationBranch.BranchB;
                            var specCost = battle.Balance.GetTowerSpecialization(tower.Kind, branch).SpecializationCost;
                            if (battle.Gold >= specCost && battle.TrySpecializeTower(tower.SiteIndex, branch))
                            {
                                branchToggle++;
                                progressed = true;
                                break;
                            }
                        }
                    }
                }
            }
        }

        private static TowerArchetype PickLeastRepresentedRole(PrototypeBattle battle, TowerArchetype[] roles)
        {
            var best = roles[0];
            var bestCount = int.MaxValue;
            for (var i = 0; i < roles.Length; i++)
            {
                var c = 0;
                for (var t = 0; t < battle.Towers.Count; t++)
                {
                    if (battle.Towers[t].Kind == roles[i]) c++;
                }

                // Cap barracks at 2 so remaining pads maximize DPS coverage across 2-3 lanes.
                if (roles[i] == TowerArchetype.SheBing && c >= 2 && roles.Length > 1)
                {
                    c += 10;
                }

                if (c < bestCount)
                {
                    bestCount = c;
                    best = roles[i];
                }
            }
            return best;
        }

        private static int PickBestChokeSite(PrototypeBattle battle, TowerArchetype kind)
        {
            var waveIdx = Math.Min(battle.CurrentWaveNumber, battle.Level.Waves.Count - 1);
            var activeRoutes = new bool[battle.Level.Paths.Count];
            if (waveIdx >= 0)
            {
                var spawns = battle.Level.Waves[waveIdx].Spawns;
                for (var s = 0; s < spawns.Count; s++)
                {
                    if (spawns[s].PathIndex < activeRoutes.Length)
                    {
                        activeRoutes[spawns[s].PathIndex] = true;
                    }
                }
            }

            var gate = battle.Level.Paths[0].Points[battle.Level.Paths[0].Points.Count - 1];
            var bestSite = -1;
            var bestScore = float.MinValue;
            var sampleRadius = kind == TowerArchetype.SheBing ? 0.175f : 0.225f;

            for (var site = 0; site < battle.Level.BuildSites.Count; site++)
            {
                var occupied = false;
                for (var t = 0; t < battle.Towers.Count; t++)
                {
                    if (battle.Towers[t].SiteIndex == site) { occupied = true; break; }
                }
                if (occupied) continue;

                var pt = battle.Level.BuildSites[site];
                var routeCoverage = 0f;
                for (var p = 0; p < battle.Level.Paths.Count; p++)
                {
                    var weight = activeRoutes[p] ? 1.5f : 0.85f;
                    var pts = battle.Level.Paths[p].Points;
                    var touchesRoute = false;
                    for (var k = 0; k < pts.Count; k++)
                    {
                        var dx = pts[k].X - pt.X;
                        var dy = pts[k].Y - pt.Y;
                        var d = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (d <= sampleRadius)
                        {
                            routeCoverage += weight * (sampleRadius - d);
                            touchesRoute = true;
                        }
                    }
                    if (touchesRoute) routeCoverage += 1.2f * weight;
                }

                var gdx = gate.X - pt.X;
                var gdy = gate.Y - pt.Y;
                var gateDist = (float)Math.Sqrt(gdx * gdx + gdy * gdy);
                var score = routeCoverage - gateDist * (kind == TowerArchetype.SheBing ? 1.4f : 0.45f);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestSite = site;
                }
            }

            return bestSite;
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
