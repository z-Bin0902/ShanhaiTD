using System.Collections;
using System.Linq;
using NUnit.Framework;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Presentation;
using ShanhaiTD.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ShanhaiTD.Tests.PlayMode
{
    /// <summary>
    /// M2 result-flow smoke: defeat routes through the unified result screen, retry starts
    /// a fresh battle, a defeat never unlocks the next node, and a recorded victory drives
    /// the campaign map unlock/star state through the real shell.
    /// </summary>
    public sealed class M2ResultFlowTests
    {
        private static readonly ContentId FirstLevelId = new ContentId("level.south-01.juanjiao-yi");
        private static readonly ContentId SecondLevelId = new ContentId("level.south-01.zhaoyao-caopo");

        [UnityTest]
        public IEnumerator Defeat_OpensResult_AndRetryStartsFresh_WithoutUnlocking()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();

            flow.StartLevel(FirstLevelId);
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Battle));
            Assert.That(battle.Battle, Is.Not.Null);

            // Drive the rules directly to defeat: start every wave with no towers. Keep a
            // local reference because the flow clears battle.Battle once the outcome lands.
            var rules = battle.Battle;
            while (rules.Outcome == PrototypeBattleOutcome.InProgress && rules.TotalWaves > 0)
            {
                if (rules.CanStartWave && !rules.IsWaveActive)
                {
                    Assert.That(rules.TryStartNextWave(), Is.True);
                }

                for (var tick = 0; tick < 200 && rules.Outcome == PrototypeBattleOutcome.InProgress; tick++)
                {
                    rules.Tick();
                }

                yield return null;
            }

            Assert.That(rules.Outcome, Is.EqualTo(PrototypeBattleOutcome.Defeat), "Leaking all waves must defeat the battle.");

            // Let the controller's Update observe the outcome and raise BattleEnded.
            yield return null;
            yield return null;

            Assert.That(flow.State, Is.EqualTo(AppFlowState.Result), "Defeat must route to the unified result screen.");
            Assert.That(battle.enabled, Is.False, "The battle must stop while the result screen is shown.");
            Assert.That(flow.Progress.IsUnlocked(SecondLevelId), Is.False, "A defeat must not unlock the next node.");
            Assert.That(flow.Progress.GetBestStars(FirstLevelId), Is.Zero, "A defeat earns no scroll seal.");

            // Retry must start a completely fresh battle.
            flow.RetryCurrentLevel();
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Battle));
            Assert.That(battle.Battle, Is.Not.Null);
            var level = PrototypeContent.CreateLevelOne();
            Assert.That(battle.Battle.Gold, Is.EqualTo(level.StartingGold), "Retry must restore the starting gold.");
            Assert.That(battle.Battle.Enemies.Count, Is.Zero, "Retry must start with no enemies.");

            flow.ReturnToCampaignMap();
            Assert.That(flow.State, Is.EqualTo(AppFlowState.CampaignMap));
        }

        [UnityTest]
        public IEnumerator RecordedVictory_DrivesTheCampaignMapUnlockAndStars()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var chapter = PrototypeContent.CreateSouthChapterCatalog();

            // Simulate a completed three-star clear through the same progress API the
            // flow uses when a real battle ends in victory.
            flow.Progress.RecordResult(FirstLevelId, victory: true, stars: 3, chapter);
            flow.ShowCampaignMap();

            Assert.That(flow.Progress.IsUnlocked(FirstLevelId), Is.True);
            Assert.That(flow.Progress.IsUnlocked(SecondLevelId), Is.True, "A victory must unlock the next node.");
            Assert.That(flow.Progress.GetBestStars(FirstLevelId), Is.EqualTo(3));

            // The unlocked first node must still be enterable through the shell, and a
            // round trip to the map must re-render without errors.
            flow.StartLevel(FirstLevelId);
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Battle));
            flow.ReturnToCampaignMap();
            Assert.That(flow.State, Is.EqualTo(AppFlowState.CampaignMap));

            // No controller stacking after the full loop.
            Assert.That(Object.FindObjectsByType<AppFlowController>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<FirstBattleController>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator MainMenu_ShowsTotalBestStarsAfterRestoreRefreshAndNavigation()
        {
            yield return LoadBootScene();
            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            var label = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(text => text.gameObject.name == "ScrollCount");
            Assert.That(label.text, Is.EqualTo("卷印  0"));

            // Restored ratings do not trigger a battle-ended event. The persistence
            // observer uses this refresh entry point, including while the menu is hidden.
            flow.ShowCampaignMap();
            flow.Progress.Unlock(SecondLevelId);
            flow.Progress.RecordResult(FirstLevelId, false, 3, chapter);
            flow.Progress.RecordResult(SecondLevelId, false, 2, chapter);
            flow.RefreshProgressViews();
            Assert.That(flow.State, Is.EqualTo(AppFlowState.CampaignMap));
            Assert.That(label.text, Is.EqualTo("卷印  5"));

            flow.Progress.RecordResult(FirstLevelId, true, 1, chapter);
            flow.ShowMainMenu();
            Assert.That(label.gameObject.activeInHierarchy, Is.True);
            Assert.That(label.text, Is.EqualTo("卷印  5"), "A worse replay must not lower the total.");
        }

        private static IEnumerator LoadBootScene()
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            yield return null;

            AppFlowController.EnsureExists();

            for (var frame = 0; frame < 10; frame++)
            {
                yield return null;
            }
        }
    }
}
