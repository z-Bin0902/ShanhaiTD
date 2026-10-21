using System.Collections;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Presentation;
using ShanhaiTD.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ShanhaiTD.Tests.PlayMode
{
    /// <summary>
    /// M1 shell navigation smoke: boot -> main menu -> campaign map -> battle -> back.
    /// Verifies the shell owns page transitions, the battle never ticks outside Battle
    /// state, and re-entering a level always starts from a completely fresh battle.
    /// </summary>
    public sealed class M1ShellSmokeTests
    {
        [UnityTest]
        public IEnumerator Boot_OpensMainMenu_WithNoBattleRunning()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();
            Assert.That(flow, Is.Not.Null, "AppFlowController must exist after boot.");
            Assert.That(battle, Is.Not.Null, "FirstBattleController must be hosted by the flow.");
            Assert.That(flow.State, Is.EqualTo(AppFlowState.MainMenu), "Boot must land on the main menu.");
            Assert.That(battle.enabled, Is.False, "No battle may tick on the main menu.");
            Assert.That(battle.Battle, Is.Null, "No battle instance may exist on the main menu.");
            Assert.That(Object.FindObjectsByType<AppFlowController>(FindObjectsSortMode.None).Length,
                Is.EqualTo(1), "Only one flow controller may exist.");
        }

        [UnityTest]
        public IEnumerator MainMenu_ToCampaignMap_ToBattle_AndBack_ResetsCleanly()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();

            flow.ShowCampaignMap();
            Assert.That(flow.State, Is.EqualTo(AppFlowState.CampaignMap));
            Assert.That(battle.enabled, Is.False, "No battle may tick on the campaign map.");

            flow.StartLevel(new ContentId("level.south-01.juanjiao-yi"));
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Battle));
            Assert.That(battle.enabled, Is.True, "Battle must tick while a battle is active.");
            Assert.That(battle.Battle, Is.Not.Null);

            // Confirm the existing battle core still behaves after the shell refactor.
            Assert.That(battle.Battle.TryBuildTower(0, TowerArchetype.JiNu), Is.True);
            Assert.That(battle.Battle.TryBuildTower(1, TowerArchetype.SheBing), Is.True);
            Assert.That(battle.Battle.TryStartNextWave(), Is.True);
            yield return null;

            var battleBackground = Resources.Load<Texture2D>("Art/Battle/bg_juanjiao_v3");
            Assert.That(battleBackground, Is.Not.Null,
                "The rebuilt battlefield art must be present in the player Resources catalog.");
            Assert.That(battleBackground.width, Is.EqualTo(2048));
            Assert.That(battleBackground.height, Is.EqualTo(1152));
            Assert.That(Resources.Load<Texture2D>("Art/Units/sprite_tower_jinutai"), Is.Not.Null,
                "The readable cartoon tower sprite must be present in player Resources.");
            Assert.That(Resources.Load<Texture2D>("Art/Units/sprite_enemy_mokui"), Is.Not.Null,
                "The readable cartoon enemy sprite must be present in player Resources.");
            var walkAtlasAsset = Resources.Load<UnityEngine.U2D.SpriteAtlas>("Art/Production/EnemyWalkP7");
            Assert.That(walkAtlasAsset, Is.Not.Null,
                "The offline transparent SpriteAtlas must be present in player Resources.");
            Assert.That(walkAtlasAsset.spriteCount, Is.EqualTo(17));
            var towerModel = GameObject.Find("Portrait_sprite_tower_jinutai");
            Assert.That(towerModel, Is.Not.Null,
                "Battle presentation must use the readable transparent tower sprite.");
            var towerVisual = towerModel.transform.Find("Portrait_sprite_tower_jinutai_L1_A");
            Assert.That(towerVisual, Is.Not.Null,
                "The tower portrait must expose its calibrated visual child.");
            var towerBaseArt = Resources.Load<Texture2D>(PaintedTowerCrew.BaseResource);
            Assert.That(towerBaseArt, Is.Not.Null);
            Assert.That(towerVisual.GetComponent<MeshRenderer>().sharedMaterial.mainTexture, Is.EqualTo(towerBaseArt));
            Assert.That(towerVisual.localPosition.x, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(towerVisual.localPosition.y, Is.EqualTo(-0.055f).Within(0.0001f));
            Assert.That(towerModel.transform.Find("P9 Painted Base"), Is.Not.Null);
            var towerMesh = towerVisual.GetComponent<MeshFilter>().sharedMesh;
            foreach (var uv in towerMesh.uv)
            {
                Assert.That(uv.x, Is.InRange(0f, 0.5f), "Crossbow uses only its own atlas column.");
                Assert.That(uv.y, Is.InRange(0.5f, 1f), "Crossbow uses only its own atlas row.");
            }
            Assert.That(towerMesh.vertexCount, Is.EqualTo(8),
                "The portrait mesh must support articulated outer regions without stretching the card.");
            Assert.That(towerMesh.triangles.Length, Is.EqualTo(18));
            var modelCamera = GameObject.Find("Battle Model Camera").GetComponent<Camera>();
            var siteViewport = modelCamera.WorldToViewportPoint(towerModel.transform.position);
            var authoredSite = PrototypeContent.CreateLevelOne().BuildSites[0];
            Assert.That(siteViewport.x, Is.EqualTo(authoredSite.X).Within(0.001f));
            Assert.That(siteViewport.y, Is.EqualTo(1f - authoredSite.Y).Within(0.001f));
            Assert.That(towerModel.transform.Find("Shadow_Portrait_sprite_tower_jinutai"), Is.Not.Null,
                "A cartoon tower sprite should retain a contact shadow on the battlefield.");
            Assert.That(GameObject.Find("Tower_JiNu_L1"), Is.Null,
                "The old blockout Mesh Prefab must not cover the readable sprite in gameplay.");

            Assert.That(battle.Battle.Guards.Count, Is.EqualTo(PrototypeBattle.GuardsPerBarracks));
            var guardIds = new ulong[battle.Battle.Guards.Count];
            for (var guardIndex = 0; guardIndex < battle.Battle.Guards.Count; guardIndex++)
            {
                var guard = battle.Battle.Guards[guardIndex];
                guardIds[guardIndex] = guard.Id.Value;
                var guardModel = GameObject.Find("Guard_" + guard.Id.Value);
                Assert.That(guardModel, Is.Not.Null, "Every barracks guard must have a stable visible model.");
                Assert.That(guardModel.transform.Find("GuardVisual").GetComponent<PaintedGuardAnimator>(), Is.Not.Null);
                Assert.That(guardModel.transform.Find("GuardVisual").GetComponent<MeshRenderer>().sharedMaterial.mainTexture,
                    Is.EqualTo(Resources.Load<Texture2D>("Art/Production/guard_spear_p8")));
                Assert.That(guardModel.transform.Find("GuardShadow"), Is.Not.Null);
            }

            // Returning to the map must fully stop and clear the battle.
            flow.ReturnToCampaignMap();
            Assert.That(flow.State, Is.EqualTo(AppFlowState.CampaignMap));
            Assert.That(battle.enabled, Is.False, "Battle must stop after returning to the map.");
            Assert.That(battle.Battle, Is.Null, "Battle state must be cleared after returning to the map.");
            yield return null;
            for (var guardIndex = 0; guardIndex < guardIds.Length; guardIndex++)
            {
                Assert.That(GameObject.Find("Guard_" + guardIds[guardIndex]), Is.Null,
                    "Leaving battle must destroy guard presentation objects.");
            }

            // Re-entering must start a brand-new battle with restored economy.
            flow.StartLevel(new ContentId("level.south-01.juanjiao-yi"));
            var level = PrototypeContent.CreateLevelOne();
            Assert.That(battle.Battle.Gold, Is.EqualTo(level.StartingGold));
            Assert.That(battle.Battle.Lives, Is.EqualTo(level.StartingLives));
            Assert.That(battle.Battle.Enemies.Count, Is.Zero);
            Assert.That(battle.Battle.Towers.Count, Is.Zero);
            Assert.That(battle.Battle.Guards.Count, Is.Zero);

            // And the round-trip must not stack controllers.
            flow.ReturnToCampaignMap();
            Assert.That(Object.FindObjectsByType<AppFlowController>(FindObjectsSortMode.None).Length,
                Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<FirstBattleController>(FindObjectsSortMode.None).Length,
                Is.EqualTo(1));
        }

        private static IEnumerator LoadBootScene()
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return null;

            // Unity Test Runner deliberately suppresses AfterSceneLoad runtime hooks for
            // isolation, so tests create the shell through the same public entry point
            // the runtime hook uses.
            AppFlowController.EnsureExists();

            // Give the shell Awake a few frames to construct its UI.
            for (var frame = 0; frame < 10; frame++)
            {
                yield return null;
            }
        }
    }
}
