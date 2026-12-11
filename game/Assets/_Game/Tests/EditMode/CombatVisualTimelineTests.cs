using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Core;
using ShanhaiTD.Presentation;

namespace ShanhaiTD.Tests.EditMode
{
    public sealed class CombatVisualTimelineTests
    {
        private readonly List<PrototypeCombatEvent> _releases = new List<PrototypeCombatEvent>();
        private readonly List<PrototypeCombatEvent> _impacts = new List<PrototypeCombatEvent>();
        private readonly List<PrototypeCombatEvent> _contacts = new List<PrototypeCombatEvent>();
        private CombatVisualTimeline _timeline;

        [SetUp]
        public void SetUp()
        {
            _timeline = new CombatVisualTimeline();
            _releases.Clear(); _impacts.Clear(); _contacts.Clear();
        }

        [Test]
        public void Shot_WindsUpThenFliesBeforeHitAndDeath()
        {
            QueueShot(TowerArchetype.JiNu, 1, 0, 1, true);
            Advance(0); Advance(0.13);
            Assert.That(_releases, Is.Empty);
            Advance(0.14);
            Assert.That(_releases.Count, Is.EqualTo(1));
            Assert.That(_contacts, Is.Empty);
            Advance(0.31);
            Assert.That(_contacts, Is.Empty);
            Advance(0.33);
            Assert.That(_impacts.Count, Is.EqualTo(1));
            Assert.That(_contacts.ConvertAll(e => e.Kind), Is.EqualTo(new[] {
                PrototypeCombatEventKind.EnemyHit, PrototypeCombatEventKind.EnemyDied }));
            Assert.That(_timeline.PendingCount, Is.Zero);
        }

        [Test]
        public void SlowReleaseFrame_DoesNotConsumeProjectileFlightAtBirth()
        {
            QueueShot(TowerArchetype.SuiHuo, 1, 0, 1, true);
            Advance(2.0);
            Assert.That(_releases.Count, Is.EqualTo(1));
            Assert.That(_contacts, Is.Empty);
            Advance(2.23);
            Assert.That(_contacts, Is.Empty);
            Advance(2.25);
            Assert.That(_contacts.Count, Is.EqualTo(2));
        }

        [Test]
        public void FasterLethalShot_WaitsForEarlierHitOnSameEnemy()
        {
            QueueShot(TowerArchetype.SuiHuo, 1, 0, 1, false);
            QueueShot(TowerArchetype.JiNu, 1, 1, 1, true);
            Advance(0.15); Advance(0.32); Advance(0.34);
            Assert.That(_contacts, Is.Empty);
            Advance(0.57);
            Assert.That(_contacts.Count, Is.EqualTo(3));
            Assert.That(_contacts[0].TowerKind, Is.EqualTo(TowerArchetype.SuiHuo));
            Assert.That(_contacts[2].Kind, Is.EqualTo(PrototypeCombatEventKind.EnemyDied));
        }

        [Test]
        public void GuardLastBlow_WaitsForProjectileButUnrelatedEnemyDoesNot()
        {
            QueueShot(TowerArchetype.SuiHuo, 1, 0, 1, false);
            _timeline.Enqueue(Cue(PrototypeCombatEventKind.EnemyHit, null, 2, -1, 1), 0);
            _timeline.Enqueue(Cue(PrototypeCombatEventKind.EnemyDied, null, 2, -1, 1), 0);
            _timeline.Enqueue(Cue(PrototypeCombatEventKind.EnemyHit, null, 2, -1, 2), 0);
            Advance(0);
            Assert.That(_contacts.Count, Is.EqualTo(1));
            Assert.That(_contacts[0].TargetEntityId, Is.EqualTo(new EntityId(2)));
            Advance(0.32); Advance(0.57);
            Assert.That(_contacts[3].Kind, Is.EqualTo(PrototypeCombatEventKind.EnemyDied));
        }

