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
    }
}
