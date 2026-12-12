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
    /// Mounted on <c>Shell Canvas</c> above <see cref="BattlefieldCanvasView"/>.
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

        private sealed class ActiveSkillSlot
        {
            public PrototypeActiveSkillKind Kind;
            public RectTransform Root;
            public Button Button;
            public Image CardBackground;
            public Image SealDisc;
            public Image ArmedGlow;
            public RectTransform CooldownVeil;
            public Text CooldownText;
            public int CachedDisplaySeconds = int.MinValue;
            public bool? CachedReady;
            public bool? CachedArmed;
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
        private UiStatFeedback _goldStatFeedback;
        private UiStatFeedback _livesStatFeedback;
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

        // Top-center Finale Boss health banner (讹火九尾)
        private RectTransform _bossBanner;
        private RawImage _bossPortrait;
        private Text _bossTitleText;
        private Text _bossPhaseTagText;
        private Image _bossPhaseTagBg;
        private RectTransform _bossHpFill;
        private Image _bossHpFillImage;
        private Text _bossHpValueText;

        // Pause tactical guide card
        private RectTransform _pauseGuideCard;
        private bool _showingPauseGuide;
        private int _pauseGuideTabIndex;
        private readonly Image[] _pauseGuideTabBgs = new Image[3];
        private Text _pauseGuideHeadingText;
        private Text _pauseGuideBodyText;

        // Next-wave route brief
        private RectTransform _waveBriefCard;
        private Text _waveBriefHeaderText;
        private Text _waveBriefRoutesText;

        // Notice toast
        private RectTransform _noticeBanner;
        private Text _noticeText;

        // Bottom-right active tactical scroll seals
        private RectTransform _skillDock;
        private readonly ActiveSkillSlot[] _skillSlots = new ActiveSkillSlot[2];

        // Empty-site tower picker
        private RectTransform _towerPickerPanel;
        private readonly TowerChoiceSlot[] _pickerSlots = new TowerChoiceSlot[4];

        private sealed class SpecializationChoiceCard
        {
            public TowerSpecializationBranch Branch;
            public RectTransform Root;
            public Button Button;
            public Image Background;
            public Image BadgeBg;
            public Text BadgeText;
            public RawImage Icon;
            public Text TitleCostText;
            public Text RoleTagText;
            public Text SkillDescText;
            public bool? CachedAffordable;
        }

        // Built-tower upgrade / Lv.3 A-B specialization / Lv.4 skill cooldown / rally / sell panel
        private RectTransform _towerActionPanel;
        private RawImage _selectedTowerPreview;
        private Text _selectedTowerTitleText;
        private Text _selectedTowerStatsText;
        private Button _upgradeButton;
        private Image _upgradeButtonImage;
        private Text _upgradeButtonLabel;
        private readonly SpecializationChoiceCard[] _specCards = new SpecializationChoiceCard[2];
        private RectTransform _masterSkillStatusCard;
        private Text _masterSkillTitleText;
        private Text _masterSkillSummaryText;
        private Text _masterSkillCooldownText;
        private RectTransform _masterSkillBarFill;
        private Image _masterSkillBarFillImage;
        private Button _rallyButton;
        private Button _sellButton;
        private Text _sellButtonLabel;

        // Live individual unit inspector panel (tapped enemy or road guard)
        private RectTransform _unitInspectorPanel;
        private RawImage _unitInspectorPortrait;
        private Text _unitInspectorTitleText;
        private Text _unitInspectorRoleBadgeText;
        private Image _unitInspectorRoleBadgeBg;
        private RectTransform _unitInspectorHpFill;
        private Image _unitInspectorHpFillImage;
        private Text _unitInspectorHpValueText;
        private Text _unitInspectorAttributesText;
        private Text _unitInspectorStatusTipText;
        private Button _unitLocateBarracksButton;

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
        private string _cachedSubtitleKey;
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
        private TowerSpecializationBranch _cachedActionSpec = TowerSpecializationBranch.None;
        private int _cachedActionRefund = int.MinValue;
        private int _cachedSkillQuarterSecs = int.MinValue;
        private bool? _cachedUpgradeAffordable;
        private int _cachedSoundPct = int.MinValue;
        private int _cachedAmbiencePct = int.MinValue;
        private bool? _cachedReducedMotion;

        public RectTransform Root => _root;

        public bool IsVisible => _root != null && _root.gameObject.activeSelf;

        /// <summary>True when the active build/action/unit panel docks below TopHudBar to avoid occluding southern sites or units.</summary>
        public bool IsContextualPanelDockedAtTop { get; private set; }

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
            BuildBossBanner();
            BuildWaveBriefCard();
            BuildNoticeBanner();
            BuildActiveSkillDock();
            BuildTowerPickerPanel();
            BuildTowerActionPanel();
            BuildUnitInspectorPanel();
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
            _showingPauseGuide = false;
            if (_bossBanner != null) _bossBanner.gameObject.SetActive(false);
            _skillDock.gameObject.SetActive(false);
            _towerPickerPanel.gameObject.SetActive(false);
            _towerActionPanel.gameObject.SetActive(false);
            if (_unitInspectorPanel != null) _unitInspectorPanel.gameObject.SetActive(false);
            _waveBriefCard.gameObject.SetActive(false);
            _noticeBanner.gameObject.SetActive(false);
            _root.gameObject.SetActive(false);

            // The HUD survives between battles. Hidden RawImages still retain their atlases.
            _bossPortrait.texture = null;
            _unitInspectorPortrait.texture = null;
            _selectedTowerPreview.texture = null;
            foreach (var slot in _pickerSlots) slot.Icon.texture = null;
            foreach (var card in _specCards) card.Icon.texture = null;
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

            if (_unitInspectorPanel != null && _unitInspectorPanel.gameObject.activeSelf &&
                RectTransformUtility.RectangleContainsScreenPoint(_unitInspectorPanel, screenPoint))
            {
                return true;
            }

            if (_skillDock.gameObject.activeSelf &&
                RectTransformUtility.RectangleContainsScreenPoint(_skillDock, screenPoint))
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
            SyncActiveSkills(battle, showingStory, paused, snapshot.SpeedMultiplier);
            SyncTowerPanels(battle, balance, showingStory, paused);
            SyncUnitInspectorPanel(battle, balance, showingStory, paused);
            SyncBossBanner(battle, showingStory, paused);
            SyncStoryModal(level, showingStory);
            SyncPauseModal(battle, showingStory, paused);
        }

        private void InvalidateCaches()
        {
            _cachedTitle = null;
            _cachedSubtitleKey = null;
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

            for (var index = 0; index < _skillSlots.Length; index++)
            {
                if (_skillSlots[index] != null)
                {
                    _skillSlots[index].CachedDisplaySeconds = int.MinValue;
                    _skillSlots[index].CachedReady = null;
                    _skillSlots[index].CachedArmed = null;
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

            var statsRoot = ShellUiFactory.CreateRect(_topBar, "HudStatsContainer");
            statsRoot.anchorMin = new Vector2(0f, 0f);
            statsRoot.anchorMax = new Vector2(1f, 1f);
            statsRoot.offsetMin = new Vector2(348f, 0f);
            statsRoot.offsetMax = new Vector2(-430f, 0f);

            BuildStatColumn(statsRoot, "GoldColumn", 0f, 1f / 3f, "筑塔所需的残卷灵息", out _goldValueText);
            BuildStatColumn(statsRoot, "LivesColumn", 1f / 3f, 2f / 3f, "妖物抵达卷尾时受损", out _livesValueText);
            _goldStatFeedback = _goldValueText.gameObject.AddComponent<UiStatFeedback>();
            _livesStatFeedback = _livesValueText.gameObject.AddComponent<UiStatFeedback>();
            BuildStatColumn(statsRoot, "WaveColumn", 2f / 3f, 1f, "山路暂得清静", out _waveValueText, out _waveStateText);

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

        private void BuildBossBanner()
        {
            _bossBanner = ShellUiFactory.CreateRect(_root, "BossHealthBanner");
            _bossBanner.anchorMin = new Vector2(0.5f, 1f);
            _bossBanner.anchorMax = new Vector2(0.5f, 1f);
            _bossBanner.pivot = new Vector2(0.5f, 1f);
            _bossBanner.anchoredPosition = new Vector2(0f, -104f);
            _bossBanner.sizeDelta = new Vector2(656f, 68f);

            var bg = _bossBanner.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.WhiteSprite;
            bg.color = new Color(0.11f, 0.06f, 0.06f, 0.94f);
            bg.raycastTarget = false;
            ShellUiFactory.AddCornerOrnaments(_bossBanner, BrightGold, 5f, 14f, 2f);

            var pFrame = ShellUiFactory.CreateRect(_bossBanner, "BossPortraitFrame");
            SetTopLeftBox(pFrame, 10f, 8f, 52f, 52f);
            var pBg = pFrame.gameObject.AddComponent<Image>();
            pBg.sprite = ShellUiFactory.WhiteSprite;
            pBg.color = ShellUiFactory.Paper;
            pBg.raycastTarget = false;

            var pRaw = ShellUiFactory.CreateRect(pFrame, "BossPortrait");
            ShellUiFactory.Stretch(pRaw);
            pRaw.offsetMin = new Vector2(3f, 3f);
            pRaw.offsetMax = new Vector2(-3f, -3f);
            _bossPortrait = pRaw.gameObject.AddComponent<RawImage>();
            _bossPortrait.raycastTarget = false;
            _bossPortrait.uvRect = new Rect(0f, 2f / 3f, 0.25f, 1f / 3f);

            _bossTitleText = ShellUiFactory.CreateText(_bossBanner, "BossNameText", "首领 · 讹火九尾", 19,
                BrightGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(_bossTitleText.rectTransform, 72f, 6f, 340f, 24f);

            var tagRect = ShellUiFactory.CreateRect(_bossBanner, "BossPhaseBadge");
            tagRect.anchorMin = new Vector2(1f, 1f);
            tagRect.anchorMax = new Vector2(1f, 1f);
            tagRect.pivot = new Vector2(1f, 1f);
            tagRect.anchoredPosition = new Vector2(-12f, -7f);
            tagRect.sizeDelta = new Vector2(214f, 22f);
            _bossPhaseTagBg = tagRect.gameObject.AddComponent<Image>();
            _bossPhaseTagBg.sprite = ShellUiFactory.WhiteSprite;
            _bossPhaseTagBg.color = BrightCinnabar;
            _bossPhaseTagBg.raycastTarget = false;
            _bossPhaseTagText = ShellUiFactory.CreateText(tagRect, "PhaseText", "青丘灵主 · 浊墨狐火障", 13,
                ShellUiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_bossPhaseTagText.rectTransform);

            var track = ShellUiFactory.CreateRect(_bossBanner, "BossHpTrack");
            SetTopLeftBox(track, 72f, 35f, 572f, 23f);
            var trackBg = track.gameObject.AddComponent<Image>();
            trackBg.sprite = ShellUiFactory.WhiteSprite;
            trackBg.color = new Color(0.04f, 0.03f, 0.03f, 0.96f);
            trackBg.raycastTarget = false;

            var fill = ShellUiFactory.CreateImage(track, "BossHpFill", ShellUiFactory.WhiteSprite, BrightCinnabar);
            _bossHpFill = fill.rectTransform;
            _bossHpFill.anchorMin = Vector2.zero;
            _bossHpFill.anchorMax = Vector2.one;
            _bossHpFill.offsetMin = new Vector2(2f, 2f);
            _bossHpFill.offsetMax = new Vector2(-2f, -2f);
            _bossHpFillImage = fill;

            _bossHpValueText = ShellUiFactory.CreateText(track, "BossHpText", string.Empty, 14,
                ShellUiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_bossHpValueText.rectTransform);

            _bossBanner.gameObject.SetActive(false);
        }

        private void SyncBossBanner(
            PrototypeBattle battle,
            bool showingStory,
            bool paused)
        {
            if (_bossBanner == null) return;
            var boss = (!showingStory && !paused) ? battle.FindActiveBoss() : null;
            var active = boss != null && boss.IsAlive;
            if (_bossBanner.gameObject.activeSelf != active)
            {
                _bossBanner.gameObject.SetActive(active);
            }
            if (!active) return;

            var anyTopPanel = IsContextualPanelDockedAtTop &&
                ((_towerPickerPanel != null && _towerPickerPanel.gameObject.activeSelf) ||
                 (_towerActionPanel != null && _towerActionPanel.gameObject.activeSelf) ||
                 (_unitInspectorPanel != null && _unitInspectorPanel.gameObject.activeSelf));
            var desiredY = anyTopPanel ? -316f : -104f;
            if (Mathf.Abs(_bossBanner.anchoredPosition.y - desiredY) > 0.5f)
            {
                _bossBanner.anchoredPosition = new Vector2(0f, desiredY);
            }

            var bossTex = _controller.BossAtlas;
            if (_bossPortrait.texture != bossTex)
            {
                _bossPortrait.texture = bossTex;
                _bossPortrait.enabled = bossTex != null;
            }

            var hp = Mathf.Max(0, _controller.GetDisplayedEnemyHealth(boss));
            var maxHp = Mathf.Max(1, boss.MaxHealth);
            _bossHpFill.anchorMax = new Vector2(Mathf.Clamp01((float)hp / maxHp), 1f);
            var sunderSuffix = boss.IsArmorSundered ? "  ·  【已碎甲】" : $"  ·  灵甲 {boss.EffectiveArmor}";
            _bossHpValueText.text = $"{hp} / {maxHp}{sunderSuffix}";

            if (boss.IsBossEnraged)
            {
                _bossTitleText.text = "终章首领 · 讹火九尾【狂暴】";
                _bossPhaseTagText.text = "二阶 · 九尾怒焰";
                var pulse = ExperienceSettings.ReducedMotion ? 1f : (0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5.5f));
                _bossPhaseTagBg.color = new Color(0.95f * pulse, 0.24f, 0.12f, 1f);
                _bossHpFillImage.color = Color.Lerp(BrightCinnabar, BrightGold, 0.32f);
            }
            else
            {
                _bossTitleText.text = "终章首领 · 讹火九尾";
                _bossPhaseTagText.text = "一阶 · 浊墨狐火障";
                _bossPhaseTagBg.color = new Color(0.58f, 0.22f, 0.18f, 1f);
                _bossHpFillImage.color = BrightCinnabar;
            }
        }

        private void BuildWaveBriefCard()
        {
            _waveBriefCard = ShellUiFactory.CreateRect(_root, "NextWaveBriefCard");
            _waveBriefCard.anchorMin = new Vector2(0f, 1f);
            _waveBriefCard.anchorMax = new Vector2(0f, 1f);
            _waveBriefCard.pivot = new Vector2(0f, 1f);
            _waveBriefCard.anchoredPosition = new Vector2(18f, -108f);
            _waveBriefCard.sizeDelta = new Vector2(640f, 108f);

            var bg = _waveBriefCard.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.WhiteSprite;
            bg.color = new Color(ShellUiFactory.Paper.r, ShellUiFactory.Paper.g, ShellUiFactory.Paper.b, 0.94f);
            // Read-only route preview must not block taps on upper-left build pads underneath it.
            bg.raycastTarget = false;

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
            _noticeBanner.sizeDelta = new Vector2(640f, 48f);

            var bg = _noticeBanner.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.WhiteSprite;
            bg.color = PanelInk;
            bg.raycastTarget = false;

            _noticeText = ShellUiFactory.CreateText(_noticeBanner, "BattleNoticeText", string.Empty, 20,
                BrightGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_noticeText.rectTransform);
            ShellUiFactory.AttachModalPopIn(_noticeBanner, 0.90f, 0.16f, horizontalUnfurlOnly: true);
            _noticeBanner.gameObject.SetActive(false);
        }

        private void BuildActiveSkillDock()
        {
            _skillDock = ShellUiFactory.CreateRect(_root, "ActiveSkillDock");
            _skillDock.anchorMin = new Vector2(1f, 0f);
            _skillDock.anchorMax = new Vector2(1f, 0f);
            _skillDock.pivot = new Vector2(1f, 0f);
            _skillDock.anchoredPosition = new Vector2(-18f, 18f);
            _skillDock.sizeDelta = new Vector2(228f, 118f);

            _skillSlots[0] = CreateActiveSkillCard(
                _skillDock,
                "SkillSkyfireButton",
                PrototypeActiveSkillKind.SkyfireSeal,
                leftX: 0f,
                glyph: "火",
                title: "朱批天火",
                subtitle: "空地 · 破甲",
                sealColor: BrightCinnabar);

            _skillSlots[1] = CreateActiveSkillCard(
                _skillDock,
                "SkillMilitiaButton",
                PrototypeActiveSkillKind.MilitiaCall,
                leftX: 120f,
                glyph: "勇",
                title: "山社义勇",
                subtitle: "双卫 · 拦路",
                sealColor: ShellUiFactory.JadeTeal);

            _skillDock.gameObject.SetActive(false);
        }

        private ActiveSkillSlot CreateActiveSkillCard(
            RectTransform parent,
            string objectName,
            PrototypeActiveSkillKind kind,
            float leftX,
            string glyph,
            string title,
            string subtitle,
            Color sealColor)
        {
            var card = ShellUiFactory.CreateRect(parent, objectName);
            card.anchorMin = new Vector2(0f, 0f);
            card.anchorMax = new Vector2(0f, 0f);
            card.pivot = new Vector2(0f, 0f);
            card.anchoredPosition = new Vector2(leftX, 0f);
            card.sizeDelta = new Vector2(108f, 118f);

            var cardBg = card.gameObject.AddComponent<Image>();
            cardBg.sprite = ShellUiFactory.ScrollPlaqueSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = PanelInk;
            cardBg.raycastTarget = true;

            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = cardBg;
            button.transition = Selectable.Transition.None;
            var capturedKind = kind;
            button.onClick.AddListener(() => _controller?.ToggleSkillTargeting(capturedKind));
            ShellUiFactory.AttachTactileSpring(card);

            var armedGlow = ShellUiFactory.CreateImage(card, "ArmedGlow", ShellUiFactory.SoftGlowSprite,
                new Color(BrightGold.r, BrightGold.g, BrightGold.b, 0.55f));
            ShellUiFactory.Place(armedGlow.rectTransform, new Vector2(0f, 20f), new Vector2(100f, 100f));
            armedGlow.gameObject.SetActive(false);

            ShellUiFactory.AddCornerOrnaments(card, ShellUiFactory.Gold, 5f, 12f, 1.8f);

            var sealDisc = ShellUiFactory.CreateImage(card, "SealDisc", ShellUiFactory.MedallionDiscSprite, sealColor);
            sealDisc.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            sealDisc.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            sealDisc.rectTransform.pivot = new Vector2(0.5f, 1f);
            sealDisc.rectTransform.anchoredPosition = new Vector2(0f, -9f);
            sealDisc.rectTransform.sizeDelta = new Vector2(52f, 52f);

            var sealRim = ShellUiFactory.CreateImage(sealDisc.rectTransform, "Rim",
                ShellUiFactory.DoubleRingSprite, BrightGold);
            ShellUiFactory.Stretch(sealRim.rectTransform);

            var glyphText = ShellUiFactory.CreateText(sealDisc.rectTransform, "Glyph", glyph, 24,
                ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(glyphText.rectTransform);

            var titleText = ShellUiFactory.CreateText(card, "Title", title, 16,
                ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            titleText.rectTransform.anchorMin = new Vector2(0f, 0f);
            titleText.rectTransform.anchorMax = new Vector2(1f, 0f);
            titleText.rectTransform.pivot = new Vector2(0.5f, 0f);
            titleText.rectTransform.offsetMin = new Vector2(4f, 27f);
            titleText.rectTransform.offsetMax = new Vector2(-4f, 52f);

            var subText = ShellUiFactory.CreateText(card, "Subtitle", subtitle, 13,
                BrightGold, TextAnchor.MiddleCenter);
            subText.rectTransform.anchorMin = new Vector2(0f, 0f);
            subText.rectTransform.anchorMax = new Vector2(1f, 0f);
            subText.rectTransform.pivot = new Vector2(0.5f, 0f);
            subText.rectTransform.offsetMin = new Vector2(4f, 7f);
            subText.rectTransform.offsetMax = new Vector2(-4f, 27f);

            var veilImg = ShellUiFactory.CreateImage(card, "CooldownVeil", ShellUiFactory.WhiteSprite,
                new Color(0.02f, 0.06f, 0.07f, 0.78f));
            var veilRect = veilImg.rectTransform;
            veilRect.anchorMin = Vector2.zero;
            veilRect.anchorMax = Vector2.one;
            veilRect.offsetMin = new Vector2(3f, 3f);
            veilRect.offsetMax = new Vector2(-3f, -3f);
            veilRect.gameObject.SetActive(false);

            var cdText = ShellUiFactory.CreateText(card, "CooldownSeconds", string.Empty, 22,
                BrightGold, TextAnchor.MiddleCenter, FontStyle.Bold);
            cdText.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            cdText.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            cdText.rectTransform.offsetMin = Vector2.zero;
            cdText.rectTransform.offsetMax = Vector2.zero;
            cdText.gameObject.SetActive(false);

            return new ActiveSkillSlot
            {
                Kind = kind,
                Root = card,
                Button = button,
                CardBackground = cardBg,
                SealDisc = sealDisc,
                ArmedGlow = armedGlow,
                CooldownVeil = veilRect,
                CooldownText = cdText
            };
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
                ShellUiFactory.AttachTactileSpring(cardRect);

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
            previewRect.anchoredPosition = new Vector2(14f, 0f);
            previewRect.sizeDelta = new Vector2(82f, 82f);
            _selectedTowerPreview = previewRect.gameObject.AddComponent<RawImage>();
            _selectedTowerPreview.raycastTarget = false;

            _selectedTowerTitleText = ShellUiFactory.CreateText(_towerActionPanel, "SelectedTowerTitleText",
                string.Empty, 22, ShellUiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(_selectedTowerTitleText.rectTransform, 106f, 20f, 208f, 36f);

            _selectedTowerStatsText = ShellUiFactory.CreateText(_towerActionPanel, "SelectedTowerStatsText",
                string.Empty, 16, PaperLightCaption, TextAnchor.UpperLeft);
            SetTopLeftBox(_selectedTowerStatsText.rectTransform, 106f, 60f, 208f, 108f);

            _upgradeButton = ShellUiFactory.CreateButton(_towerActionPanel, "UpgradeTowerButton", "升级",
                () => _controller?.TryUpgradeSelectedTower(), BrightGold, ShellUiFactory.Ink, 20);
            _upgradeButtonImage = _upgradeButton.GetComponent<Image>();
            _upgradeButtonLabel = _upgradeButton.GetComponentInChildren<Text>(true);

            _specCards[0] = BuildSpecializationChoiceCard(
                _towerActionPanel,
                "SpecializeBranchAButton",
                TowerSpecializationBranch.BranchA,
                "甲宗",
                BrightCinnabar);
            _specCards[1] = BuildSpecializationChoiceCard(
                _towerActionPanel,
                "SpecializeBranchBButton",
                TowerSpecializationBranch.BranchB,
                "乙宗",
                new Color(0.16f, 0.56f, 0.62f, 1f));

            _masterSkillStatusCard = BuildMasterSkillStatusCard(_towerActionPanel);

            _rallyButton = ShellUiFactory.CreateButton(_towerActionPanel, "RallyPointButton", "调集结点",
                () => _controller?.BeginRallyPointPickForSelectedSite(), ShellUiFactory.Paper, ShellUiFactory.Ink, 19);

            _sellButton = ShellUiFactory.CreateButton(_towerActionPanel, "SellTowerButton", "出售",
                () => _controller?.SellSelectedTower(), BrightCinnabar, ShellUiFactory.Paper, 19);
            _sellButtonLabel = _sellButton.GetComponentInChildren<Text>(true);

            LayoutTowerActionButtons(false, isChoosingSpec: false, isMasterSpecialized: false);
            _towerActionPanel.gameObject.SetActive(false);
        }

        private SpecializationChoiceCard BuildSpecializationChoiceCard(
            RectTransform parent,
            string name,
            TowerSpecializationBranch branch,
            string sealLabel,
            Color accentColor)
        {
            var cardRect = ShellUiFactory.CreateRect(parent, name);
            var cardBg = cardRect.gameObject.AddComponent<Image>();
            cardBg.sprite = ShellUiFactory.WhiteSprite;
            cardBg.color = ShellUiFactory.Paper;
            cardBg.raycastTarget = true;
            ShellUiFactory.AddCornerOrnaments(cardRect, accentColor, 5f, 12f, 2f);

            var button = cardRect.gameObject.AddComponent<Button>();
            button.targetGraphic = cardBg;
            button.transition = Selectable.Transition.None;
            var captured = branch;
            button.onClick.AddListener(() => _controller?.TrySpecializeSelectedTower(captured));
            ShellUiFactory.AttachTactileSpring(cardRect);

            var iconRect = ShellUiFactory.CreateRect(cardRect, "SpecIcon");
            iconRect.anchorMin = new Vector2(0f, 1f);
            iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0f, 1f);
            iconRect.anchoredPosition = new Vector2(8f, -10f);
            iconRect.sizeDelta = new Vector2(74f, 74f);
            var rawIcon = iconRect.gameObject.AddComponent<RawImage>();
            rawIcon.raycastTarget = false;

            var badgeRect = ShellUiFactory.CreateRect(cardRect, "BranchBadge");
            badgeRect.anchorMin = new Vector2(0f, 0f);
            badgeRect.anchorMax = new Vector2(0f, 0f);
            badgeRect.pivot = new Vector2(0f, 0f);
            badgeRect.anchoredPosition = new Vector2(12f, 12f);
            badgeRect.sizeDelta = new Vector2(66f, 24f);
            var badgeBg = badgeRect.gameObject.AddComponent<Image>();
            badgeBg.sprite = ShellUiFactory.WhiteSprite;
            badgeBg.color = accentColor;
            badgeBg.raycastTarget = false;
            var badgeText = ShellUiFactory.CreateText(badgeRect, "BadgeText", sealLabel, 14,
                ShellUiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(badgeText.rectTransform);

            var titleText = ShellUiFactory.CreateText(cardRect, "SpecTitleCost", string.Empty, 18,
                ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(titleText.rectTransform, 88f, 10f, 186f, 26f);

            var roleText = ShellUiFactory.CreateText(cardRect, "SpecRoleTag", string.Empty, 14,
                accentColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(roleText.rectTransform, 88f, 38f, 186f, 22f);

            var skillText = ShellUiFactory.CreateText(cardRect, "SpecSkillSummary", string.Empty, 14,
                ShellUiFactory.MutedInk, TextAnchor.UpperLeft);
            SetTopLeftBox(skillText.rectTransform, 88f, 64f, 186f, 104f);

            cardRect.gameObject.SetActive(false);
            return new SpecializationChoiceCard
            {
                Branch = branch,
                Root = cardRect,
                Button = button,
                Background = cardBg,
                BadgeBg = badgeBg,
                BadgeText = badgeText,
                Icon = rawIcon,
                TitleCostText = titleText,
                RoleTagText = roleText,
                SkillDescText = skillText
            };
        }

        private RectTransform BuildMasterSkillStatusCard(RectTransform parent)
        {
            var card = ShellUiFactory.CreateRect(parent, "MasterSkillStatusCard");
            var bg = card.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.WhiteSprite;
            bg.color = new Color(0.06f, 0.22f, 0.23f, 0.96f);
            bg.raycastTarget = false;
            ShellUiFactory.AddCornerOrnaments(card, BrightGold, 6f, 14f, 2f);

            _masterSkillTitleText = ShellUiFactory.CreateText(card, "MasterSkillTitleText", string.Empty, 19,
                BrightGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(_masterSkillTitleText.rectTransform, 16f, 12f, 220f, 28f);

            _masterSkillCooldownText = ShellUiFactory.CreateText(card, "MasterSkillCooldownText", string.Empty, 16,
                ShellUiFactory.Paper, TextAnchor.MiddleRight, FontStyle.Bold);
            _masterSkillCooldownText.rectTransform.anchorMin = new Vector2(1f, 1f);
            _masterSkillCooldownText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _masterSkillCooldownText.rectTransform.pivot = new Vector2(1f, 1f);
            _masterSkillCooldownText.rectTransform.anchoredPosition = new Vector2(-16f, -12f);
            _masterSkillCooldownText.rectTransform.sizeDelta = new Vector2(160f, 28f);

            _masterSkillSummaryText = ShellUiFactory.CreateText(card, "MasterSkillSummaryText", string.Empty, 15,
                PaperLightCaption, TextAnchor.UpperLeft);
            SetTopLeftBox(_masterSkillSummaryText.rectTransform, 16f, 46f, 340f, 62f);

            var barTrack = ShellUiFactory.CreateImage(card, "CooldownBarTrack", ShellUiFactory.WhiteSprite,
                new Color(0.02f, 0.08f, 0.09f, 0.92f));
            barTrack.rectTransform.anchorMin = new Vector2(0f, 0f);
            barTrack.rectTransform.anchorMax = new Vector2(1f, 0f);
            barTrack.rectTransform.pivot = new Vector2(0.5f, 0f);
            barTrack.rectTransform.offsetMin = new Vector2(16f, 14f);
            barTrack.rectTransform.offsetMax = new Vector2(-16f, 26f);

            var fillImg = ShellUiFactory.CreateImage(barTrack.rectTransform, "CooldownBarFill",
                ShellUiFactory.WhiteSprite, BrightGold);
            _masterSkillBarFill = fillImg.rectTransform;
            _masterSkillBarFill.anchorMin = Vector2.zero;
            _masterSkillBarFill.anchorMax = Vector2.one;
            _masterSkillBarFill.offsetMin = Vector2.zero;
            _masterSkillBarFill.offsetMax = Vector2.zero;
            _masterSkillBarFillImage = fillImg;

            card.gameObject.SetActive(false);
            return card;
        }

        private void LayoutTowerActionButtons(
            bool includeRallyButton,
            bool isChoosingSpec,
            bool isMasterSpecialized)
        {
            if (isChoosingSpec)
            {
                _towerActionPanel.sizeDelta = new Vector2(1040f, 206f);
                _upgradeButton.gameObject.SetActive(false);
                _masterSkillStatusCard.gameObject.SetActive(false);
                _specCards[0].Root.gameObject.SetActive(true);
                _specCards[1].Root.gameObject.SetActive(true);

                SetTopLeftBox(_specCards[0].Root, 294f, 14f, 282f, 178f);
                SetTopLeftBox(_specCards[1].Root, 586f, 14f, 282f, 178f);

                const float rightX = 878f;
                const float rightW = 146f;
                _rallyButton.gameObject.SetActive(includeRallyButton);
                if (includeRallyButton)
                {
                    SetTopLeftBox(_rallyButton.GetComponent<RectTransform>(), rightX, 14f, rightW, 84f);
                    SetTopLeftBox(_sellButton.GetComponent<RectTransform>(), rightX, 108f, rightW, 84f);
                }
                else
                {
                    SetTopLeftBox(_sellButton.GetComponent<RectTransform>(), rightX, 14f, rightW, 178f);
                }
                return;
            }

            if (isMasterSpecialized)
            {
                _towerActionPanel.sizeDelta = new Vector2(960f, 186f);
                _upgradeButton.gameObject.SetActive(false);
                _specCards[0].Root.gameObject.SetActive(false);
                _specCards[1].Root.gameObject.SetActive(false);
                _masterSkillStatusCard.gameObject.SetActive(true);

                SetTopLeftBox(_masterSkillStatusCard, 318f, 18f, 382f, 150f);

                const float rightStartX = 712f;
                const float rightGap = 10f;
                var rightAvail = 960f - rightStartX - 18f;
                _rallyButton.gameObject.SetActive(includeRallyButton);
                if (includeRallyButton)
                {
                    var halfH = (150f - rightGap) * 0.5f;
                    SetTopLeftBox(_rallyButton.GetComponent<RectTransform>(), rightStartX, 18f, rightAvail, halfH);
                    SetTopLeftBox(_sellButton.GetComponent<RectTransform>(), rightStartX, 18f + halfH + rightGap, rightAvail, halfH);
                }
                else
                {
                    SetTopLeftBox(_sellButton.GetComponent<RectTransform>(), rightStartX, 18f, rightAvail, 150f);
                }
                return;
            }

            _towerActionPanel.sizeDelta = new Vector2(920f, 182f);
            _upgradeButton.gameObject.SetActive(true);
            _specCards[0].Root.gameObject.SetActive(false);
            _specCards[1].Root.gameObject.SetActive(false);
            _masterSkillStatusCard.gameObject.SetActive(false);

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

            ShellUiFactory.AddCornerOrnaments(panel, ShellUiFactory.Gold, 8f, 18f, 2f);
            var topTrim = ShellUiFactory.CreateImage(panel, "TopTrim", ShellUiFactory.WhiteSprite,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.45f));
            topTrim.rectTransform.anchorMin = new Vector2(0f, 1f);
            topTrim.rectTransform.anchorMax = new Vector2(1f, 1f);
            topTrim.rectTransform.pivot = new Vector2(0.5f, 1f);
            topTrim.rectTransform.offsetMin = new Vector2(12f, -2f);
            topTrim.rectTransform.offsetMax = new Vector2(-12f, 0f);
            ShellUiFactory.AttachModalPopIn(panel, 0.90f, 0.18f);
            return panel;
        }

        private static void DockContextualPanel(RectTransform panel, bool dockAtTop)
        {
            if (panel == null)
            {
                return;
            }

            if (dockAtTop)
            {
                if (Mathf.Abs(panel.anchorMin.y - 1f) > 0.001f || Mathf.Abs(panel.anchoredPosition.y - (-104f)) > 0.5f)
                {
                    panel.anchorMin = new Vector2(0.5f, 1f);
                    panel.anchorMax = new Vector2(0.5f, 1f);
                    panel.pivot = new Vector2(0.5f, 1f);
                    panel.anchoredPosition = new Vector2(0f, -104f);
                }
            }
            else
            {
                if (Mathf.Abs(panel.anchorMin.y) > 0.001f || Mathf.Abs(panel.anchoredPosition.y - 18f) > 0.5f)
                {
                    panel.anchorMin = new Vector2(0.5f, 0f);
                    panel.anchorMax = new Vector2(0.5f, 0f);
                    panel.pivot = new Vector2(0.5f, 0f);
                    panel.anchoredPosition = new Vector2(0f, 18f);
                }
            }
        }


        private void BuildUnitInspectorPanel()
        {
            _unitInspectorPanel = CreateBottomPanel("UnitInspectorPanel");
            _unitInspectorPanel.sizeDelta = new Vector2(820f, 158f);

            var portraitFrame = ShellUiFactory.CreateRect(_unitInspectorPanel, "PortraitFrame");
            SetTopLeftBox(portraitFrame, 18f, 20f, 118f, 118f);
            var frameBg = portraitFrame.gameObject.AddComponent<Image>();
            frameBg.sprite = ShellUiFactory.WhiteSprite;
            frameBg.color = new Color(ShellUiFactory.Paper.r, ShellUiFactory.Paper.g, ShellUiFactory.Paper.b, 0.96f);
            frameBg.raycastTarget = false;
            ShellUiFactory.AddCornerOrnaments(portraitFrame, ShellUiFactory.BronzeGold, 4f, 10f, 1.5f);

            var portraitRect = ShellUiFactory.CreateRect(portraitFrame, "UnitPortraitImage");
            ShellUiFactory.Stretch(portraitRect);
            portraitRect.offsetMin = new Vector2(6f, 6f);
            portraitRect.offsetMax = new Vector2(-6f, -6f);
            _unitInspectorPortrait = portraitRect.gameObject.AddComponent<RawImage>();
            _unitInspectorPortrait.raycastTarget = false;

            _unitInspectorTitleText = ShellUiFactory.CreateText(_unitInspectorPanel, "UnitTitleText", string.Empty, 23,
                ShellUiFactory.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(_unitInspectorTitleText.rectTransform, 154f, 16f, 340f, 32f);

            var roleBadge = ShellUiFactory.CreateRect(_unitInspectorPanel, "UnitRoleBadge");
            SetTopLeftBox(roleBadge, 468f, 19f, 166f, 26f);
            _unitInspectorRoleBadgeBg = roleBadge.gameObject.AddComponent<Image>();
            _unitInspectorRoleBadgeBg.sprite = ShellUiFactory.WhiteSprite;
            _unitInspectorRoleBadgeBg.color = BrightCinnabar;
            _unitInspectorRoleBadgeBg.raycastTarget = false;
            _unitInspectorRoleBadgeText = ShellUiFactory.CreateText(roleBadge, "RoleLabel", string.Empty, 14,
                ShellUiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_unitInspectorRoleBadgeText.rectTransform);

            var hpTrack = ShellUiFactory.CreateRect(_unitInspectorPanel, "UnitHpBarTrack");
            SetTopLeftBox(hpTrack, 154f, 54f, 480f, 22f);
            var hpTrackBg = hpTrack.gameObject.AddComponent<Image>();
            hpTrackBg.sprite = ShellUiFactory.WhiteSprite;
            hpTrackBg.color = new Color(0.03f, 0.08f, 0.09f, 0.94f);
            hpTrackBg.raycastTarget = false;

            var hpFillImg = ShellUiFactory.CreateImage(hpTrack, "UnitHpBarFill", ShellUiFactory.WhiteSprite, BrightCinnabar);
            _unitInspectorHpFill = hpFillImg.rectTransform;
            _unitInspectorHpFill.anchorMin = Vector2.zero;
            _unitInspectorHpFill.anchorMax = Vector2.one;
            _unitInspectorHpFill.offsetMin = new Vector2(2f, 2f);
            _unitInspectorHpFill.offsetMax = new Vector2(-2f, -2f);
            _unitInspectorHpFillImage = hpFillImg;

            _unitInspectorHpValueText = ShellUiFactory.CreateText(hpTrack, "UnitHpValueText", string.Empty, 14,
                ShellUiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_unitInspectorHpValueText.rectTransform);

            _unitInspectorAttributesText = ShellUiFactory.CreateText(_unitInspectorPanel, "UnitAttributesText", string.Empty, 16,
                BrightGold, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(_unitInspectorAttributesText.rectTransform, 154f, 82f, 510f, 26f);

            _unitInspectorStatusTipText = ShellUiFactory.CreateText(_unitInspectorPanel, "UnitStatusTipText", string.Empty, 15,
                PaperLightCaption, TextAnchor.MiddleLeft);
            SetTopLeftBox(_unitInspectorStatusTipText.rectTransform, 154f, 110f, 510f, 28f);

            _unitLocateBarracksButton = ShellUiFactory.CreateButton(_unitInspectorPanel, "LocateBarracksButton", "定位兵营",
                () => _controller?.SelectBarracksForSelectedGuard(), BrightGold, ShellUiFactory.Ink, 17);
            SetTopLeftBox(_unitLocateBarracksButton.GetComponent<RectTransform>(), 656f, 54f, 146f, 42f);

            var closeButton = ShellUiFactory.CreateButton(_unitInspectorPanel, "CloseUnitInspectorButton", "收起检视",
                () => _controller?.ClearUnitSelection(), DeepTealLight, ShellUiFactory.Paper, 16);
            SetTopLeftBox(closeButton.GetComponent<RectTransform>(), 656f, 102f, 146f, 38f);

            _unitInspectorPanel.gameObject.SetActive(false);
        }

        private void SyncUnitInspectorPanel(
            PrototypeBattle battle,
            BalanceTable balance,
            bool showingStory,
            bool paused)
        {
            if (_unitInspectorPanel == null) return;
            if (showingStory || paused || _controller.SelectedSiteIndex >= 0 ||
                _controller.ActiveSkillPick.HasValue || _controller.RallyPickSiteIndex >= 0)
            {
                if (_unitInspectorPanel.gameObject.activeSelf)
                {
                    _unitInspectorPanel.gameObject.SetActive(false);
                }
                return;
            }

            if (_controller.TryGetSelectedEnemy(out var enemy))
            {
                var enemyFootVp = _controller.GetEnemyFootViewportPoint(enemy);
                var dockEnemyTop = enemyFootVp.y < 0.46f;
                IsContextualPanelDockedAtTop = dockEnemyTop;
                DockContextualPanel(_unitInspectorPanel, dockEnemyTop);
                if (!_unitInspectorPanel.gameObject.activeSelf)
                {
                    _unitInspectorPanel.gameObject.SetActive(true);
                }
                if (_unitLocateBarracksButton.gameObject.activeSelf)
                {
                    _unitLocateBarracksButton.gameObject.SetActive(false);
                }

                var def = balance.GetEnemyDefinition(enemy.Kind);
                BindEnemyPortrait(enemy.Kind);

                _unitInspectorTitleText.text = def.DisplayName;
                _unitInspectorRoleBadgeBg.color = (enemy.Kind == EnemyArchetype.JiuWei) ? BrightCinnabar : (enemy.Kind == EnemyArchetype.MoYa)
                    ? new Color(0.18f, 0.56f, 0.62f, 0.96f)
                    : (def.Armor >= 10 ? new Color(0.58f, 0.36f, 0.14f, 0.96f) : BrightCinnabar);
                _unitInspectorRoleBadgeText.text = enemy.Kind == EnemyArchetype.JiuWei
                    ? (enemy.IsBossEnraged ? "终章首领 · 二阶怒焰" : "终章首领 · 狐火灵主")
                    : ((enemy.Kind == EnemyArchetype.MoYa)
                        ? "空袭飞禽 · 免拦"
                        : (def.Armor >= 10 ? "重甲巨兽 · 攻坚" : (def.SpeedPerTick >= 0.0033f ? "疾行异兽 · 突袭" : "山道妖群 · 步战")));

                var hp = Mathf.Max(0, _controller.GetDisplayedEnemyHealth(enemy));
                var maxHp = Mathf.Max(1, enemy.MaxHealth);
                _unitInspectorHpFill.anchorMax = new Vector2(Mathf.Clamp01((float)hp / maxHp), 1f);
                _unitInspectorHpFillImage.color = BrightCinnabar;
                _unitInspectorHpValueText.text = $"气血  {hp} / {maxHp}";

                var armorText = enemy.IsArmorSundered
                    ? $"护甲 {enemy.EffectiveArmor}（原{enemy.BaseArmor}·已碎）"
                    : $"护甲 {enemy.EffectiveArmor}";
                var speedLabel = def.SpeedPerTick >= 0.0033f ? "极快" : (def.SpeedPerTick >= 0.0024f ? "中等" : "沉稳");
                _unitInspectorAttributesText.text =
                    $"{armorText}  ·  移速 {speedLabel}  ·  赏金 +{def.Bounty}  ·  漏失 -{def.LeakDamage}";

                var statusPrefix = BuildEnemyStatusTagPrefix(enemy);
                var counterTip = DescribeEnemyCounterTip(enemy.Kind);
                _unitInspectorStatusTipText.text = $"{statusPrefix}{counterTip}";
                return;
            }

            if (_controller.TryGetSelectedGuard(out var guard))
            {
                var guardFootVp = _controller.GetGuardFootViewportPoint(guard);
                var dockGuardTop = guardFootVp.y < 0.46f;
                IsContextualPanelDockedAtTop = dockGuardTop;
                DockContextualPanel(_unitInspectorPanel, dockGuardTop);
                if (!_unitInspectorPanel.gameObject.activeSelf)
                {
                    _unitInspectorPanel.gameObject.SetActive(true);
                }
                var canLocate = !guard.IsSummonedMilitia && guard.SiteIndex >= 0;
                if (_unitLocateBarracksButton.gameObject.activeSelf != canLocate)
                {
                    _unitLocateBarracksButton.gameObject.SetActive(canLocate);
                }

                var guardAtlas = _controller.GuardAtlas;
                _unitInspectorPortrait.texture = guardAtlas;
                _unitInspectorPortrait.enabled = guardAtlas != null;
                _unitInspectorPortrait.uvRect = new Rect(0f, 0.5f, 0.25f, 0.5f);

                string guardTitle;
                string roleLabel;
                var meleeDmg = 14;
                if (guard.IsSummonedMilitia)
                {
                    guardTitle = "山社义勇";
                    roleLabel = "神通召援 · 临时驻守";
                    meleeDmg = 16;
                }
                else if (_controller.TryGetTowerOnSite(guard.SiteIndex, out var barracks))
                {
                    var effStats = battle.GetEffectiveTowerStats(barracks);
                    meleeDmg = effStats.Damage;
                    if (barracks.IsSpecialized)
                    {
                        var spec = balance.GetTowerSpecialization(barracks.Kind, barracks.Specialization);
                        guardTitle = barracks.Specialization == TowerSpecializationBranch.BranchA ? "金钟镇岳甲士" : "飞羽游弈锐士";
                        roleLabel = $"{spec.DisplayName} · 肆阶";
                    }
                    else
                    {
                        guardTitle = $"社兵营卫 · {FirstBattleController.FormatTierNumeral(barracks.Level)}阶";
                        roleLabel = "山道拦截 · 贴身肉搏";
                    }
                }
                else
                {
                    guardTitle = "社兵营卫";
                    roleLabel = "山道拦截 · 贴身肉搏";
                }

                _unitInspectorTitleText.text = guardTitle;
                _unitInspectorRoleBadgeBg.color = new Color(0.14f, 0.56f, 0.52f, 0.96f);
                _unitInspectorRoleBadgeText.text = roleLabel;

                var hp = Mathf.Max(0, _controller.GetDisplayedGuardHealth(guard));
                var maxHp = Mathf.Max(1, guard.MaxHealth);
                _unitInspectorHpFill.anchorMax = new Vector2(Mathf.Clamp01((float)hp / maxHp), 1f);
                _unitInspectorHpFillImage.color = new Color(0.20f, 0.76f, 0.70f, 1f);
                _unitInspectorHpValueText.text = $"气血  {hp} / {maxHp}";

                var armorDesc = guard.BonusArmorRemainingTicks > 0
                    ? $"护甲 {guard.EffectiveArmor}（+{guard.BonusArmor}金钟）"
                    : $"护甲 {guard.Armor}";
                var stateDesc = guard.IsEngaged ? "交锋拦敌中" : "驻守集结点";
                _unitInspectorAttributesText.text = $"{armorDesc}  ·  矛伤 {meleeDmg}  ·  态势 {stateDesc}";

                if (guard.IsSummonedMilitia && guard.TotalLifetimeTicks > 0)
                {
                    var ticksPerSec = 30f * FirstBattleController.LiveBattlePaceScale * Mathf.Max(1, _controller.SpeedMultiplier);
                    var remSec = Mathf.Max(1, Mathf.CeilToInt(guard.RemainingLifetimeTicks / ticksPerSec));
                    _unitInspectorStatusTipText.text = $"【驻卷余时 {remSec}s】与燧火、司灵火力圈配合可将妖潮聚歼于路口";
                }
                else if (guard.BonusArmorRemainingTicks > 0)
                {
                    _unitInspectorStatusTipText.text = "【金钟护体生效中】大幅减免异兽反击伤害，稳固封锁咽喉要道";
                }
                else
                {
                    _unitInspectorStatusTipText.text = "战术提示：可将集结点设于燧火坊与司灵台交叉射程内聚敌";
                }
                return;
            }

            if (_unitInspectorPanel.gameObject.activeSelf)
            {
                _unitInspectorPanel.gameObject.SetActive(false);
            }
        }

        private void BindEnemyPortrait(EnemyArchetype kind)
        {
            if (kind == EnemyArchetype.MoKui)
            {
                var tex = _controller.MoKuiAtlas;
                _unitInspectorPortrait.texture = tex;
                _unitInspectorPortrait.enabled = tex != null;
                _unitInspectorPortrait.uvRect = new Rect(0f, 2f / 3f, 0.25f, 1f / 3f);
                return;
            }

            if (kind == EnemyArchetype.JiuWei)
            {
                var bossTex = _controller.BossAtlas;
                _unitInspectorPortrait.texture = bossTex;
                _unitInspectorPortrait.enabled = bossTex != null;
                _unitInspectorPortrait.uvRect = new Rect(0f, 2f / 3f, 0.25f, 1f / 3f);
                return;
            }

            var speciesTex = _controller.SpeciesEnemyAtlas;
            _unitInspectorPortrait.texture = speciesTex;
            _unitInspectorPortrait.enabled = speciesTex != null;
            var row = kind switch
            {
                EnemyArchetype.ShanZao => 0,
                EnemyArchetype.JiYuan => 1,
                EnemyArchetype.JiaXiao => 2,
                EnemyArchetype.MoYa => 3,
                _ => 0
            };
            _unitInspectorPortrait.uvRect = new Rect(0f, (3 - row) * 0.25f, 0.125f, 0.25f);
        }

        private static string BuildEnemyStatusTagPrefix(PrototypeEnemyState enemy)
        {
            var tags = string.Empty;
            if (enemy.IsStunned) tags += "【眩晕】";
            if (enemy.IsArmorSundered) tags += "【碎甲】";
            else if (enemy.HasArmorPierceMark) tags += "【穿甲命中】";
            if (enemy.IsBurning) tags += "【灼烧】";
            if (enemy.IsSlowed) tags += "【迟滞】";
            return tags.Length > 0 ? tags + " " : string.Empty;
        }

        private static string DescribeEnemyCounterTip(EnemyArchetype kind)
        {
            return kind switch
            {
                EnemyArchetype.JiuWei => "克制：半血触发九尾怒焰召鸦；宜用司灵/神臂与朱批天火破甲集火",
                EnemyArchetype.JiaXiao => "克制：司灵法术真伤直穿重甲，或借古碑/朱批天火碎甲",
                EnemyArchetype.MoYa => "克制：飞行越过社兵，需机弩台或司灵台提前对空截击",
                EnemyArchetype.JiYuan => "克制：疾奔突防，宜用社兵拦路配合司灵/迷榖缓速",
                EnemyArchetype.ShanZao => "克制：成群结队，燧火坊丹炉溅射可一举清扫",
                _ => "克制：社兵聚敌于隘口，配合燧火与机弩集火歼灭"
            };
        }

        private void BuildStoryModal()
        {
            _storyModal = ShellUiFactory.CreateRect(_root, "StoryModal");
            ShellUiFactory.Stretch(_storyModal);
            // Overscan beyond safeArea so notched edge gutters on 20:9+ Android screens are dimmed and touch-shielded.
            _storyModal.offsetMin = new Vector2(-360f, -200f);
            _storyModal.offsetMax = new Vector2(360f, 200f);
            var backdrop = _storyModal.gameObject.AddComponent<Image>();
            backdrop.sprite = ShellUiFactory.WhiteSprite;
            backdrop.color = ModalDim;
            backdrop.raycastTarget = true;

            var card = ShellUiFactory.CreateRect(_storyModal, "StoryCard");
            ShellUiFactory.Place(card, Vector2.zero, new Vector2(820f, 436f));
            ShellUiFactory.AttachModalPopIn(card, 0.92f, 0.22f);
            var cardBg = card.gameObject.AddComponent<Image>();
            cardBg.sprite = ShellUiFactory.WhiteSprite;
            cardBg.color = ShellUiFactory.Paper;
            cardBg.raycastTarget = true;

            ShellUiFactory.AddCornerOrnaments(card, ShellUiFactory.Cinnabar, 14f, 24f, 2.5f);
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
            _pauseModal.offsetMin = new Vector2(-360f, -200f);
            _pauseModal.offsetMax = new Vector2(360f, 200f);
            var backdrop = _pauseModal.gameObject.AddComponent<Image>();
            backdrop.sprite = ShellUiFactory.WhiteSprite;
            backdrop.color = ModalDim;
            backdrop.raycastTarget = true;

            _pauseSettingsCard = ShellUiFactory.CreateRect(_pauseModal, "PauseSettingsCard");
            ShellUiFactory.Place(_pauseSettingsCard, Vector2.zero, new Vector2(520f, 454f));
            ShellUiFactory.AttachModalPopIn(_pauseSettingsCard, 0.88f, 0.18f);
            var settingsBg = _pauseSettingsCard.gameObject.AddComponent<Image>();
            settingsBg.sprite = ShellUiFactory.WhiteSprite;
            settingsBg.color = ShellUiFactory.Paper;
            settingsBg.raycastTarget = true;

            ShellUiFactory.AddCornerOrnaments(_pauseSettingsCard, ShellUiFactory.BronzeGold, 12f, 22f, 2f);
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

            var guideButton = ShellUiFactory.CreateButton(_pauseSettingsCard, "PauseGuideButton", "守卷指南 · 克制速查",
                () =>
                {
                    _showingPauseGuide = true;
                    SwitchPauseGuideTab(0);
                },
                ShellUiFactory.JadeTeal, ShellUiFactory.PaperLight, 18);
            SetTopLeftBox(guideButton.GetComponent<RectTransform>(), 40f, 254f, 440f, 44f);

            var leaveButton = ShellUiFactory.CreateButton(_pauseSettingsCard, "PauseLeaveButton", "返回南山",
                () => _controller?.RequestLeaveConfirmation(), BrightGold, ShellUiFactory.Ink, 20);
            SetTopLeftBox(leaveButton.GetComponent<RectTransform>(), 40f, 310f, 440f, 52f);

            var resumeButton = ShellUiFactory.CreateButton(_pauseSettingsCard, "PauseResumeButton", "续笔",
                () => _controller?.SetPaused(false), ShellUiFactory.PaperShadow, ShellUiFactory.Ink, 21);
            SetTopLeftBox(resumeButton.GetComponent<RectTransform>(), 40f, 374f, 440f, 54f);

            _confirmLeaveCard = ShellUiFactory.CreateRect(_pauseModal, "ConfirmLeaveCard");
            ShellUiFactory.Place(_confirmLeaveCard, Vector2.zero, new Vector2(620f, 246f));
            ShellUiFactory.AttachModalPopIn(_confirmLeaveCard, 0.88f, 0.18f);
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

            BuildPauseGuideCard();
            _confirmLeaveCard.gameObject.SetActive(false);
            _pauseModal.gameObject.SetActive(false);
        }

        private void BuildPauseGuideCard()
        {
            _pauseGuideCard = ShellUiFactory.CreateRect(_pauseModal, "PauseGuideCard");
            ShellUiFactory.Place(_pauseGuideCard, Vector2.zero, new Vector2(780f, 470f));
            ShellUiFactory.AttachModalPopIn(_pauseGuideCard, 0.90f, 0.18f);
            var bg = _pauseGuideCard.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.WhiteSprite;
            bg.color = ShellUiFactory.Paper;
            bg.raycastTarget = true;
            ShellUiFactory.AddCornerOrnaments(_pauseGuideCard, ShellUiFactory.Cinnabar, 12f, 24f, 2.5f);

            var header = ShellUiFactory.CreateText(_pauseGuideCard, "GuideHeader", "山海守卷指南", 28,
                ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetTopLeftBox(header.rectTransform, 30f, 16f, 720f, 38f);

            var tabTitles = new[] { "一 · 四塔与专精", "二 · 神通与古迹", "三 · 试炼与九尾" };
            for (var i = 0; i < 3; i++)
            {
                var captured = i;
                var tabBtn = ShellUiFactory.CreateButton(_pauseGuideCard, $"PauseGuideTab_{i}", tabTitles[i],
                    () => SwitchPauseGuideTab(captured), DeepTealLight, ShellUiFactory.Paper, 17);
                SetTopLeftBox(tabBtn.GetComponent<RectTransform>(), 42f + i * 238f, 64f, 220f, 42f);
                _pauseGuideTabBgs[i] = tabBtn.GetComponent<Image>();
            }

            var contentBox = ShellUiFactory.CreateImage(_pauseGuideCard, "GuideBodyBox",
                ShellUiFactory.WhiteSprite, ShellUiFactory.PaperLight);
            SetTopLeftBox(contentBox.rectTransform, 42f, 118f, 696f, 268f);

            _pauseGuideHeadingText = ShellUiFactory.CreateText(contentBox.rectTransform, "GuideSubHeading",
                string.Empty, 21, ShellUiFactory.Cinnabar, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeftBox(_pauseGuideHeadingText.rectTransform, 22f, 14f, 650f, 30f);

            _pauseGuideBodyText = ShellUiFactory.CreateText(contentBox.rectTransform, "GuideBodyText",
                string.Empty, 18, ShellUiFactory.Ink, TextAnchor.UpperLeft);
            _pauseGuideBodyText.lineSpacing = 1.25f;
            SetTopLeftBox(_pauseGuideBodyText.rectTransform, 22f, 52f, 652f, 202f);

            var backBtn = ShellUiFactory.CreateButton(_pauseGuideCard, "PauseGuideBackButton", "返回小憩",
                () => _showingPauseGuide = false, BrightCinnabar, ShellUiFactory.Paper, 20);
            SetTopLeftBox(backBtn.GetComponent<RectTransform>(), 270f, 400f, 240f, 50f);

            _pauseGuideCard.gameObject.SetActive(false);
        }

        private void SwitchPauseGuideTab(int tabIndex)
        {
            _pauseGuideTabIndex = Mathf.Clamp(tabIndex, 0, 2);
            for (var i = 0; i < 3; i++)
            {
                if (_pauseGuideTabBgs[i] != null)
                {
                    _pauseGuideTabBgs[i].color = i == _pauseGuideTabIndex ? BrightCinnabar : DeepTealLight;
                }
            }

            if (_pauseGuideTabIndex == 0)
            {
                _pauseGuideHeadingText.text = "【百工四塔克制与肆阶分宗专精】";
                _pauseGuideBodyText.text =
                    "· 机弩台：高频点射、主力防空，克制飞行「墨鸦」与轻甲「山獐/疾猿」。\n" +
                    "· 燧火台：范围爆燃清群，配合社兵聚怪威力倍增（不可对空）。\n" +
                    "· 司灵台：100%无视护甲且可对空，克制重甲「甲魈」与首领「讹火九尾」。\n" +
                    "· 社兵营：常驻三名甲士拦截陆行异兽，可随时「调集结点」封锁双路交汇口。\n" +
                    "· 升至叁阶后可择甲/乙两宗晋升肆阶，解锁8种独立冷却绝技！";
            }
            else if (_pauseGuideTabIndex == 1)
            {
                _pauseGuideHeadingText.text = "【正名双神通、击鼓催阵与山川古迹】";
                _pauseGuideBodyText.text =
                    "· 朱批天火：全图落印空地通杀，并使幸存重甲与首领陷入「碎甲（0护甲）」！\n" +
                    "· 山社义勇：轻触任意山道急召双矛卫拦路，是拦截漏网疾猿的救场利器。\n" +
                    "· 击鼓催阵：当波次刷怪完毕后，轻触路线鼓印提前开波可获额外灵材赏金。\n" +
                    "· 山川古迹：每关皆设两处可交互古迹（古钟震晕、烽燧扩程、神木落金、古碑碎甲），善加利用可事半功倍。";
            }
            else
            {
                _pauseGuideHeadingText.text = "【三阶试炼模式与终章首领·讹火九尾】";
                _pauseGuideBodyText.text =
                    "· 正名正卷：标准20点气数，通关获1-3★星章，可在大地图「卷印天赋阁」强化全军。\n" +
                    "· 铁血试炼 / 孤印绝境：正卷≥1★解锁！仅1点气数（零漏怪），分别考验+15%强敌与限升叁阶的纯正布阵功底，胜者授专属朱印金章。\n" +
                    "· 讹火九尾（第七关首领）：周期释放「浊墨狐火障」疗愈群兽并灼烧社兵；半血觉醒「九尾怒焰」狂暴加速并召双路墨鸦，须留天火与防空集火破之！";
            }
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

            var subtitleKey = $"{_controller.HasBackgroundArt}|{level.ChallengeMode}|{level.MaxAllowedTowerLevel}";
            if (!string.Equals(_cachedSubtitleKey, subtitleKey, StringComparison.Ordinal))
            {
                _cachedSubtitleKey = subtitleKey;
                if (!_controller.HasBackgroundArt)
                {
                    _subtitleText.text = "玩法草图 · 美术待制作";
                    _subtitleText.color = PaperLightCaption;
                }
                else if (level.ChallengeMode == BattleChallengeMode.IronTrial)
                {
                    _subtitleText.text = "【铁血试炼】 零漏挑战 · 敌血+15%";
                    _subtitleText.color = BrightGold;
                }
                else if (level.ChallengeMode == BattleChallengeMode.LoneSeal)
                {
                    _subtitleText.text = "【孤印绝境】 零漏挑战 · 限升叁阶";
                    _subtitleText.color = BrightGold;
                }
                else
                {
                    _subtitleText.text = $"南山全卷 · v{Application.version}";
                    _subtitleText.color = PaperLightCaption;
                }
            }

            if (_cachedGold != battle.Gold)
            {
                if (_cachedGold != int.MinValue && battle.Gold > _cachedGold)
                {
                    _goldStatFeedback?.TriggerGainBounce();
                }

                _cachedGold = battle.Gold;
                _goldValueText.text = $"灵材  {battle.Gold}";
            }

            if (_cachedLives != battle.Lives)
            {
                if (_cachedLives != int.MinValue && battle.Lives < _cachedLives)
                {
                    _livesStatFeedback?.TriggerLossShake();
                }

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
            var hasUnitInspected = _controller.TryGetSelectedEnemy(out _) || _controller.TryGetSelectedGuard(out _);
            var shouldShow = !showingStory &&
                             !paused &&
                             _controller.SelectedSiteIndex < 0 &&
                             !hasUnitInspected &&
                             _controller.RallyPickSiteIndex < 0 &&
                             !_controller.ActiveSkillPick.HasValue &&
                             battle.CanStartWave;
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
                _waveBriefCard.sizeDelta = new Vector2(640f, height);
                _waveBriefHeaderText.text = $"下一波 · {level.Waves[waveIndex].DisplayName}    布阵后开波";
                _waveBriefRoutesText.text = _controller.GetWaveBrief(waveIndex);
            }
        }

        private void SyncNotice()
        {
            string notice;
            if (_controller.ActiveSkillPick.HasValue)
            {
                notice = _controller.ActiveSkillPick.Value == PrototypeActiveSkillKind.SkyfireSeal
                    ? "轻触战场落印「朱批天火」· 空地通杀并破甲（再点印章取消）"
                    : "轻触山道召集「山社义勇」· 双卫驻守拦路（再点印章取消）";
            }
            else if (_controller.RallyPickSiteIndex >= 0)
            {
                notice = "轻触青圈内的道路迁驻社兵（点圈外取消）";
            }
            else
            {
                notice = _controller.ActiveNotice;
            }

            var hasNotice = !string.IsNullOrEmpty(notice);
            if (hasNotice)
            {
                var anyTopContextualOpen = IsContextualPanelDockedAtTop &&
                    ((_towerPickerPanel != null && _towerPickerPanel.gameObject.activeSelf) ||
                     (_towerActionPanel != null && _towerActionPanel.gameObject.activeSelf) ||
                     (_unitInspectorPanel != null && _unitInspectorPanel.gameObject.activeSelf));
                if (anyTopContextualOpen)
                {
                    _noticeBanner.anchorMin = new Vector2(0.5f, 0f);
                    _noticeBanner.anchorMax = new Vector2(0.5f, 0f);
                    _noticeBanner.pivot = new Vector2(0.5f, 0f);
                    _noticeBanner.anchoredPosition = new Vector2(0f, 22f);
                }
                else
                {
                    _noticeBanner.anchorMin = new Vector2(0.5f, 1f);
                    _noticeBanner.anchorMax = new Vector2(0.5f, 1f);
                    _noticeBanner.pivot = new Vector2(0.5f, 1f);
                    _noticeBanner.anchoredPosition = new Vector2(0f, -112f);
                }
            }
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

        private void SyncActiveSkills(
            PrototypeBattle battle,
            bool showingStory,
            bool paused,
            int speedMultiplier)
        {
            var showDock = !showingStory && !paused && battle.Outcome == PrototypeBattleOutcome.InProgress;
            if (_skillDock.gameObject.activeSelf != showDock)
            {
                _skillDock.gameObject.SetActive(showDock);
            }

            if (!showDock)
            {
                return;
            }

            var ticksPerRealSec = 30f * FirstBattleController.LiveBattlePaceScale * Mathf.Max(1, speedMultiplier);
            for (var index = 0; index < _skillSlots.Length; index++)
            {
                var slot = _skillSlots[index];
                if (slot == null)
                {
                    continue;
                }

                var remainingTicks = battle.GetSkillCooldownRemainingTicks(slot.Kind);
                var totalTicks = battle.GetEffectiveSkillCooldownDurationTicks(slot.Kind);
                var ready = remainingTicks <= 0;
                var armed = ready && _controller.ActiveSkillPick.HasValue && _controller.ActiveSkillPick.Value == slot.Kind;

                if (slot.CachedReady != ready || slot.CachedArmed != armed)
                {
                    slot.CachedReady = ready;
                    slot.CachedArmed = armed;
                    slot.CardBackground.color = armed
                        ? new Color(0.24f, 0.17f, 0.08f, 0.97f)
                        : (ready ? PanelInk : new Color(0.06f, 0.10f, 0.11f, 0.90f));
                    slot.ArmedGlow.gameObject.SetActive(armed);
                    slot.CooldownVeil.gameObject.SetActive(!ready);
                    slot.CooldownText.gameObject.SetActive(!ready);
                }

                if (armed)
                {
                    var pulse = ExperienceSettings.ReducedMotion
                        ? 0.65f
                        : 0.45f + 0.30f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f));
                    slot.ArmedGlow.color = new Color(BrightGold.r, BrightGold.g, BrightGold.b, pulse);
                }

                if (!ready)
                {
                    var ratio = totalTicks > 0 ? Mathf.Clamp01((float)remainingTicks / totalTicks) : 0f;
                    slot.CooldownVeil.anchorMax = new Vector2(1f, ratio);
                    var displaySec = Mathf.Max(1, Mathf.CeilToInt(remainingTicks / ticksPerRealSec));
                    if (slot.CachedDisplaySeconds != displaySec)
                    {
                        slot.CachedDisplaySeconds = displaySec;
                        slot.CooldownText.text = $"{displaySec}s";
                    }
                }
            }
        }

        private void SyncTowerPanels(
            PrototypeBattle battle,
            BalanceTable balance,
            bool showingStory,
            bool paused)
        {
            var selectedSite = _controller.SelectedSiteIndex;
            if (showingStory || paused || selectedSite < 0 ||
                _controller.RallyPickSiteIndex >= 0 || _controller.ActiveSkillPick.HasValue)
            {
                if (_towerPickerPanel.gameObject.activeSelf) _towerPickerPanel.gameObject.SetActive(false);
                if (_towerActionPanel.gameObject.activeSelf) _towerActionPanel.gameObject.SetActive(false);
                if (_unitInspectorPanel == null || !_unitInspectorPanel.gameObject.activeSelf)
                {
                    IsContextualPanelDockedAtTop = false;
                }
                return;
            }

            var level = _controller.Level;
            var dockAtTop = level != null &&
                            selectedSite >= 0 &&
                            selectedSite < level.BuildSites.Count &&
                            level.BuildSites[selectedSite].Y > 0.54f;
            IsContextualPanelDockedAtTop = dockAtTop;

            if (_controller.TryGetSelectedTower(out var selectedTower))
            {
                if (_towerPickerPanel.gameObject.activeSelf) _towerPickerPanel.gameObject.SetActive(false);
                DockContextualPanel(_towerActionPanel, dockAtTop);
                if (!_towerActionPanel.gameObject.activeSelf) _towerActionPanel.gameObject.SetActive(true);
                SyncSelectedTowerPanel(battle, balance, selectedTower);
                return;
            }

            if (_towerActionPanel.gameObject.activeSelf) _towerActionPanel.gameObject.SetActive(false);
            DockContextualPanel(_towerPickerPanel, dockAtTop);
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
            var stats = battle.GetEffectiveTowerStats(tower);
            var isMaster = tower.IsSpecialized;
            var atLinearCap = !isMaster && tower.Level >= PrototypeBattle.MaxTowerLevel;
            var isChoosingSpec = atLinearCap && battle.IsSpecializationAllowed;
            var isModeCappedAtLv3 = atLinearCap && !battle.IsSpecializationAllowed;
            var baseAtlas = _controller.TowerBaseAtlas;
            var specAtlas = _controller.TowerSpecializationAtlas;

            var refund = (int)Math.Floor((tower.TotalInvested * Math.Round(balance.SellRefundRatio, 4)) + 1e-9d);
            var towerChanged = _cachedActionSite != tower.SiteIndex ||
                               _cachedActionKind != tower.Kind ||
                               _cachedActionLevel != tower.Level ||
                               _cachedActionSpec != tower.Specialization;

            if (towerChanged)
            {
                _cachedActionSite = tower.SiteIndex;
                _cachedActionKind = tower.Kind;
                _cachedActionLevel = tower.Level;
                _cachedActionSpec = tower.Specialization;
                _cachedSkillQuarterSecs = int.MinValue;

                if (isMaster)
                {
                    var activeSpec = balance.GetTowerSpecialization(tower.Kind, tower.Specialization);
                    _selectedTowerPreview.texture = specAtlas != null ? specAtlas : baseAtlas;
                    _selectedTowerPreview.enabled = _selectedTowerPreview.texture != null;
                    _selectedTowerPreview.uvRect = specAtlas != null
                        ? PaintedTowerCrew.GetSpecializationUvRect(tower.Kind, tower.Specialization)
                        : PaintedTowerCrew.GetBaseUvRect(tower.Kind, 3);
                    _selectedTowerTitleText.text = $"{activeSpec.DisplayName} · 肆";
                    if (tower.Kind == TowerArchetype.SheBing)
                    {
                        _selectedTowerStatsText.text =
                            $"{activeSpec.RoleTag}\n卫血 {activeSpec.GuardMaxHealth} · 护甲 {activeSpec.GuardArmor}\n矛伤 {activeSpec.Damage} · 整备 {Mathf.RoundToInt(activeSpec.GuardRespawnDurationTicks / 30f)}s";
                    }
                    else
                    {
                        _selectedTowerStatsText.text =
                            $"{activeSpec.RoleTag}\n伤害 {stats.Damage} · 射程 {Mathf.RoundToInt(stats.Range * 100f)}%";
                    }

                    _masterSkillTitleText.text = $"绝技 · {activeSpec.SkillName}";
                    _masterSkillSummaryText.text = activeSpec.SkillSummary;
                }
                else
                {
                    var previewLevel = atLinearCap ? 3 : tower.Level + 1;
                    _selectedTowerPreview.texture = baseAtlas;
                    _selectedTowerPreview.enabled = baseAtlas != null;
                    _selectedTowerPreview.uvRect = PaintedTowerCrew.GetBaseUvRect(tower.Kind, previewLevel);
                    _selectedTowerTitleText.text =
                        $"{def.DisplayName} · {FirstBattleController.FormatTierNumeral(tower.Level)}";
                    if (isChoosingSpec)
                    {
                        _selectedTowerStatsText.text = tower.Kind == TowerArchetype.SheBing
                            ? $"卫血 {balance.GetGuardStats(3).MaxHealth} · 矛伤 {stats.Damage}\n择一宗脉晋升肆阶"
                            : $"伤害 {stats.Damage} · 射程 {Mathf.RoundToInt(stats.Range * 100f)}%\n择一宗脉晋升肆阶";
                        PopulateSpecializationChoiceCard(_specCards[0], balance.GetTowerSpecialization(tower.Kind, TowerSpecializationBranch.BranchA), specAtlas);
                        PopulateSpecializationChoiceCard(_specCards[1], balance.GetTowerSpecialization(tower.Kind, TowerSpecializationBranch.BranchB), specAtlas);
                    }
                    else if (isModeCappedAtLv3)
                    {
                        _selectedTowerStatsText.text =
                            $"伤害 {stats.Damage} · 射程 {Mathf.RoundToInt(stats.Range * 100f)}%\n孤印绝境限升叁阶";
                        _upgradeButtonLabel.text = "孤印限叁阶";
                    }
                    else
                    {
                        _selectedTowerStatsText.text =
                            $"伤害 {stats.Damage} · 射程 {Mathf.RoundToInt(stats.Range * 100f)}%";
                        _upgradeButtonLabel.text = $"升级 · {stats.UpgradeCost}";
                    }
                }

                LayoutTowerActionButtons(
                    tower.Kind == TowerArchetype.SheBing,
                    isChoosingSpec: isChoosingSpec,
                    isMasterSpecialized: isMaster);
            }

            if (!isMaster && !isChoosingSpec)
            {
                var upgradeAffordable = !isModeCappedAtLv3 && battle.Gold >= stats.UpgradeCost;
                if (towerChanged || _cachedUpgradeAffordable != upgradeAffordable)
                {
                    _cachedUpgradeAffordable = upgradeAffordable;
                    _upgradeButton.interactable = upgradeAffordable;
                    _upgradeButtonImage.color = !upgradeAffordable ? DeepTealLight : BrightGold;
                    _upgradeButtonLabel.color = !upgradeAffordable ? ShellUiFactory.Paper : ShellUiFactory.Ink;
                }
            }
            else if (isChoosingSpec)
            {
                SyncSpecializationCardAffordability(_specCards[0], battle.Gold, balance.GetTowerSpecialization(tower.Kind, TowerSpecializationBranch.BranchA), towerChanged);
                SyncSpecializationCardAffordability(_specCards[1], battle.Gold, balance.GetTowerSpecialization(tower.Kind, TowerSpecializationBranch.BranchB), towerChanged);
            }
            else
            {
                var activeSpec = balance.GetTowerSpecialization(tower.Kind, tower.Specialization);
                var totalTicks = Mathf.Max(1, tower.SkillCooldownDurationTicks > 0 ? tower.SkillCooldownDurationTicks : activeSpec.SkillCooldownTicks);
                var remTicks = Mathf.Max(0, tower.SkillCooldownRemainingTicks);
                var readyRatio = 1f - Mathf.Clamp01((float)remTicks / totalTicks);
                _masterSkillBarFill.anchorMax = new Vector2(readyRatio, 1f);

                var ticksPerSec = 30f * FirstBattleController.LiveBattlePaceScale * Mathf.Max(1, _controller.SpeedMultiplier);
                var quarterSecs = remTicks <= 0 ? 0 : Mathf.Max(1, Mathf.CeilToInt((remTicks / ticksPerSec) * 2f));
                if (_cachedSkillQuarterSecs != quarterSecs)
                {
                    _cachedSkillQuarterSecs = quarterSecs;
                    if (quarterSecs == 0)
                    {
                        _masterSkillCooldownText.text = "已蓄满 · 待敌触发";
                        _masterSkillCooldownText.color = BrightGold;
                        _masterSkillBarFillImage.color = BrightGold;
                    }
                    else
                    {
                        var secVal = quarterSecs * 0.5f;
                        _masterSkillCooldownText.text = $"回气 {secVal:0.0}s";
                        _masterSkillCooldownText.color = ShellUiFactory.Paper;
                        _masterSkillBarFillImage.color = new Color(0.24f, 0.78f, 0.76f, 1f);
                    }
                }
            }

            if (towerChanged || _cachedActionRefund != refund)
            {
                _cachedActionRefund = refund;
                _sellButtonLabel.text = $"出售 · 返还 {refund}";
            }
        }

        private static void PopulateSpecializationChoiceCard(
            SpecializationChoiceCard card,
            TowerSpecializationDefinition spec,
            Texture2D specAtlas)
        {
            card.Icon.texture = specAtlas;
            card.Icon.enabled = specAtlas != null;
            if (specAtlas != null)
            {
                card.Icon.uvRect = PaintedTowerCrew.GetSpecializationUvRect(spec.TowerKind, spec.Branch);
            }

            card.TitleCostText.text = $"{spec.DisplayName} · {spec.SpecializationCost}";
            card.RoleTagText.text = spec.RoleTag;
            var statLead = spec.TowerKind == TowerArchetype.SheBing
                ? $"血{spec.GuardMaxHealth} 甲{spec.GuardArmor} 伤{spec.Damage}"
                : $"伤{spec.Damage} 程{Mathf.RoundToInt(spec.Range * 100f)}%";
            card.SkillDescText.text = $"{statLead}\n【{spec.SkillName}】{spec.SkillSummary}";
            card.CachedAffordable = null;
        }

        private static void SyncSpecializationCardAffordability(
            SpecializationChoiceCard card,
            int currentGold,
            TowerSpecializationDefinition spec,
            bool force)
        {
            var affordable = currentGold >= spec.SpecializationCost;
            if (!force && card.CachedAffordable == affordable)
            {
                return;
            }

            card.CachedAffordable = affordable;
            card.Button.interactable = affordable;
            card.Background.color = affordable ? ShellUiFactory.Paper : DeepTealLight;
            card.TitleCostText.color = affordable ? ShellUiFactory.Ink : ShellUiFactory.Paper;
            card.SkillDescText.color = affordable ? ShellUiFactory.MutedInk : PaperLightCaption;
            card.Icon.color = affordable ? Color.white : new Color(0.62f, 0.65f, 0.65f, 0.86f);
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
                _showingPauseGuide = false;
                return;
            }

            var confirmingLeave = _controller.IsConfirmingLeave;
            var showGuide = !confirmingLeave && _showingPauseGuide;
            var showSettings = !confirmingLeave && !_showingPauseGuide;
            if (_pauseSettingsCard.gameObject.activeSelf != showSettings)
            {
                _pauseSettingsCard.gameObject.SetActive(showSettings);
            }

            if (_pauseGuideCard != null && _pauseGuideCard.gameObject.activeSelf != showGuide)
            {
                _pauseGuideCard.gameObject.SetActive(showGuide);
            }

            if (_confirmLeaveCard.gameObject.activeSelf != confirmingLeave)
            {
                _confirmLeaveCard.gameObject.SetActive(confirmingLeave);
            }

            if (showSettings)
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
