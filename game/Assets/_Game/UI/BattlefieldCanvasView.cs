using System;
using System.Collections.Generic;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// Native uGUI battlefield viewport mounted at sibling index 0 of <c>Shell Canvas</c>,
    /// directly underneath <see cref="BattleHudView"/>. Composites the painted landscape map,
    /// ground tactical rings (build sites, tower attack range, barracks rally command radius,
    /// route entry/exit seals, active skill impact rings), the 3D/2.5D model <see cref="RenderTexture"/>,
    /// floating unit health bars with armor-break talismans and summoned-militia duration strips,
    /// interactive route incoming-wave drum seals, pooled floating bounty/status popups, and
    /// gate-leak cinnabar edge warnings inside one unified uGUI render pass.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattlefieldCanvasView : MonoBehaviour
    {
        private const int MaxFloatingPopups = 24;

        /// <summary>
        /// Mounted directly on <c>BattlefieldCanvasRoot</c> inside <c>Shell Canvas</c> so
        /// <see cref="GraphicRaycaster"/> and <see cref="ExecuteEvents"/> deliver touch/mouse
        /// pointer events straight from the raycast target <see cref="Image"/>.
        /// </summary>
        private sealed class CanvasPointerRelay :
            MonoBehaviour,
            IPointerDownHandler,
            IPointerUpHandler,
            IDragHandler,
            IPointerClickHandler
        {
            private BattlefieldCanvasView _owner;
            private readonly HashSet<int> _tapCandidates = new HashSet<int>();

            public void Bind(BattlefieldCanvasView owner)
            {
                _owner = owner;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (eventData.button == PointerEventData.InputButton.Left)
                    _tapCandidates.Add(eventData.pointerId);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (eventData.button == PointerEventData.InputButton.Left && ExceededTapDrift(eventData))
                {
                    _tapCandidates.Remove(eventData.pointerId);
                    eventData.eligibleForClick = false;
                }
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (eventData.button == PointerEventData.InputButton.Left && !_tapCandidates.Remove(eventData.pointerId))
                    eventData.eligibleForClick = false;
            }

            private void OnDisable() => _tapCandidates.Clear();

            public void OnPointerClick(PointerEventData eventData) => _owner?.HandleCanvasPointerClick(eventData);
        }

        private static readonly Color JadeRallyFill = new Color(0.16f, 0.68f, 0.62f, 0.14f);
        private static readonly Color JadeRallyRing = new Color(0.32f, 0.88f, 0.78f, 0.86f);
        private static readonly Color GuardHealthFill = new Color(0.20f, 0.72f, 0.68f, 1f);
        private static readonly Color MilitiaHealthFill = new Color(0.28f, 0.86f, 0.76f, 1f);
        private static readonly Color EnemyHealthFill = new Color(0.82f, 0.25f, 0.19f, 1f);
        private static readonly Color ArmorBrokenBadgeColor = new Color(0.24f, 0.90f, 0.82f, 0.98f);
        private static readonly Color ArmorIntactBadgeColor = new Color(0.23f, 0.28f, 0.34f, 0.96f);
        private static readonly Color ArmorBrokenFrameColor = new Color(0.28f, 0.88f, 0.80f, 1f);

        private sealed class SiteVisual
        {
            public RectTransform Root;
            public Image PadRing;
            public Image SelectionFill;
            public Image FlashRing;
            public RectTransform TierBadgeRoot;
            public Text TierText;
            public int CachedLevel = -1;
        }

        private sealed class HealthBarVisual
        {
            public RectTransform Root;
            public Image Frame;
            public Image FillImage;
            public RectTransform Fill;
            public float MaxFillWidth;
            public RectTransform ArmorBadgeRoot;
            public Image ArmorBadgeBg;
            public Text ArmorBadgeText;
            public int CachedBadgeMode = -1;
            public RectTransform StatusTagRoot;
            public Image StatusTagBg;
            public Text StatusTagText;
            public int CachedStatusMode = -1;
            public RectTransform SubBarRoot;
            public RectTransform SubBarFill;
        }

        private sealed class LandmarkVisual
        {
            public int LandmarkIndex;
            public BattlefieldLandmarkDefinition Definition;
            public RectTransform AnchorRoot;
            public Image ActiveAuraRing;
            public Image BeaconFlameOuter;
            public Image BeaconFlameInner;
            public RectTransform PlaqueButtonRoot;
            public Image PlaqueBg;
            public Button Button;
            public Text ActionText;
            public Text SubText;
            public int CachedStateCode = int.MinValue;
            public int CachedCooldownSec = int.MinValue;
        }

        private sealed class AmbientScrollMote
        {
            public RectTransform Rect;
            public Image Image;
            public float BaseY;
            public float Speed;
            public float Phase;
            public float BaseAlpha;
            public bool IsGoldenLeaf;
        }

        private sealed class RouteWaveSealVisual
        {
            public int PathIndex;
            public NormalizedPoint AnchorPoint;
            public RectTransform Root;
            public Image AuraGlow;
            public Image Disc;
            public Image OuterRing;
            public Button Button;
            public UiTactileSpring Spring;
            public Text ActionText;
            public Text CountText;
            public RectTransform ThreatRibbon;
            public Text ThreatText;
            public int CachedWaveIndex = -1;
            public bool? CachedEarlyMode;
            public int CachedRouteCount = -1;
        }

        private sealed class FloatingPopupSlot
        {
            public RectTransform Root;
            public Image PillBg;
            public Text Label;
            public Shadow Shadow;
            public Vector2 StartViewport;
            public Color BaseTextColor;
            public Color BasePillColor;
            public float SpawnRealtime;
            public float Duration;
            public float RisePixels;
            public bool Active;
        }

        private FirstBattleController _controller;
        private RectTransform _root;
        private RectTransform _mapContainer;
        private RawImage _backgroundImage;
        private RectTransform _greyboxRoadsRoot;
        private RectTransform _entryExitRoot;
        private RectTransform _groundSitesRoot;
        private RectTransform _selectedRangeRoot;
        private Image _selectedRangeFill;
        private Image _selectedRangeRing;
        private RectTransform _rallyRangeRoot;
        private Image _rallyRangeFill;
        private Image _rallyRangeRing;
        private RectTransform _rallyAnchorMarker;
        private RectTransform _skillImpactRingsRoot;
        private Image _skyfireCastRing;
        private Image _militiaCastRing;
        private Image _landmarkPulseRing;
        private RectTransform _unitFootHalosRoot;
        private RectTransform _selectedUnitRingRoot;
        private Image _selectedUnitOuterRing;
        private Image _selectedUnitInnerFill;
        private RectTransform _landmarksRoot;
        private RectTransform _ambientScrollRoot;
        private RawImage _modelLayerImage;
        private RectTransform _tierBadgesRoot;
        private RectTransform _healthBarsRoot;
        private RectTransform _routeSealsRoot;
        private RectTransform _floatingPopupsRoot;
        private Text _leftFooterText;
        private Text _rightFooterText;
        private RectTransform _skillAimingFrameRoot;
        private readonly Image[] _skillAimingBorders = new Image[4];
        private RectTransform _leakVignetteRoot;
        private readonly Image[] _leakVignetteBorders = new Image[4];

        private readonly List<SiteVisual> _siteVisuals = new List<SiteVisual>(20);
        private readonly List<HealthBarVisual> _enemyHealthPool = new List<HealthBarVisual>(32);
        private readonly List<HealthBarVisual> _guardHealthPool = new List<HealthBarVisual>(16);
        private readonly List<RouteWaveSealVisual> _routeSeals = new List<RouteWaveSealVisual>(4);
        private readonly List<LandmarkVisual> _landmarkVisuals = new List<LandmarkVisual>(4);
        private readonly List<Image> _footHaloPool = new List<Image>(24);
        private readonly List<AmbientScrollMote> _ambientMotes = new List<AmbientScrollMote>(6);
        private readonly List<FloatingPopupSlot> _popupPool = new List<FloatingPopupSlot>(MaxFloatingPopups);
        private int _nextPopupOverwriteIndex;

        private PrototypeLevelDefinition _builtForLevel;
        private float _appliedViewportAspect = -1f;

        public RectTransform Root => _root;

        public RectTransform MapContainer => _mapContainer;

        public bool IsVisible => _root != null && _root.gameObject.activeSelf;

        public int ActivePopupCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < _popupPool.Count; i++)
                {
                    if (_popupPool[i].Active)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public void Build(RectTransform canvasRoot)
        {
            if (canvasRoot == null)
            {
                throw new ArgumentNullException(nameof(canvasRoot));
            }

            _root = ShellUiFactory.CreateRect(canvasRoot, "BattlefieldCanvasRoot");
            ShellUiFactory.Stretch(_root);
            var backdrop = _root.gameObject.AddComponent<Image>();
            backdrop.sprite = ShellUiFactory.WhiteSprite;
            backdrop.color = ShellUiFactory.DeepTeal;
            backdrop.raycastTarget = true;
            _root.gameObject.AddComponent<CanvasPointerRelay>().Bind(this);

            _mapContainer = ShellUiFactory.CreateRect(_root, "BattleMapProjection");
            ShellUiFactory.Stretch(_mapContainer);

            var bgRect = ShellUiFactory.CreateRect(_mapContainer, "BattleBackgroundImage");
            ShellUiFactory.Stretch(bgRect);
            _backgroundImage = bgRect.gameObject.AddComponent<RawImage>();
            _backgroundImage.raycastTarget = false;

            _greyboxRoadsRoot = ShellUiFactory.CreateRect(_mapContainer, "GreyboxRoadsLayer");
            ShellUiFactory.Stretch(_greyboxRoadsRoot);

            _entryExitRoot = ShellUiFactory.CreateRect(_mapContainer, "RouteEntryExitLayer");
            ShellUiFactory.Stretch(_entryExitRoot);

            _selectedRangeRoot = ShellUiFactory.CreateRect(_mapContainer, "SelectedTowerRange");
            _selectedRangeRoot.sizeDelta = new Vector2(200f, 200f);
            _selectedRangeFill = ShellUiFactory.CreateImage(_selectedRangeRoot, "Fill",
                ShellUiFactory.CircleSprite, new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.15f));
            ShellUiFactory.Stretch(_selectedRangeFill.rectTransform);
            _selectedRangeRing = ShellUiFactory.CreateImage(_selectedRangeRoot, "Ring",
                ShellUiFactory.RingSprite, new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.74f));
            ShellUiFactory.Stretch(_selectedRangeRing.rectTransform);
            _selectedRangeRoot.gameObject.SetActive(false);

            _rallyRangeRoot = ShellUiFactory.CreateRect(_mapContainer, "BarracksRallyRadius");
            _rallyRangeRoot.sizeDelta = new Vector2(240f, 240f);
            _rallyRangeFill = ShellUiFactory.CreateImage(_rallyRangeRoot, "Fill",
                ShellUiFactory.CircleSprite, JadeRallyFill);
            ShellUiFactory.Stretch(_rallyRangeFill.rectTransform);
            _rallyRangeRing = ShellUiFactory.CreateImage(_rallyRangeRoot, "Ring",
                ShellUiFactory.RingSprite, JadeRallyRing);
            ShellUiFactory.Stretch(_rallyRangeRing.rectTransform);
            _rallyRangeRoot.gameObject.SetActive(false);

            _rallyAnchorMarker = ShellUiFactory.CreateRect(_mapContainer, "BarracksRallyAnchor");
            _rallyAnchorMarker.sizeDelta = new Vector2(36f, 36f);
            var markerRing = ShellUiFactory.CreateImage(_rallyAnchorMarker, "Ring",
                ShellUiFactory.RingSprite, JadeRallyRing);
            ShellUiFactory.Stretch(markerRing.rectTransform);
            var markerDot = ShellUiFactory.CreateImage(_rallyAnchorMarker, "CenterDot",
                ShellUiFactory.CircleSprite, ShellUiFactory.Gold);
            ShellUiFactory.Place(markerDot.rectTransform, Vector2.zero, new Vector2(12f, 12f));
            _rallyAnchorMarker.gameObject.SetActive(false);

            _skillImpactRingsRoot = ShellUiFactory.CreateRect(_mapContainer, "SkillImpactRingsLayer");
            ShellUiFactory.Stretch(_skillImpactRingsRoot);
            _skyfireCastRing = ShellUiFactory.CreateImage(_skillImpactRingsRoot, "SkyfireCastSealRing",
                ShellUiFactory.DoubleRingSprite, ShellUiFactory.BrightGold);
            _skyfireCastRing.gameObject.SetActive(false);
            _militiaCastRing = ShellUiFactory.CreateImage(_skillImpactRingsRoot, "MilitiaCastSealRing",
                ShellUiFactory.DoubleRingSprite, JadeRallyRing);
            _militiaCastRing.gameObject.SetActive(false);
            _landmarkPulseRing = ShellUiFactory.CreateImage(_skillImpactRingsRoot, "LandmarkTriggerPulseRing",
                ShellUiFactory.DoubleRingSprite, ShellUiFactory.BrightGold);
            _landmarkPulseRing.gameObject.SetActive(false);

            _groundSitesRoot = ShellUiFactory.CreateRect(_mapContainer, "BuildSiteGroundRings");
            ShellUiFactory.Stretch(_groundSitesRoot);

            _unitFootHalosRoot = ShellUiFactory.CreateRect(_mapContainer, "UnitFootStatusHalosLayer");
            ShellUiFactory.Stretch(_unitFootHalosRoot);

            _selectedUnitRingRoot = ShellUiFactory.CreateRect(_mapContainer, "SelectedUnitGroundRing");
            _selectedUnitRingRoot.sizeDelta = new Vector2(68f, 44f);
            _selectedUnitInnerFill = ShellUiFactory.CreateImage(_selectedUnitRingRoot, "InnerFill",
                ShellUiFactory.CircleSprite, new Color(0.98f, 0.80f, 0.28f, 0.22f));
            ShellUiFactory.Stretch(_selectedUnitInnerFill.rectTransform);
            _selectedUnitOuterRing = ShellUiFactory.CreateImage(_selectedUnitRingRoot, "OuterRing",
                ShellUiFactory.DoubleRingSprite, new Color(0.99f, 0.84f, 0.34f, 0.94f));
            ShellUiFactory.Stretch(_selectedUnitOuterRing.rectTransform);
            _selectedUnitRingRoot.gameObject.SetActive(false);

            var modelRect = ShellUiFactory.CreateRect(_mapContainer, "BattleModelLayerImage");
            ShellUiFactory.Stretch(modelRect);
            _modelLayerImage = modelRect.gameObject.AddComponent<RawImage>();
            _modelLayerImage.raycastTarget = false;

            _ambientScrollRoot = ShellUiFactory.CreateRect(_mapContainer, "AmbientScrollAtmosphereLayer");
            ShellUiFactory.Stretch(_ambientScrollRoot);
            BuildAmbientScrollMotes();

            _tierBadgesRoot = ShellUiFactory.CreateRect(_mapContainer, "TowerTierBadgesLayer");
            ShellUiFactory.Stretch(_tierBadgesRoot);

            _landmarksRoot = ShellUiFactory.CreateRect(_mapContainer, "InteractiveLandmarksLayer");
            ShellUiFactory.Stretch(_landmarksRoot);

            _healthBarsRoot = ShellUiFactory.CreateRect(_mapContainer, "UnitHealthBarsLayer");
            ShellUiFactory.Stretch(_healthBarsRoot);

            _routeSealsRoot = ShellUiFactory.CreateRect(_mapContainer, "RouteWaveSealsLayer");
            ShellUiFactory.Stretch(_routeSealsRoot);

            _floatingPopupsRoot = ShellUiFactory.CreateRect(_mapContainer, "FloatingPopupsLayer");
            ShellUiFactory.Stretch(_floatingPopupsRoot);

            _leftFooterText = ShellUiFactory.CreateText(_root, "LeftScrollCaption",
                "双径  ·  妖物由此入卷", 17,
                new Color(ShellUiFactory.Paper.r, ShellUiFactory.Paper.g, ShellUiFactory.Paper.b, 0.55f),
                TextAnchor.MiddleLeft);
            _leftFooterText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _leftFooterText.rectTransform.anchorMax = new Vector2(0f, 0f);
            _leftFooterText.rectTransform.pivot = new Vector2(0f, 0f);
            _leftFooterText.rectTransform.anchoredPosition = new Vector2(24f, 10f);
            _leftFooterText.rectTransform.sizeDelta = new Vector2(260f, 26f);

            _rightFooterText = ShellUiFactory.CreateText(_root, "RightScrollCaption",
                string.Empty, 17,
                new Color(ShellUiFactory.Paper.r, ShellUiFactory.Paper.g, ShellUiFactory.Paper.b, 0.55f),
                TextAnchor.MiddleRight);
            _rightFooterText.rectTransform.anchorMin = new Vector2(1f, 0f);
            _rightFooterText.rectTransform.anchorMax = new Vector2(1f, 0f);
            _rightFooterText.rectTransform.pivot = new Vector2(1f, 0f);
            _rightFooterText.rectTransform.anchoredPosition = new Vector2(-24f, 10f);
            _rightFooterText.rectTransform.sizeDelta = new Vector2(300f, 26f);

            BuildEdgeIndicatorFrame("SkillAimingEdgeFrame", 3.5f, out _skillAimingFrameRoot, _skillAimingBorders);
            BuildEdgeIndicatorFrame("GateLeakVignette", 18f, out _leakVignetteRoot, _leakVignetteBorders);

            _root.gameObject.SetActive(false);
        }

        private void BuildEdgeIndicatorFrame(
            string name,
            float thickness,
            out RectTransform container,
            Image[] borders)
        {
            container = ShellUiFactory.CreateRect(_root, name);
            ShellUiFactory.Stretch(container);

            borders[0] = ShellUiFactory.CreateImage(container, "Top", ShellUiFactory.WhiteSprite, Color.clear);
            borders[0].rectTransform.anchorMin = new Vector2(0f, 1f);
            borders[0].rectTransform.anchorMax = new Vector2(1f, 1f);
            borders[0].rectTransform.pivot = new Vector2(0.5f, 1f);
            borders[0].rectTransform.offsetMin = new Vector2(0f, -thickness);
            borders[0].rectTransform.offsetMax = Vector2.zero;

            borders[1] = ShellUiFactory.CreateImage(container, "Bottom", ShellUiFactory.WhiteSprite, Color.clear);
            borders[1].rectTransform.anchorMin = new Vector2(0f, 0f);
            borders[1].rectTransform.anchorMax = new Vector2(1f, 0f);
            borders[1].rectTransform.pivot = new Vector2(0.5f, 0f);
            borders[1].rectTransform.offsetMin = Vector2.zero;
            borders[1].rectTransform.offsetMax = new Vector2(0f, thickness);

            borders[2] = ShellUiFactory.CreateImage(container, "Left", ShellUiFactory.WhiteSprite, Color.clear);
            borders[2].rectTransform.anchorMin = new Vector2(0f, 0f);
            borders[2].rectTransform.anchorMax = new Vector2(0f, 1f);
            borders[2].rectTransform.pivot = new Vector2(0f, 0.5f);
            borders[2].rectTransform.offsetMin = Vector2.zero;
            borders[2].rectTransform.offsetMax = new Vector2(thickness, 0f);

            borders[3] = ShellUiFactory.CreateImage(container, "Right", ShellUiFactory.WhiteSprite, Color.clear);
            borders[3].rectTransform.anchorMin = new Vector2(1f, 0f);
            borders[3].rectTransform.anchorMax = new Vector2(1f, 1f);
            borders[3].rectTransform.pivot = new Vector2(1f, 0.5f);
            borders[3].rectTransform.offsetMin = new Vector2(-thickness, 0f);
            borders[3].rectTransform.offsetMax = Vector2.zero;

            container.gameObject.SetActive(false);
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

            _builtForLevel = null;
            _appliedViewportAspect = -1f;
            DeactivateAllPopups();
            _root.SetAsFirstSibling();
            _root.gameObject.SetActive(true);
            RefreshView();
        }

        public void Hide()
        {
            if (_root == null)
            {
                return;
            }

            ReleaseBoundTextures();
            DeactivateAllPopups();
            _root.gameObject.SetActive(false);
        }

        public void ReleaseBoundTextures()
        {
            if (_backgroundImage != null)
            {
                _backgroundImage.texture = null;
            }

            if (_modelLayerImage != null)
            {
                _modelLayerImage.texture = null;
                _modelLayerImage.enabled = false;
            }

            _builtForLevel = null;
            _appliedViewportAspect = -1f;
        }

        private void OnDisable()
        {
            ReleaseBoundTextures();
        }

        private void OnDestroy()
        {
            ReleaseBoundTextures();
        }
        
        private static bool ExceededTapDrift(PointerEventData eventData)
        {
            var maxDrift = Screen.dpi > 0f ? Mathf.Clamp(Screen.dpi * 0.18f, 48f, 96f) : 48f;
            return (eventData.position - eventData.pressPosition).sqrMagnitude > maxDrift * maxDrift;
        }

        internal void HandleCanvasPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left ||
                !eventData.eligibleForClick || ExceededTapDrift(eventData))
            {
                return;
            }

            DispatchScreenTap(eventData.position, eventData.pressEventCamera);
        }

        public bool DispatchScreenTap(Vector2 screenPosition, Camera eventCamera = null)
        {
            if (!IsVisible || _controller == null || _controller.Battle == null || _mapContainer == null)
            {
                return false;
            }

            var parentCanvas = _root.GetComponentInParent<Canvas>();
            var rootCanvas = parentCanvas != null ? parentCanvas.rootCanvas : null;
            var resolvedCamera = rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? (rootCanvas.worldCamera != null ? rootCanvas.worldCamera : eventCamera)
                : null;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _mapContainer, screenPosition, resolvedCamera, out var localPoint))
            {
                return false;
            }

            var rect = _mapContainer.rect;
            if (rect.width <= 1f || rect.height <= 1f || !rect.Contains(localPoint))
            {
                return false;
            }

            var nx = (localPoint.x - rect.xMin) / rect.width;
            var ny = 1f - ((localPoint.y - rect.yMin) / rect.height);
            return _controller.HandleBattlefieldMapTap(nx, ny);
        }

        private void LateUpdate()
        {
            if (!IsVisible || _controller == null || _controller.Battle == null || _controller.Level == null)
            {
                return;
            }

            RefreshView();
        }

        public void RefreshView()
        {
            if (_root == null || _controller == null || _controller.Battle == null || _controller.Level == null)
            {
                return;
            }

            UpdateMapProjectionAnchors();

            var level = _controller.Level;
            var battle = _controller.Battle;
            var bgTex = _controller.BackgroundTexture;

            if (_backgroundImage.texture != bgTex)
            {
                _backgroundImage.texture = bgTex != null ? bgTex : ShellUiFactory.WhiteSprite.texture;
            }
            _backgroundImage.color = bgTex != null ? Color.white : ShellUiFactory.Paper;

            var modelRt = _controller.ModelRenderTexture;
            if (_modelLayerImage.texture != modelRt)
            {
                _modelLayerImage.texture = modelRt;
            }
            _modelLayerImage.enabled = modelRt != null;

            if (!ReferenceEquals(_builtForLevel, level))
            {
                RebuildStaticLevelVisuals(level, bgTex != null);
                _builtForLevel = level;
            }

            SyncBuildSites(level);
            SyncSelectedRangeAndRally(battle, level);
            SyncSkillCastAndEdgeFeedback();
            SyncLandmarks(battle);
            SyncRouteWaveSeals(battle, level);
            SyncSelectedUnitAndStatusHalos(battle);
            SyncHealthBars(battle);
            SyncAmbientScrollMotes();
            DrainAndAnimateFloatingPopups();
            SyncImpactShake();
        }

        private void SyncImpactShake()
        {
            if (_mapContainer == null || _controller == null)
            {
                return;
            }

            if (ExperienceSettings.ReducedMotion || _controller.ImpactShakeIntensity <= 0f)
            {
                if (_mapContainer.anchoredPosition != Vector2.zero)
                {
                    _mapContainer.anchoredPosition = Vector2.zero;
                }
                return;
            }

            var elapsed = Time.unscaledTime - _controller.ImpactShakeRealtime;
            var duration = Mathf.Max(0.05f, _controller.ImpactShakeDuration);
            if (elapsed < 0f || elapsed >= duration)
            {
                if (_mapContainer.anchoredPosition != Vector2.zero)
                {
                    _mapContainer.anchoredPosition = Vector2.zero;
                }
                return;
            }

            var progress = elapsed / duration;
            var damper = (1f - progress) * (1f - progress);
            var amp = _controller.ImpactShakeIntensity * damper;
            _mapContainer.anchoredPosition = new Vector2(
                Mathf.Sin(elapsed * 72f) * amp,
                Mathf.Cos(elapsed * 89f) * amp * 0.68f);
        }

        private void UpdateMapProjectionAnchors()
        {
            var rootRect = _root.rect;
            var width = rootRect.width > 1f ? rootRect.width : Mathf.Max(1f, Screen.width);
            var height = rootRect.height > 1f ? rootRect.height : Mathf.Max(1f, Screen.height);
            var viewportAspect = width / height;
            if (Mathf.Abs(viewportAspect - _appliedViewportAspect) < 0.0005f)
            {
                return;
            }

            _appliedViewportAspect = viewportAspect;
            var projection = FirstBattleController.ComputeMapProjectionRect(new Rect(0f, 0f, width, height));
            _mapContainer.anchorMin = new Vector2(0f, projection.yMin / height);
            _mapContainer.anchorMax = new Vector2(1f, projection.yMax / height);

            _mapContainer.pivot = new Vector2(0.5f, 0.5f);
            _mapContainer.offsetMin = Vector2.zero;
            _mapContainer.offsetMax = Vector2.zero;
        }

        private void RebuildStaticLevelVisuals(PrototypeLevelDefinition level, bool hasPaintedBackground)
        {
            ClearChildren(_greyboxRoadsRoot);
            ClearChildren(_entryExitRoot);
            ClearChildren(_groundSitesRoot);
            ClearChildren(_tierBadgesRoot);
            ClearChildren(_landmarksRoot);
            ClearChildren(_routeSealsRoot);
            _siteVisuals.Clear();
            _landmarkVisuals.Clear();
            _routeSeals.Clear();
            DeactivateAllPopups();

            _rightFooterText.text = $"{level.DisplayName}  ·  守住卷尾";

            if (!hasPaintedBackground)
            {
                BuildGreyboxRoadSegments(level);
            }

            if (level.Paths != null && level.Paths.Count > 0)
            {
                for (var pathIndex = 0; pathIndex < level.Paths.Count; pathIndex++)
                {
                    var path = level.Paths[pathIndex];
                    var points = path.Points;
                    if (points.Count == 0) continue;
                    var startRing = ShellUiFactory.CreateImage(_entryExitRoot, $"EntrySeal_{pathIndex}",
                        ShellUiFactory.RingSprite,
                        new Color(ShellUiFactory.Cinnabar.r, ShellUiFactory.Cinnabar.g, ShellUiFactory.Cinnabar.b, 0.78f));
                    AnchorAtMapPoint(startRing.rectTransform, points[0], new Vector2(68f, 68f));

                    var sealAnchor = ComputeRouteSealMapPoint(path, level.BuildSites);
                    _routeSeals.Add(CreateRouteWaveSealVisual(pathIndex, sealAnchor));
                }

                var firstPath = level.Paths[0].Points;
                var exitPoint = firstPath[firstPath.Count - 1];
                var exitRing = ShellUiFactory.CreateImage(_entryExitRoot, "GateExitSeal",
                    ShellUiFactory.DoubleRingSprite,
                    new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.85f));
                AnchorAtMapPoint(exitRing.rectTransform, exitPoint, new Vector2(74f, 74f));
            }

            for (var siteIndex = 0; siteIndex < level.BuildSites.Count; siteIndex++)
            {
                var sitePoint = level.BuildSites[siteIndex];
                var siteRoot = ShellUiFactory.CreateRect(_groundSitesRoot, $"BuildSiteGround_{siteIndex}");
                AnchorAtMapPoint(siteRoot, sitePoint, new Vector2(96f, 96f));

                var selectionFill = ShellUiFactory.CreateImage(siteRoot, "SelectionFill",
                    ShellUiFactory.CircleSprite,
                    new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.40f));
                ShellUiFactory.Place(selectionFill.rectTransform, Vector2.zero, new Vector2(78f, 78f));
                selectionFill.gameObject.SetActive(false);

                var padRing = ShellUiFactory.CreateImage(siteRoot, "PadRing",
                    ShellUiFactory.RingSprite,
                    new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.30f));
                ShellUiFactory.Place(padRing.rectTransform, Vector2.zero, new Vector2(46f, 46f));

                var flashRing = ShellUiFactory.CreateImage(siteRoot, "FlashRing",
                    ShellUiFactory.RingSprite,
                    new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.86f));
                ShellUiFactory.Place(flashRing.rectTransform, Vector2.zero, new Vector2(90f, 90f));
                flashRing.gameObject.SetActive(false);

                var badgeRoot = ShellUiFactory.CreateRect(_tierBadgesRoot, $"TowerTierBadge_{siteIndex}");
                AnchorAtMapPoint(badgeRoot, sitePoint, new Vector2(54f, 22f));
                badgeRoot.anchoredPosition = new Vector2(0f, -38f);
                var badgeBg = badgeRoot.gameObject.AddComponent<Image>();
                badgeBg.sprite = ShellUiFactory.WhiteSprite;
                badgeBg.color = new Color(ShellUiFactory.Ink.r, ShellUiFactory.Ink.g, ShellUiFactory.Ink.b, 0.86f);
                badgeBg.raycastTarget = false;
                var tierText = ShellUiFactory.CreateText(badgeRoot, "Label", string.Empty, 14,
                    ShellUiFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                ShellUiFactory.Stretch(tierText.rectTransform);
                badgeRoot.gameObject.SetActive(false);

                _siteVisuals.Add(new SiteVisual
                {
                    Root = siteRoot,
                    PadRing = padRing,
                    SelectionFill = selectionFill,
                    FlashRing = flashRing,
                    TierBadgeRoot = badgeRoot,
                    TierText = tierText
                });
            }

            if (level.Landmarks != null)
            {
                for (var lmIdx = 0; lmIdx < level.Landmarks.Count; lmIdx++)
                {
                    var def = level.Landmarks[lmIdx];
                    if (def == null) continue;
                    _landmarkVisuals.Add(CreateLandmarkVisual(lmIdx, def));
                }
            }
        }

        private static NormalizedPoint ComputeRouteSealMapPoint(
            PrototypePath path,
            IReadOnlyList<NormalizedPoint> buildSites)
        {
            var entry = path.Points[0];
            var targetX = entry.X;
            var targetY = entry.Y;
            if (path.Points.Count > 1)
            {
                var next = path.Points[1];
                targetX = Mathf.Lerp(entry.X, next.X, 0.65f);
                targetY = Mathf.Lerp(entry.Y, next.Y, 0.65f);
            }

            // Keep route wave-call drum seals and their lower ThreatRibbons strictly inside
            // the 20:9 safe vertical viewport [0.092, 0.908] and clear of TopHudBar & build pads.
            targetX = Mathf.Clamp(targetX, 0.082f, 0.918f);
            targetY = Mathf.Clamp(targetY, 0.228f, 0.772f);

            const float minSiteClearance = 0.115f;
            const float aspectY = 9f / 16f;
            if (buildSites != null)
            {
                for (var i = 0; i < buildSites.Count; i++)
                {
                    var site = buildSites[i];
                    var dx = targetX - site.X;
                    var dy = (targetY - site.Y) * aspectY;
                    var dist = Mathf.Sqrt((dx * dx) + (dy * dy));
                    if (dist < minSiteClearance)
                    {
                        if (dist < 0.001f)
                        {
                            dx = -1f;
                            dy = 0f;
                            dist = 1f;
                        }
                        var push = (minSiteClearance - dist) + 0.014f;
                        targetX = Mathf.Clamp(targetX + (dx / dist) * push, 0.075f, 0.925f);
                        targetY = Mathf.Clamp(targetY + ((dy / dist) * push) / aspectY, 0.218f, 0.782f);
                    }
                }
            }

            return new NormalizedPoint(targetX, targetY);
        }

        private RouteWaveSealVisual CreateRouteWaveSealVisual(int pathIndex, NormalizedPoint anchorPoint)
        {
            var root = ShellUiFactory.CreateRect(_routeSealsRoot, $"RouteWaveCallSeal_{pathIndex}");
            AnchorAtMapPoint(root, anchorPoint, new Vector2(84f, 84f));

            var aura = ShellUiFactory.CreateImage(root, "AuraGlow", ShellUiFactory.SoftGlowSprite,
                new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0.48f));
            ShellUiFactory.Place(aura.rectTransform, Vector2.zero, new Vector2(114f, 114f));

            var discRect = ShellUiFactory.CreateRect(root, "DrumDiscButton");
            ShellUiFactory.Place(discRect, Vector2.zero, new Vector2(76f, 76f));
            var discImage = discRect.gameObject.AddComponent<Image>();
            discImage.sprite = ShellUiFactory.MedallionDiscSprite;
            discImage.color = ShellUiFactory.BrightCinnabar;
            discImage.raycastTarget = true;

            var button = discRect.gameObject.AddComponent<Button>();
            button.targetGraphic = discImage;
            button.transition = Selectable.Transition.None;
            var capturedRoute = pathIndex;
            button.onClick.AddListener(() => _controller?.TriggerWaveOrEarlyCallFromRoute(capturedRoute));
            var spring = ShellUiFactory.AttachTactileSpring(discRect);

            var ring = ShellUiFactory.CreateImage(discRect, "OuterRing", ShellUiFactory.DoubleRingSprite,
                ShellUiFactory.BrightGold);
            ShellUiFactory.Place(ring.rectTransform, Vector2.zero, new Vector2(82f, 82f));

            var actionText = ShellUiFactory.CreateText(discRect, "ActionLabel", "开波", 17,
                ShellUiFactory.PaperLight, TextAnchor.LowerCenter, FontStyle.Bold);
            actionText.rectTransform.anchorMin = new Vector2(0f, 0.46f);
            actionText.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            actionText.rectTransform.offsetMin = Vector2.zero;
            actionText.rectTransform.offsetMax = Vector2.zero;

            var countText = ShellUiFactory.CreateText(discRect, "CountLabel", string.Empty, 14,
                ShellUiFactory.BrightGold, TextAnchor.UpperCenter, FontStyle.Bold);
            countText.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            countText.rectTransform.anchorMax = new Vector2(1f, 0.48f);
            countText.rectTransform.offsetMin = Vector2.zero;
            countText.rectTransform.offsetMax = Vector2.zero;

            var ribbon = ShellUiFactory.CreateRect(root, "ThreatRibbon");
            ShellUiFactory.Place(ribbon, new Vector2(0f, -52f), new Vector2(118f, 24f));
            var ribbonBg = ribbon.gameObject.AddComponent<Image>();
            ribbonBg.sprite = ShellUiFactory.ScrollPlaqueSprite;
            ribbonBg.type = Image.Type.Sliced;
            ribbonBg.color = new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.92f);
            ribbonBg.raycastTarget = false;

            var threatText = ShellUiFactory.CreateText(ribbon, "ThreatText", string.Empty, 13,
                ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(threatText.rectTransform);

            root.gameObject.SetActive(false);
            return new RouteWaveSealVisual
            {
                PathIndex = pathIndex,
                AnchorPoint = anchorPoint,
                Root = root,
                AuraGlow = aura,
                Disc = discImage,
                OuterRing = ring,
                Button = button,
                Spring = spring,
                ActionText = actionText,
                CountText = countText,
                ThreatRibbon = ribbon,
                ThreatText = threatText
            };
        }

        private void SyncRouteWaveSeals(PrototypeBattle battle, PrototypeLevelDefinition level)
        {
            var canStart = battle.CanStartWave;
            var canEarly = battle.CanCallWaveEarly;
            var upcomingWaveIndex = battle.CurrentWaveNumber;
            var allowSeals = !_controller.IsShowingStory &&
                             !_controller.IsPaused &&
                             !_controller.ActiveSkillPick.HasValue &&
                             _controller.RallyPickSiteIndex < 0 &&
                             (canStart || canEarly) &&
                             upcomingWaveIndex >= 0 &&
                             upcomingWaveIndex < level.Waves.Count;

            for (var i = 0; i < _routeSeals.Count; i++)
            {
                var seal = _routeSeals[i];
                if (!allowSeals)
                {
                    if (seal.Root.gameObject.activeSelf)
                    {
                        seal.Root.gameObject.SetActive(false);
                    }
                    continue;
                }

                var wave = level.Waves[upcomingWaveIndex];
                var routeCount = 0;
                var hasBoss = false;
                var hasFlying = false;
                var hasHeavyArmor = false;
                EnemyArchetype leadKind = EnemyArchetype.MoKui;

                for (var s = 0; s < wave.Spawns.Count; s++)
                {
                    var spawn = wave.Spawns[s];
                    if (spawn.PathIndex != seal.PathIndex)
                    {
                        continue;
                    }

                    if (routeCount == 0)
                    {
                        leadKind = spawn.Kind;
                    }
                    routeCount++;
                    if (spawn.Kind == EnemyArchetype.JiuWei)
                    {
                        hasBoss = true;
                    }
                    else if (spawn.Kind == EnemyArchetype.MoYa)
                    {
                        hasFlying = true;
                    }
                    else if (spawn.Kind == EnemyArchetype.JiaXiao)
                    {
                        hasHeavyArmor = true;
                    }
                }

                if (routeCount <= 0)
                {
                    if (seal.Root.gameObject.activeSelf)
                    {
                        seal.Root.gameObject.SetActive(false);
                    }
                    continue;
                }

                if (!seal.Root.gameObject.activeSelf)
                {
                    seal.Root.gameObject.SetActive(true);
                }

                if (seal.CachedWaveIndex != upcomingWaveIndex ||
                    seal.CachedEarlyMode != canEarly ||
                    seal.CachedRouteCount != routeCount)
                {
                    seal.CachedWaveIndex = upcomingWaveIndex;
                    seal.CachedEarlyMode = canEarly;
                    seal.CachedRouteCount = routeCount;

                    seal.ActionText.text = canEarly ? "催阵" : "开波";
                    seal.ActionText.color = canEarly ? ShellUiFactory.NightInk : ShellUiFactory.PaperLight;
                    seal.CountText.text = $"来敌 ×{routeCount}";
                    seal.CountText.color = canEarly ? ShellUiFactory.Ink : ShellUiFactory.BrightGold;
                    seal.Disc.color = canEarly ? ShellUiFactory.BrightGold : ShellUiFactory.BrightCinnabar;
                    seal.OuterRing.color = canEarly ? ShellUiFactory.Cinnabar : ShellUiFactory.BrightGold;

                    if (hasBoss)
                    {
                        seal.ThreatText.text = "首领 · 九尾";
                        seal.ThreatText.color = ShellUiFactory.BrightGold;
                    }
                    else if (hasFlying && hasHeavyArmor)
                    {
                        seal.ThreatText.text = "空鸦 · 重甲";
                        seal.ThreatText.color = ShellUiFactory.BrightGold;
                    }
                    else if (hasFlying)
                    {
                        seal.ThreatText.text = "空袭 · 墨鸦";
                        seal.ThreatText.color = ArmorBrokenBadgeColor;
                    }
                    else if (hasHeavyArmor)
                    {
                        seal.ThreatText.text = "重甲 · 甲魈";
                        seal.ThreatText.color = ShellUiFactory.BrightGold;
                    }
                    else
                    {
                        var leadName = _controller.Balance.GetEnemyDefinition(leadKind).DisplayName;
                        seal.ThreatText.text = $"妖潮 · {leadName}";
                        seal.ThreatText.color = ShellUiFactory.PaperLight;
                    }
                }

                if (!ExperienceSettings.ReducedMotion)
                {
                    var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f + seal.PathIndex * 1.1f);
                    var auraColor = canEarly ? ShellUiFactory.BrightGold : ShellUiFactory.BrightCinnabar;
                    seal.AuraGlow.color = new Color(auraColor.r, auraColor.g, auraColor.b, 0.30f + 0.26f * pulse);
                    if (seal.Spring == null || !seal.Spring.IsAnimating)
                    {
                        var scale = 1f + 0.045f * pulse;
                        seal.Disc.rectTransform.localScale = new Vector3(scale, scale, 1f);
                    }
                }
                else if (seal.Spring == null || !seal.Spring.IsAnimating)
                {
                    seal.Disc.rectTransform.localScale = Vector3.one;
                }
            }
        }

        private void SyncSkillCastAndEdgeFeedback()
        {
            var mapWidth = _mapContainer.rect.width > 1f ? _mapContainer.rect.width : 1920f;
            var now = Time.unscaledTime;

            // 1. Skyfire impact ground ring (0.52s expansion)
            var skyfireAge = now - _controller.LastSkyfireCastRealtime;
            var showSkyfireRing = skyfireAge >= 0f && skyfireAge < 0.52f;
            if (_skyfireCastRing.gameObject.activeSelf != showSkyfireRing)
            {
                _skyfireCastRing.gameObject.SetActive(showSkyfireRing);
            }
            if (showSkyfireRing)
            {
                var p = Mathf.Clamp01(skyfireAge / 0.52f);
                var eased = 1f - Mathf.Pow(1f - p, 3f);
                var diameter = PrototypeBattle.SkyfireRadius * mapWidth * 2f * Mathf.Lerp(0.45f, 1.04f, eased);
                AnchorAtMapPoint(_skyfireCastRing.rectTransform, _controller.LastSkyfireCastMapPoint,
                    new Vector2(diameter, diameter));
                _skyfireCastRing.color = new Color(
                    ShellUiFactory.BrightGold.r,
                    ShellUiFactory.BrightGold.g,
                    ShellUiFactory.BrightGold.b,
                    (1f - p) * 0.90f);
            }

            // 2. Militia summon ground ring (0.48s expansion)
            var militiaAge = now - _controller.LastMilitiaCastRealtime;
            var showMilitiaRing = militiaAge >= 0f && militiaAge < 0.48f;
            if (_militiaCastRing.gameObject.activeSelf != showMilitiaRing)
            {
                _militiaCastRing.gameObject.SetActive(showMilitiaRing);
            }
            if (showMilitiaRing)
            {
                var p = Mathf.Clamp01(militiaAge / 0.48f);
                var diameter = Mathf.Lerp(54f, 138f, 1f - Mathf.Pow(1f - p, 2f));
                AnchorAtMapPoint(_militiaCastRing.rectTransform, _controller.LastMilitiaCastMapPoint,
                    new Vector2(diameter, diameter));
                _militiaCastRing.color = new Color(JadeRallyRing.r, JadeRallyRing.g, JadeRallyRing.b, (1f - p) * 0.88f);
            }

            // 3. Armed active-skill viewport hairline frame
            var activeSkill = !_controller.IsShowingStory && !_controller.IsPaused
                ? _controller.ActiveSkillPick
                : null;
            var showAimFrame = activeSkill.HasValue;
            if (_skillAimingFrameRoot.gameObject.activeSelf != showAimFrame)
            {
                _skillAimingFrameRoot.gameObject.SetActive(showAimFrame);
            }
            if (showAimFrame)
            {
                var baseColor = activeSkill.Value == PrototypeActiveSkillKind.SkyfireSeal
                    ? ShellUiFactory.BrightCinnabar
                    : JadeRallyRing;
                var alpha = ExperienceSettings.ReducedMotion
                    ? 0.65f
                    : 0.42f + 0.34f * (0.5f + 0.5f * Mathf.Sin(now * 4.8f));
                var c = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
                for (var i = 0; i < _skillAimingBorders.Length; i++)
                {
                    _skillAimingBorders[i].color = c;
                }
            }

            // 4. Gate-leak cinnabar edge pulse
            var leakAge = now - _controller.LastLeakRealtime;
            var showLeakFlash = !ExperienceSettings.ReducedMotion && leakAge >= 0f && leakAge < 0.48f;
            if (_leakVignetteRoot.gameObject.activeSelf != showLeakFlash)
            {
                _leakVignetteRoot.gameObject.SetActive(showLeakFlash);
            }
            if (showLeakFlash)
            {
                var leakAlpha = (1f - Mathf.Clamp01(leakAge / 0.48f)) * 0.34f;
                var c = new Color(ShellUiFactory.BrightCinnabar.r, 0.14f, 0.10f, leakAlpha);
                for (var i = 0; i < _leakVignetteBorders.Length; i++)
                {
                    _leakVignetteBorders[i].color = c;
                }
            }
        }

        private void BuildGreyboxRoadSegments(PrototypeLevelDefinition level)
        {
            var mapRect = _mapContainer.rect;
            var width = mapRect.width > 1f ? mapRect.width : 1920f;
            var height = mapRect.height > 1f ? mapRect.height : 1080f;

            for (var pathIndex = 0; pathIndex < level.Paths.Count; pathIndex++)
            {
                var points = level.Paths[pathIndex].Points;
                for (var i = 0; i < points.Count - 1; i++)
                {
                    var from = new Vector2(points[i].X * width, (1f - points[i].Y) * height);
                    var to = new Vector2(points[i + 1].X * width, (1f - points[i + 1].Y) * height);
                    var delta = to - from;
                    var seg = ShellUiFactory.CreateImage(_greyboxRoadsRoot, $"Road_{pathIndex}_{i}",
                        ShellUiFactory.WhiteSprite, ShellUiFactory.PaperShadow);
                    var rt = seg.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.zero;
                    rt.pivot = new Vector2(0f, 0.5f);
                    rt.anchoredPosition = from;
                    rt.sizeDelta = new Vector2(delta.magnitude, 34f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                }
            }
        }

        private void SyncBuildSites(PrototypeLevelDefinition level)
        {
            var selectedSite = _controller.SelectedSiteIndex;
            for (var siteIndex = 0; siteIndex < _siteVisuals.Count && siteIndex < level.BuildSites.Count; siteIndex++)
            {
                var visual = _siteVisuals[siteIndex];
                var selected = siteIndex == selectedSite;
                if (_controller.TryGetTowerOnSite(siteIndex, out var tower))
                {
                    if (visual.PadRing.gameObject.activeSelf)
                    {
                        visual.PadRing.gameObject.SetActive(false);
                    }

                    if (visual.SelectionFill.gameObject.activeSelf != selected)
                    {
                        visual.SelectionFill.gameObject.SetActive(selected);
                    }
                    if (selected)
                    {
                        var selScale = ExperienceSettings.ReducedMotion
                            ? 1f
                            : 1f + 0.055f * Mathf.Sin(Time.unscaledTime * 4.6f);
                        visual.SelectionFill.rectTransform.localScale = new Vector3(selScale, selScale, 1f);
                    }

                    var flashing = _controller.IsSiteFlashing(siteIndex);
                    if (visual.FlashRing.gameObject.activeSelf != flashing)
                    {
                        visual.FlashRing.gameObject.SetActive(flashing);
                    }

                    var showBadge = tower.Level > 1;
                    if (visual.TierBadgeRoot.gameObject.activeSelf != showBadge)
                    {
                        visual.TierBadgeRoot.gameObject.SetActive(showBadge);
                    }

                    if (showBadge && visual.CachedLevel != tower.Level)
                    {
                        visual.CachedLevel = tower.Level;
                        visual.TierText.text = $"Lv.{tower.Level}";
                    }
                }
                else
                {
                    if (visual.SelectionFill.gameObject.activeSelf)
                    {
                        visual.SelectionFill.gameObject.SetActive(false);
                    }

                    if (visual.FlashRing.gameObject.activeSelf)
                    {
                        visual.FlashRing.gameObject.SetActive(false);
                    }

                    if (visual.TierBadgeRoot.gameObject.activeSelf)
                    {
                        visual.TierBadgeRoot.gameObject.SetActive(false);
                        visual.CachedLevel = -1;
                    }

                    if (!visual.PadRing.gameObject.activeSelf)
                    {
                        visual.PadRing.gameObject.SetActive(true);
                    }

                    visual.PadRing.color = selected
                        ? ShellUiFactory.Cinnabar
                        : new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.50f);
                    visual.PadRing.rectTransform.sizeDelta = selected
                        ? new Vector2(64f, 64f)
                        : new Vector2(54f, 54f);
                    var padScale = (selected && !ExperienceSettings.ReducedMotion)
                        ? 1f + 0.075f * Mathf.Sin(Time.unscaledTime * 5.2f)
                        : 1f;
                    visual.PadRing.rectTransform.localScale = new Vector3(padScale, padScale, 1f);
                }
            }
        }

        private void SyncSelectedRangeAndRally(PrototypeBattle battle, PrototypeLevelDefinition level)
        {
            var mapSize = _mapContainer.rect.size;
            var mapWidth = mapSize.x > 1f ? mapSize.x : 1920f;

            PrototypeTowerState selectedTower = null;
            var showRange = _controller.TryGetSelectedTower(out selectedTower);
            if (_selectedRangeRoot.gameObject.activeSelf != showRange)
            {
                _selectedRangeRoot.gameObject.SetActive(showRange);
            }

            if (showRange)
            {
                var sitePoint = level.BuildSites[selectedTower.SiteIndex];
                var stats = battle.GetEffectiveTowerStats(selectedTower);
                var diameter = Mathf.Clamp(stats.Range * mapWidth * 2f, 110f, mapWidth);
                AnchorAtMapPoint(_selectedRangeRoot, sitePoint, new Vector2(diameter, diameter));
            }

            var rallyPickSite = _controller.RallyPickSiteIndex;
            var showRallyRadius = rallyPickSite >= 0 && rallyPickSite < level.BuildSites.Count;
            if (_rallyRangeRoot.gameObject.activeSelf != showRallyRadius)
            {
                _rallyRangeRoot.gameObject.SetActive(showRallyRadius);
            }

            if (showRallyRadius)
            {
                var rallyRadius = _controller.TryGetTowerAt(rallyPickSite, out var rallyBarracks)
                    ? (float)battle.GetEffectiveBarracksRallyRadius(rallyBarracks)
                    : (float)PrototypeBattle.MaxBarracksRallyRadius;
                AnchorAtMapPoint(
                    _rallyRangeRoot,
                    level.BuildSites[rallyPickSite],
                    new Vector2(rallyRadius * mapWidth * 2f, rallyRadius * mapWidth * 2f));
            }

            var activeBarracksSite = showRallyRadius
                ? rallyPickSite
                : (showRange && selectedTower.Kind == TowerArchetype.SheBing ? selectedTower.SiteIndex : -1);
            NormalizedPoint rallyCenter = default;
            var showRallyAnchor = activeBarracksSite >= 0 && TryComputeBarracksRallyCenter(battle, activeBarracksSite, out rallyCenter);
            if (_rallyAnchorMarker.gameObject.activeSelf != showRallyAnchor)
            {
                _rallyAnchorMarker.gameObject.SetActive(showRallyAnchor);
            }

            if (showRallyAnchor)
            {
                AnchorAtMapPoint(_rallyAnchorMarker, rallyCenter, new Vector2(36f, 36f));
                var markerScale = ExperienceSettings.ReducedMotion
                    ? 1f
                    : 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4.4f);
                _rallyAnchorMarker.localScale = new Vector3(markerScale, markerScale, 1f);
            }

            if (!ExperienceSettings.ReducedMotion)
            {
                if (showRange)
                {
                    var rs = 1f + 0.012f * Mathf.Sin(Time.unscaledTime * 3.2f);
                    _selectedRangeRing.rectTransform.localScale = new Vector3(rs, rs, 1f);
                }
                if (showRallyRadius)
                {
                    var rrs = 1f + 0.014f * Mathf.Sin(Time.unscaledTime * 3.8f);
                    _rallyRangeRing.rectTransform.localScale = new Vector3(rrs, rrs, 1f);
                }
            }
        }

        private static bool TryComputeBarracksRallyCenter(
            PrototypeBattle battle,
            int siteIndex,
            out NormalizedPoint center)
        {
            var sumX = 0f;
            var sumY = 0f;
            var count = 0;
            var guards = battle.Guards;
            for (var index = 0; index < guards.Count; index++)
            {
                if (guards[index].SiteIndex != siteIndex)
                {
                    continue;
                }

                sumX += guards[index].RallyPosition.X;
                sumY += guards[index].RallyPosition.Y;
                count++;
            }

            if (count == 0)
            {
                center = default;
                return false;
            }

            center = new NormalizedPoint(
                Mathf.Clamp01(sumX / count),
                Mathf.Clamp01(sumY / count));
            return true;
        }

        private void SyncHealthBars(PrototypeBattle battle)
        {
            var activeEnemyBars = 0;
            var enemies = battle.Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                var enemy = enemies[index];
                var displayedHealth = _controller.GetDisplayedEnemyHealth(enemy);
                if (displayedHealth <= 0)
                {
                    continue;
                }

                var width = enemy.Kind == EnemyArchetype.JiuWei ? 52f : (enemy.Kind == EnemyArchetype.JiaXiao ? 38f : 29f);
                var bar = EnsureHealthBar(_enemyHealthPool, activeEnemyBars++, width, 4.5f, EnemyHealthFill, "EnemyHp", true, false);
                var vp = _controller.GetEnemyHealthViewportPoint(enemy);
                PlaceHealthBar(bar, vp, enemy.MaxHealth > 0 ? (float)displayedHealth / enemy.MaxHealth : 0f);

                var badgeMode = enemy.IsArmorSundered ? 2 : (enemy.EffectiveArmor >= 8 ? 1 : 0);
                if (bar.CachedBadgeMode != badgeMode)
                {
                    bar.CachedBadgeMode = badgeMode;
                    if (badgeMode == 0)
                    {
                        bar.ArmorBadgeRoot.gameObject.SetActive(false);
                        bar.Frame.color = ShellUiFactory.Ink;
                    }
                    else if (badgeMode == 2)
                    {
                        bar.ArmorBadgeRoot.gameObject.SetActive(true);
                        bar.ArmorBadgeBg.color = ArmorBrokenBadgeColor;
                        bar.ArmorBadgeText.text = "破";
                        bar.ArmorBadgeText.color = ShellUiFactory.NightInk;
                        bar.Frame.color = ArmorBrokenFrameColor;
                    }
                    else
                    {
                        bar.ArmorBadgeRoot.gameObject.SetActive(true);
                        bar.ArmorBadgeBg.color = ArmorIntactBadgeColor;
                        bar.ArmorBadgeText.text = "甲";
                        bar.ArmorBadgeText.color = ShellUiFactory.PaperLight;
                        bar.Frame.color = ShellUiFactory.Ink;
                    }
                }

                // Live combat ailment badge above health bar (1 = Stunned, 2 = Burning, 3 = Snared/Slowed)
                var statusMode = enemy.IsStunned ? 1 : (enemy.IsBurning ? 2 : (enemy.IsSlowed ? 3 : 0));
                if (bar.StatusTagRoot != null)
                {
                    if (bar.CachedStatusMode != statusMode)
                    {
                        bar.CachedStatusMode = statusMode;
                        if (statusMode == 0)
                        {
                            bar.StatusTagRoot.gameObject.SetActive(false);
                        }
                        else
                        {
                            bar.StatusTagRoot.gameObject.SetActive(true);
                            if (statusMode == 1)
                            {
                                bar.StatusTagBg.color = new Color(0.96f, 0.78f, 0.20f, 0.96f);
                                bar.StatusTagText.text = "眩晕";
                                bar.StatusTagText.color = ShellUiFactory.NightInk;
                            }
                            else if (statusMode == 2)
                            {
                                bar.StatusTagBg.color = new Color(0.92f, 0.30f, 0.12f, 0.96f);
                                bar.StatusTagText.text = "灼炎";
                                bar.StatusTagText.color = ShellUiFactory.PaperLight;
                            }
                            else
                            {
                                bar.StatusTagBg.color = new Color(0.16f, 0.62f, 0.64f, 0.94f);
                                bar.StatusTagText.text = "迟滞";
                                bar.StatusTagText.color = ShellUiFactory.PaperLight;
                            }
                        }
                    }

                    if (statusMode == 1 && !ExperienceSettings.ReducedMotion)
                    {
                        var orbitX = Mathf.Sin(Time.unscaledTime * 7.2f + index) * 4.5f;
                        bar.StatusTagRoot.anchoredPosition = new Vector2(orbitX, 11f);
                    }
                    else if (statusMode != 0)
                    {
                        bar.StatusTagRoot.anchoredPosition = new Vector2(0f, 10f);
                    }
                }
            }

            for (var index = activeEnemyBars; index < _enemyHealthPool.Count; index++)
            {
                if (_enemyHealthPool[index].Root.gameObject.activeSelf)
                {
                    _enemyHealthPool[index].Root.gameObject.SetActive(false);
                }
            }

            var activeGuardBars = 0;
            var guards = battle.Guards;
            for (var index = 0; index < guards.Count; index++)
            {
                var guard = guards[index];
                var displayedHealth = _controller.GetDisplayedGuardHealth(guard);
                if (displayedHealth <= 0)
                {
                    continue;
                }

                var bar = EnsureHealthBar(_guardHealthPool, activeGuardBars++, 24f, 4f, GuardHealthFill, "GuardHp", false, true);
                bar.FillImage.color = guard.IsSummonedMilitia ? MilitiaHealthFill : GuardHealthFill;
                var vp = _controller.GetGuardHealthViewportPoint(guard);
                PlaceHealthBar(bar, vp, guard.MaxHealth > 0 ? (float)displayedHealth / guard.MaxHealth : 0f);

                var showDuration = guard.IsSummonedMilitia && guard.TotalLifetimeTicks > 0;
                if (bar.SubBarRoot.gameObject.activeSelf != showDuration)
                {
                    bar.SubBarRoot.gameObject.SetActive(showDuration);
                }
                if (showDuration)
                {
                    var lifeRatio = Mathf.Clamp01((float)guard.RemainingLifetimeTicks / guard.TotalLifetimeTicks);
                    bar.SubBarFill.sizeDelta = new Vector2(lifeRatio * bar.MaxFillWidth, 0f);
                }

                var aegisMode = guard.BonusArmorRemainingTicks > 0 ? 4 : 0;
                if (bar.StatusTagRoot != null && bar.CachedStatusMode != aegisMode)
                {
                    bar.CachedStatusMode = aegisMode;
                    bar.StatusTagRoot.gameObject.SetActive(aegisMode != 0);
                    if (aegisMode != 0)
                    {
                        bar.StatusTagBg.color = new Color(0.95f, 0.76f, 0.24f, 0.95f);
                        bar.StatusTagText.text = "金钟";
                        bar.StatusTagText.color = ShellUiFactory.NightInk;
                        bar.StatusTagRoot.anchoredPosition = new Vector2(0f, 10f);
                    }
                }
            }

            for (var index = activeGuardBars; index < _guardHealthPool.Count; index++)
            {
                if (_guardHealthPool[index].Root.gameObject.activeSelf)
                {
                    _guardHealthPool[index].Root.gameObject.SetActive(false);
                }
            }
        }

        private HealthBarVisual EnsureHealthBar(
            List<HealthBarVisual> pool,
            int index,
            float width,
            float height,
            Color fillColor,
            string prefix,
            bool withArmorBadge,
            bool withSubDurationBar)
        {
            while (pool.Count <= index)
            {
                var root = ShellUiFactory.CreateRect(_healthBarsRoot, $"{prefix}_{pool.Count}");
                root.sizeDelta = new Vector2(width, height);
                var frame = root.gameObject.AddComponent<Image>();
                frame.sprite = ShellUiFactory.WhiteSprite;
                frame.color = ShellUiFactory.Ink;
                frame.raycastTarget = false;

                var fillImage = ShellUiFactory.CreateImage(root, "Fill", ShellUiFactory.WhiteSprite, fillColor);
                var fillRect = fillImage.rectTransform;
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(0f, 1f);
                fillRect.pivot = new Vector2(0f, 0.5f);
                fillRect.anchoredPosition = new Vector2(1f, 0f);
                fillRect.sizeDelta = new Vector2(width - 2f, -2f);

                RectTransform badgeRoot = null;
                Image badgeBg = null;
                Text badgeText = null;
                if (withArmorBadge)
                {
                    badgeRoot = ShellUiFactory.CreateRect(root, "ArmorStatusBadge");
                    badgeRoot.anchorMin = new Vector2(0f, 0.5f);
                    badgeRoot.anchorMax = new Vector2(0f, 0.5f);
                    badgeRoot.pivot = new Vector2(1f, 0.5f);
                    badgeRoot.anchoredPosition = new Vector2(-3f, 0f);
                    badgeRoot.sizeDelta = new Vector2(17f, 17f);

                    badgeBg = badgeRoot.gameObject.AddComponent<Image>();
                    badgeBg.sprite = ShellUiFactory.MedallionDiscSprite;
                    badgeBg.color = ArmorBrokenBadgeColor;
                    badgeBg.raycastTarget = false;

                    badgeText = ShellUiFactory.CreateText(badgeRoot, "Label", "破", 11,
                        ShellUiFactory.NightInk, TextAnchor.MiddleCenter, FontStyle.Bold);
                    ShellUiFactory.Stretch(badgeText.rectTransform);
                    badgeRoot.gameObject.SetActive(false);
                }

                RectTransform subBarRoot = null;
                RectTransform subBarFill = null;
                if (withSubDurationBar)
                {
                    subBarRoot = ShellUiFactory.CreateRect(root, "DurationSubBar");
                    subBarRoot.anchorMin = new Vector2(0f, 0f);
                    subBarRoot.anchorMax = new Vector2(1f, 0f);
                    subBarRoot.pivot = new Vector2(0.5f, 1f);
                    subBarRoot.anchoredPosition = new Vector2(0f, -1f);
                    subBarRoot.sizeDelta = new Vector2(0f, 2.5f);
                    var subFrame = subBarRoot.gameObject.AddComponent<Image>();
                    subFrame.sprite = ShellUiFactory.WhiteSprite;
                    subFrame.color = ShellUiFactory.Ink;
                    subFrame.raycastTarget = false;

                    var subFillImg = ShellUiFactory.CreateImage(subBarRoot, "Fill", ShellUiFactory.WhiteSprite,
                        ShellUiFactory.BrightGold);
                    subBarFill = subFillImg.rectTransform;
                    subBarFill.anchorMin = new Vector2(0f, 0f);
                    subBarFill.anchorMax = new Vector2(0f, 1f);
                    subBarFill.pivot = new Vector2(0f, 0.5f);
                    subBarFill.anchoredPosition = new Vector2(1f, 0f);
                    subBarFill.sizeDelta = new Vector2(width - 2f, 0f);
                    subBarRoot.gameObject.SetActive(false);
                }

                var statusRoot = ShellUiFactory.CreateRect(root, "StatusTag");
                statusRoot.anchorMin = new Vector2(0.5f, 1f);
                statusRoot.anchorMax = new Vector2(0.5f, 1f);
                statusRoot.pivot = new Vector2(0.5f, 0f);
                statusRoot.anchoredPosition = new Vector2(0f, 10f);
                statusRoot.sizeDelta = new Vector2(30f, 13f);
                var statusBg = statusRoot.gameObject.AddComponent<Image>();
                statusBg.sprite = ShellUiFactory.WhiteSprite;
                statusBg.raycastTarget = false;
                var statusTxt = ShellUiFactory.CreateText(statusRoot, "StatusText", string.Empty, 9,
                    ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
                ShellUiFactory.Stretch(statusTxt.rectTransform);
                statusRoot.gameObject.SetActive(false);

                pool.Add(new HealthBarVisual
                {
                    Root = root,
                    Frame = frame,
                    FillImage = fillImage,
                    Fill = fillRect,
                    MaxFillWidth = width - 2f,
                    ArmorBadgeRoot = badgeRoot,
                    ArmorBadgeBg = badgeBg,
                    ArmorBadgeText = badgeText,
                    StatusTagRoot = statusRoot,
                    StatusTagBg = statusBg,
                    StatusTagText = statusTxt,
                    SubBarRoot = subBarRoot,
                    SubBarFill = subBarFill
                });
            }

            var visual = pool[index];
            if (!Mathf.Approximately(visual.Root.sizeDelta.x, width))
            {
                visual.Root.sizeDelta = new Vector2(width, height);
                visual.MaxFillWidth = width - 2f;
            }

            if (!visual.Root.gameObject.activeSelf)
            {
                visual.Root.gameObject.SetActive(true);
            }

            return visual;
        }

        private static void PlaceHealthBar(HealthBarVisual bar, Vector2 viewportPoint, float ratio)
        {
            var clampedX = Mathf.Clamp(viewportPoint.x, -0.05f, 1.05f);
            var clampedY = Mathf.Clamp(viewportPoint.y, -0.05f, 1.05f);
            bar.Root.anchorMin = new Vector2(clampedX, clampedY);
            bar.Root.anchorMax = new Vector2(clampedX, clampedY);
            bar.Root.pivot = new Vector2(0.5f, 0f);
            bar.Root.anchoredPosition = Vector2.zero;
            bar.Fill.sizeDelta = new Vector2(Mathf.Clamp01(ratio) * bar.MaxFillWidth, -2f);
        }

        private void DrainAndAnimateFloatingPopups()
        {
            var now = Time.unscaledTime;
            BattlefieldPopupCue cue;
            while (_controller.TryDequeuePopup(out cue))
            {
                SpawnFloatingPopup(cue, now);
            }

            for (var i = 0; i < _popupPool.Count; i++)
            {
                var slot = _popupPool[i];
                if (!slot.Active)
                {
                    continue;
                }

                var elapsed = now - slot.SpawnRealtime;
                if (elapsed >= slot.Duration)
                {
                    slot.Active = false;
                    slot.Root.gameObject.SetActive(false);
                    continue;
                }

                var progress = Mathf.Clamp01(elapsed / slot.Duration);
                var riseEase = 1f - Mathf.Pow(1f - progress, 2.4f);
                var fade = progress < 0.58f ? 1f : 1f - ((progress - 0.58f) / 0.42f);
                var popScale = 1f;
                if (!ExperienceSettings.ReducedMotion && progress < 0.26f)
                {
                    var pt = progress / 0.26f;
                    popScale = pt < 0.55f
                        ? Mathf.Lerp(0.62f, 1.16f, pt / 0.55f)
                        : Mathf.Lerp(1.16f, 1f, (pt - 0.55f) / 0.45f);
                }

                slot.Root.localScale = new Vector3(popScale, popScale, 1f);
                slot.Root.anchoredPosition = new Vector2(0f, riseEase * slot.RisePixels);
                slot.Label.color = new Color(
                    slot.BaseTextColor.r,
                    slot.BaseTextColor.g,
                    slot.BaseTextColor.b,
                    slot.BaseTextColor.a * fade);
                slot.PillBg.color = new Color(
                    slot.BasePillColor.r,
                    slot.BasePillColor.g,
                    slot.BasePillColor.b,
                    slot.BasePillColor.a * fade);
            }
        }

        private void SpawnFloatingPopup(BattlefieldPopupCue cue, float now)
        {
            var slot = AcquirePopupSlot();
            var clampedX = Mathf.Clamp(cue.ViewportPoint.x, 0.06f, 0.94f);
            var clampedY = Mathf.Clamp(cue.ViewportPoint.y, 0.08f, 0.90f);

            slot.StartViewport = new Vector2(clampedX, clampedY);
            slot.Root.anchorMin = slot.StartViewport;
            slot.Root.anchorMax = slot.StartViewport;
            slot.Root.pivot = new Vector2(0.5f, 0f);
            slot.Root.anchoredPosition = Vector2.zero;
            slot.SpawnRealtime = now;
            slot.Active = true;

            switch (cue.Style)
            {
                case BattlefieldPopupStyle.EarlyWaveBonus:
                    slot.Label.fontSize = 21;
                    slot.BaseTextColor = ShellUiFactory.BrightGold;
                    slot.BasePillColor = new Color(0.10f, 0.14f, 0.14f, 0.86f);
                    slot.Duration = 1.08f;
                    slot.RisePixels = 40f;
                    slot.Root.sizeDelta = new Vector2(154f, 30f);
                    break;
                case BattlefieldPopupStyle.ArmorBreak:
                    slot.Label.fontSize = 18;
                    slot.BaseTextColor = ArmorBrokenBadgeColor;
                    slot.BasePillColor = new Color(0.05f, 0.16f, 0.17f, 0.84f);
                    slot.Duration = 0.78f;
                    slot.RisePixels = 30f;
                    slot.Root.sizeDelta = new Vector2(68f, 25f);
                    break;
                case BattlefieldPopupStyle.SkillBanner:
                    slot.Label.fontSize = 21;
                    slot.BaseTextColor = ShellUiFactory.PaperLight;
                    slot.BasePillColor = new Color(0.52f, 0.16f, 0.12f, 0.88f);
                    slot.Duration = 1.05f;
                    slot.RisePixels = 36f;
                    slot.Root.sizeDelta = new Vector2(158f, 30f);
                    break;
                case BattlefieldPopupStyle.GateLeak:
                    slot.Label.fontSize = 21;
                    slot.BaseTextColor = new Color(1f, 0.42f, 0.34f, 1f);
                    slot.BasePillColor = new Color(0.24f, 0.05f, 0.05f, 0.90f);
                    slot.Duration = 1.10f;
                    slot.RisePixels = 38f;
                    slot.Root.sizeDelta = new Vector2(112f, 28f);
                    break;
                default:
                    slot.Label.fontSize = 18;
                    slot.BaseTextColor = ShellUiFactory.BrightGold;
                    slot.BasePillColor = new Color(0.08f, 0.14f, 0.15f, 0.76f);
                    slot.Duration = 0.86f;
                    slot.RisePixels = 32f;
                    slot.Root.sizeDelta = new Vector2(96f, 25f);
                    break;
            }

            slot.Label.text = cue.Text;
            slot.Label.color = slot.BaseTextColor;
            slot.PillBg.color = slot.BasePillColor;
            if (!slot.Root.gameObject.activeSelf)
            {
                slot.Root.gameObject.SetActive(true);
            }
        }

        private FloatingPopupSlot AcquirePopupSlot()
        {
            for (var i = 0; i < _popupPool.Count; i++)
            {
                if (!_popupPool[i].Active)
                {
                    return _popupPool[i];
                }
            }

            if (_popupPool.Count < MaxFloatingPopups)
            {
                var root = ShellUiFactory.CreateRect(_floatingPopupsRoot, $"FloatingPopup_{_popupPool.Count}");
                root.sizeDelta = new Vector2(96f, 25f);
                var pill = root.gameObject.AddComponent<Image>();
                pill.sprite = ShellUiFactory.ScrollPlaqueSprite;
                pill.type = Image.Type.Sliced;
                pill.raycastTarget = false;

                var label = ShellUiFactory.CreateText(root, "Text", string.Empty, 18,
                    ShellUiFactory.BrightGold, TextAnchor.MiddleCenter, FontStyle.Bold);
                ShellUiFactory.Stretch(label.rectTransform);
                var shadow = label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
                shadow.effectDistance = new Vector2(1.2f, -1.2f);

                var created = new FloatingPopupSlot
                {
                    Root = root,
                    PillBg = pill,
                    Label = label,
                    Shadow = shadow
                };
                _popupPool.Add(created);
                return created;
            }

            var reused = _popupPool[_nextPopupOverwriteIndex % _popupPool.Count];
            _nextPopupOverwriteIndex = (_nextPopupOverwriteIndex + 1) % _popupPool.Count;
            return reused;
        }

        private void DeactivateAllPopups()
        {
            for (var i = 0; i < _popupPool.Count; i++)
            {
                _popupPool[i].Active = false;
                if (_popupPool[i].Root != null && _popupPool[i].Root.gameObject.activeSelf)
                {
                    _popupPool[i].Root.gameObject.SetActive(false);
                }
            }
        }


        private LandmarkVisual CreateLandmarkVisual(int landmarkIndex, BattlefieldLandmarkDefinition def)
        {
            var root = ShellUiFactory.CreateRect(_landmarksRoot, $"Landmark_{landmarkIndex}_{def.Kind}");
            AnchorAtMapPoint(root, def.Position, new Vector2(118f, 118f));

            var auraColor = def.Kind == BattlefieldLandmarkKind.SignalBeacon
                ? new Color(1.00f, 0.54f, 0.16f, 0.55f)
                : new Color(0.28f, 0.92f, 0.84f, 0.55f);
            var auraRing = ShellUiFactory.CreateImage(root, "ActiveAuraRing", ShellUiFactory.DoubleRingSprite, auraColor);
            ShellUiFactory.Place(auraRing.rectTransform, Vector2.zero, new Vector2(96f, 64f));
            auraRing.gameObject.SetActive(false);

            var flameOuter = ShellUiFactory.CreateImage(root, "BeaconFlameOuter", ShellUiFactory.SoftGlowSprite,
                new Color(1.00f, 0.42f, 0.10f, 0.82f));
            ShellUiFactory.Place(flameOuter.rectTransform, new Vector2(0f, 18f), new Vector2(46f, 58f));
            flameOuter.gameObject.SetActive(false);

            var flameInner = ShellUiFactory.CreateImage(flameOuter.rectTransform, "BeaconFlameInner", ShellUiFactory.CircleSprite,
                new Color(1.00f, 0.88f, 0.34f, 0.95f));
            ShellUiFactory.Place(flameInner.rectTransform, new Vector2(0f, -4f), new Vector2(18f, 26f));

            var plaqueOffset = def.Position.Y < 0.25f ? new Vector2(0f, -54f) : new Vector2(0f, 48f);
            if (def.Position.Y < 0.25f && Mathf.Abs(def.Position.X - 0.5f) < 0.18f)
            {
                plaqueOffset = new Vector2(416f, -44f);
            }
            else if (def.Position.Y > 0.80f)
            {
                plaqueOffset = new Vector2(-132f, 38f);
            }

            var plaque = ShellUiFactory.CreateRect(root, "LandmarkPlaqueButton");
            ShellUiFactory.Place(plaque, plaqueOffset, new Vector2(126f, 42f));
            var plaqueBg = plaque.gameObject.AddComponent<Image>();
            plaqueBg.sprite = ShellUiFactory.ScrollPlaqueSprite;
            plaqueBg.type = Image.Type.Sliced;
            plaqueBg.color = new Color(0.08f, 0.16f, 0.17f, 0.92f);
            plaqueBg.raycastTarget = true;
            ShellUiFactory.AddCornerOrnaments(plaque, ShellUiFactory.Gold, 3f, 8f, 1.5f);

            var btn = plaque.gameObject.AddComponent<Button>();
            btn.targetGraphic = plaqueBg;
            btn.transition = Selectable.Transition.None;
            var captured = landmarkIndex;
            btn.onClick.AddListener(() => _controller?.TriggerLandmark(captured));
            ShellUiFactory.AttachTactileSpring(plaque);

            var actionText = ShellUiFactory.CreateText(plaque, "ActionText", def.ActionLabel, 13,
                ShellUiFactory.BrightGold, TextAnchor.LowerCenter, FontStyle.Bold);
            actionText.rectTransform.anchorMin = new Vector2(0.04f, 0.46f);
            actionText.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            actionText.rectTransform.offsetMin = Vector2.zero;
            actionText.rectTransform.offsetMax = Vector2.zero;

            var subText = ShellUiFactory.CreateText(plaque, "SubText", def.DisplayName, 11,
                ShellUiFactory.PaperLight, TextAnchor.UpperCenter);
            subText.rectTransform.anchorMin = new Vector2(0.04f, 0.04f);
            subText.rectTransform.anchorMax = new Vector2(0.96f, 0.48f);
            subText.rectTransform.offsetMin = Vector2.zero;
            subText.rectTransform.offsetMax = Vector2.zero;

            return new LandmarkVisual
            {
                LandmarkIndex = landmarkIndex,
                Definition = def,
                AnchorRoot = root,
                ActiveAuraRing = auraRing,
                BeaconFlameOuter = flameOuter,
                BeaconFlameInner = flameInner,
                PlaqueButtonRoot = plaque,
                PlaqueBg = plaqueBg,
                Button = btn,
                ActionText = actionText,
                SubText = subText
            };
        }

        private void SyncLandmarks(PrototypeBattle battle)
        {
            var hideInteractive = _controller.IsShowingStory || _controller.IsPaused ||
                                  battle.Outcome != PrototypeBattleOutcome.InProgress;
            var ticksPerSec = 30f * FirstBattleController.LiveBattlePaceScale * Mathf.Max(1, _controller.SpeedMultiplier);
            var now = Time.unscaledTime;

            for (var i = 0; i < _landmarkVisuals.Count && i < battle.Landmarks.Count; i++)
            {
                var vis = _landmarkVisuals[i];
                var state = battle.Landmarks[i];
                var def = vis.Definition;

                if (vis.PlaqueButtonRoot.gameObject.activeSelf == hideInteractive)
                {
                    vis.PlaqueButtonRoot.gameObject.SetActive(!hideInteractive);
                }

                var showPermanentAura = def.IsOneTimePermanent && state.IsActivated;
                if (vis.ActiveAuraRing.gameObject.activeSelf != showPermanentAura)
                {
                    vis.ActiveAuraRing.gameObject.SetActive(showPermanentAura);
                }

                var showBeaconFire = showPermanentAura && def.Kind == BattlefieldLandmarkKind.SignalBeacon;
                if (vis.BeaconFlameOuter.gameObject.activeSelf != showBeaconFire)
                {
                    vis.BeaconFlameOuter.gameObject.SetActive(showBeaconFire);
                }

                if (showPermanentAura && !ExperienceSettings.ReducedMotion)
                {
                    var pulse = 0.5f + 0.5f * Mathf.Sin(now * 4.2f + i);
                    var auraScale = 1f + 0.06f * pulse;
                    vis.ActiveAuraRing.rectTransform.localScale = new Vector3(auraScale, auraScale, 1f);
                    if (showBeaconFire)
                    {
                        var flicker = 0.88f + 0.20f * Mathf.Sin(now * 11.5f);
                        vis.BeaconFlameOuter.rectTransform.localScale = new Vector3(1f, flicker, 1f);
                        vis.BeaconFlameInner.rectTransform.localScale = new Vector3(0.92f + 0.14f * pulse, flicker, 1f);
                    }
                }

                // State codes: 0 = permanent active, 1 = ready & affordable, 2 = ready & unaffordable, 3 = cooldown
                int stateCode;
                var cooldownSec = 0;
                if (def.IsOneTimePermanent && state.IsActivated)
                {
                    stateCode = 0;
                    if (def.Kind == BattlefieldLandmarkKind.ZhaoyaoRuneStele && state.CooldownRemainingTicks > 0)
                    {
                        cooldownSec = Mathf.Max(1, Mathf.CeilToInt(state.CooldownRemainingTicks / ticksPerSec));
                    }
                }
                else if (!state.IsReadyToTrigger)
                {
                    stateCode = 3;
                    cooldownSec = Mathf.Max(1, Mathf.CeilToInt(state.CooldownRemainingTicks / ticksPerSec));
                }
                else
                {
                    stateCode = battle.Gold >= def.GoldCost ? 1 : 2;
                }

                if (vis.CachedStateCode != stateCode || vis.CachedCooldownSec != cooldownSec)
                {
                    vis.CachedStateCode = stateCode;
                    vis.CachedCooldownSec = cooldownSec;

                    if (stateCode == 0)
                    {
                        vis.PlaqueBg.color = new Color(0.08f, 0.25f, 0.24f, 0.92f);
                        vis.ActionText.color = ArmorBrokenBadgeColor;
                        if (def.Kind == BattlefieldLandmarkKind.SignalBeacon)
                        {
                            vis.ActionText.text = "烽燧长明";
                            vis.SubText.text = "全塔射程 +8%";
                        }
                        else
                        {
                            vis.ActionText.text = "古碑镇守";
                            vis.SubText.text = cooldownSec > 0 ? $"下次震波 {cooldownSec}s" : "敌入即碎甲";
                        }
                        vis.SubText.color = ShellUiFactory.PaperLight;
                    }
                    else if (stateCode == 1)
                    {
                        vis.PlaqueBg.color = new Color(0.14f, 0.18f, 0.16f, 0.94f);
                        vis.ActionText.text = def.ActionLabel;
                        vis.ActionText.color = ShellUiFactory.BrightGold;
                        vis.SubText.text = def.GoldCost > 0 ? $"{def.DisplayName} · 可启用" : $"{def.DisplayName} · 免费就绪";
                        vis.SubText.color = ShellUiFactory.PaperLight;
                    }
                    else if (stateCode == 2)
                    {
                        vis.PlaqueBg.color = new Color(0.08f, 0.12f, 0.13f, 0.88f);
                        vis.ActionText.text = def.ActionLabel;
                        vis.ActionText.color = new Color(0.75f, 0.72f, 0.64f, 0.88f);
                        vis.SubText.text = $"需 {def.GoldCost} 灵材";
                        vis.SubText.color = new Color(0.84f, 0.56f, 0.48f, 0.92f);
                    }
                    else
                    {
                        vis.PlaqueBg.color = new Color(0.07f, 0.11f, 0.12f, 0.86f);
                        vis.ActionText.text = def.DisplayName;
                        vis.ActionText.color = new Color(0.76f, 0.80f, 0.78f, 0.90f);
                        vis.SubText.text = $"回气 {cooldownSec}s";
                        vis.SubText.color = ArmorBrokenBadgeColor;
                    }
                }
            }

            // Landmark trigger AoE expanding pulse ring
            var lmPulseAge = now - _controller.LastTriggeredLandmarkRealtime;
            var lmIdxTriggered = _controller.LastTriggeredLandmarkIndex;
            var showLmPulse = lmPulseAge >= 0f && lmPulseAge < 0.55f &&
                              lmIdxTriggered >= 0 && lmIdxTriggered < battle.Landmarks.Count;
            if (_landmarkPulseRing.gameObject.activeSelf != showLmPulse)
            {
                _landmarkPulseRing.gameObject.SetActive(showLmPulse);
            }

            if (showLmPulse)
            {
                var trigDef = battle.Landmarks[lmIdxTriggered].Definition;
                var mapWidth = _mapContainer.rect.width > 1f ? _mapContainer.rect.width : 1920f;
                var p = Mathf.Clamp01(lmPulseAge / 0.55f);
                var eased = 1f - Mathf.Pow(1f - p, 3f);
                var radiusNorm = Mathf.Clamp(trigDef.EffectRadius, 0.10f, 0.30f);
                var diameter = radiusNorm * mapWidth * 2f * Mathf.Lerp(0.35f, 1.04f, eased);
                AnchorAtMapPoint(_landmarkPulseRing.rectTransform, trigDef.Position, new Vector2(diameter, diameter));
                var c = trigDef.Kind == BattlefieldLandmarkKind.ZhaoyaoRuneStele
                    ? ArmorBrokenBadgeColor
                    : ShellUiFactory.BrightGold;
                _landmarkPulseRing.color = new Color(c.r, c.g, c.b, (1f - p) * 0.88f);
            }
        }

        private void SyncSelectedUnitAndStatusHalos(PrototypeBattle battle)
        {
            var showSelectedUnit = false;
            Vector2 selectedFootVp = default;
            var selectedIsGuard = false;

            if (_controller.TryGetSelectedEnemy(out var selEnemy))
            {
                showSelectedUnit = true;
                selectedFootVp = _controller.GetEnemyFootViewportPoint(selEnemy);
            }
            else if (_controller.TryGetSelectedGuard(out var selGuard))
            {
                showSelectedUnit = true;
                selectedIsGuard = true;
                selectedFootVp = _controller.GetGuardFootViewportPoint(selGuard);
            }

            if (_selectedUnitRingRoot.gameObject.activeSelf != showSelectedUnit)
            {
                _selectedUnitRingRoot.gameObject.SetActive(showSelectedUnit);
            }

            if (showSelectedUnit)
            {
                var ringColor = selectedIsGuard ? JadeRallyRing : ShellUiFactory.BrightGold;
                _selectedUnitOuterRing.color = ringColor;
                _selectedUnitInnerFill.color = new Color(ringColor.r, ringColor.g, ringColor.b, 0.20f);
                _selectedUnitRingRoot.anchorMin = selectedFootVp;
                _selectedUnitRingRoot.anchorMax = selectedFootVp;
                _selectedUnitRingRoot.pivot = new Vector2(0.5f, 0.5f);
                _selectedUnitRingRoot.anchoredPosition = new Vector2(0f, 4f);
                var pulse = ExperienceSettings.ReducedMotion
                    ? 1f
                    : 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 5.4f);
                _selectedUnitRingRoot.localScale = new Vector3(pulse, pulse, 1f);
            }

            // On-unit foot status rings: azure snare/frost ring under slowed enemies & golden bell halo under aegis guards!
            var activeHalos = 0;
            var enemies = battle.Enemies;
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (!enemy.IsAlive || _controller.GetDisplayedEnemyHealth(enemy) <= 0) continue;
                if (!enemy.IsSlowed && !enemy.IsBurning) continue;

                var halo = EnsureFootHalo(activeHalos++);
                var vp = _controller.GetEnemyFootViewportPoint(enemy);
                halo.rectTransform.anchorMin = vp;
                halo.rectTransform.anchorMax = vp;
                halo.rectTransform.anchoredPosition = new Vector2(0f, 3f);
                halo.rectTransform.sizeDelta = new Vector2(46f, 28f);
                halo.color = enemy.IsBurning
                    ? new Color(1.00f, 0.38f, 0.12f, 0.68f)
                    : new Color(0.24f, 0.88f, 0.86f, 0.66f);
            }

            var guards = battle.Guards;
            for (var i = 0; i < guards.Count; i++)
            {
                var guard = guards[i];
                if (!guard.IsAlive || guard.BonusArmorRemainingTicks <= 0 || _controller.GetDisplayedGuardHealth(guard) <= 0)
                {
                    continue;
                }

                var halo = EnsureFootHalo(activeHalos++);
                var vp = _controller.GetGuardFootViewportPoint(guard);
                halo.rectTransform.anchorMin = vp;
                halo.rectTransform.anchorMax = vp;
                halo.rectTransform.anchoredPosition = new Vector2(0f, 4f);
                halo.rectTransform.sizeDelta = new Vector2(48f, 32f);
                halo.color = new Color(0.98f, 0.82f, 0.28f, 0.78f);
            }

            for (var i = activeHalos; i < _footHaloPool.Count; i++)
            {
                if (_footHaloPool[i].gameObject.activeSelf)
                {
                    _footHaloPool[i].gameObject.SetActive(false);
                }
            }
        }

        private Image EnsureFootHalo(int index)
        {
            while (_footHaloPool.Count <= index)
            {
                var img = ShellUiFactory.CreateImage(_unitFootHalosRoot, $"UnitFootHalo_{_footHaloPool.Count}",
                    ShellUiFactory.DoubleRingSprite, Color.white);
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _footHaloPool.Add(img);
            }

            var target = _footHaloPool[index];
            if (!target.gameObject.activeSelf)
            {
                target.gameObject.SetActive(true);
            }
            return target;
        }

        private void BuildAmbientScrollMotes()
        {
            _ambientMotes.Clear();
            var specs = new[]
            {
                (y: 0.14f, w: 260f, h: 58f, speed: 0.011f, phase: 0.08f, alpha: 0.085f, leaf: false),
                (y: 0.88f, w: 300f, h: 64f, speed: 0.009f, phase: 0.52f, alpha: 0.080f, leaf: false),
                (y: 0.28f, w: 14f,  h: 9f,  speed: 0.024f, phase: 0.21f, alpha: 0.36f,  leaf: true),
                (y: 0.62f, w: 13f,  h: 8f,  speed: 0.020f, phase: 0.64f, alpha: 0.34f,  leaf: true),
                (y: 0.46f, w: 12f,  h: 8f,  speed: 0.027f, phase: 0.83f, alpha: 0.30f,  leaf: true)
            };

            for (var i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                var color = s.leaf
                    ? new Color(0.95f, 0.79f, 0.34f, s.alpha)
                    : new Color(0.95f, 0.93f, 0.86f, s.alpha);
                var sprite = s.leaf ? ShellUiFactory.CircleSprite : ShellUiFactory.SoftGlowSprite;
                var img = ShellUiFactory.CreateImage(_ambientScrollRoot, $"ScrollAmbient_{i}", sprite, color);
                img.raycastTarget = false;
                img.rectTransform.sizeDelta = new Vector2(s.w, s.h);
                _ambientMotes.Add(new AmbientScrollMote
                {
                    Rect = img.rectTransform,
                    Image = img,
                    BaseY = s.y,
                    Speed = s.speed,
                    Phase = s.phase,
                    BaseAlpha = s.alpha,
                    IsGoldenLeaf = s.leaf
                });
            }
        }

        private void SyncAmbientScrollMotes()
        {
            if (_ambientScrollRoot == null) return;
            var showAmbient = !ExperienceSettings.ReducedMotion && !_controller.IsShowingStory;
            if (_ambientScrollRoot.gameObject.activeSelf != showAmbient)
            {
                _ambientScrollRoot.gameObject.SetActive(showAmbient);
            }
            if (!showAmbient) return;

            var t = Time.unscaledTime;
            for (var i = 0; i < _ambientMotes.Count; i++)
            {
                var m = _ambientMotes[i];
                var x = Mathf.Repeat(m.Phase + t * m.Speed, 1.16f) - 0.08f;
                var yWave = Mathf.Sin(t * (m.IsGoldenLeaf ? 1.6f : 0.55f) + i * 1.7f) * (m.IsGoldenLeaf ? 0.028f : 0.010f);
                var ny = Mathf.Clamp01(m.BaseY + yWave);
                m.Rect.anchorMin = new Vector2(x, 1f - ny);
                m.Rect.anchorMax = new Vector2(x, 1f - ny);
                m.Rect.anchoredPosition = Vector2.zero;
                if (m.IsGoldenLeaf)
                {
                    m.Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.3f + i) * 32f);
                }
            }
        }

        private static void AnchorAtMapPoint(RectTransform rect, NormalizedPoint point, Vector2 size)
        {
            var anchor = new Vector2(point.X, 1f - point.Y);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
        }

        private static void ClearChildren(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            for (var index = parent.childCount - 1; index >= 0; index--)
            {
                Destroy(parent.GetChild(index).gameObject);
            }
        }
    }
}