        [Test]
        public void GuardContact_WaitsForAuthoredThrustPose()
        {
            _timeline.Enqueue(Cue(PrototypeCombatEventKind.EnemyHit, null, 1, -1, 1, 9), 0);
            _timeline.Enqueue(Cue(PrototypeCombatEventKind.EnemyDied, null, 1, -1, 1, 9), 0);
            Advance(0.09);
            Assert.That(_contacts, Is.Empty);
            Advance(0.10);
            Assert.That(_contacts.Count, Is.EqualTo(2));
            Assert.That(_contacts[0].Kind, Is.EqualTo(PrototypeCombatEventKind.EnemyHit));
            Assert.That(_contacts[1].Kind, Is.EqualTo(PrototypeCombatEventKind.EnemyDied));
        }

        [Test]
        public void Splash_HasOneProjectileAndGroundImpactForSeveralContacts()
        {
            QueueShot(TowerArchetype.SuiHuo, 1, 0, 1, false);
            for (ulong id = 2; id <= 8; id++)
                _timeline.Enqueue(Cue(PrototypeCombatEventKind.EnemyHit, TowerArchetype.SuiHuo, 1, 0, id), 0);
            Advance(0.32); Advance(0.57);
            Assert.That(_releases.Count, Is.EqualTo(1));
            Assert.That(_impacts.Count, Is.EqualTo(1));
            Assert.That(_contacts.Count, Is.EqualTo(8));
        }

        [Test]
        public void PauseAtSameTime_RetainsTargetWithoutReleasingOrHitting()
        {
            QueueShot(TowerArchetype.JiNu, 1, 0, 1, true);
            for (var frame = 0; frame < 30; frame++) Advance(0.1);
            Assert.That(_timeline.HasPendingTarget(new EntityId(1)), Is.True);
            Assert.That(_releases, Is.Empty);
            Advance(0.14); Advance(0.33);
            Assert.That(_timeline.HasPendingTarget(new EntityId(1)), Is.False);
        }

        [Test]
        public void ClearAcrossFiveBattles_DropsUnreleasedAndInFlightContacts()
        {
            for (var battle = 0; battle < 5; battle++)
            {
                QueueShot(TowerArchetype.JiNu, 1, 0, 1, true);
                if (battle % 2 == 0) Advance(0.14);
                _timeline.Clear();
                Advance(100);
                Assert.That(_timeline.PendingCount, Is.Zero);
                Assert.That(_contacts, Is.Empty);
                Assert.That(_impacts, Is.Empty);
            }
        }

        [Test]
        public void EveryTowerTier_CompletesRecoveryBeforeNextRulesAttack()
        {
            foreach (TowerArchetype kind in Enum.GetValues(typeof(TowerArchetype)))
                for (var level = 1; level <= 3; level++)
                    Assert.That(CombatVisualTimeline.AttackDuration(kind),
                        Is.LessThan(PrototypeContent.GetTowerStats(kind, level).CooldownTicks / 30f),
                        kind + " level " + level);
        }

        [TestCase(TowerArchetype.JiNu)]
        [TestCase(TowerArchetype.SuiHuo)]
        [TestCase(TowerArchetype.SiLing)]
        public void DisplayedHealth_ChangesAtContactNotAtRulesDamage(TowerArchetype kind)
        {
            var battle = CreateHealthBattle(kind, 2);
            battle.Tick();
            foreach (var cue in battle.ConsumeCombatEvents()) _timeline.Enqueue(cue, 0);
            Assert.That(battle.Enemies[0].Health, Is.LessThan(battle.Enemies[0].MaxHealth));
            foreach (var enemy in battle.Enemies)
                Assert.That(_timeline.GetDisplayedHealth(enemy), Is.EqualTo(enemy.MaxHealth));

            var release = CombatVisualTimeline.AttackDuration(kind) * CombatVisualTimeline.ReleasePhase(kind) + 0.001;
            Advance(release);
            for (var frame = 0; frame < 5; frame++) Advance(release); // Paused during flight.
            foreach (var enemy in battle.Enemies)
                Assert.That(_timeline.GetDisplayedHealth(enemy), Is.EqualTo(enemy.MaxHealth));

            Advance(release + CombatVisualTimeline.FlightDuration(kind) + 0.01);
            foreach (var enemy in battle.Enemies)
                Assert.That(_timeline.GetDisplayedHealth(enemy), Is.EqualTo(enemy.Health));
        }

