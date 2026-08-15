using System.Collections;
using NUnit.Framework;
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
            Assert.That(battle.Battle.TryStartNextWave(), Is.True);

            // Returning to the map must fully stop and clear the battle.
            flow.ReturnToCampaignMap();
            Assert.That(flow.State, Is.EqualTo(AppFlowState.CampaignMap));
            Assert.That(battle.enabled, Is.False, "Battle must stop after returning to the map.");
            Assert.That(battle.Battle, Is.Null, "Battle state must be cleared after returning to the map.");

            // Re-entering must start a brand-new battle with restored economy.
            flow.StartLevel(new ContentId("level.south-01.juanjiao-yi"));
            var level = PrototypeContent.CreateLevelOne();
            Assert.That(battle.Battle.Gold, Is.EqualTo(level.StartingGold));
            Assert.That(battle.Battle.Lives, Is.EqualTo(level.StartingLives));
            Assert.That(battle.Battle.Enemies.Count, Is.Zero);
            Assert.That(battle.Battle.Towers.Count, Is.Zero);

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
