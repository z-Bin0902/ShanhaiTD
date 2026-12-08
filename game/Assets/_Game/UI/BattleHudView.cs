using System;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// Native uGUI implementation of the battle HUD, pre-wave route brief, 4-role tower picker,
    /// built-tower upgrade/rally/sell panel, pre-battle story card, and pause/audio settings modal.
    /// Replaces legacy IMGUI controls on <see cref="FirstBattleController"/> so layout scales cleanly
    /// through <see cref="CanvasScaler"/> and formats strings only when underlying state changes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleHudView : MonoBehaviour, IBattleHudView
    {
        private static readonly Color DeepTealLight = new Color(0.086f, 0.314f, 0.322f, 1f);
        private static readonly Color PanelInk = new Color(0.090f, 0.157f, 0.165f, 0.94f);
        private static readonly Color ModalDim = new Color(0.020f, 0.070f, 0.070f, 0.80f);
        private static readonly Color PaperLightCaption = new Color(0.906f, 0.839f, 0.690f, 0.74f);
        private static readonly Color BrightCinnabar = new Color(0.851f, 0.290f, 0.196f, 1f);
        private static readonly Color BrightGold = new Color(0.949f, 0.757f, 0.306f, 1f);

        private sealed class TowerChoiceSlot
        {
            public TowerArchetype Kind;
            public Button Button;
            public Image Background;
            public RawImage Icon;
            public Text TitleText;
            public Text RoleText;
            public int LastCost = -1;
            public bool LastAffordable = true;
            public bool Initialized;
        }

        private FirstBattleController _controller;
        private RectTransform _root;
        private Rect _appliedSafeArea;

        // Top HUD bar
        private RectTransform _topBar;
        private Text _titleText;
        private Text _subtitleText;
        private Text _goldValueText;
        private Text _livesValueText;
        private Text _waveValueText;
        private Text _waveStateText;
        private Button _waveButton;
        private Image _waveButtonImage;
        private Text _waveButtonLabel;
        private Button _pauseButton;
        private Text _pauseButtonLabel;
        private Button _speed1xButton;
        private Image _speed1xImage;
        private Text _speed1xLabel;
        private Button _speed2xButton;
        private Image _speed2xImage;
        private Text _speed2xLabel;

        // Next-wave route brief
        private RectTransform _waveBriefCard;
        private Text _waveBriefHeaderText;
        private Text _waveBriefRoutesText;

        // Notice toast
        private RectTransform _noticeBanner;
        private Text _noticeText;

        // Empty-site tower picker
        private RectTransform _towerPickerPanel;
        private readonly TowerChoiceSlot[] _pickerSlots = new TowerChoiceSlot[4];

        // Built-tower upgrade / rally / sell panel
        private RectTransform _towerActionPanel;
        private RawImage _selectedTowerPreview;
        private Text _selectedTowerTitleText;
        private Text _selectedTowerStatsText;
        private Button _upgradeButton;
        private Image _upgradeButtonImage;
        private Text _upgradeButtonLabel;
        private Button _rallyButton;
        private Button _sellButton;
        private Text _sellButtonLabel;

        // Pre-battle story modal
        private RectTransform _storyModal;
        private Text _storyTitleText;
        private Text _storyBodyText;
        private Text _storyHintText;

        // Pause & leave-confirm modal
        private RectTransform _pauseModal;
        private RectTransform _pauseSettingsCard;
        private RectTransform _confirmLeaveCard;
        private Text _soundVolumeLabel;
        private Slider _soundVolumeSlider;
        private Text _ambienceVolumeLabel;
        private Slider _ambienceVolumeSlider;
        private Text _reducedMotionLabel;
        private bool _suppressSliderCallbacks;

        // Dirty-check cache to avoid per-frame string allocations
        private string _cachedTitle;
        private bool? _cachedHasBg;
        private int _cachedGold = int.MinValue;
        private int _cachedLives = int.MinValue;
        private int _cachedWave = int.MinValue;
        private int _cachedTotalWaves = int.MinValue;
        private bool? _cachedWaveActive;
        private string _cachedWaveButtonText;
        private bool? _cachedPaused;
        private int _cachedSpeed = int.MinValue;
        private int _cachedBriefWaveIndex = int.MinValue;
        private string _cachedNotice;
        private string _cachedStoryKey;
        private int _cachedActionSite = int.MinValue;
        private TowerArchetype _cachedActionKind;
        private int _cachedActionLevel = int.MinValue;
        private int _cachedActionRefund = int.MinValue;
        private bool? _cachedUpgradeAffordable;
        private int _cachedSoundPct = int.MinValue;
        private int _cachedAmbiencePct = int.MinValue;
        private bool? _cachedReducedMotion;

        public bool IsVisible => _root != null && _root.gameObject.activeSelf;

        public void Build(RectTransform canvasRoot)
        {
            if (canvasRoot == null)
            {
                throw new ArgumentNullException(nameof(canvasRoot));
            }

            _root = ShellUiFactory.CreateRect(canvasRoot, "BattleHudRoot");
            ShellUiFactory.FitToSafeArea(_root);
            _appliedSafeArea = Screen.safeArea;

            BuildTopBar();
            BuildWaveBriefCard();
            BuildNoticeBanner();
            BuildTowerPickerPanel();
            BuildTowerActionPanel();
            BuildStoryModal();
            BuildPauseModal();

            _root.gameObject.SetActive(false);
        }

        public void Bind(FirstBattleController controller)
        {
            _controller = controller;
        }

        public void Show()
        {
            if (_root == null)
            {
                return;
            }

            InvalidateCaches();
            ShellUiFactory.FitToSafeArea(_root);
            _appliedSafeArea = Screen.safeArea;
            _root.gameObject.SetActive(true);
            if (_controller != null)
            {
                Render(_controller.CapturePresentationSnapshot());
            }
        }

        public void Hide()
        {
            if (_root == null)
            {
                return;
            }

            _storyModal.gameObject.SetActive(false);
            _pauseModal.gameObject.SetActive(false);
            _towerPickerPanel.gameObject.SetActive(false);
            _towerActionPanel.gameObject.SetActive(false);
            _waveBriefCard.gameObject.SetActive(false);
            _noticeBanner.gameObject.SetActive(false);
            _root.gameObject.SetActive(false);
        }

        public bool BlocksGuiPoint(Vector2 guiPoint)
        {
            if (!IsVisible)
            {
                return false;
            }

            if (_storyModal.gameObject.activeSelf || _pauseModal.gameObject.activeSelf)
            {
                return true;
            }

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return true;
            }

            var screenPoint = new Vector2(guiPoint.x, Screen.height - guiPoint.y);
            if (RectTransformUtility.RectangleContainsScreenPoint(_topBar, screenPoint))
            {
                return true;
            }

            if (_waveBriefCard.gameObject.activeSelf &&
                RectTransformUtility.RectangleContainsScreenPoint(_waveBriefCard, screenPoint))
            {
                return true;
            }

            if (_towerPickerPanel.gameObject.activeSelf &&
                RectTransformUtility.RectangleContainsScreenPoint(_towerPickerPanel, screenPoint))
            {
                return true;
            }

            if (_towerActionPanel.gameObject.activeSelf &&
                RectTransformUtility.RectangleContainsScreenPoint(_towerActionPanel, screenPoint))
            {
                return true;
            }

            return false;
        }

        private void LateUpdate()
        {
            if (!IsVisible || _controller == null || _controller.Battle == null)
            {
                return;
            }

            if (_appliedSafeArea != Screen.safeArea)
            {
                ShellUiFactory.FitToSafeArea(_root);
                _appliedSafeArea = Screen.safeArea;
            }

            Render(_controller.CapturePresentationSnapshot());
        }

        public void Render(BattlePresentationSnapshot snapshot)
        {
            if (_root == null || _controller == null || _controller.Battle == null || _controller.Level == null)
            {
                return;
            }

            var battle = _controller.Battle;
            var level = _controller.Level;
            var balance = _controller.Balance;
            var showingStory = _controller.IsShowingStory;
            var paused = snapshot.IsPaused;

            SyncTopBar(battle, level, showingStory, paused, snapshot.SpeedMultiplier);
            SyncWaveBrief(battle, level, showingStory, paused);
            SyncNotice();
            SyncTowerPanels(battle, balance, showingStory, paused);
            SyncStoryModal(level, showingStory);
            SyncPauseModal(battle, showingStory, paused);
        }

        private void InvalidateCaches()
        {
            _cachedTitle = null;
            _cachedHasBg = null;
            _cachedGold = int.MinValue;
            _cachedLives = int.MinValue;
            _cachedWave = int.MinValue;
            _cachedTotalWaves = int.MinValue;
            _cachedWaveActive = null;
            _cachedWaveButtonText = null;
            _cachedPaused = null;
            _cachedSpeed = int.MinValue;
            _cachedBriefWaveIndex = int.MinValue;
            _cachedNotice = null;
            _cachedStoryKey = null;
            _cachedActionSite = int.MinValue;
            _cachedActionLevel = int.MinValue;
            _cachedActionRefund = int.MinValue;
            _cachedUpgradeAffordable = null;
            _cachedSoundPct = int.MinValue;
            _cachedAmbiencePct = int.MinValue;
            _cachedReducedMotion = null;
            for (var index = 0; index < _pickerSlots.Length; index++)
            {
                if (_pickerSlots[index] != null)
                {
                    _pickerSlots[index].Initialized = false;
                }
            }
        }

        private void BuildTopBar()
        {
            _topBar = ShellUiFactory.CreateRect(_root, "TopHudBar");
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.offsetMin = new Vector2(18f, -98f);
            _topBar.offsetMax = new Vector2(-18f, -14f);

            var bg = _topBar.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.WhiteSprite;
            bg.color = PanelInk;
            bg.raycastTarget = true;

            var bottomTrim = ShellUiFactory.CreateImage(_topBar, "GoldTrim", ShellUiFactory.WhiteSprite,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.45f));
            bottomTrim.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomTrim.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomTrim.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomTrim.rectTransform.offsetMin = new Vector2(12f, 0f);
            bottomTrim.rectTransform.offsetMax = new Vector2(-12f, 2f);

            _titleText = ShellUiFactory.CreateText(_topBar, "BattleTitleText", string.Empty, 27,
                ShellUiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(_titleText.rectTransform, 18f, 6f, 320f, 38f);

            _subtitleText = ShellUiFactory.CreateText(_topBar, "BattleSubtitleText", string.Empty, 16,
                PaperLightCaption, TextAnchor.MiddleLeft);
            SetTopLeftBox(_subtitleText.rectTransform, 18f, 46f, 320f, 28f);

            // Center stat columns
            var statsRoot = ShellUiFactory.CreateRect(_topBar, "HudStatsContainer");
            statsRoot.anchorMin = new Vector2(0f, 0f);
            statsRoot.anchorMax = new Vector2(1f, 1f);
            statsRoot.offsetMin = new Vector2(348f, 0f);
            statsRoot.offsetMax = new Vector2(-430f, 0f);

            BuildStatColumn(statsRoot, "GoldColumn", 0f, 1f / 3f, "筑塔所需的残卷灵息", out _goldValueText);
            BuildStatColumn(statsRoot, "LivesColumn", 1f / 3f, 2f / 3f, "妖物抵达卷尾时受损", out _livesValueText);
            BuildStatColumn(statsRoot, "WaveColumn", 2f / 3f, 1f, "山路暂得清静", out _waveValueText, out _waveStateText);

            // Right action buttons
            _speed2xButton = ShellUiFactory.CreateButton(_topBar, "Speed2xButton", "2×",
                () => _controller?.SetSpeedMultiplier(2), DeepTealLight, ShellUiFactory.Paper, 19);
            SetRightCenterBox(_speed2xButton.GetComponent<RectTransform>(), 16f, 62f, 52f);
            _speed2xImage = _speed2xButton.GetComponent<Image>();
            _speed2xLabel = _speed2xButton.GetComponentInChildren<Text>(true);

            _speed1xButton = ShellUiFactory.CreateButton(_topBar, "Speed1xButton", "1×",
                () => _controller?.SetSpeedMultiplier(1), BrightGold, ShellUiFactory.Ink, 19);
            SetRightCenterBox(_speed1xButton.GetComponent<RectTransform>(), 86f, 62f, 52f);
            _speed1xImage = _speed1xButton.GetComponent<Image>();
            _speed1xLabel = _speed1xButton.GetComponentInChildren<Text>(true);

            _pauseButton = ShellUiFactory.CreateButton(_topBar, "PauseToggleButton", "暂停",
                () => _controller?.TogglePause(), ShellUiFactory.Paper, ShellUiFactory.Ink, 19);
            SetRightCenterBox(_pauseButton.GetComponent<RectTransform>(), 156f, 92f, 52f);
            _pauseButtonLabel = _pauseButton.GetComponentInChildren<Text>(true);

            _waveButton = ShellUiFactory.CreateButton(_topBar, "WaveActionButton", "开始下一波",
                () => _controller?.TriggerWaveOrEarlyCall(), BrightCinnabar, ShellUiFactory.Paper, 19);
            SetRightCenterBox(_waveButton.GetComponent<RectTransform>(), 256f, 166f, 52f);
            _waveButtonImage = _waveButton.GetComponent<Image>();
            _waveButtonLabel = _waveButton.GetComponentInChildren<Text>(true);
        }

        private static void BuildStatColumn(
            RectTransform parent,
            string name,
            float minX,
            float maxX,
            string defaultCaption,
            out Text valueText,
            out Text captionText)
        {
            var col = ShellUiFactory.CreateRect(parent, name);
            col.anchorMin = new Vector2(minX, 0f);
            col.anchorMax = new Vector2(maxX, 1f);
            col.offsetMin = new Vector2(8f, 6f);
            col.offsetMax = new Vector2(-8f, -6f);

            valueText = ShellUiFactory.CreateText(col, "Value", string.Empty, 22,
                ShellUiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            valueText.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            valueText.rectTransform.anchorMax = new Vector2(1f, 1f);
            valueText.rectTransform.offsetMin = Vector2.zero;
            valueText.rectTransform.offsetMax = Vector2.zero;

            captionText = ShellUiFactory.CreateText(col, "Caption", defaultCaption, 16,
                PaperLightCaption, TextAnchor.MiddleLeft);
            captionText.rectTransform.anchorMin = new Vector2(0f, 0f);
            captionText.rectTransform.anchorMax = new Vector2(1f, 0.44f);
            captionText.rectTransform.offsetMin = Vector2.zero;
            captionText.rectTransform.offsetMax = Vector2.zero;
        }

        private static void BuildStatColumn(
            RectTransform parent,
            string name,
            float minX,
            float maxX,
            string defaultCaption,
            out Text valueText)
        {
            BuildStatColumn(parent, name, minX, maxX, defaultCaption, out valueText, out _);
        }

        private void BuildWaveBriefCard()
        {
            _waveBriefCard = ShellUiFactory.CreateRect(_root, "NextWaveBriefCard");
            _waveBriefCard.anchorMin = new Vector2(0f, 1f);
            _waveBriefCard.anchorMax = new Vector2(0f, 1f);
            _waveBriefCard.pivot = new Vector2(0f, 1f);
            _waveBriefCard.anchoredPosition = new Vector2(18f, -108f);
            _waveBriefCard.sizeDelta = new Vector2(800f, 108f);

            var bg = _waveBriefCard.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.WhiteSprite;
            bg.color = new Color(ShellUiFactory.Paper.r, ShellUiFactory.Paper.g, ShellUiFactory.Paper.b, 0.94f);
            bg.raycastTarget = true;

            var accent = ShellUiFactory.CreateImage(_waveBriefCard, "LeftAccent", ShellUiFactory.WhiteSprite, ShellUiFactory.Cinnabar);
            accent.rectTransform.anchorMin = new Vector2(0f, 0f);
            accent.rectTransform.anchorMax = new Vector2(0f, 1f);
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.offsetMin = Vector2.zero;
            accent.rectTransform.offsetMax = new Vector2(5f, 0f);

            _waveBriefHeaderText = ShellUiFactory.CreateText(_waveBriefCard, "NextWaveHeaderText", string.Empty, 19,
                ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _waveBriefHeaderText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _waveBriefHeaderText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _waveBriefHeaderText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _waveBriefHeaderText.rectTransform.offsetMin = new Vector2(16f, -36f);
            _waveBriefHeaderText.rectTransform.offsetMax = new Vector2(-14f, -4f);

            _waveBriefRoutesText = ShellUiFactory.CreateText(_waveBriefCard, "NextWaveRoutesText", string.Empty, 18,
                ShellUiFactory.MutedInk, TextAnchor.UpperLeft);
            _waveBriefRoutesText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _waveBriefRoutesText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _waveBriefRoutesText.rectTransform.offsetMin = new Vector2(16f, 8f);
            _waveBriefRoutesText.rectTransform.offsetMax = new Vector2(-14f, -40f);
            _waveBriefCard.gameObject.SetActive(false);
        }

        private void BuildNoticeBanner()
        {
            _noticeBanner = ShellUiFactory.CreateRect(_root, "BattleNoticeBanner");
            _noticeBanner.anchorMin = new Vector2(0.5f, 1f);
            _noticeBanner.anchorMax = new Vector2(0.5f, 1f);
            _noticeBanner.pivot = new Vector2(0.5f, 1f);
            _noticeBanner.anchoredPosition = new Vector2(0f, -112f);
            _noticeBanner.sizeDelta = new Vector2(500f, 48f);

            var bg = _noticeBanner.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.WhiteSprite;
            bg.color = PanelInk;
            bg.raycastTarget = false;

            _noticeText = ShellUiFactory.CreateText(_noticeBanner, "BattleNoticeText", string.Empty, 20,
                BrightGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_noticeText.rectTransform);
            _noticeBanner.gameObject.SetActive(false);
        }

        private void BuildTowerPickerPanel()
        {
            _towerPickerPanel = CreateBottomPanel("TowerPickerPanel");

            var header = ShellUiFactory.CreateText(_towerPickerPanel, "PickerTitle", "择塔落印", 23,
                ShellUiFactory.Paper, TextAnchor.UpperLeft, FontStyle.Bold);
            SetTopLeftBox(header.rectTransform, 18f, 16f, 140f, 36f);

            var hint = ShellUiFactory.CreateText(_towerPickerPanel, "PickerHint", "点击塔位可收起\n价格以灵材计", 16,
                PaperLightCaption, TextAnchor.UpperLeft);
            SetTopLeftBox(hint.rectTransform, 18f, 58f, 140f, 64f);

            var kinds = FirstBattleController.AvailableTowerKinds;
            const float startX = 166f;
            const float gap = 10f;
            var availableWidth = 920f - startX - 18f;
            var cardWidth = (availableWidth - gap * 3f) / 4f;

            for (var index = 0; index < kinds.Count && index < _pickerSlots.Length; index++)
            {
                var kind = kinds[index];
                var cardRect = ShellUiFactory.CreateRect(_towerPickerPanel, $"TowerChoice_{kind}");
                SetTopLeftBox(cardRect, startX + index * (cardWidth + gap), 14f, cardWidth, 154f);

                var cardBg = cardRect.gameObject.AddComponent<Image>();
                cardBg.sprite = ShellUiFactory.WhiteSprite;
                cardBg.color = ShellUiFactory.Paper;
                cardBg.raycastTarget = true;

                var button = cardRect.gameObject.AddComponent<Button>();
                button.targetGraphic = cardBg;
                button.transition = Selectable.Transition.None;
                var capturedKind = kind;
                button.onClick.AddListener(() => _controller?.TryBuildAtSelectedSite(capturedKind));

                var iconRect = ShellUiFactory.CreateRect(cardRect, "Icon");
                iconRect.anchorMin = new Vector2(0.5f, 1f);
                iconRect.anchorMax = new Vector2(0.5f, 1f);
                iconRect.pivot = new Vector2(0.5f, 1f);
                iconRect.anchoredPosition = new Vector2(0f, -6f);
                iconRect.sizeDelta = new Vector2(78f, 78f);
                var rawIcon = iconRect.gameObject.AddComponent<RawImage>();
                rawIcon.raycastTarget = false;
                rawIcon.uvRect = PaintedTowerCrew.GetBaseUvRect(kind, 1);

                var titleText = ShellUiFactory.CreateText(cardRect, "Title", string.Empty, 19,
                    ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                titleText.rectTransform.anchorMin = new Vector2(0f, 0f);
                titleText.rectTransform.anchorMax = new Vector2(1f, 0f);
                titleText.rectTransform.pivot = new Vector2(0.5f, 0f);
                titleText.rectTransform.offsetMin = new Vector2(4f, 34f);
                titleText.rectTransform.offsetMax = new Vector2(-4f, 66f);

                var roleText = ShellUiFactory.CreateText(cardRect, "Role", FirstBattleController.DescribeTowerRole(kind), 16,
                    ShellUiFactory.MutedInk, TextAnchor.MiddleCenter);
                roleText.rectTransform.anchorMin = new Vector2(0f, 0f);
                roleText.rectTransform.anchorMax = new Vector2(1f, 0f);
                roleText.rectTransform.pivot = new Vector2(0.5f, 0f);
                roleText.rectTransform.offsetMin = new Vector2(4f, 8f);
                roleText.rectTransform.offsetMax = new Vector2(-4f, 34f);

                _pickerSlots[index] = new TowerChoiceSlot
                {
                    Kind = kind,
                    Button = button,
                    Background = cardBg,
                    Icon = rawIcon,
                    TitleText = titleText,
                    RoleText = roleText
                };
            }

            _towerPickerPanel.gameObject.SetActive(false);
        }

        private void BuildTowerActionPanel()
        {
            _towerActionPanel = CreateBottomPanel("TowerActionPanel");

            var previewRect = ShellUiFactory.CreateRect(_towerActionPanel, "TowerPreviewArt");
            previewRect.anchorMin = new Vector2(0f, 0.5f);
            previewRect.anchorMax = new Vector2(0f, 0.5f);
            previewRect.pivot = new Vector2(0f, 0.5f);
            previewRect.anchoredPosition = new Vector2(16f, 0f);
            previewRect.sizeDelta = new Vector2(84f, 84f);
            _selectedTowerPreview = previewRect.gameObject.AddComponent<RawImage>();
            _selectedTowerPreview.raycastTarget = false;

            _selectedTowerTitleText = ShellUiFactory.CreateText(_towerActionPanel, "SelectedTowerTitleText",
                string.Empty, 23, ShellUiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(_selectedTowerTitleText.rectTransform, 112f, 26f, 200f, 40f);

            _selectedTowerStatsText = ShellUiFactory.CreateText(_towerActionPanel, "SelectedTowerStatsText",
                string.Empty, 17, PaperLightCaption, TextAnchor.MiddleLeft);
            SetTopLeftBox(_selectedTowerStatsText.rectTransform, 112f, 70f, 200f, 40f);

            _upgradeButton = ShellUiFactory.CreateButton(_towerActionPanel, "UpgradeTowerButton", "升级",
                () => _controller?.TryUpgradeSelectedTower(), BrightGold, ShellUiFactory.Ink, 20);
            _upgradeButtonImage = _upgradeButton.GetComponent<Image>();
            _upgradeButtonLabel = _upgradeButton.GetComponentInChildren<Text>(true);

            _rallyButton = ShellUiFactory.CreateButton(_towerActionPanel, "RallyPointButton", "调集结点",
                () => _controller?.BeginRallyPointPickForSelectedSite(), ShellUiFactory.Paper, ShellUiFactory.Ink, 20);

            _sellButton = ShellUiFactory.CreateButton(_towerActionPanel, "SellTowerButton", "出售",
                () => _controller?.SellSelectedTower(), BrightCinnabar, ShellUiFactory.Paper, 20);
            _sellButtonLabel = _sellButton.GetComponentInChildren<Text>(true);

            LayoutTowerActionButtons(false);
            _towerActionPanel.gameObject.SetActive(false);
        }

        private void LayoutTowerActionButtons(bool includeRallyButton)
        {
            const float startX = 320f;
            const float gap = 10f;
            var totalWidth = 920f - startX - 18f;
            var count = includeRallyButton ? 3 : 2;
            var buttonWidth = (totalWidth - gap * (count - 1)) / count;

            var cursor = startX;
            SetTopLeftBox(_upgradeButton.GetComponent<RectTransform>(), cursor, 18f, buttonWidth, 146f);
            cursor += buttonWidth + gap;

            _rallyButton.gameObject.SetActive(includeRallyButton);
            if (includeRallyButton)
            {
                SetTopLeftBox(_rallyButton.GetComponent<RectTransform>(), cursor, 18f, buttonWidth, 146f);
                cursor += buttonWidth + gap;
            }

            SetTopLeftBox(_sellButton.GetComponent<RectTransform>(), cursor, 18f, buttonWidth, 146f);
        }

        private RectTransform CreateBottomPanel(string name)
        {
            var panel = ShellUiFactory.CreateRect(_root, name);
            panel.anchorMin = new Vector2(0.5f, 0f);
            panel.anchorMax = new Vector2(0.5f, 0f);
            panel.pivot = new Vector2(0.5f, 0f);
            panel.anchoredPosition = new Vector2(0f, 18f);
            panel.sizeDelta = new Vector2(920f, 182f);

            var bg = panel.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.WhiteSprite;
            bg.color = PanelInk;
            bg.raycastTarget = true;

            var topTrim = ShellUiFactory.CreateImage(panel, "TopTrim", ShellUiFactory.WhiteSprite,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.45f));
            topTrim.rectTransform.anchorMin = new Vector2(0f, 1f);
            topTrim.rectTransform.anchorMax = new Vector2(1f, 1f);
            topTrim.rectTransform.pivot = new Vector2(0.5f, 1f);
            topTrim.rectTransform.offsetMin = new Vector2(12f, -2f);
            topTrim.rectTransform.offsetMax = new Vector2(-12f, 0f);
            return panel;
        }

        private void BuildStoryModal()
        {
            _storyModal = ShellUiFactory.CreateRect(_root, "StoryModal");
            ShellUiFactory.Stretch(_storyModal);
            var backdrop = _storyModal.gameObject.AddComponent<Image>();
            backdrop.sprite = ShellUiFactory.WhiteSprite;
            backdrop.color = ModalDim;
            backdrop.raycastTarget = true;

            var card = ShellUiFactory.CreateRect(_storyModal, "StoryCard");
            ShellUiFactory.Place(card, Vector2.zero, new Vector2(820f, 436f));
            var cardBg = card.gameObject.AddComponent<Image>();
            cardBg.sprite = ShellUiFactory.WhiteSprite;
            cardBg.color = ShellUiFactory.Paper;
            cardBg.raycastTarget = true;

            var topRule = ShellUiFactory.CreateImage(card, "TopRule", ShellUiFactory.WhiteSprite, ShellUiFactory.Cinnabar);
            SetTopLeftBox(topRule.rectTransform, 26f, 22f, 768f, 3f);

            var bottomRule = ShellUiFactory.CreateImage(card, "BottomRule", ShellUiFactory.WhiteSprite, ShellUiFactory.Gold);
            bottomRule.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomRule.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomRule.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomRule.rectTransform.offsetMin = new Vector2(26f, 22f);
            bottomRule.rectTransform.offsetMax = new Vector2(-26f, 25f);

            var seal = ShellUiFactory.CreateRect(card, "ChapterSeal");
            SetTopLeftBox(seal, 40f, 44f, 82f, 82f);
            var sealBg = seal.gameObject.AddComponent<Image>();
            sealBg.sprite = ShellUiFactory.WhiteSprite;
            sealBg.color = BrightCinnabar;
            sealBg.raycastTarget = false;
            var sealText = ShellUiFactory.CreateText(seal, "SealText", "南\n山", 24,
                ShellUiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(sealText.rectTransform);

            _storyTitleText = ShellUiFactory.CreateText(card, "StoryTitleText", string.Empty, 28,
                ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(_storyTitleText.rectTransform, 144f, 40f, 630f, 48f);

            var chapterSubtitle = ShellUiFactory.CreateText(card, "StoryChapterSubtitle", "第一章 · 青丘失字", 19,
                ShellUiFactory.MutedInk, TextAnchor.MiddleLeft);
            SetTopLeftBox(chapterSubtitle.rectTransform, 144f, 88f, 630f, 34f);

            _storyBodyText = ShellUiFactory.CreateText(card, "StoryBodyText", string.Empty, 25,
                ShellUiFactory.Ink, TextAnchor.MiddleCenter);
            SetTopLeftBox(_storyBodyText.rectTransform, 54f, 138f, 712f, 112f);

            _storyHintText = ShellUiFactory.CreateText(card, "StoryTacticalHintText", string.Empty, 19,
                ShellUiFactory.MutedInk, TextAnchor.MiddleCenter);
            SetTopLeftBox(_storyHintText.rectTransform, 54f, 254f, 712f, 54f);

            var enterButton = ShellUiFactory.CreateButton(card, "StoryEnterButton", "轻触入卷",
                () => _controller?.DismissStory(), BrightCinnabar, ShellUiFactory.Paper, 22);
            var enterRect = enterButton.GetComponent<RectTransform>();
            enterRect.anchorMin = new Vector2(0.5f, 0f);
            enterRect.anchorMax = new Vector2(0.5f, 0f);
            enterRect.pivot = new Vector2(0.5f, 0f);
            enterRect.anchoredPosition = new Vector2(0f, 42f);
            enterRect.sizeDelta = new Vector2(256f, 56f);

            _storyModal.gameObject.SetActive(false);
        }

        private void BuildPauseModal()
        {
            _pauseModal = ShellUiFactory.CreateRect(_root, "PauseModal");
            ShellUiFactory.Stretch(_pauseModal);
            var backdrop = _pauseModal.gameObject.AddComponent<Image>();
            backdrop.sprite = ShellUiFactory.WhiteSprite;
            backdrop.color = ModalDim;
            backdrop.raycastTarget = true;

            _pauseSettingsCard = ShellUiFactory.CreateRect(_pauseModal, "PauseSettingsCard");
            ShellUiFactory.Place(_pauseSettingsCard, Vector2.zero, new Vector2(520f, 396f));
            var settingsBg = _pauseSettingsCard.gameObject.AddComponent<Image>();
            settingsBg.sprite = ShellUiFactory.WhiteSprite;
            settingsBg.color = ShellUiFactory.Paper;
            settingsBg.raycastTarget = true;

            var title = ShellUiFactory.CreateText(_pauseSettingsCard, "PauseHeaderText", "已停笔 · 山间小憩", 29,
                ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetTopLeftBox(title.rectTransform, 20f, 18f, 480f, 44f);

            _soundVolumeLabel = ShellUiFactory.CreateText(_pauseSettingsCard, "SoundVolumeLabel", "战斗音效    100%", 18,
                ShellUiFactory.MutedInk, TextAnchor.MiddleCenter);
            SetTopLeftBox(_soundVolumeLabel.rectTransform, 40f, 74f, 440f, 28f);
            _soundVolumeSlider = CreateVolumeSlider(_pauseSettingsCard, "SoundVolumeSlider", 104f, value =>
            {
                if (_suppressSliderCallbacks) return;
                ExperienceSettings.SoundVolume = value;
            });

            _ambienceVolumeLabel = ShellUiFactory.CreateText(_pauseSettingsCard, "AmbienceVolumeLabel", "山间环境声    100%", 18,
                ShellUiFactory.MutedInk, TextAnchor.MiddleCenter);
            SetTopLeftBox(_ambienceVolumeLabel.rectTransform, 40f, 136f, 440f, 28f);
            _ambienceVolumeSlider = CreateVolumeSlider(_pauseSettingsCard, "AmbienceVolumeSlider", 166f, value =>
            {
                if (_suppressSliderCallbacks) return;
                ExperienceSettings.AmbienceVolume = value;
            });

            var motionButton = ShellUiFactory.CreateButton(_pauseSettingsCard, "ReducedMotionButton",
                "精简装饰动效：关",
                () =>
                {
                    ExperienceSettings.ReducedMotion = !ExperienceSettings.ReducedMotion;
                    ExperienceSettings.Save();
                    SyncAudioSettingsControls();
                },
                DeepTealLight, ShellUiFactory.Paper, 18);
            SetTopLeftBox(motionButton.GetComponent<RectTransform>(), 40f, 204f, 440f, 40f);
            _reducedMotionLabel = motionButton.GetComponentInChildren<Text>(true);

            var leaveButton = ShellUiFactory.CreateButton(_pauseSettingsCard, "PauseLeaveButton", "返回南山",
                () => _controller?.RequestLeaveConfirmation(), BrightGold, ShellUiFactory.Ink, 20);
            SetTopLeftBox(leaveButton.GetComponent<RectTransform>(), 40f, 258f, 440f, 52f);

            var resumeButton = ShellUiFactory.CreateButton(_pauseSettingsCard, "PauseResumeButton", "续笔",
                () => _controller?.SetPaused(false), ShellUiFactory.PaperShadow, ShellUiFactory.Ink, 21);
            SetTopLeftBox(resumeButton.GetComponent<RectTransform>(), 40f, 322f, 440f, 54f);

            // Leave confirmation card
            _confirmLeaveCard = ShellUiFactory.CreateRect(_pauseModal, "ConfirmLeaveCard");
            ShellUiFactory.Place(_confirmLeaveCard, Vector2.zero, new Vector2(620f, 246f));
            var confirmBg = _confirmLeaveCard.gameObject.AddComponent<Image>();
            confirmBg.sprite = ShellUiFactory.WhiteSprite;
            confirmBg.color = ShellUiFactory.Paper;
            confirmBg.raycastTarget = true;

            var confirmText = ShellUiFactory.CreateText(_confirmLeaveCard, "ConfirmPromptText",
                "返回南山将放弃本局进度。", 28, ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetTopLeftBox(confirmText.rectTransform, 36f, 38f, 548f, 68f);

            var stayButton = ShellUiFactory.CreateButton(_confirmLeaveCard, "StayInBattleButton", "留在本局",
                () => _controller?.CancelLeaveConfirmation(), ShellUiFactory.PaperShadow, ShellUiFactory.Ink, 20);
            SetTopLeftBox(stayButton.GetComponent<RectTransform>(), 48f, 152f, 252f, 58f);

            var abandonButton = ShellUiFactory.CreateButton(_confirmLeaveCard, "AbandonBattleButton", "放弃并返回",
                () => _controller?.ConfirmLeaveToCampaign(), BrightCinnabar, ShellUiFactory.Paper, 20);
            SetTopLeftBox(abandonButton.GetComponent<RectTransform>(), 320f, 152f, 252f, 58f);

            _confirmLeaveCard.gameObject.SetActive(false);
            _pauseModal.gameObject.SetActive(false);
        }

        private static Slider CreateVolumeSlider(
            RectTransform parent,
            string name,
            float topY,
            Action<float> onValueChanged)
        {
            var sliderRect = ShellUiFactory.CreateRect(parent, name);
            SetTopLeftBox(sliderRect, 40f, topY, 440f, 24f);

            var track = ShellUiFactory.CreateImage(sliderRect, "Background", ShellUiFactory.WhiteSprite,
                ShellUiFactory.PaperShadow);
            track.rectTransform.anchorMin = new Vector2(0f, 0.32f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.68f);
            track.rectTransform.offsetMin = Vector2.zero;
            track.rectTransform.offsetMax = Vector2.zero;

            var fillArea = ShellUiFactory.CreateRect(sliderRect, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.32f);
            fillArea.anchorMax = new Vector2(1f, 0.68f);
            fillArea.offsetMin = Vector2.zero;
            fillArea.offsetMax = Vector2.zero;

            var fill = ShellUiFactory.CreateImage(fillArea, "Fill", ShellUiFactory.WhiteSprite, DeepTealLight);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            var handleSlideArea = ShellUiFactory.CreateRect(sliderRect, "Handle Slide Area");
            ShellUiFactory.Stretch(handleSlideArea);
            var handle = ShellUiFactory.CreateImage(handleSlideArea, "Handle", ShellUiFactory.CircleSprite,
                BrightCinnabar);
            handle.rectTransform.sizeDelta = new Vector2(22f, 22f);
            handle.raycastTarget = true;

            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            if (onValueChanged != null)
            {
                slider.onValueChanged.AddListener(v => onValueChanged(v));
            }

            return slider;
        }

        private void SyncTopBar(
            PrototypeBattle battle,
            PrototypeLevelDefinition level,
            bool showingStory,
            bool paused,
            int speedMultiplier)
        {
            var title = _controller.LevelTitle;
            if (!string.Equals(_cachedTitle, title, StringComparison.Ordinal))
            {
                _cachedTitle = title;
                _titleText.text = title;
            }

            var hasBg = _controller.HasBackgroundArt;
            if (_cachedHasBg != hasBg)
            {
                _cachedHasBg = hasBg;
                _subtitleText.text = hasBg ? $"山海守卷 · v{Application.version}" : "玩法草图 · 美术待制作";
            }

            if (_cachedGold != battle.Gold)
            {
                _cachedGold = battle.Gold;
                _goldValueText.text = $"灵材  {battle.Gold}";
            }

            if (_cachedLives != battle.Lives)
            {
                _cachedLives = battle.Lives;
                _livesValueText.text = $"卷面完整度  {battle.Lives}";
            }

            if (_cachedWave != battle.CurrentWaveNumber || _cachedTotalWaves != battle.TotalWaves ||
                _cachedWaveActive != battle.IsWaveActive)
            {
                _cachedWave = battle.CurrentWaveNumber;
                _cachedTotalWaves = battle.TotalWaves;
                _cachedWaveActive = battle.IsWaveActive;
                _waveValueText.text = $"波次  {battle.CurrentWaveNumber} / {battle.TotalWaves}";
                _waveStateText.text = battle.IsWaveActive && battle.CurrentWaveNumber > 0
                    ? level.Waves[battle.CurrentWaveNumber - 1].DisplayName
                    : "山路暂得清静";
            }

            var canStart = !showingStory && !paused && battle.CanStartWave &&
                battle.Outcome == PrototypeBattleOutcome.InProgress;
            var canCallEarly = !showingStory && !paused && battle.CanCallWaveEarly;
            var waveLabel = canCallEarly ? "击鼓催阵" :
                battle.IsWaveActive ? "妖潮行进" :
                (battle.CurrentWaveNumber >= battle.TotalWaves ? "末波已出" : "开始下一波");
            if (!string.Equals(_cachedWaveButtonText, waveLabel, StringComparison.Ordinal))
            {
                _cachedWaveButtonText = waveLabel;
                _waveButtonLabel.text = waveLabel;
            }

            var waveEnabled = canStart || canCallEarly;
            _waveButton.interactable = waveEnabled;
            _waveButtonImage.color = !waveEnabled
                ? DeepTealLight
                : (canCallEarly ? BrightGold : BrightCinnabar);
            _waveButtonLabel.color = canCallEarly && waveEnabled ? ShellUiFactory.Ink : ShellUiFactory.Paper;

            _pauseButton.interactable = !showingStory;
            if (_cachedPaused != paused)
            {
                _cachedPaused = paused;
                _pauseButtonLabel.text = paused ? "续笔" : "暂停";
            }

            _speed1xButton.interactable = !showingStory;
            _speed2xButton.interactable = !showingStory;
            if (_cachedSpeed != speedMultiplier)
            {
                _cachedSpeed = speedMultiplier;
                var isOneX = speedMultiplier != 2;
                _speed1xImage.color = isOneX ? BrightGold : DeepTealLight;
                _speed1xLabel.color = isOneX ? ShellUiFactory.Ink : ShellUiFactory.Paper;
                _speed2xImage.color = !isOneX ? BrightGold : DeepTealLight;
                _speed2xLabel.color = !isOneX ? ShellUiFactory.Ink : ShellUiFactory.Paper;
            }
        }

        private void SyncWaveBrief(
            PrototypeBattle battle,
            PrototypeLevelDefinition level,
            bool showingStory,
            bool paused)
        {
            var shouldShow = !showingStory && !paused && _controller.SelectedSiteIndex < 0 && battle.CanStartWave;
            if (_waveBriefCard.gameObject.activeSelf != shouldShow)
            {
                _waveBriefCard.gameObject.SetActive(shouldShow);
            }

            if (!shouldShow)
            {
                return;
            }

            var waveIndex = battle.CurrentWaveNumber;
            if (_cachedBriefWaveIndex != waveIndex)
            {
                _cachedBriefWaveIndex = waveIndex;
                var height = 46f + 28f * level.Paths.Count;
                _waveBriefCard.sizeDelta = new Vector2(800f, height);
                _waveBriefHeaderText.text = $"下一波 · {level.Waves[waveIndex].DisplayName}    布阵后开波";
                _waveBriefRoutesText.text = _controller.GetWaveBrief(waveIndex);
            }
        }

        private void SyncNotice()
        {
            var notice = _controller.ActiveNotice;
            var hasNotice = !string.IsNullOrEmpty(notice);
            if (_noticeBanner.gameObject.activeSelf != hasNotice)
            {
                _noticeBanner.gameObject.SetActive(hasNotice);
            }

            if (hasNotice && !string.Equals(_cachedNotice, notice, StringComparison.Ordinal))
            {
                _cachedNotice = notice;
                _noticeText.text = notice;
            }
        }

        private void SyncTowerPanels(
            PrototypeBattle battle,
            BalanceTable balance,
            bool showingStory,
            bool paused)
        {
            var selectedSite = _controller.SelectedSiteIndex;
            if (showingStory || paused || selectedSite < 0)
            {
                if (_towerPickerPanel.gameObject.activeSelf) _towerPickerPanel.gameObject.SetActive(false);
                if (_towerActionPanel.gameObject.activeSelf) _towerActionPanel.gameObject.SetActive(false);
                return;
            }

            if (_controller.TryGetSelectedTower(out var selectedTower))
            {
                if (_towerPickerPanel.gameObject.activeSelf) _towerPickerPanel.gameObject.SetActive(false);
                if (!_towerActionPanel.gameObject.activeSelf) _towerActionPanel.gameObject.SetActive(true);
                SyncSelectedTowerPanel(battle, balance, selectedTower);
                return;
            }

            if (_towerActionPanel.gameObject.activeSelf) _towerActionPanel.gameObject.SetActive(false);
            if (!_towerPickerPanel.gameObject.activeSelf) _towerPickerPanel.gameObject.SetActive(true);
            SyncTowerPickerCards(battle, balance);
        }

        private void SyncTowerPickerCards(PrototypeBattle battle, BalanceTable balance)
        {
            var atlas = _controller.TowerBaseAtlas;
            for (var index = 0; index < _pickerSlots.Length; index++)
            {
                var slot = _pickerSlots[index];
                if (slot == null)
                {
                    continue;
                }

                var def = balance.GetTowerDefinition(slot.Kind);
                var affordable = battle.Gold >= def.Cost;
                if (slot.Icon.texture != atlas)
                {
                    slot.Icon.texture = atlas;
                    slot.Icon.enabled = atlas != null;
                }

                if (!slot.Initialized || slot.LastCost != def.Cost)
                {
                    slot.LastCost = def.Cost;
                    slot.TitleText.text = $"{def.DisplayName} · {def.Cost}";
                }

                if (!slot.Initialized || slot.LastAffordable != affordable)
                {
                    slot.LastAffordable = affordable;
                    slot.Initialized = true;
                    slot.Button.interactable = affordable;
                    slot.Background.color = affordable ? ShellUiFactory.Paper : DeepTealLight;
                    slot.TitleText.color = affordable ? ShellUiFactory.Ink : ShellUiFactory.Paper;
                    slot.RoleText.color = affordable ? ShellUiFactory.MutedInk : PaperLightCaption;
                    slot.Icon.color = affordable ? Color.white : new Color(0.62f, 0.65f, 0.65f, 0.88f);
                }
            }
        }

        private void SyncSelectedTowerPanel(
            PrototypeBattle battle,
            BalanceTable balance,
            PrototypeTowerState tower)
        {
            var def = balance.GetTowerDefinition(tower.Kind);
            var stats = balance.GetTowerStats(tower.Kind, tower.Level);
            var maxed = tower.Level >= PrototypeBattle.MaxTowerLevel;
            var previewLevel = maxed ? tower.Level : tower.Level + 1;
            var atlas = _controller.TowerBaseAtlas;
            if (_selectedTowerPreview.texture != atlas)
            {
                _selectedTowerPreview.texture = atlas;
                _selectedTowerPreview.enabled = atlas != null;
            }

            var upgradeAffordable = !maxed && battle.Gold >= stats.UpgradeCost;
            var refund = (int)Math.Floor((tower.TotalInvested * Math.Round(balance.SellRefundRatio, 4)) + 1e-9d);
            var towerChanged = _cachedActionSite != tower.SiteIndex ||
                               _cachedActionKind != tower.Kind ||
                               _cachedActionLevel != tower.Level;

            if (towerChanged)
            {
                _cachedActionSite = tower.SiteIndex;
                _cachedActionKind = tower.Kind;
                _cachedActionLevel = tower.Level;
                _selectedTowerPreview.uvRect = PaintedTowerCrew.GetBaseUvRect(tower.Kind, previewLevel);
                _selectedTowerTitleText.text =
                    $"{def.DisplayName} · {FirstBattleController.FormatTierNumeral(tower.Level)}";
                _selectedTowerStatsText.text =
                    $"伤害 {stats.Damage} · 射程 {Mathf.RoundToInt(stats.Range * 100f)}%";
                _upgradeButtonLabel.text = maxed ? "已至圆满" : $"升级 · {stats.UpgradeCost}";
                LayoutTowerActionButtons(tower.Kind == TowerArchetype.SheBing);
            }

            if (towerChanged || _cachedUpgradeAffordable != upgradeAffordable)
            {
                _cachedUpgradeAffordable = upgradeAffordable;
                _upgradeButton.interactable = upgradeAffordable;
                _upgradeButtonImage.color = maxed || !upgradeAffordable ? DeepTealLight : BrightGold;
                _upgradeButtonLabel.color = maxed || !upgradeAffordable ? ShellUiFactory.Paper : ShellUiFactory.Ink;
            }

            if (towerChanged || _cachedActionRefund != refund)
            {
                _cachedActionRefund = refund;
                _sellButtonLabel.text = $"出售 · 返还 {refund}";
            }
        }

        private void SyncStoryModal(PrototypeLevelDefinition level, bool showingStory)
        {
            if (_storyModal.gameObject.activeSelf != showingStory)
            {
                _storyModal.gameObject.SetActive(showingStory);
            }

            if (!showingStory)
            {
                return;
            }

            var storyKey = level.Id.Value + "|" + _controller.LevelTitle;
            if (!string.Equals(_cachedStoryKey, storyKey, StringComparison.Ordinal))
            {
                _cachedStoryKey = storyKey;
                _storyTitleText.text = _controller.LevelTitle;
                var charsPerLine = ChineseTextLayout.CharsPerLine(712f, 25);
                _storyBodyText.text = ChineseTextLayout.WrapLines(level.StoryLine, charsPerLine);
                _storyHintText.text = level.TacticalHint;
            }
        }

        private void SyncPauseModal(PrototypeBattle battle, bool showingStory, bool paused)
        {
            var shouldShow = paused && !showingStory && battle.Outcome == PrototypeBattleOutcome.InProgress;
            if (_pauseModal.gameObject.activeSelf != shouldShow)
            {
                _pauseModal.gameObject.SetActive(shouldShow);
            }

            if (!shouldShow)
            {
                return;
            }

            var confirmingLeave = _controller.IsConfirmingLeave;
            if (_pauseSettingsCard.gameObject.activeSelf == confirmingLeave)
            {
                _pauseSettingsCard.gameObject.SetActive(!confirmingLeave);
            }

            if (_confirmLeaveCard.gameObject.activeSelf != confirmingLeave)
            {
                _confirmLeaveCard.gameObject.SetActive(confirmingLeave);
            }

            if (!confirmingLeave)
            {
                SyncAudioSettingsControls();
            }
        }

        private void SyncAudioSettingsControls()
        {
            var soundPct = Mathf.RoundToInt(ExperienceSettings.SoundVolume * 100f);
            if (_cachedSoundPct != soundPct)
            {
                _cachedSoundPct = soundPct;
                _soundVolumeLabel.text = $"战斗音效    {soundPct}%";
            }

            var ambiencePct = Mathf.RoundToInt(ExperienceSettings.AmbienceVolume * 100f);
            if (_cachedAmbiencePct != ambiencePct)
            {
                _cachedAmbiencePct = ambiencePct;
                _ambienceVolumeLabel.text = $"山间环境声    {ambiencePct}%";
            }

            _suppressSliderCallbacks = true;
            if (!Mathf.Approximately(_soundVolumeSlider.value, ExperienceSettings.SoundVolume))
            {
                _soundVolumeSlider.value = ExperienceSettings.SoundVolume;
            }

            if (!Mathf.Approximately(_ambienceVolumeSlider.value, ExperienceSettings.AmbienceVolume))
            {
                _ambienceVolumeSlider.value = ExperienceSettings.AmbienceVolume;
            }
            _suppressSliderCallbacks = false;

            var reducedMotion = ExperienceSettings.ReducedMotion;
            if (_cachedReducedMotion != reducedMotion)
            {
                _cachedReducedMotion = reducedMotion;
                _reducedMotionLabel.text = reducedMotion ? "精简装饰动效：开" : "精简装饰动效：关";
            }
        }

        private static void SetTopLeftBox(RectTransform rect, float x, float topY, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -topY);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetRightCenterBox(RectTransform rect, float rightInset, float width, float height)
        {
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-rightInset, 0f);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