        [Test]
        public void DisplayedHealth_RetainsLethalTargetUntilImpactAndClearDropsPendingDamage()
        {
            var battle = CreateHealthBattle(TowerArchetype.JiNu, 1);
            battle.Tick();
            foreach (var cue in battle.ConsumeCombatEvents()) _timeline.Enqueue(cue, 0);
            Advance(0.14); Advance(0.33);
            var enemy = battle.Enemies[0];
            var healthAfterFirstImpact = enemy.Health;

            for (var tick = 0; tick < 100 && enemy.IsAlive; tick++)
            {
                battle.Tick();
                foreach (var cue in battle.ConsumeCombatEvents()) _timeline.Enqueue(cue, 0.33);
            }
            Assert.That(enemy.Health, Is.Zero);
            Assert.That(_timeline.GetDisplayedHealth(enemy), Is.EqualTo(healthAfterFirstImpact));
            Advance(0.50);
            Assert.That(_timeline.GetDisplayedHealth(enemy), Is.GreaterThan(0));
            Advance(0.70);
            Assert.That(_timeline.GetDisplayedHealth(enemy), Is.Zero);

            // A new battle reuses entity ids; clearing its predecessor must leave no HUD debt.
            var next = CreateHealthBattle(TowerArchetype.JiNu, 1);
            next.Tick();
            foreach (var cue in next.ConsumeCombatEvents()) _timeline.Enqueue(cue, 1);
            _timeline.Clear();
            Assert.That(_timeline.GetDisplayedHealth(next.Enemies[0]), Is.EqualTo(next.Enemies[0].Health));
        }

        [Test]
        public void DisplayedHealth_HidesLeakedEnemyEvenWithPendingProjectile()
        {
            var battle = CreateHealthBattle(TowerArchetype.JiNu, 1);
            battle.Tick();
            foreach (var cue in battle.ConsumeCombatEvents()) _timeline.Enqueue(cue, 0);
            battle.SellTower(0);
            for (var tick = 0; tick < 1000 && battle.Enemies[0].IsAlive; tick++) battle.Tick();
            Assert.That(battle.Enemies[0].IsAlive, Is.False);
            Assert.That(battle.Enemies[0].Health, Is.GreaterThan(0));
            Assert.That(_timeline.GetDisplayedHealth(battle.Enemies[0]), Is.Zero);
        }

