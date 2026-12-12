using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ShanhaiTD.Tests.PlayMode
{
    public sealed class M0CombatPresentationTests
    {
        private GameObject _host;
        private FirstBattleController _controller;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _host = new GameObject("M0 Test Battle");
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
        public IEnumerator PauseRestartAndDisable_ClearOnlyWhenBattleEnds()
        {
            Begin();
            _controller.Battle.TryBuildTower(0, TowerArchetype.JiNu);
            _controller.Battle.TryStartNextWave();
            _controller.Battle.Tick();
            Invoke("ProcessCombatEvents"); Invoke("UpdateModelLayer");
            var timeline = Field<CombatVisualTimeline>("_combatTimeline");
            Assert.That(timeline.PendingCount, Is.GreaterThan(0));
            var pending = timeline.PendingCount;
            var time = Field<double>("_visualSimulationTime");
            for (var i = 0; i < 5; i++) yield return null;
            Assert.That(timeline.PendingCount, Is.EqualTo(pending));
            Assert.That(Field<double>("_visualSimulationTime"), Is.EqualTo(time));
            Begin();
            Assert.That(timeline.PendingCount, Is.Zero);
            Assert.That(Field<double>("_outcomeCombatVisualUntil"), Is.LessThan(0));
            _controller.Battle.TryBuildTower(0, TowerArchetype.JiNu);
            _controller.Battle.TryStartNextWave(); _controller.Battle.Tick(); Invoke("ProcessCombatEvents");
            _controller.enabled = false;
            Assert.That(timeline.PendingCount, Is.Zero);
            yield return null;
            Assert.That(_host.GetComponentsInChildren<Camera>().Length, Is.Zero);
        }

        [UnityTest]
        public IEnumerator LastHit_RetainsModelThroughReleaseFlightAndDeath()
        {
            Begin();
            var rules = _controller.Battle;
            rules.TryBuildTower(0, TowerArchetype.JiNu);
            rules.TryStartNextWave();
            for (var tick = 0; tick < 80 && rules.Outcome == PrototypeBattleOutcome.InProgress; tick++)
            {
                rules.Tick(); Invoke("ProcessCombatEvents");
                Present((tick + 1) / 30d);
            }
            Assert.That(rules.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory));
            var enemy = _host.GetComponentsInChildren<PresentationAnchors>()
                .Single(a => a.gameObject.name.StartsWith("Portrait_sprite_enemy_"));
            var started = Field<double>("_visualSimulationTime");
            Present(started + 0.15);
            Assert.That(enemy != null, Is.True, "Lethal shot must keep a visible target before arrival.");
            Present(started + 0.34);
            Assert.That(enemy != null, Is.True, "Death animation must start after the flight.");
            Present(started + 0.90); Present(started + 0.94);
            yield return null;
            Assert.That(enemy == null, Is.True, "Retained enemy must eventually be destroyed.");
        }

        [UnityTest]
        public IEnumerator BattleExit_DropsLegacyStylesAndReleasesOnlyItsOwnRenderTarget()
        {
            Begin();
            // Batch mode need not dispatch OnGUI. Bind a real generated texture as the fallback UI does.
            Invoke("EnsureLegacyChromeTextures");
            var paper = Field<Texture2D>("_roundedPaperTexture");
            Assert.That(paper != null, Is.True);
            Set("_buttonStyle", new GUIStyle { normal = { background = paper } });
            var owned = _controller.ModelRenderTexture;
            var previous = RenderTexture.active;
            var other = RenderTexture.GetTemporary(64, 64);
            try
            {
                RenderTexture.active = owned;
                _controller.StopBattle();
                Assert.That(RenderTexture.active, Is.Null);
                Assert.That(Field<GUIStyle>("_buttonStyle"), Is.Null, "Cached style still points to released artwork.");
                yield return null;
                Assert.That(paper == null && owned == null, Is.True);

                Begin();
                Assert.That(_controller.ModelRenderTexture != null, Is.True);
                RenderTexture.active = other;
                _controller.StopBattle();
                Assert.That(RenderTexture.active, Is.SameAs(other));
            }
            finally
            {
                RenderTexture.active = previous != null ? previous : null;
                RenderTexture.ReleaseTemporary(other);
            }
        }

        [UnityTest]
        public IEnumerator FiveReentries_DoNotGrowOwnedMeshesOrTextureMemory()
        {
            long textureBytes = -1;
            int meshCount = -1;
            for (var cycle = 0; cycle <= 5; cycle++)
            {
                Begin();
                for (var site = 0; site < 4; site++)
                    _controller.Battle.TryBuildTower(site, (TowerArchetype)site);
                _controller.Battle.TryStartNextWave(); _controller.Battle.Tick();
                Invoke("ProcessCombatEvents"); Present(0.05);
                yield return null;
                _controller.StopBattle();
                yield return null; yield return null;
                var currentMeshes = Resources.FindObjectsOfTypeAll<Mesh>().Count(m =>
                    m.name.StartsWith("Tower Rig") || m.name.StartsWith("Shared Disc") ||
                    m.name.StartsWith("Guard") || m.name.StartsWith("P9 Crew Pose") || m.name.Contains("Portrait_") || m.name.StartsWith("Battle Ground"));
                var currentTextureBytes = Resources.FindObjectsOfTypeAll<Texture>().Where(t =>
                    t.name.Contains("EnemyWalkP7") || t.name == "enemy_mokui_p10" ||
                    t.name.Contains("tower_") || t.name == "Battle Model RT")
                    .Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
                if (cycle == 0) { meshCount = currentMeshes; textureBytes = currentTextureBytes; }
                else
                {
                    Assert.That(currentMeshes, Is.EqualTo(meshCount), "Owned mesh growth on reentry " + cycle);
                    Assert.That(currentTextureBytes, Is.LessThanOrEqualTo(textureBytes), "Texture growth on reentry " + cycle);
                }
            }
        }

        [UnityTest]
        public IEnumerator TowerAndFeetAnchors_ProjectToTheSharedMapPoint()
        {
            Begin();
            _controller.Battle.TryBuildTower(0, TowerArchetype.JiNu);
            _controller.Battle.TryStartNextWave(); _controller.Battle.Tick();
            Invoke("ProcessCombatEvents"); Present(0.01);
            var camera = _host.GetComponentInChildren<Camera>();
            var anchors = _host.GetComponentsInChildren<PresentationAnchors>();
            var tower = anchors.Single(a => a.TowerBaseAnchor != null);
            var projected = camera.WorldToViewportPoint(tower.TowerBaseAnchor.position);
            var site = _controller.Battle.Level.BuildSites[0];
            Assert.That(projected.x, Is.EqualTo(site.X).Within(0.002f));
            Assert.That(projected.y, Is.EqualTo(1f - site.Y).Within(0.002f));
            Assert.That(tower.OperatorAnchor, Is.Not.Null); Assert.That(tower.MuzzleAnchor, Is.Not.Null);
            var enemy = anchors.Single(a => a.FeetAnchor != null);
            Assert.That(enemy.FeetAnchor.position, Is.EqualTo(enemy.transform.position));
            var head = camera.WorldToViewportPoint(enemy.HeadAnchor.position);
            var body = camera.WorldToViewportPoint(enemy.BodyHitAnchor.position);
            var feet = camera.WorldToViewportPoint(enemy.FeetAnchor.position);
            Assert.That(head.y, Is.GreaterThan(body.y)); Assert.That(body.y, Is.GreaterThan(feet.y));
            var visual = enemy.BodyHitAnchor.parent;
            var origin = camera.WorldToScreenPoint(visual.position);
            var right = camera.WorldToScreenPoint(visual.TransformPoint(Vector3.right));
            var up = camera.WorldToScreenPoint(visual.TransformPoint(Vector3.up));
            var projectedRatio = Vector2.Distance(up, origin) / Vector2.Distance(right, origin);
            Assert.That(projectedRatio, Is.EqualTo(1f).Within(0.002f),
                "Square sprite frames must stay square after camera projection.");
            var shadow = enemy.transform.Find("Shadow_" + enemy.gameObject.name);
            Assert.That(Vector3.Dot(shadow.up, Vector3.up), Is.GreaterThan(0.999f),
                "Facing the camera must not rotate the contact shadow off the ground.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator DestroyedProjectileTarget_UsesLastKnownPositionSafely()
        {
            var target = new GameObject("M0 FX target");
            var fx = new CombatFeedbackLayer(_host.transform);
            try
            {
                fx.SpawnProjectile(Vector3.zero, Vector3.one, CombatFeedbackLayer.ProjectileStyle.Arrow,
                    Color.white, target: target.transform);
                Assert.That(fx.ActiveCount, Is.EqualTo(5), "Projectile, three trail samples and muzzle flash.");
                Object.Destroy(target); yield return null;
                Assert.DoesNotThrow(() => fx.Tick(0.1f));
                fx.Tick(1f); Assert.That(fx.ActiveCount, Is.Zero);
                fx.Clear(); fx.Dispose(); fx.Dispose();
            }
            finally { fx.Dispose(); if (target != null) Object.Destroy(target); }
        }

        [UnityTest]
        public IEnumerator RapidTowerAndThreeGuardTriggers_ReachReleaseWithoutReset()
        {
            using (var rig = TowerActionRig.Create(_host, TowerArchetype.JiNu))
            {
                for (var shot = 0; shot < 5; shot++)
                {
                    var now = shot / 3f;
                    rig.TriggerAttack(now); rig.Tick(now + 0.16f);
                    Assert.That(rig.AttackStartedAt, Is.EqualTo(now));
                    Assert.That(_host.GetComponentsInChildren<Transform>(true)
                        .Single(t => t.name == "Nocked Arrow").gameObject.activeSelf, Is.False);
                }
            }
            using (var rig = TowerActionRig.Create(_host, TowerArchetype.SheBing))
            {
                rig.TriggerAttack(1f); rig.TriggerAttack(1.04f); rig.TriggerAttack(1.08f);
                Assert.That(rig.AttackStartedAt, Is.EqualTo(1f));
                rig.Tick(1.16f);
            }
            yield return null;
        }

        private void Begin()
        {
            BeginFixture();
        }

        [UnityTest]
        public IEnumerator FirstGuardAttack_IsBoundWhenModelsAreCreated()
        {
            Begin(); _controller.Battle.TryBuildTower(0, TowerArchetype.SheBing);
            _controller.Battle.TryStartNextWave(); _controller.Battle.Tick();
            Invoke("ProcessCombatEvents"); Invoke("UpdateModelLayer");
            var states = Field<IDictionary>("_modelMotions");
            var animatedGuard = false;
            foreach (DictionaryEntry pair in states)
            {
                var state = pair.Value; var type = state.GetType();
                if ((bool)type.GetField("IsGuard").GetValue(state) &&
                    (double)type.GetField("AttackAnimationStartTime").GetValue(state) >= 0d)
                    animatedGuard = true;
            }
            Assert.That(animatedGuard, Is.True, "The first guard attack precedes its model creation and must be replayed.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator PaintedGuard_PosesAndLayeredEffectsUseOnlyTheBattleClock()
        {
            var shader = Resources.Load<Shader>("Art/Production/BattlePaint");
            Assert.That(shader, Is.Not.Null);
            Assert.That(shader.isSupported, Is.True);
            var material = new Material(shader);
            material.mainTexture = Resources.Load<Texture2D>("Art/Production/guard_spear_p8");
            Assert.That(material.mainTexture, Is.Not.Null);
            var host = new GameObject("P8 guard pose fixture");
            var guard = host.AddComponent<PaintedGuardAnimator>();
            var fx = new CombatFeedbackLayer(_host.transform, 8);
            try
            {
                guard.Initialize(material);
                guard.Sample(1f, 10f, false, 0f, false, 0f, 0.46f);
                Assert.That(guard.CurrentPose, Is.Zero);
                guard.Sample(1f, 0.05f, false, 0f, false, 0f, 0.46f);
                Assert.That(guard.CurrentPose, Is.EqualTo(4));
                guard.Sample(1f, 0.11f, false, 0f, false, 0f, 0.46f);
                Assert.That(guard.CurrentPose, Is.EqualTo(5));
                guard.Sample(1f, 0.22f, false, 0f, false, 0f, 0.46f);
                Assert.That(guard.CurrentPose, Is.EqualTo(6));
                guard.Sample(1f, 10f, false, 0f, true, 0.2f, 0.46f);
                Assert.That(guard.CurrentPose, Is.EqualTo(7));
                guard.Sample(1f, 10f, false, 0f, false, 0f, 0.46f);
                Assert.That(guard.CurrentPose, Is.Zero, "Respawn restores the idle card.");
                for (var i = 0; i < 20; i++) fx.SpawnImpact(Vector3.zero, Color.yellow, 0.7f, true);
                Assert.That(fx.ActiveCount, Is.InRange(1, 8));
                var count = fx.ActiveCount;
                fx.Tick(0f);
                Assert.That(fx.ActiveCount, Is.EqualTo(count));
                fx.Tick(1f);
                Assert.That(fx.ActiveCount, Is.Zero);
            }
            finally { fx.Dispose(); Object.Destroy(host); Object.Destroy(material); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator CaptureProductionBattle_ForVisualReview()
        {
            var level = PrototypeContent.CreateLevelOne();
            _controller.BeginBattle(new PrototypeLevelDefinition(level.Id, "M0 Capture", "Capture", 2000, 20,
                level.Paths, level.BuildSites, level.Waves));
            Set("_showStory", false); Set("_paused", true);
            for (var site = 0; site < 8; site++) _controller.Battle.TryBuildTower(site, (TowerArchetype)(site % 4));
            _controller.Battle.TryStartNextWave();
            for (var tick = 0; tick < 150; tick++)
            {
                _controller.Battle.Tick(); Invoke("ProcessCombatEvents"); Present(tick / 30d);
            }
            var camera = _host.GetComponentInChildren<Camera>();
            var ground = Field<GameObject>("_modelGround").GetComponent<MeshRenderer>();
            ground.enabled = true;
            // The capture-only backdrop must precede transparent actors, just as the
            // normal UI backdrop does; distance sorting can otherwise paint over them.
            ground.sortingOrder = -100;
            ground.sharedMaterial.SetTexture("_MainTex", Resources.Load<Texture2D>("Art/Battle/bg_juanjiao_v3"));
            camera.Render();
            var rt = Field<RenderTexture>("_modelRt");
            var previous = RenderTexture.active; RenderTexture.active = rt;
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            try
            {
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); image.Apply();
                var output = System.IO.Path.GetFullPath("../artifacts/test-results/p10-battle-review.png");
                System.IO.File.WriteAllBytes(output, image.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; Object.Destroy(image); }
            yield return null;
        }

        private void BeginFixture()
        {
            _controller.BeginBattle(new PrototypeLevelDefinition(new ContentId("test.m0-visual"), "M0", "Fixture", 1000, 20,
                new[] { new NormalizedPoint(0.2f, 0.5f), new NormalizedPoint(0.8f, 0.5f) },
                new[] { new NormalizedPoint(0.2f, 0.5f), new NormalizedPoint(0.22f, 0.45f),
                    new NormalizedPoint(0.23f, 0.55f), new NormalizedPoint(0.3f, 0.5f) },
                new[] { new WaveDefinition("Wave", new[] { new EnemySpawnDefinition(EnemyArchetype.MoKui, 0) }) }));
            Set("_showStory", false); Set("_paused", true);
        }
        private void Present(double now)
        {
            var previous = Field<double>("_visualSimulationTime"); Set("_visualSimulationTime", now);
            Invoke("UpdateModelLayer"); Field<CombatFeedbackLayer>("_combatFeedback").Tick((float)(now - previous));
            Invoke("FlushPendingCombatVisuals");
        }
        private T Field<T>(string name) => (T)typeof(FirstBattleController).GetField(name, Private).GetValue(_controller);
        private void Set(string name, object value) => typeof(FirstBattleController).GetField(name, Private).SetValue(_controller, value);
        private void Invoke(string name) => typeof(FirstBattleController).GetMethod(name, Private).Invoke(_controller, null);
    }
}
