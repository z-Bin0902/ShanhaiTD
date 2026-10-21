using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Core;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.TestTools;
using EntityId = ShanhaiTD.Core.EntityId;
using Object = UnityEngine.Object;

namespace ShanhaiTD.Tests.PlayMode
{
    public sealed class P10EnemyPresentationTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _host;
        private FirstBattleController _controller;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _host = new GameObject("P10 Ink Puppet Fixture");
            _controller = _host.AddComponent<FirstBattleController>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_host);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator InkPuppet_AuthoredPosesUseFixedClockAndConstantScale()
        {
            Begin(false);
            var ink = _host.GetComponentInChildren<PaintedEnemyAnimator>();
            Assert.That(ink, Is.Not.Null, "The new sprite must be used by actual enemy creation.");
            var root = ink.transform.parent;
            var origin = root.position;
            var size = root.localScale;
            var texture = ink.GetComponent<MeshRenderer>().sharedMaterial.mainTexture;
            Assert.That(texture.name, Is.EqualTo("enemy_mokui_p10"));
            var poses = new HashSet<int>();
            ink.Sample(0f, 10f, false, 0f, false, 0f, 0.46f); poses.Add(ink.CurrentPose);
            foreach (var clock in new[] { 0f, 0.126f, 0.251f })
            { ink.Sample(clock, 10f, true, 0f, false, 0f, 0.46f); poses.Add(ink.CurrentPose); }
            foreach (var age in new[] { 0.05f, 0.13f, 0.25f })
            { ink.Sample(1f, age, false, 0.12f, false, 0f, 0.46f); poses.Add(ink.CurrentPose); }
            ink.Sample(1f, 10f, false, 0.12f, false, 0f, 0.46f); poses.Add(ink.CurrentPose);
            foreach (var age in new[] { 0.04f, 0.14f, 0.26f, 0.37f })
            { ink.Sample(1f, 0.05f, false, 0.12f, true, age, 0.46f); poses.Add(ink.CurrentPose); }
            Assert.That(poses.OrderBy(p => p), Is.EqualTo(Enumerable.Range(0, 12)));
            var mesh = ink.GetComponent<MeshFilter>().sharedMesh;
            var before = mesh.vertices;
            var alpha = ink.DisplayedAlpha;
            for (var i = 0; i < 5; i++)
            {
                yield return null;
                ink.Sample(1f, 0.05f, false, 0.12f, true, 0.37f, 0.46f);
                CollectionAssert.AreEqual(before, mesh.vertices);
                Assert.That(ink.DisplayedAlpha, Is.EqualTo(alpha));
            }
            ink.transform.localScale = new Vector3(-1, 1, 1);
            ink.Sample(1f, 10f, false, 0, false, 0, 0.46f);
            Assert.That(ink.transform.localScale.x, Is.EqualTo(-1f), "Pose sampling preserves target-facing mirror.");
            Assert.That(ink.CurrentPose, Is.Zero);
            Assert.That(ink.DisplayedAlpha, Is.EqualTo(1f));
            Assert.That(root.position, Is.EqualTo(origin));
            Assert.That(root.localScale, Is.EqualTo(size));
        }

        [UnityTest]
        public IEnumerator Counterattack_HealthAndHitWaitForSwipeAndBlockedEnemyStopsWalking()
        {
            Begin(true);
            var battle = _controller.Battle;
            var guard = battle.Guards.Single(g => g.Health < g.MaxHealth);
            var ink = _host.GetComponentInChildren<PaintedEnemyAnimator>();
            var timeline = Field<CombatVisualTimeline>("_combatTimeline");
            var guardModel = Field<Dictionary<EntityId, GameObject>>("_guardModels")[guard.Id];
            Present(0.09);
            Assert.That(ink.CurrentPose, Is.EqualTo(4));
            Assert.That(timeline.GetDisplayedHealth(guard), Is.EqualTo(guard.MaxHealth));
            Assert.That(MotionField<double>(guardModel, "HitAnimationUntil"), Is.LessThan(0d));
            Present(0.13);
            Assert.That(ink.CurrentPose, Is.EqualTo(5));
            Assert.That(timeline.GetDisplayedHealth(guard), Is.EqualTo(guard.Health));
            Assert.That(MotionField<double>(guardModel, "HitAnimationUntil"), Is.GreaterThan(0.13d));
            var direction = guardModel.transform.position.x - ink.transform.parent.position.x;
            if (Mathf.Abs(direction) > 0.001f)
                Assert.That(Mathf.Sign(ink.transform.localScale.x), Is.EqualTo(Mathf.Sign(direction)));
            Present(0.33);
            Assert.That(ink.CurrentPose, Is.Zero, "A blocked enemy must not run its walk loop in place.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator LethalCounterattack_RetainsGuardUntilContactThenDeath()
        {
            Begin(true);
            Present(0.4);
            var guard = _controller.Battle.Guards[0];
            var guardModel = Field<Dictionary<EntityId, GameObject>>("_guardModels")[guard.Id];
            var origin = guardModel.transform.position;
            var health = guard.Health;
            typeof(PrototypeGuardState).GetMethod("TakeDamage", Private).Invoke(guard,
                new object[] { guard.MaxHealth + guard.Armor });
            var timeline = Field<CombatVisualTimeline>("_combatTimeline");
            timeline.Enqueue(Cue(PrototypeCombatEventKind.SoldierHit, guard.Id, health), 0.4);
            timeline.Enqueue(Cue(PrototypeCombatEventKind.SoldierDied, guard.Id, health), 0.4);
            Present(0.50);
            Assert.That(guardModel.activeSelf, Is.True);
            Assert.That(guardModel.transform.position, Is.EqualTo(origin));
            Assert.That(timeline.GetDisplayedHealth(guard), Is.EqualTo(health));
            Assert.That(MotionField<bool>(guardModel, "IsDying"), Is.False);
            Present(0.53); Present(0.55);
            Assert.That(timeline.GetDisplayedHealth(guard), Is.Zero);
            Assert.That(guardModel.GetComponentInChildren<PaintedGuardAnimator>().CurrentPose, Is.EqualTo(7));
            Present(1.05);
            Assert.That(guardModel.activeSelf, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InkDeath_MeltsThroughFourPosesWithoutMovingOrShrinkingRoot()
        {
            Begin(false);
            var enemy = _controller.Battle.Enemies[0];
            var ink = _host.GetComponentInChildren<PaintedEnemyAnimator>();
            var origin = ink.transform.parent.position;
            var size = ink.transform.parent.localScale;
            typeof(PrototypeEnemyState).GetMethod("TakeDamage", Private).Invoke(enemy, new object[] { enemy.MaxHealth });
            var timeline = Field<CombatVisualTimeline>("_combatTimeline");
            timeline.Enqueue(Cue(PrototypeCombatEventKind.EnemyDied, enemy.Id, enemy.MaxHealth, EntityId.None), 0);
            Present(0.01);
            Assert.That(Field<CombatFeedbackLayer>("_combatFeedback").ActiveCount, Is.EqualTo(4));
            var ages = new[] { 0.04, 0.14, 0.26, 0.37 };
            for (var i = 0; i < ages.Length; i++)
            {
                Present(0.01 + ages[i]);
                Assert.That(ink.CurrentPose, Is.EqualTo(8 + i));
                Assert.That(ink.transform.parent.position, Is.EqualTo(origin));
                Assert.That(ink.transform.parent.localScale, Is.EqualTo(size));
                Assert.That(ink.transform.localRotation, Is.EqualTo(Quaternion.identity));
            }
            Assert.That(ink.DisplayedAlpha, Is.LessThan(1f));
            Present(0.60);
            Assert.That(Field<CombatFeedbackLayer>("_combatFeedback").ActiveCount, Is.Zero);
            yield return null;
            Assert.That(ink == null, Is.True);
        }

        [Test]
        public void CounterattackTimeline_PauseOrderAndClearDoNotLeakContacts()
        {
            var timeline = new CombatVisualTimeline();
            var seen = new List<PrototypeCombatEventKind>();
            var id = new EntityId(91);
            timeline.Enqueue(Cue(PrototypeCombatEventKind.SoldierHit, id, 5), 0);
            timeline.Enqueue(Cue(PrototypeCombatEventKind.SoldierDied, id, 5), 0);
            for (var i = 0; i < 10; i++) timeline.Advance(0.11, _ => { }, _ => { }, e => seen.Add(e.Kind));
            Assert.That(seen, Is.Empty);
            Assert.That(timeline.HasPendingTarget(id), Is.True);
            timeline.Advance(CombatVisualTimeline.EnemyContactDelay, _ => { }, _ => { }, e => seen.Add(e.Kind));
            CollectionAssert.AreEqual(new[] { PrototypeCombatEventKind.SoldierHit, PrototypeCombatEventKind.SoldierDied }, seen);
            timeline.Enqueue(Cue(PrototypeCombatEventKind.SoldierHit, id, 5), 1);
            timeline.Clear();
            timeline.Advance(100, _ => { }, _ => { }, e => seen.Add(e.Kind));
            Assert.That(seen.Count, Is.EqualTo(2));
            Assert.That(timeline.PendingCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Restart_ClearsCounterattackContactsAndInkInstances()
        {
            Begin(true);
            var ink = _host.GetComponentInChildren<PaintedEnemyAnimator>();
            var timeline = Field<CombatVisualTimeline>("_combatTimeline");
            Assert.That(timeline.PendingCount, Is.GreaterThan(0));
            _controller.StopBattle();
            yield return null;
            Assert.That(ink == null, Is.True);
            Assert.That(timeline.PendingCount, Is.Zero);
            Begin(false);
            Assert.That(_host.GetComponentsInChildren<PaintedEnemyAnimator>().Length, Is.EqualTo(1));
            Assert.That(timeline.PendingCount, Is.Zero);
        }

        private void Begin(bool barracks)
        {
            _controller.BeginBattle(new PrototypeLevelDefinition(new ContentId("test.p10-ink"), "Ink", "Fixture", 1000, 20,
                new[] { new NormalizedPoint(0.2f, 0.5f), new NormalizedPoint(0.8f, 0.5f) },
                new[] { new NormalizedPoint(0.2f, 0.5f) },
                new[] { new WaveDefinition("Wave", new[] { new EnemySpawnDefinition(EnemyArchetype.MoKui, 0) }) }));
            Set("_showStory", false); Set("_paused", true);
            if (barracks) _controller.Battle.TryBuildTower(0, TowerArchetype.SheBing);
            _controller.Battle.TryStartNextWave(); _controller.Battle.Tick();
            Invoke("ProcessCombatEvents"); Present(0);
        }

        private void Present(double now)
        {
            var previous = Field<double>("_visualSimulationTime"); Set("_visualSimulationTime", now);
            Invoke("UpdateModelLayer"); Field<CombatFeedbackLayer>("_combatFeedback").Tick((float)(now - previous));
            Invoke("FlushPendingCombatVisuals");
        }
        private T MotionField<T>(GameObject model, string name)
        {
            var motion = Field<IDictionary>("_modelMotions")[model];
            return (T)motion.GetType().GetField(name).GetValue(motion);
        }
        private T Field<T>(string name) => (T)typeof(FirstBattleController).GetField(name, Private).GetValue(_controller);
        private void Set(string name, object value) => typeof(FirstBattleController).GetField(name, Private).SetValue(_controller, value);
        private void Invoke(string name) => typeof(FirstBattleController).GetMethod(name, Private).Invoke(_controller, null);
        private static PrototypeCombatEvent Cue(PrototypeCombatEventKind kind, EntityId target, int damage, EntityId? source = null) =>
            (PrototypeCombatEvent)Activator.CreateInstance(typeof(PrototypeCombatEvent), Private, null,
                new object[] { kind, 1, source ?? new EntityId(100), target, -1, null,
                    new NormalizedPoint(0.2f, 0.5f), new NormalizedPoint(0.2f, 0.5f), damage, 0f, 0f }, null);
    }
}