        [Test]
        public void PaintedEnemyAnimator_MovingHitPreservesContinuousWalkAndFlightPoses()
        {
            var go = new UnityEngine.GameObject("P23EnemyAnimTest");
            try
            {
                var filter = go.AddComponent<UnityEngine.MeshFilter>();
                var mesh = new UnityEngine.Mesh
                {
                    vertices = new[]
                    {
                        new UnityEngine.Vector3(-0.5f, 0f, 0f),
                        new UnityEngine.Vector3(0.5f, 0f, 0f),
                        new UnityEngine.Vector3(0.5f, 1f, 0f),
                        new UnityEngine.Vector3(-0.5f, 1f, 0f)
                    },
                    uv = new[]
                    {
                        UnityEngine.Vector2.zero,
                        UnityEngine.Vector2.right,
                        UnityEngine.Vector2.one,
                        UnityEngine.Vector2.up
                    },
                    triangles = new[] { 0, 2, 1, 0, 3, 2 }
                };
                filter.sharedMesh = mesh;
                var renderer = go.AddComponent<UnityEngine.MeshRenderer>();
                var anim = go.AddComponent<PaintedEnemyAnimator>();

                anim.Initialize(mesh, renderer);
                anim.Sample(0.15f, 10f, true, 0.12f, false, 0f, 0.46f);
                Assert.That(anim.CurrentPose, Is.InRange(1, 3),
                    "Advancing MoKui hit by ranged fire must stay in walk cycle instead of snapping to recoil pose 7.");
                anim.Sample(0.15f, 10f, false, 0.12f, false, 0f, 0.46f);
                Assert.That(anim.CurrentPose, Is.EqualTo(7),
                    "Stationary MoKui hit while blocked must still display recoil pose 7.");

                anim.InitializeSpecies(mesh, renderer, EnemyArchetype.JiYuan);
                anim.Sample(0.20f, 10f, true, 0.12f, false, 0f, 0.46f);
                Assert.That(anim.CurrentPose, Is.InRange(1, 3),
                    "Advancing JiYuan hit by ranged fire must keep leaping walk pose.");
                anim.Sample(0.60f, 0.85f, false, 0f, false, 0f, 0.46f);
                Assert.That(anim.CurrentPose, Is.EqualTo(1),
                    "Blocked JiYuan between melee swings must stay in combat crouch (pose 1) instead of sitting idle (pose 0).");

                anim.InitializeSpecies(mesh, renderer, EnemyArchetype.MoYa);
                anim.Sample(0.25f, 10f, true, 0.12f, false, 0f, 0.46f);
                Assert.That(anim.CurrentPose, Is.InRange(0, 3),
                    "Flying MoYa hit mid-air must continue wingbeat cycle instead of knockdown pose 6.");

                UnityEngine.Object.DestroyImmediate(mesh);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PaintedGuardAnimator_SetVisualTier_SwitchesSingleTwinAndMilitiaPennants()
        {
            var go = new UnityEngine.GameObject("P23GuardTierTest");
            var shader = UnityEngine.Shader.Find("ShanhaiTD/BattlePaint");
            var mat = new UnityEngine.Material(shader);
            try
            {
                var guardAnim = go.AddComponent<PaintedGuardAnimator>();
                guardAnim.Initialize(mat);

                guardAnim.SetVisualTier(2, false);
                Assert.That(guardAnim.VisualTier, Is.EqualTo(2));
                Assert.That(guardAnim.HasPrimaryPennantActive, Is.True);
                Assert.That(guardAnim.HasSecondaryPennantActive, Is.False);

                guardAnim.SetVisualTier(3, false);
                Assert.That(guardAnim.VisualTier, Is.EqualTo(3));
                Assert.That(guardAnim.HasPrimaryPennantActive, Is.True);
                Assert.That(guardAnim.HasSecondaryPennantActive, Is.True);

                guardAnim.SetVisualTier(1, false);
                Assert.That(guardAnim.VisualTier, Is.EqualTo(1));
                Assert.That(guardAnim.HasPrimaryPennantActive, Is.False);
                Assert.That(guardAnim.HasSecondaryPennantActive, Is.False);

                guardAnim.SetVisualTier(1, true);
                Assert.That(guardAnim.HasPrimaryPennantActive, Is.True);
                Assert.That(guardAnim.HasSecondaryPennantActive, Is.False);

                guardAnim.Sample(0.35f, 10f, true, 0f, false, 0f, 0.5f);
                Assert.That(guardAnim.CurrentPose, Is.InRange(1, 3));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(mat);
            }
        }

        private static PrototypeBattle CreateHealthBattle(TowerArchetype kind, int count)
        {
            var spawns = new EnemySpawnDefinition[count];
            for (var i = 0; i < count; i++) spawns[i] = new EnemySpawnDefinition(EnemyArchetype.MoKui, 0);
            var battle = new PrototypeBattle(new PrototypeLevelDefinition(
                new ContentId("test.visual-health"), "Health", "Health presentation fixture.", 1000, 20,
                new[] { new NormalizedPoint(0.2f, 0.5f), new NormalizedPoint(0.8f, 0.5f) },
                new[] { new NormalizedPoint(0.2f, 0.5f) },
                new[] { new WaveDefinition("Wave", spawns) }));
            battle.TryBuildTower(0, kind);
            battle.TryStartNextWave();
            return battle;
        }

        private void Advance(double now) => _timeline.Advance(now, _releases.Add, _impacts.Add, _contacts.Add);

        private void QueueShot(TowerArchetype kind, int tick, int site, ulong id, bool lethal)
        {
            _timeline.Enqueue(Cue(PrototypeCombatEventKind.TowerFired, kind, tick, site, id), 0);
            _timeline.Enqueue(Cue(PrototypeCombatEventKind.EnemyHit, kind, tick, site, id), 0);
            if (lethal) _timeline.Enqueue(Cue(PrototypeCombatEventKind.EnemyDied, kind, tick, site, id), 0);
        }

        private static PrototypeCombatEvent Cue(PrototypeCombatEventKind cue, TowerArchetype? tower,
            int tick, int site, ulong id, ulong sourceId = 0) => (PrototypeCombatEvent)Activator.CreateInstance(
                typeof(PrototypeCombatEvent), BindingFlags.Instance | BindingFlags.NonPublic,
                null, new object[] { cue, tick, sourceId == 0 ? EntityId.None : new EntityId(sourceId), new EntityId(id), site, tower,
                    new NormalizedPoint(0.2f, 0.5f), new NormalizedPoint(0.4f, 0.5f), 10, 0.3f, 0.1f }, null);
        [Test]
        public void P25ArchitecturalMechanism_BuildsZeroHumanCrewStickers_AndAnimatesCleanly()
        {
            foreach (TowerArchetype kind in Enum.GetValues(typeof(TowerArchetype)))
            {
                var towerRoot = new UnityEngine.GameObject("Portrait_sprite_tower_test");
                var card = new UnityEngine.GameObject("Portrait_sprite_tower_test_L4A_A");
                card.transform.SetParent(towerRoot.transform, false);
                new UnityEngine.GameObject("P9 Painted Base").transform.SetParent(towerRoot.transform, false);
                new UnityEngine.GameObject("P25 Architectural Mechanism").transform.SetParent(towerRoot.transform, false);

                using (var rig = TowerActionRig.Create(towerRoot, kind))
                {
                    Assert.That(rig.UsesArchitecturalMechanism, Is.True);
                    Assert.That(rig.UsesPaintedCrew, Is.False, "Built battlefield towers must not paste a human crew sticker.");
                    Assert.That(rig.MuzzleAnchor, Is.Not.Null);
                    var basePos = towerRoot.transform.position;
                    rig.TriggerAttack(1.0f);
                    rig.Tick(1.08f);
                    rig.ShowReleaseFrame(1.12f);
                    rig.AimAt(new UnityEngine.Vector3(-4f, 0f, 0f));
                    rig.Tick(2.0f);
                    Assert.That(towerRoot.transform.position, Is.EqualTo(basePos));
                }
            }
        }

        [Test]
        public void PaintedAnimators_LeftFacingUnitsLungeForwardTowardNegativeX_AndRecoilPositiveX()
        {
            var prevMotion = ExperienceSettings.ReducedMotion;
            ExperienceSettings.ReducedMotion = false;
            var shader = UnityEngine.Shader.Find("Universal Render Pipeline/2D/Mesh2D-Lit-Default")
                         ?? UnityEngine.Shader.Find("Unlit/Color");
            var mat = new UnityEngine.Material(shader);
            var guardHost = new UnityEngine.GameObject("P26GuardAnimatorTest");
            var enemyHost = new UnityEngine.GameObject("P26EnemyAnimatorTest", typeof(UnityEngine.MeshFilter), typeof(UnityEngine.MeshRenderer));
            try
            {
                var guardAnim = guardHost.AddComponent<PaintedGuardAnimator>();
                guardAnim.Initialize(mat);
                guardHost.transform.localScale = new UnityEngine.Vector3(-1f, 1f, 1f);

                guardAnim.Sample(1.0f, 0.14f, moving: false, hitRemaining: 0f, dying: false, deathAge: 0f, deathDuration: 0.46f);
                Assert.That(guardHost.transform.localPosition.x, Is.LessThan(-0.02f),
                    "Left-facing guard spear strike must lunge toward -X (into opponent), never backward.");
                Assert.That(guardHost.transform.localScale.x, Is.EqualTo(-1f));

                guardAnim.Sample(1.0f, 10f, moving: false, hitRemaining: 0.08f, dying: false, deathAge: 0f, deathDuration: 0.46f);
                Assert.That(guardHost.transform.localPosition.x, Is.GreaterThan(0.02f),
                    "Left-facing guard hit recoil must push toward +X (away from blow).");

                guardAnim.Sample(0.45f, 10f, moving: false, hitRemaining: 0f, dying: false, deathAge: 0f, deathDuration: 0.46f, engaged: true);
                Assert.That(guardAnim.CurrentPose, Is.Zero);
                Assert.That(UnityEngine.Mathf.Abs(guardHost.transform.localPosition.x) + guardHost.transform.localPosition.y, Is.GreaterThan(0.002f));

                var quadMesh = new UnityEngine.Mesh { name = "P26EnemyQuad" };
                quadMesh.vertices = new UnityEngine.Vector3[8];
                quadMesh.uv = new UnityEngine.Vector2[8];
                quadMesh.triangles = new[] { 0, 4, 1, 1, 4, 5, 1, 5, 2, 2, 5, 6, 2, 6, 3, 3, 6, 7 };
                enemyHost.GetComponent<UnityEngine.MeshFilter>().sharedMesh = quadMesh;
                var enemyRenderer = enemyHost.GetComponent<UnityEngine.MeshRenderer>();
                enemyRenderer.sharedMaterial = mat;

                var enemyAnim = enemyHost.AddComponent<PaintedEnemyAnimator>();
                enemyAnim.InitializeSpecies(quadMesh, enemyRenderer, EnemyArchetype.JiaXiao);
                enemyHost.transform.localScale = new UnityEngine.Vector3(-1f, 1f, 1f);

                enemyAnim.Sample(1.0f, 0.22f, moving: false, hitRemaining: 0f, dying: false, deathAge: 0f, deathDuration: 0.46f);
                Assert.That(enemyHost.transform.localPosition.x, Is.LessThan(-0.02f),
                    "Left-facing JiaXiao slam must lunge toward -X.");

                enemyAnim.Sample(1.0f, 10f, moving: false, hitRemaining: 0.08f, dying: false, deathAge: 0f, deathDuration: 0.46f);
                Assert.That(enemyHost.transform.localPosition.x, Is.GreaterThan(0.01f),
                    "Left-facing JiaXiao recoil must push toward +X.");

                enemyAnim.Sample(1.0f, 0.05f, moving: false, hitRemaining: 0.10f, dying: true, deathAge: 0.35f, deathDuration: 0.46f);
                var dyingVerts = quadMesh.vertices;
                enemyAnim.Sample(1.2f, 0.05f, moving: false, hitRemaining: 0.10f, dying: true, deathAge: 0.35f, deathDuration: 0.46f);
                CollectionAssert.AreEqual(dyingVerts, quadMesh.vertices, "Dying pose vertices must stay completely stable.");
                UnityEngine.Object.DestroyImmediate(quadMesh);
            }
            finally
            {
                ExperienceSettings.ReducedMotion = prevMotion;
                UnityEngine.Object.DestroyImmediate(guardHost);
                UnityEngine.Object.DestroyImmediate(enemyHost);
                UnityEngine.Object.DestroyImmediate(mat);
            }
        }

        [Test]
        public void TowerActionRig_TrackTargetSmoothlyPitchesBallista_AndFlipsFacing()
        {
            var towerRoot = new UnityEngine.GameObject("P26TowerTrackFixture");
            new UnityEngine.GameObject("P25 Architectural Mechanism").transform.SetParent(towerRoot.transform, false);
            new UnityEngine.GameObject("Portrait_sprite_tower_jinutai_L4B_A").transform.SetParent(towerRoot.transform, false);
            var rig = TowerActionRig.Create(towerRoot, TowerArchetype.JiNu);
            try
            {
                Assert.That(rig.UsesArchitecturalMechanism, Is.True);
                Assert.That(rig.IsTrackingTarget, Is.False);

                for (var step = 0; step < 8; step++)
                {
                    rig.TrackTarget(new UnityEngine.Vector3(-2.4f, 1.45f, 0f), 0.05f);
                }
                rig.Tick(0.5f);
                Assert.That(rig.IsTrackingTarget, Is.True);
                Assert.That(rig.AimFacingSign, Is.EqualTo(-1f),
                    "Ballista carriage must swivel left toward a western target.");
                Assert.That(rig.CurrentAimPitchDegrees, Is.GreaterThan(3f),
                    "Ballista carriage must pitch upward toward an elevated target.");

                for (var step = 0; step < 15; step++)
                {
                    rig.TrackTarget(null, 0.08f);
                }
                Assert.That(rig.IsTrackingTarget, Is.False);
                Assert.That(UnityEngine.Mathf.Abs(rig.CurrentAimPitchDegrees), Is.LessThan(1.0f));
            }
            finally
            {
                rig.Dispose();
                UnityEngine.Object.DestroyImmediate(towerRoot);
            }
        }

        [Test]
        public void ThreeEngagedGuards_FanIntoDistinctCrescentPositions_AroundInterceptedBeast()
        {
            var host = new UnityEngine.GameObject("P26CrescentDuelFixture");
            var controller = host.AddComponent<FirstBattleController>();
            try
            {
                var level = new PrototypeLevelDefinition(
                    new ContentId("test.p26-crescent"),
                    "Crescent",
                    "Fixture",
                    startingGold: 500,
                    startingLives: 20,
                    path: new[] { new NormalizedPoint(0.20f, 0.50f), new NormalizedPoint(0.80f, 0.50f) },
                    buildSites: new[] { new NormalizedPoint(0.40f, 0.42f) },
                    waves: new[]
                    {
                        new WaveDefinition("W1", new[]
                        {
                            new EnemySpawnDefinition(EnemyArchetype.JiaXiao, 0),
                            new EnemySpawnDefinition(EnemyArchetype.JiaXiao, 1),
                            new EnemySpawnDefinition(EnemyArchetype.JiaXiao, 1)
                        })
                    });

                controller.BeginBattle(level);
                Assert.That(controller.Battle.TryBuildTower(0, TowerArchetype.SheBing), Is.True);
                Assert.That(controller.Battle.TryStartNextWave(), Is.True);

                for (var tick = 0; tick < 180; tick++)
                {
                    controller.Battle.Tick();
                    var engagedCount = 0;
                    for (var g = 0; g < controller.Battle.Guards.Count; g++)
                    {
                        if (controller.Battle.Guards[g].IsEngaged) engagedCount++;
                    }
                    if (engagedCount >= 3) break;
                }

                var method = typeof(FirstBattleController).GetMethod(
                    "GuardVisualMapPoint",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null);

                var pts = new NormalizedPoint[3];
                for (var g = 0; g < 3; g++)
                {
                    Assert.That(controller.Battle.Guards[g].IsEngaged, Is.True, "All 3 guards should engage bunched JiaXiao brutes at the chokepoint.");
                    pts[g] = (NormalizedPoint)method.Invoke(controller, new object[] { controller.Battle.Guards[g] });
                }

                for (var i = 0; i < 3; i++)
                {
                    for (var j = i + 1; j < 3; j++)
                    {
                        var dx = pts[i].X - pts[j].X;
                        var dy = pts[i].Y - pts[j].Y;
                        var sep = UnityEngine.Mathf.Sqrt((dx * dx) + (dy * dy));
                        Assert.That(sep, Is.GreaterThan(0.012f),
                            $"Engaged guards {i} and {j} must fan out in a crescent rather than stacking (sep={sep:F4}).");
                    }
                }
            }
            finally
            {
                controller.StopBattle();
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}
