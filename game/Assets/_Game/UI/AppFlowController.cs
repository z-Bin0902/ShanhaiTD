using System.Linq;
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
    /// requests; this controller performs page switches, owns the reusable battle, uGUI
    /// battlefield viewport, HUD and result controllers, and holds session campaign progress.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AppFlowController : MonoBehaviour
    {
        private readonly CampaignProgress _progress = new CampaignProgress();

        private AppFlowState _state;
        private MainMenuView _mainMenu;
        private CampaignMapView _campaignMap;
        private FirstBattleController _battleController;
        private BattlefieldCanvasView _battlefieldView;
        private BattleHudView _battleHud;
        private BattleResultView _resultView;
        private ContentId _activeLevelId;
        private BattleChallengeMode _activeChallengeMode = BattleChallengeMode.Standard;
        private CampaignChapterDefinition _chapter;

        public AppFlowState State => _state;

        public CampaignProgress Progress => _progress;

        public BattlefieldCanvasView BattlefieldView => _battlefieldView;

        public IBattleHudView BattleHud => _battleHud;

        public BattleChallengeMode ActiveChallengeMode => _activeChallengeMode;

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

            if (_chapter.Nodes.Count > 0)
            {
                _progress.Unlock(_chapter.Nodes[0].LevelId);
            }

            _progress.Changed += RefreshProgressViews;

            var battleHost = new GameObject("FirstBattleController", typeof(FirstBattleController));
            battleHost.transform.SetParent(transform, false);
            _battleController = battleHost.GetComponent<FirstBattleController>();
            _battleController.ReturnToCampaignRequested += ReturnToCampaignMap;
            _battleController.BattleEnded += OnBattleEnded;
            _battleController.enabled = false;

            // Build battlefield viewport FIRST (sibling 0) and BattleHudView SECOND (sibling 1)
            // inside Shell Canvas so HUD controls are guaranteed to composite and raycast above the map.
            _battlefieldView = new GameObject("BattlefieldCanvasView", typeof(BattlefieldCanvasView))
                .GetComponent<BattlefieldCanvasView>();
            _battlefieldView.transform.SetParent(transform, false);
            _battlefieldView.Build(shellRoot);
            _battlefieldView.Bind(_battleController);

            _battleHud = new GameObject("BattleHudView", typeof(BattleHudView)).GetComponent<BattleHudView>();
            _battleHud.transform.SetParent(transform, false);
            _battleHud.Build(shellRoot);
            _battleHud.Bind(_battleController);
            _battleController.AttachExternalHud(_battleHud.BlocksGuiPoint);

            _mainMenu = new GameObject("MainMenuView", typeof(MainMenuView)).GetComponent<MainMenuView>();
            _mainMenu.transform.SetParent(transform, false);
            _mainMenu.Build(shellRoot);
            _mainMenu.StartGameRequested += ShowCampaignMap;
            _mainMenu.ResetSaveRequested += ResetCampaignProgress;

            _campaignMap = new GameObject("CampaignMapView", typeof(CampaignMapView)).GetComponent<CampaignMapView>();
            _campaignMap.transform.SetParent(transform, false);
            _campaignMap.Build(shellRoot, _chapter);
            _campaignMap.LevelModeSelected += StartLevel;
            _campaignMap.LevelSelected += id => StartLevel(id, BattleChallengeMode.Standard);
            _campaignMap.BackRequested += ShowMainMenu;
            _campaignMap.RefreshProgress(_progress);

            _resultView = new GameObject("BattleResultView", typeof(BattleResultView)).GetComponent<BattleResultView>();
            _resultView.transform.SetParent(transform, false);
            _resultView.Build(shellRoot);
            _resultView.RetryRequested += RetryCurrentLevel;
            _resultView.ContinueRequested += ContinueToNextLevel;
            _resultView.BackRequested += ReturnToCampaignMap;

            ShowMainMenu();
        }

        private void OnDestroy()
        {
            _progress.Changed -= RefreshProgressViews;
        }

        /// <summary>Refreshes owned views after loading or recording campaign progress.</summary>
        public void RefreshProgressViews()
        {
            _mainMenu.SetScrollCount(CampaignProgressStore.CalculateTotalStars(_progress, _chapter));
            _campaignMap.RefreshProgress(_progress);
        }

        public void ResetCampaignProgress()
        {
            _progress.ResetAllProgress(_chapter);
            RefreshProgressViews();
        }

        public void ShowMainMenu()
        {
            _state = AppFlowState.MainMenu;
            RefreshProgressViews();
            _battleHud.Hide();
            _battlefieldView.Hide();
            _mainMenu.Show();
            _campaignMap.Hide();
            _resultView.Hide();
            StopActiveBattle();
        }

        public void ShowCampaignMap()
        {
            _state = AppFlowState.CampaignMap;
            _battleHud.Hide();
            _battlefieldView.Hide();
            _mainMenu.Hide();
            _campaignMap.Show();
            RefreshProgressViews();
            _resultView.Hide();
            StopActiveBattle();
        }

        public void StartLevel(ContentId levelId) =>
            StartLevel(levelId, BattleChallengeMode.Standard);

        public void StartLevel(ContentId levelId, BattleChallengeMode challengeMode)
        {
            if (!LevelCatalog.TryCreateLevel(levelId, out var baseLevel))
            {
                Debug.LogWarning($"[Flow] No playable content for level '{levelId}'; staying on the map.");
                ShowCampaignMap();
                return;
            }

            if (!LevelCatalog.TryCreateDefaultBalance(out var baseBalance))
            {
                Debug.LogError("[Flow] Missing default balance asset; refusing to start battle.");
                ShowCampaignMap();
                return;
            }

            if (!_progress.IsChallengeUnlocked(levelId, challengeMode))
            {
                Debug.LogWarning($"[Flow] Level '{levelId}' ({challengeMode}) is not unlocked; staying on the map.");
                ShowCampaignMap();
                return;
            }

            ScrollTalentCatalog.ApplyTalents(
                _progress,
                baseLevel,
                baseBalance,
                out var talentedLevel,
                out var talentedBalance);

            BattleChallengeCatalog.ApplyMode(
                challengeMode,
                talentedLevel,
                talentedBalance,
                out var effectiveLevel,
                out var effectiveBalance);

            var levelTitle = LevelCatalog.GetLevelTitle(levelId);
            if (challengeMode != BattleChallengeMode.Standard)
            {
                levelTitle = $"{levelTitle} · {BattleChallengeCatalog.GetModeDisplayName(challengeMode)}";
            }

            _state = AppFlowState.Battle;
            _activeLevelId = levelId;
            _activeChallengeMode = challengeMode;
            _mainMenu.Hide();
            _campaignMap.Hide();
            _resultView.Hide();
            _battleController.BeginBattle(effectiveLevel, levelTitle, effectiveBalance);
            _battlefieldView.Show();
            _battlefieldView.Root.SetSiblingIndex(0);
            _battleHud.Root.SetSiblingIndex(1);
            _battleHud.Show();
        }

        public void ReturnToCampaignMap()
        {
            RecordSlainBeastsFromActiveBattle(notify: true);
            _battleHud.Hide();
            _battlefieldView.Hide();
            _battleController.StopBattle();
            ShowCampaignMap();
        }

        /// <summary>Re-enters the level and challenge mode whose result screen is currently visible.</summary>
        public void RetryCurrentLevel()
        {
            if (!_activeLevelId.IsValid)
            {
                Debug.LogWarning("[Flow] Retry requested without an active level; staying put.");
                return;
            }

            StartLevel(_activeLevelId, _activeChallengeMode);
        }

        public void ContinueToNextLevel()
        {
            if (_state == AppFlowState.Result && TryGetNextPlayableNode(out var next))
            {
                StartLevel(next.LevelId, BattleChallengeMode.Standard);
            }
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

            RecordSlainBeastsFromActiveBattle(notify: false);
            var stars = _activeChallengeMode == BattleChallengeMode.Standard
                ? StarRating.Calculate(victory, livesRemaining)
                : (victory ? 3 : 0);
            _progress.RecordChallengeResult(_activeLevelId, _activeChallengeMode, victory, stars, _chapter);
            RefreshProgressViews();

            _state = AppFlowState.Result;
            _battleHud.Hide();
            _battlefieldView.Hide();
            var nextName = victory && _activeChallengeMode == BattleChallengeMode.Standard && TryGetNextPlayableNode(out var next)
                ? next.DisplayName
                : null;
            _resultView.Show(new BattleResultData(_activeLevelId, victory, livesRemaining, livesMax, stars,
                _activeChallengeMode, _battleController.Battle?.BossEscaped == true), nextName);
            _battleController.StopBattle();
        }

        private void RecordSlainBeastsFromActiveBattle(bool notify)
        {
            var activeBattle = _battleController != null ? _battleController.Battle : null;
            if (activeBattle == null)
            {
                return;
            }

            _progress.RecordNamedEnemies(activeBattle.Enemies
                .Where(enemy => !enemy.IsAlive && enemy.Health == 0)
                .Select(enemy => enemy.Kind), notify);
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
