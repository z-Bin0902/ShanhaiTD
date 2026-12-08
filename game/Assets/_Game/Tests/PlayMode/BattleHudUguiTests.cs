using System.Collections;
using NUnit.Framework;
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
    /// Verifies that the battle HUD, story card, tower picker, upgrade/rally/sell panel and
    /// pause/settings modal run through native uGUI on Shell Canvas and cleanly deactivate on exit.
    /// </summary>
    public sealed class BattleHudUguiTests
    {
        private static readonly ContentId FirstLevelId = new ContentId("level.south-01.juanjiao-yi");

        [UnityTest]
        public IEnumerator BattleHud_DrivesStoryBuildUpgradeWaveSpeedPauseAndCleanTeardown()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();
            var hud = Object.FindFirstObjectByType<BattleHudView>();
            Assert.That(flow, Is.Not.Null);
            Assert.That(battle, Is.Not.Null);
            Assert.That(hud, Is.Not.Null);
            Assert.That(hud.IsVisible, Is.False, "Battle HUD must stay hidden on the main menu.");

            flow.StartLevel(FirstLevelId);
            yield return null;

            Assert.That(battle.HasExternalHud, Is.True);
            Assert.That(hud.IsVisible, Is.True);
            Assert.That(battle.IsShowingStory, Is.True);

            var storyModal = GameObject.Find("StoryModal");
            Assert.That(storyModal, Is.Not.Null);
            Assert.That(storyModal.activeInHierarchy, Is.True);

            var enterButton = GameObject.Find("StoryEnterButton").GetComponent<Button>();
            enterButton.onClick.Invoke();
            yield return null;

            Assert.That(battle.IsShowingStory, Is.False);
            Assert.That(GameObject.Find("StoryModal"), Is.Null, "StoryModal must deactivate after entering.");
            Assert.That(GameObject.Find("NextWaveBriefCard"), Is.Not.Null, "Pre-wave route brief must appear.");

            // Select empty site 0 -> uGUI TowerPickerPanel opens -> build barracks
            battle.SelectSite(0);
            yield return null;

            Assert.That(GameObject.Find("TowerPickerPanel"), Is.Not.Null);
            var startingGold = battle.Battle.Gold;
            var barracksChoice = GameObject.Find("TowerChoice_SheBing").GetComponent<Button>();
            barracksChoice.onClick.Invoke();
            yield return null;

            Assert.That(battle.Battle.Towers.Count, Is.EqualTo(1));
            Assert.That(battle.Battle.Gold, Is.EqualTo(startingGold - 70));
            Assert.That(GameObject.Find("TowerPickerPanel"), Is.Null, "Picker must close after construction.");

            // Select built barracks -> uGUI TowerActionPanel opens with RallyPointButton -> upgrade
            battle.SelectSite(0);
            yield return null;

            Assert.That(GameObject.Find("TowerActionPanel"), Is.Not.Null);
            Assert.That(GameObject.Find("RallyPointButton"), Is.Not.Null);
            var upgradeButton = GameObject.Find("UpgradeTowerButton").GetComponent<Button>();
            upgradeButton.onClick.Invoke();
            yield return null;

            Assert.That(battle.Battle.Towers[0].Level, Is.EqualTo(2));
            var selectedTitle = GameObject.Find("SelectedTowerTitleText").GetComponent<Text>();
            Assert.That(selectedTitle.text, Does.Contain("贰"));

            // Start wave and toggle 2x speed via uGUI TopHudBar buttons
            GameObject.Find("Speed2xButton").GetComponent<Button>().onClick.Invoke();
            GameObject.Find("WaveActionButton").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(battle.SpeedMultiplier, Is.EqualTo(2));
            Assert.That(battle.Battle.IsWaveActive, Is.True);

            // Open pause modal -> leave confirmation -> abandon back to campaign map
            GameObject.Find("PauseToggleButton").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(battle.IsPaused, Is.True);
            Assert.That(GameObject.Find("PauseModal"), Is.Not.Null);
            Assert.That(GameObject.Find("SoundVolumeSlider").GetComponent<Slider>(), Is.Not.Null);

            GameObject.Find("PauseLeaveButton").GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(GameObject.Find("ConfirmLeaveCard"), Is.Not.Null);

            GameObject.Find("AbandonBattleButton").GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.That(flow.State, Is.EqualTo(AppFlowState.CampaignMap));
            Assert.That(hud.IsVisible, Is.False, "Battle HUD must hide cleanly when returning to the map.");
            Assert.That(GameObject.Find("BattleHudRoot"), Is.Null);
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
