using System.Collections;
using System.Collections.Generic;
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
    /// Regression: the "back to campaign map" button on the result screen must actually
    /// navigate when clicked, and the retry button must restart a fresh battle. Existing
    /// tests only called the flow API directly, so the button wiring was never exercised.
    /// </summary>
    public sealed class ResultNavigationTests
    {
        private static readonly ContentId FirstLevelId = new ContentId("level.south-01.juanjiao-yi");

        [UnityTest]
        public IEnumerator Victory_BackButton_ReturnsToCampaignMap()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();

            flow.StartLevel(FirstLevelId);
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Battle));
            var rules = battle.Battle;

            // Drive a real victory with a scripted mixed lineup.
            RunToVictory(rules);
            Assert.That(rules.Outcome, Is.EqualTo(PrototypeBattleOutcome.Victory));

            // Let the flow observe the outcome and open the result screen.
            yield return null;
            yield return null;
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Result), "Victory must open the result screen.");

            // Click the actual BackButton and verify navigation.
            var backButton = FindButton("返回南山");
            Assert.That(backButton, Is.Not.Null, "The result screen must expose a BackButton.");
            Debug.Log($"[Nav] before click: state={flow.State} buttonActive={backButton.gameObject.activeSelf} " +
                $"persistent={backButton.onClick.GetPersistentEventCount()} " +
                $"battleEnabled={battle.enabled}");
            backButton.onClick.Invoke();
            Debug.Log($"[Nav] after click: state={flow.State} battleEnabled={battle.enabled}");

            yield return null;
            Assert.That(flow.State, Is.EqualTo(AppFlowState.CampaignMap), "Back button must return to the map.");
            Assert.That(battle.enabled, Is.False, "Battle must be stopped after returning.");
        }

        [UnityTest]
        public IEnumerator Defeat_RetryButton_StartsAFreshBattle()
        {
            yield return LoadBootScene();

            var flow = Object.FindFirstObjectByType<AppFlowController>();
            var battle = Object.FindFirstObjectByType<FirstBattleController>();

            flow.StartLevel(FirstLevelId);
            var rules = battle.Battle;

            // Drive straight to defeat by leaking every wave.
            RunToDefeat(rules);
            Assert.That(rules.Outcome, Is.EqualTo(PrototypeBattleOutcome.Defeat));

            yield return null;
            yield return null;
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Result), "Defeat must open the result screen.");

            var retryButton = FindButton("再战一次");
            Assert.That(retryButton, Is.Not.Null, "The result screen must show a retry button on defeat.");
            retryButton.onClick.Invoke();

            yield return null;
            Assert.That(flow.State, Is.EqualTo(AppFlowState.Battle), "Retry must re-enter the battle.");
            Assert.That(battle.Battle, Is.Not.Null);
            var level = PrototypeContent.CreateLevelOne();
            Assert.That(battle.Battle.Gold, Is.EqualTo(level.StartingGold), "Retry must restore the starting gold.");
            Assert.That(battle.Battle.Enemies.Count, Is.Zero, "Retry must start with no enemies.");
        }

        private static void RunToVictory(PrototypeBattle rules)
        {
            var commander = new Commander(rules,
                new[] { TowerArchetype.SiLing, TowerArchetype.SuiHuo, TowerArchetype.JiNu, TowerArchetype.SheBing });
            var guard = 0;
            while (rules.Outcome == PrototypeBattleOutcome.InProgress && guard < 200000)
            {
                if (rules.CanStartWave)
                {
                    commander.SpendAll();
                    rules.TryStartNextWave();
                }

                rules.Tick();
                guard++;
            }

            Assert.That(guard, Is.LessThan(200000), "Battle must not softlock.");
        }

        private static void RunToDefeat(PrototypeBattle rules)
        {
            var guard = 0;
            while (rules.Outcome == PrototypeBattleOutcome.InProgress && guard < 200000)
            {
                if (rules.CanStartWave)
                {
                    rules.TryStartNextWave();
                }

                rules.Tick();
                guard++;
            }

            Assert.That(guard, Is.LessThan(200000), "Battle must not softlock.");
        }

        private static Button FindButton(string label)
        {
            // The result view's UI root lives under the shell canvas, not under the
            // BattleResultView component's own transform, so search the whole scene.
            var buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            foreach (var button in buttons)
            {
                var text = button.GetComponentInChildren<Text>(true);
                if (text != null && text.text == label)
                {
                    return button;
                }
            }

            return null;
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

        private sealed class Commander
        {
            private readonly PrototypeBattle _battle;
            private readonly TowerArchetype[] _buildOrder;
            private readonly TowerArchetype[] _upgradePriority;

            public Commander(PrototypeBattle battle, TowerArchetype[] buildOrder)
            {
                _battle = battle;
                _buildOrder = buildOrder;
                _upgradePriority = buildOrder;
            }

            public void SpendAll()
            {
                while (SpendOnce())
                {
                }
            }

            private bool SpendOnce()
            {
                for (var i = 0; i < _buildOrder.Length; i++)
                {
                    var kind = _buildOrder[i];
                    if (HasTowerOfKind(kind))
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

            private bool HasTowerOfKind(TowerArchetype kind)
            {
                for (var i = 0; i < _battle.Towers.Count; i++)
                {
                    if (_battle.Towers[i].Kind == kind)
                    {
                        return true;
                    }
                }

                return false;
            }

            private int FindEmptySite()
            {
                for (var site = 0; site < _battle.Level.BuildSites.Count; site++)
                {
                    var occupied = false;
                    for (var i = 0; i < _battle.Towers.Count; i++)
                    {
                        if (_battle.Towers[i].SiteIndex == site)
                        {
                            occupied = true;
                            break;
                        }
                    }

                    if (!occupied)
                    {
                        return site;
                    }
                }

                return -1;
            }
        }
    }
}
