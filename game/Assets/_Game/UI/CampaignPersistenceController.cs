using System;
using System.Collections;
using System.IO;
using ShanhaiTD.Content;
using ShanhaiTD.Meta;
using ShanhaiTD.Presentation;
using UnityEngine;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// Connects campaign progress persistence to the existing shell without owning
    /// navigation. Progress is restored before the player leaves the main menu and is
    /// saved immediately whenever a battle finishes or talents/compendium/trial seals change.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CampaignPersistenceController : MonoBehaviour
    {
        private const int FlowLookupFrameLimit = 60;

        private AppFlowController _flow;
        private FirstBattleController _battle;
        private CampaignChapterDefinition _chapter;
        private CampaignProgressStore _store;
        private bool _subscribedProgress;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureExists()
        {
            if (FindFirstObjectByType<CampaignPersistenceController>() != null)
            {
                return;
            }

            new GameObject("CampaignPersistenceController")
                .AddComponent<CampaignPersistenceController>();
        }

        private IEnumerator Start()
        {
            for (var frame = 0; frame < FlowLookupFrameLimit && _flow == null; frame++)
            {
                _flow = FindFirstObjectByType<AppFlowController>();
                if (_flow == null)
                {
                    yield return null;
                }
            }

            if (_flow == null)
            {
                Debug.LogError("[Save] AppFlowController was not available; persistence is disabled.");
                yield break;
            }

            if (!ShanhaiTD.Content.Authoring.LevelCatalog.TryCreateDefaultChapter(out _chapter))
            {
                Debug.LogError("[Save] Campaign chapter asset is missing; progress persistence is disabled.");
                yield break;
            }

            _store = new CampaignProgressStore(ResolveSaveRoot());
            MergeProgress(_store.LoadOrCreate(_chapter));
            _flow.RefreshProgressViews();

            _flow.Progress.Changed += OnProgressMutated;
            _subscribedProgress = true;

            _battle = _flow.GetComponentInChildren<FirstBattleController>(true);
            if (_battle == null)
            {
                Debug.LogError("[Save] FirstBattleController was not available; victories cannot be saved.");
                yield break;
            }

            // AppFlow subscribes in Awake, so its result update runs before this observer.
            _battle.BattleEnded += OnBattleEnded;
        }

        private void OnDestroy()
        {
            if (_subscribedProgress && _flow != null)
            {
                _flow.Progress.Changed -= OnProgressMutated;
            }

            if (_battle != null)
            {
                _battle.BattleEnded -= OnBattleEnded;
            }
        }

        private void OnProgressMutated()
        {
            if (_flow != null && _store != null && _chapter != null)
            {
                _store.Save(_flow.Progress, _chapter);
            }
        }

        private void OnBattleEnded(bool victory, int livesRemaining, int livesMax)
        {
            StartCoroutine(SaveAfterAppFlowCommit());
        }

        private IEnumerator SaveAfterAppFlowCommit()
        {
            // Decouple persistence from event-subscriber order. AppFlow has committed the
            // rating, unlocks, challenge seals, and slain beast records before the next frame is rendered.
            yield return null;

            if (_flow != null && _store != null && _store.Save(_flow.Progress, _chapter))
            {
                _flow.RefreshProgressViews();
            }
        }

        private void MergeProgress(CampaignProgress loaded)
        {
            var target = _flow.Progress;
            for (var index = 0; index < _chapter.Nodes.Count; index++)
            {
                var levelId = _chapter.Nodes[index].LevelId;
                if (loaded.IsUnlocked(levelId))
                {
                    target.Unlock(levelId);
                }

                var stars = loaded.GetBestStars(levelId);
                if (stars > 0)
                {
                    target.RecordResult(levelId, false, stars, _chapter);
                }

                if (loaded.IsChallengeCleared(levelId, BattleChallengeMode.IronTrial))
                {
                    target.RestoreChallengeClear(levelId, BattleChallengeMode.IronTrial);
                }

                if (loaded.IsChallengeCleared(levelId, BattleChallengeMode.LoneSeal))
                {
                    target.RestoreChallengeClear(levelId, BattleChallengeMode.LoneSeal);
                }
            }

            var talents = ScrollTalentCatalog.All;
            for (var index = 0; index < talents.Count; index++)
            {
                var rank = loaded.GetTalentRank(talents[index].Id);
                if (rank > 0)
                {
                    target.RestoreTalentRank(talents[index].Id, rank);
                }
            }

            if (target.GetTotalSpentTalentStars() > target.CalculateEarnedStars(_chapter))
            {
                target.ResetAllTalents();
            }

            var beasts = ShanhaiCompendiumCatalog.AllBeasts;
            for (var index = 0; index < beasts.Count; index++)
            {
                if (loaded.IsExplicitlyNamedEnemy(beasts[index].Kind))
                {
                    target.RecordNamedEnemy(beasts[index].Kind, notify: false);
                }
            }
        }

        private static string ResolveSaveRoot()
        {
#if UNITY_EDITOR
            var arguments = Environment.GetCommandLineArgs();
            for (var index = 0; index < arguments.Length; index++)
            {
                if (string.Equals(arguments[index], "-runTests", StringComparison.OrdinalIgnoreCase))
                {
                    return Path.Combine(
                        Application.temporaryCachePath,
                        "ShanhaiTD-TestSaves",
                        Guid.NewGuid().ToString("N"));
                }
            }
#endif
            return Application.persistentDataPath;
        }
    }
}
