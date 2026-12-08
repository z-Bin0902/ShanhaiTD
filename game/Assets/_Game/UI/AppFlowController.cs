using ShanhaiTD.Content;
using ShanhaiTD.Content.Authoring;
using ShanhaiTD.Meta;
using ShanhaiTD.Presentation;
using UnityEngine;

namespace ShanhaiTD.UI
{
    public enum AppFlowState
    {
        MainMenu,
        CampaignMap,
        Battle,
        Result
    }

    /// <summary>
    /// The single owner of which shell page is visible. Menus and the battle only raise
    /// requests; this controller performs page switches, owns the reusable battle, HUD and
    /// result controllers, and holds the session campaign progress.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AppFlowController : MonoBehaviour
    {
        private readonly CampaignProgress _progress = new CampaignProgress();

        private AppFlowState _state;
        private MainMenuView _mainMenu;
        private CampaignMapView _campaignMap;
        private FirstBattleController _battleController;
        private BattleHudView _battleHud;
        private BattleResultView _resultView;
        private ContentId _activeLevelId;
        private CampaignChapterDefinition _chapter;

        public AppFlowState State => _state;

        public CampaignProgress Progress => _progress;

        public IBattleHudView BattleHud => _battleHud;

        /// <summary>
        /// Idempotently creates the flow controller. Used by the runtime boot hook and by
        /// tests that need the shell without relying on Unity's scene-load hook ordering.
        /// </summary>
        public static void EnsureExists()
        {
            if (FindFirstObjectByType<AppFlowController>() != null)
            {
                return;
            }

            var host = new GameObject("AppFlowController");
            host.AddComponent<AppFlowController>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureAppFlowExists()
        {
            // Deliberately not DontDestroyOnLoad: the shell lives and dies with its scene
            // so a scene reload can never leave a controller pointing at destroyed UI.
            EnsureExists();
        }

        private void Awake()
        {
            ShellUiFactory.EnsureEventSystem();
            var shellRoot = ShellUiFactory.CreateShellCanvas("Shell Canvas");
            if (!LevelCatalog.TryCreateDefaultChapter(out _chapter))
            {
                Debug.LogError("[Flow] Campaign chapter asset is missing; the map is unavailable.");
                _chapter = new CampaignChapterDefinition(
                    new ContentId("chapter.unavailable"),
                    "战役内容缺失",
                    "请先执行 ShanhaiTD/Content/Bake Level Assets",
                    new[]
                    {
                        new CampaignNodeDefinition(
                            new ContentId("level.unavailable"),
                            "内容缺失",
                            new NormalizedPoint(0.5f, 0.5f),
                            1,
                            false)
                    });
            }

            // The first node of the first chapter is always available on a fresh profile.
            if (_chapter.Nodes.Count > 0)
            {
                _progress.Unlock(_chapter.Nodes[0].LevelId);
            }

            _mainMenu = new GameObject("MainMenuView", typeof(MainMenuView)).GetComponent<MainMenuView>();
            _mainMenu.transform.SetParent(transform, false);
            _mainMenu.Build(shellRoot);
            _mainMenu.StartGameRequested += ShowCampaignMap;

            _campaignMap = new GameObject("CampaignMapView", typeof(CampaignMapView)).GetComponent<CampaignMapView>();
            _campaignMap.transform.SetParent(transform, false);
            _campaignMap.Build(shellRoot, _chapter);
            _campaignMap.LevelSelected += StartLevel;
            _campaignMap.BackRequested += ShowMainMenu;
            _campaignMap.RefreshProgress(_progress);

            var battleHost = new GameObject("FirstBattleController", typeof(FirstBattleController));
            battleHost.transform.SetParent(transform, false);
            _battleController = battleHost.GetComponent<FirstBattleController>();
            _battleController.ReturnToCampaignRequested += ReturnToCampaignMap;
            _battleController.BattleEnded += OnBattleEnded;
            _battleController.enabled = false;

            _battleHud = new GameObject("BattleHudView", typeof(BattleHudView)).GetComponent<BattleHudView>();
            _battleHud.transform.SetParent(transform, false);
            _battleHud.Build(shellRoot);
            _battleHud.Bind(_battleController);
            _battleController.AttachExternalHud(_battleHud.BlocksGuiPoint);

            _resultView = new GameObject("BattleResultView", typeof(BattleResultView)).GetComponent<BattleResultView>();
            _resultView.transform.SetParent(transform, false);
            _resultView.Build(shellRoot);
            _resultView.RetryRequested += RetryCurrentLevel;
            _resultView.ContinueRequested += ContinueToNextLevel;
            _resultView.BackRequested += ReturnToCampaignMap;

            ShowMainMenu();
        }

        /// <summary>Refreshes owned views after loading or recording campaign progress.</summary>
        public void RefreshProgressViews()
        {
            _mainMenu.SetScrollCount(CampaignProgressStore.CalculateTotalStars(_progress, _chapter));
            _campaignMap.RefreshProgress(_progress);
        }

        public void ShowMainMenu()
        {
            _state = AppFlowState.MainMenu;
            RefreshProgressViews();
            _battleHud.Hide();
            _mainMenu.Show();
            _campaignMap.Hide();
            _resultView.Hide();
            StopActiveBattle();
        }

        public void ShowCampaignMap()
        {
            _state = AppFlowState.CampaignMap;
            _battleHud.Hide();
            _mainMenu.Hide();
            _campaignMap.Show();
            RefreshProgressViews();
            _resultView.Hide();
            StopActiveBattle();
        }

        public void StartLevel(ContentId levelId)
        {
            if (!LevelCatalog.TryCreateLevel(levelId, out var level))
            {
                Debug.LogWarning($"[Flow] No playable content for level '{levelId}'; staying on the map.");
                ShowCampaignMap();
                return;
            }

            if (!LevelCatalog.TryCreateDefaultBalance(out var balance))
            {
                Debug.LogError("[Flow] Missing default balance asset; refusing to start battle.");
                ShowCampaignMap();
                return;
            }

            if (!_progress.IsUnlocked(levelId))
            {
                Debug.LogWarning($"[Flow] Level '{levelId}' is not unlocked; staying on the map.");
                ShowCampaignMap();
                return;
            }

            _state = AppFlowState.Battle;
            _activeLevelId = levelId;
            _mainMenu.Hide();
            _campaignMap.Hide();
            _resultView.Hide();
            _battleController.BeginBattle(level, LevelCatalog.GetLevelTitle(levelId), balance);
            _battleHud.Show();
        }

        public void ReturnToCampaignMap()
        {
            _battleHud.Hide();
            _battleController.StopBattle();
            ShowCampaignMap();
        }

        /// <summary>Re-enters the level whose result screen is currently visible (retry after defeat).</summary>
        public void RetryCurrentLevel()
        {
            if (!_activeLevelId.IsValid)
            {
                Debug.LogWarning("[Flow] Retry requested without an active level; staying put.");
                return;
            }

            StartLevel(_activeLevelId);
        }

        public void ContinueToNextLevel()
        {
            if (_state == AppFlowState.Result && TryGetNextPlayableNode(out var next))
                StartLevel(next.LevelId);
        }

        private bool TryGetNextPlayableNode(out CampaignNodeDefinition next)
        {
            for (var index = 0; index < _chapter.Nodes.Count - 1; index++)
            {
                if (_chapter.Nodes[index].LevelId != _activeLevelId)
                    continue;

                var candidate = _chapter.Nodes[index + 1];
                if (candidate.IsPlayable && _progress.IsUnlocked(candidate.LevelId))
                {
                    next = candidate;
                    return true;
                }
                break;
            }
            next = null;
            return false;
        }

        private void OnBattleEnded(bool victory, int livesRemaining, int livesMax)
        {
            if (_state != AppFlowState.Battle)
            {
                return;
            }

            var stars = StarRating.Calculate(victory, livesRemaining);
            _progress.RecordResult(_activeLevelId, victory, stars, _chapter);
            RefreshProgressViews();

            _state = AppFlowState.Result;
            _battleHud.Hide();
            var nextName = victory && TryGetNextPlayableNode(out var next) ? next.DisplayName : null;
            _resultView.Show(new BattleResultData(_activeLevelId, victory, livesRemaining, livesMax, stars), nextName);
            _battleController.StopBattle();
        }

        private void StopActiveBattle()
        {
            if (_battleController != null && _battleController.enabled)
            {
                _battleController.StopBattle();
            }
        }
    }
}
