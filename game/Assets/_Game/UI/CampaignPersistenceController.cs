using System;
using System.Collections;
using System.IO;
using ShanhaiTD.Content;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// Connects campaign progress persistence to the existing shell without owning
    /// navigation. Progress is restored before the player leaves the main menu and is
    /// saved immediately after AppFlow records a victory.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CampaignPersistenceController : MonoBehaviour
    {
        private const int FlowLookupFrameLimit = 60;

        private AppFlowController _flow;
        private FirstBattleController _battle;
        private CampaignChapterDefinition _chapter;
        private CampaignProgressStore _store;
        private Text _scrollCount;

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

            _chapter = PrototypeContent.CreateSouthChapterCatalog();
            _store = new CampaignProgressStore(ResolveSaveRoot());
            MergeProgress(_store.LoadOrCreate(_chapter));
            RefreshScrollCount();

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
            if (_battle != null)
            {
                _battle.BattleEnded -= OnBattleEnded;
            }
        }

        private void OnBattleEnded(bool victory, int livesRemaining, int livesMax)
        {
            if (victory)
            {
                StartCoroutine(SaveAfterAppFlowCommit());
            }
        }

        private IEnumerator SaveAfterAppFlowCommit()
        {
            // Decouple persistence from event-subscriber order. AppFlow has committed the
            // rating and unlock before the next frame is rendered.
            yield return null;

            if (_flow != null && _store != null && _store.Save(_flow.Progress, _chapter))
            {
                RefreshScrollCount();
            }
        }

        private void MergeProgress(ShanhaiTD.Meta.CampaignProgress loaded)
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
            }
        }

        private void RefreshScrollCount()
        {
            if (_scrollCount == null && _flow != null)
            {
                var labels = _flow.GetComponentsInChildren<Text>(true);
                for (var index = 0; index < labels.Length; index++)
                {
                    if (labels[index].gameObject.name == "ScrollCount")
                    {
                        _scrollCount = labels[index];
                        break;
                    }
                }
            }

            if (_scrollCount != null)
            {
                var stars = CampaignProgressStore.CalculateTotalStars(_flow.Progress, _chapter);
                _scrollCount.text = $"卷印  {Mathf.Max(0, stars)}";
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
