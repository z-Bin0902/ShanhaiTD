using System;
using System.Collections.Generic;
using ShanhaiTD.Content;
using ShanhaiTD.Meta;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// First-chapter South Mountains overworld scroll map in Song-dynasty Qinglv-Shanshui style.
    /// Features silk-brocade scroll mounting (eliminating widescreen bars), curved mountain-trail
    /// stepping markers, double-ring imperial landmark medallions with carved cinnabar numerals,
    /// breathing aura highlights on active nodes, and an illustrated Xuan-paper stage briefing card.
    /// </summary>
    public sealed partial class CampaignMapView : MonoBehaviour
    {
        public event Action<ContentId> LevelSelected;

        public event Action<ContentId, BattleChallengeMode> LevelModeSelected;

        public event Action BackRequested;

        private static readonly int[] IconCropPx = { 196, 176, 196, 176, 176, 184, 184 };

        private RectTransform _root;
        private CampaignChapterDefinition _chapter;
        private CampaignProgress _progress;
        private float _contentAspect = 16f / 9f;
        private Rect _appliedSafeArea;
        private RectTransform _backdropRect;
        private RectTransform _scrollFrameRect;
        private RectTransform _mapPanel;
        private RectTransform _trailRoot;
        private readonly List<NodeVisual> _nodeVisuals = new List<NodeVisual>();
        private readonly List<TrailSegmentVisual> _trailSegments = new List<TrailSegmentVisual>();
        private Texture2D _mapTexture;

        private Text _headerStarsText;
        private GameObject _dim;
        private RectTransform _levelCard;
        private Image _cardPreviewIcon;
        private Text _cardOrderSealText;
        private Text _cardTitle;
        private Text _cardStory;
        private Text _cardHintText;
        private Text _cardEnemies;
        private Text _cardModeRuleText;
        private readonly Image[] _cardModeBgs = new Image[3];
        private readonly Text[] _cardModeLabels = new Text[3];
        private BattleChallengeMode _selectedChallengeMode = BattleChallengeMode.Standard;
        private PrototypeLevelDefinition _cardLoadedLevel;
        private CampaignNodeDefinition _cardNode;
        private GameObject _toast;
        private Text _toastText;
        private float _toastHideAt;

        private sealed class TrailSegmentVisual
        {
            public ContentId TargetLevelId;
            public bool IsLit;
            public readonly List<Image> Dots = new List<Image>(9);
        }

        private sealed class NodeVisual
        {
            public NodeVisual(CampaignNodeDefinition node, Sprite landmarkCrop)
            {
                Node = node;
                LandmarkCrop = landmarkCrop;
            }

            public CampaignNodeDefinition Node { get; }

            public Sprite LandmarkCrop { get; }

            public Image AuraGlow { get; set; }

            public Image OuterDoubleRing { get; set; }

            public Image Icon { get; set; }

            public Image LockDim { get; set; }

            public GameObject Lock { get; set; }

            public Image OrderSealImage { get; set; }

            public Text OrderSealText { get; set; }

            public Image NamePlaque { get; set; }

            public Text NameText { get; set; }

            public Image StatusPill { get; set; }

            public Text StarsText { get; set; }

            public bool IsActiveFrontier { get; set; }

            public bool IsUnlockedPlayable { get; set; }

            public RectTransform ShadowRect { get; set; }

            public RectTransform MedallionBaseRect { get; set; }

            public RectTransform IconMaskRect { get; set; }
        }

        public void Build(RectTransform parent, CampaignChapterDefinition chapter)
        {
            _chapter = chapter ?? throw new ArgumentNullException(nameof(chapter));
            _root = ShellUiFactory.CreateRect(parent, "CampaignMap");
            ShellUiFactory.FitToSafeArea(_root);
            _appliedSafeArea = Screen.safeArea;

            BuildScrollMountingAndBackdrop();
            DrawMapPanel();
            DrawTrailSegments();
            DrawNodes();
            DrawHeader();
            DrawLevelCard();
            BuildMetaModals();
            CreateToast();
            Hide();
        }

        private void BuildScrollMountingAndBackdrop()
        {
            // Full-bleed dark-jade silk brocade mount overscanned beyond safeArea so 20:9+ notched
            // Android screens feel like an unrolled museum handscroll rather than letterboxed bars.
            var silkMount = ShellUiFactory.CreateRect(_root, "ScrollBrocadeMount");
            ShellUiFactory.Stretch(silkMount);
            silkMount.offsetMin = new Vector2(-360f, -160f);
            silkMount.offsetMax = new Vector2(360f, 160f);

            var mountBg = silkMount.gameObject.AddComponent<Image>();
            mountBg.sprite = ShellUiFactory.WhiteSprite;
            mountBg.color = ShellUiFactory.NightInk;
            mountBg.raycastTarget = false;

            var artBackdrop = Resources.Load<Sprite>("Art/art_bg_campaign_south01");
            _mapTexture = artBackdrop != null ? artBackdrop.texture : null;
            _contentAspect = _mapTexture != null
                ? (float)_mapTexture.width / Mathf.Max(1, _mapTexture.height)
                : 16f / 9f;

            // Ambient dimmed bleed of the painting behind the silk mount for warm tonal continuity
            if (artBackdrop != null)
            {
                var ambient = ShellUiFactory.CreateImage(
                    silkMount,
                    "AmbientScrollBleed",
                    artBackdrop,
                    new Color(0.22f, 0.34f, 0.33f, 0.36f));
                ShellUiFactory.Stretch(ambient.rectTransform);
            }

            // Gold brocade frame slightly larger than the mounted painting
            var frame = ShellUiFactory.CreateImage(
                _root,
                "ScrollGoldMountingFrame",
                ShellUiFactory.ScrollPlaqueSprite,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.75f));
            _scrollFrameRect = frame.rectTransform;
            FitToAspect(_scrollFrameRect, _contentAspect);
            _scrollFrameRect.offsetMin = new Vector2(-10f, -10f);
            _scrollFrameRect.offsetMax = new Vector2(10f, 10f);

            var backdrop = ShellUiFactory.CreateImage(
                _root,
                "Backdrop",
                artBackdrop != null ? artBackdrop : ShellUiFactory.WhiteSprite,
                artBackdrop != null ? Color.white : ShellUiFactory.Paper);
            _backdropRect = backdrop.rectTransform;
            FitToAspect(_backdropRect, _contentAspect);
            ShellUiFactory.AddInnerFrame(_backdropRect,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.42f),
                3f, 2f);
            ShellUiFactory.AddCornerOrnaments(_backdropRect, ShellUiFactory.Gold, 12f, 34f, 3f);
        }

        /// <summary>Fits a rect inside its parent with the given content aspect (contain) so no landmark crops.</summary>
        private static void FitToAspect(RectTransform rect, float contentAspect)
        {
            var safe = Screen.safeArea;
            var width = safe.width > 0f ? safe.width : Mathf.Max(1f, Screen.width);
            var height = safe.height > 0f ? safe.height : Mathf.Max(1f, Screen.height);
            var parentAspect = height > 0f ? width / height : 16f / 9f;
            if (parentAspect > contentAspect)
            {
                var widthFraction = contentAspect / parentAspect;
                rect.anchorMin = new Vector2((1f - widthFraction) * 0.5f, 0f);
                rect.anchorMax = new Vector2((1f + widthFraction) * 0.5f, 1f);
            }
            else
            {
                var heightFraction = parentAspect / contentAspect;
                rect.anchorMin = new Vector2(0f, (1f - heightFraction) * 0.5f);
                rect.anchorMax = new Vector2(1f, (1f + heightFraction) * 0.5f);
            }

            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void Update()
        {
            if (_root != null && _root.gameObject.activeSelf && _appliedSafeArea != Screen.safeArea)
            {
                _appliedSafeArea = Screen.safeArea;
                ShellUiFactory.FitToSafeArea(_root);
                if (_scrollFrameRect != null)
                {
                    FitToAspect(_scrollFrameRect, _contentAspect);
                    _scrollFrameRect.offsetMin = new Vector2(-10f, -10f);
                    _scrollFrameRect.offsetMax = new Vector2(10f, 10f);
                }

                if (_backdropRect != null)
                {
                    FitToAspect(_backdropRect, _contentAspect);
                }

                if (_mapPanel != null)
                {
                    FitToAspect(_mapPanel, _contentAspect);
                }
            }

            if (_toast != null && _toast.activeSelf && Time.unscaledTime >= _toastHideAt)
            {
                _toast.SetActive(false);
            }

            // Kingdom-Rush-style living overworld: breathing landmark hover & traveling golden trail pearls
            if (_root != null && _root.gameObject.activeSelf)
            {
                AnimateCampaignOverworld();
            }
        }

        private void AnimateCampaignOverworld()
        {
            var reduced = ExperienceSettings.ReducedMotion;
            var now = Time.unscaledTime;
            var pulse = 0.5f + 0.5f * Mathf.Sin(now * 2.6f);

            var litDotCursor = 0;
            var totalLitDots = 0;
            for (var s = 0; s < _trailSegments.Count; s++)
            {
                if (_trailSegments[s].IsLit)
                {
                    totalLitDots += _trailSegments[s].Dots.Count;
                }
            }

            var waveHead = totalLitDots > 0
                ? Mathf.Repeat(now * 6.2f, totalLitDots + 4f)
                : -10f;

            for (var s = 0; s < _trailSegments.Count; s++)
            {
                var seg = _trailSegments[s];
                for (var d = 0; d < seg.Dots.Count; d++)
                {
                    var dot = seg.Dots[d];
                    if (!seg.IsLit || reduced)
                    {
                        dot.rectTransform.localScale = Vector3.one;
                        continue;
                    }

                    var dist = Mathf.Abs(litDotCursor - waveHead);
                    var glow = Mathf.Clamp01(1f - (dist / 2.4f));
                    var dotScale = 1f + (0.36f * glow);
                    dot.rectTransform.localScale = new Vector3(dotScale, dotScale, 1f);
                    var baseCol = d % 2 == 0 ? ShellUiFactory.BrightGold : ShellUiFactory.BrightCinnabar;
                    dot.color = Color.Lerp(baseCol, ShellUiFactory.PaperLight, glow * 0.55f);
                    litDotCursor++;
                }
            }

            for (var index = 0; index < _nodeVisuals.Count; index++)
            {
                var visual = _nodeVisuals[index];
                var bob = (!reduced && visual.IsUnlockedPlayable)
                    ? Mathf.Sin(now * 2.3f + index * 0.85f) * (visual.IsActiveFrontier ? 4.2f : 2.0f)
                    : 0f;

                if (visual.MedallionBaseRect != null)
                {
                    visual.MedallionBaseRect.anchoredPosition = new Vector2(0f, 14f + bob);
                }
                if (visual.IconMaskRect != null)
                {
                    visual.IconMaskRect.anchoredPosition = new Vector2(0f, 14f + bob);
                }
                if (visual.OuterDoubleRing != null)
                {
                    visual.OuterDoubleRing.rectTransform.anchoredPosition = new Vector2(0f, 14f + bob);
                }
                if (visual.OrderSealImage != null)
                {
                    visual.OrderSealImage.rectTransform.anchoredPosition = new Vector2(-42f, 54f + bob);
                }
                if (visual.ShadowRect != null)
                {
                    var shScale = 1f - (bob * 0.014f);
                    visual.ShadowRect.localScale = new Vector3(shScale, shScale, 1f);
                }

                if (visual.AuraGlow == null || !visual.AuraGlow.gameObject.activeSelf)
                {
                    continue;
                }

                visual.AuraGlow.rectTransform.anchoredPosition = new Vector2(0f, 14f + bob);
                if (!reduced)
                {
                    var alpha = visual.IsActiveFrontier
                        ? Mathf.Lerp(0.38f, 0.76f, pulse)
                        : Mathf.Lerp(0.18f, 0.34f, pulse);
                    var scale = visual.IsActiveFrontier
                        ? Mathf.Lerp(0.95f, 1.12f, pulse)
                        : 1f;
                    var c = visual.AuraGlow.color;
                    c.a = alpha;
                    visual.AuraGlow.color = c;
                    visual.AuraGlow.rectTransform.localScale = new Vector3(scale, scale, 1f);
                }
                else
                {
                    visual.AuraGlow.rectTransform.localScale = Vector3.one;
                }
            }
        }

        public void Show()
        {
            if (_root == null)
            {
                return;
            }

            _root.gameObject.SetActive(true);
            if (_dim != null)
            {
                _dim.SetActive(false);
            }

            if (_levelCard != null)
            {
                _levelCard.gameObject.SetActive(false);
            }

            CloseMetaModals();
            _cardNode = null;
        }

        public void Hide()
        {
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
            }
        }

        /// <summary>Re-renders every node and trail segment from session campaign progress.</summary>
        public void RefreshProgress(CampaignProgress progress)
        {
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));

            var totalStars = CampaignProgressStore.CalculateTotalStars(progress, _chapter);
            var maxPlayableStars = 0;
            for (var i = 0; i < _chapter.Nodes.Count; i++)
            {
                if (_chapter.Nodes[i].IsPlayable)
                {
                    maxPlayableStars += 3;
                }
            }

            var earnedSeals = progress.CalculateEarnedChallengeSeals(_chapter);
            var maxSeals = _chapter.Nodes.Count * 2;
            if (_headerStarsText != null)
            {
                if (earnedSeals > 0)
                {
                    _headerStarsText.text = $"★ {totalStars}/{maxPlayableStars}  ·  试炼 {earnedSeals}/{maxSeals}";
                }
                else
                {
                    _headerStarsText.text = maxPlayableStars > 0
                        ? $"卷印  ★ {totalStars} / {maxPlayableStars}"
                        : $"卷印  ★ {totalStars}";
                }
            }

            for (var s = 0; s < _trailSegments.Count; s++)
            {
                var seg = _trailSegments[s];
                var lit = progress.IsUnlocked(seg.TargetLevelId);
                seg.IsLit = lit;
                for (var d = 0; d < seg.Dots.Count; d++)
                {
                    seg.Dots[d].color = lit
                        ? (d % 2 == 0 ? ShellUiFactory.BrightGold : ShellUiFactory.BrightCinnabar)
                        : new Color(ShellUiFactory.Ink.r, ShellUiFactory.Ink.g, ShellUiFactory.Ink.b, 0.42f);
                }
            }

            for (var index = 0; index < _nodeVisuals.Count; index++)
            {
                var visual = _nodeVisuals[index];
                var unlocked = progress.IsUnlocked(visual.Node.LevelId);
                var playable = visual.Node.IsPlayable;
                var stars = progress.GetBestStars(visual.Node.LevelId);
                var isFrontier = unlocked && playable && stars == 0;
                visual.IsActiveFrontier = isFrontier;
                visual.IsUnlockedPlayable = unlocked && playable;

                if (visual.AuraGlow != null)
                {
                    visual.AuraGlow.gameObject.SetActive(unlocked && playable);
                    visual.AuraGlow.color = isFrontier
                        ? new Color(ShellUiFactory.BrightCinnabar.r, ShellUiFactory.BrightCinnabar.g, ShellUiFactory.BrightCinnabar.b, 0.55f)
                        : new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0.28f);
                }

                if (visual.OuterDoubleRing != null)
                {
                    visual.OuterDoubleRing.color = unlocked && playable
                        ? (isFrontier ? ShellUiFactory.BrightGold : ShellUiFactory.Gold)
                        : new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.58f);
                }

                if (visual.LockDim != null)
                {
                    visual.LockDim.enabled = !unlocked || !playable;
                    visual.LockDim.color = unlocked
                        ? new Color(0.06f, 0.14f, 0.14f, 0.44f)
                        : new Color(0.04f, 0.10f, 0.11f, 0.52f);
                }

                if (visual.Lock != null)
                {
                    visual.Lock.SetActive(!unlocked || !playable);
                }

                if (visual.OrderSealImage != null)
                {
                    visual.OrderSealImage.color = unlocked && playable
                        ? ShellUiFactory.Cinnabar
                        : new Color(ShellUiFactory.Ink.r, ShellUiFactory.Ink.g, ShellUiFactory.Ink.b, 0.85f);
                }

                if (visual.OrderSealText != null)
                {
                    visual.OrderSealText.color = unlocked && playable
                        ? ShellUiFactory.PaperLight
                        : ShellUiFactory.PaperShadow;
                }

                if (visual.NamePlaque != null)
                {
                    visual.NamePlaque.color = unlocked && playable
                        ? new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.90f)
                        : new Color(ShellUiFactory.Ink.r, ShellUiFactory.Ink.g, ShellUiFactory.Ink.b, 0.72f);
                }

                visual.NameText.color = unlocked && playable
                    ? ShellUiFactory.PaperLight
                    : new Color(ShellUiFactory.Paper.r, ShellUiFactory.Paper.g, ShellUiFactory.Paper.b, 0.72f);
                visual.NameText.fontStyle = unlocked ? FontStyle.Bold : FontStyle.Normal;

                if (visual.StarsText != null)
                {
                    if (stars > 0)
                    {
                        var ironDone = progress.IsChallengeCleared(visual.Node.LevelId, BattleChallengeMode.IronTrial);
                        var loneDone = progress.IsChallengeCleared(visual.Node.LevelId, BattleChallengeMode.LoneSeal);
                        var sealSuffix = (ironDone && loneDone) ? " ◆◈" : (ironDone ? " ◆" : (loneDone ? " ◈" : string.Empty));
                        visual.StarsText.text = $"{new string('★', stars)}{new string('☆', Mathf.Max(0, 3 - stars))}{sealSuffix}";
                        visual.StarsText.color = ShellUiFactory.BrightGold;
                        visual.StarsText.gameObject.SetActive(true);
                        if (visual.StatusPill != null)
                        {
                            visual.StatusPill.color = new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.86f);
                            visual.StatusPill.gameObject.SetActive(true);
                        }
                    }
                    else if (unlocked && playable)
                    {
                        visual.StarsText.text = "可入卷";
                        visual.StarsText.color = ShellUiFactory.PaperLight;
                        visual.StarsText.gameObject.SetActive(true);
                        if (visual.StatusPill != null)
                        {
                            visual.StatusPill.color = ShellUiFactory.Cinnabar;
                            visual.StatusPill.gameObject.SetActive(true);
                        }
                    }
                    else
                    {
                        visual.StarsText.text = string.Empty;
                        visual.StarsText.gameObject.SetActive(false);
                        if (visual.StatusPill != null)
                        {
                            visual.StatusPill.gameObject.SetActive(false);
                        }
                    }
                }
            }

            RefreshMetaHeaderAndModals();
        }

        private void DrawHeader()
        {
            // Left: Jade & gold framed Return plaque
            var back = ShellUiFactory.CreateButton(
                _root,
                "BackButton",
                "⟨ 返回卷首",
                () => BackRequested?.Invoke(),
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.88f),
                ShellUiFactory.PaperLight,
                22);
            var backRect = back.transform as RectTransform;
            backRect.anchorMin = new Vector2(0f, 1f);
            backRect.anchorMax = new Vector2(0f, 1f);
            backRect.pivot = new Vector2(0f, 1f);
            backRect.anchoredPosition = new Vector2(20f, -16f);
            backRect.sizeDelta = new Vector2(188f, 56f);
            ShellUiFactory.AddInnerFrame(backRect,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.72f), 5f, 1.5f);

            // Center: Ornate Chapter Scroll Banner Plaque
            var headerPlaque = ShellUiFactory.CreateImage(
                _root,
                "ChapterHeaderPlaque",
                ShellUiFactory.ScrollPlaqueSprite,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.88f));
            headerPlaque.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            headerPlaque.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            headerPlaque.rectTransform.pivot = new Vector2(0.5f, 1f);
            headerPlaque.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            headerPlaque.rectTransform.sizeDelta = new Vector2(540f, 76f);
            ShellUiFactory.AddInnerFrame(headerPlaque.rectTransform,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.70f), 6f, 1.5f);
            ShellUiFactory.AddCornerOrnaments(headerPlaque.rectTransform, ShellUiFactory.BrightGold, 10f, 18f, 2f);

            var chapterTitle = ShellUiFactory.CreateText(
                headerPlaque.rectTransform,
                "ChapterTitle",
                _chapter.DisplayName,
                31,
                ShellUiFactory.PaperLight,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            chapterTitle.rectTransform.anchorMin = new Vector2(0f, 0f);
            chapterTitle.rectTransform.anchorMax = new Vector2(0.64f, 1f);
            chapterTitle.rectTransform.offsetMin = new Vector2(28f, 0f);
            chapterTitle.rectTransform.offsetMax = Vector2.zero;

            var subtitleSeal = ShellUiFactory.CreateImage(
                headerPlaque.rectTransform,
                "SubtitleSeal",
                ShellUiFactory.SealFrameSprite,
                ShellUiFactory.Cinnabar);
            subtitleSeal.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            subtitleSeal.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            subtitleSeal.rectTransform.pivot = new Vector2(1f, 0.5f);
            subtitleSeal.rectTransform.anchoredPosition = new Vector2(-22f, 0f);
            subtitleSeal.rectTransform.sizeDelta = new Vector2(158f, 42f);

            var subtitle = ShellUiFactory.CreateText(
                subtitleSeal.rectTransform,
                "ChapterSubtitle",
                _chapter.Subtitle,
                21,
                ShellUiFactory.PaperLight,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Stretch(subtitle.rectTransform);

            // Right: Total Scroll Seals Badge
            var starPlaque = ShellUiFactory.CreateImage(
                _root,
                "HeaderStarsPlaque",
                ShellUiFactory.ScrollPlaqueSprite,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.88f));
            starPlaque.rectTransform.anchorMin = new Vector2(1f, 1f);
            starPlaque.rectTransform.anchorMax = new Vector2(1f, 1f);
            starPlaque.rectTransform.pivot = new Vector2(1f, 1f);
            starPlaque.rectTransform.anchoredPosition = new Vector2(-20f, -16f);
            starPlaque.rectTransform.sizeDelta = new Vector2(262f, 56f);
            ShellUiFactory.AddInnerFrame(starPlaque.rectTransform,
                new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0.72f),
                5f, 1.5f);

            starPlaque.raycastTarget = true;
            var starBtn = starPlaque.gameObject.AddComponent<Button>();
            starBtn.targetGraphic = starPlaque;
            starBtn.transition = Selectable.Transition.None;
            starBtn.onClick.AddListener(OpenTalentPavilion);
            ShellUiFactory.AttachTactileSpring(starPlaque);

            _headerStarsText = ShellUiFactory.CreateText(
                starPlaque.rectTransform,
                "HeaderStarsText",
                "卷印  ★ 0 / 21",
                21,
                ShellUiFactory.BrightGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Stretch(_headerStarsText.rectTransform);

            BuildMetaHeaderButtons();
        }

        private void DrawMapPanel()
        {
            _mapPanel = ShellUiFactory.CreateRect(_root, "MapPanel");
            FitToAspect(_mapPanel, _contentAspect);

            _trailRoot = ShellUiFactory.CreateRect(_mapPanel, "CampaignTrailLayer");
            ShellUiFactory.Stretch(_trailRoot);
        }

        private void DrawTrailSegments()
        {
            _trailSegments.Clear();
            for (var index = 0; index < _chapter.Nodes.Count - 1; index++)
            {
                var fromNode = _chapter.Nodes[index];
                var toNode = _chapter.Nodes[index + 1];
                var p0 = new Vector2(fromNode.MapPosition.X, 1f - fromNode.MapPosition.Y);
                var p2 = new Vector2(toNode.MapPosition.X, 1f - toNode.MapPosition.Y);
                var chord = p2 - p0;
                var perp = new Vector2(-chord.y, chord.x);
                if (perp.sqrMagnitude > 0.0001f)
                {
                    perp.Normalize();
                }

                var archDir = (index % 2 == 0 ? 1f : -1f) * 0.038f;
                var control = (p0 + p2) * 0.5f + perp * archDir;

                var segVisual = new TrailSegmentVisual
                {
                    TargetLevelId = toNode.LevelId
                };

                const int dotCount = 8;
                for (var step = 1; step <= dotCount; step++)
                {
                    var t = step / (float)(dotCount + 1);
                    var omt = 1f - t;
                    var anchor = (omt * omt * p0) + (2f * omt * t * control) + (t * t * p2);

                    var shadow = ShellUiFactory.CreateImage(
                        _trailRoot,
                        $"TrailShadow_{index}_{step}",
                        ShellUiFactory.CircleSprite,
                        new Color(0.02f, 0.06f, 0.06f, 0.36f));
                    shadow.rectTransform.anchorMin = anchor;
                    shadow.rectTransform.anchorMax = anchor;
                    shadow.rectTransform.anchoredPosition = new Vector2(1.5f, -2f);
                    shadow.rectTransform.sizeDelta = new Vector2(13f, 13f);

                    var dot = ShellUiFactory.CreateImage(
                        _trailRoot,
                        $"TrailDot_{index}_{step}",
                        ShellUiFactory.CircleSprite,
                        ShellUiFactory.BronzeGold);
                    dot.rectTransform.anchorMin = anchor;
                    dot.rectTransform.anchorMax = anchor;
                    dot.rectTransform.anchoredPosition = Vector2.zero;
                    dot.rectTransform.sizeDelta = step % 2 == 0 ? new Vector2(11f, 11f) : new Vector2(8.5f, 8.5f);
                    segVisual.Dots.Add(dot);
                }

                _trailSegments.Add(segVisual);
            }
        }

        private void DrawNodes()
        {
            for (var index = 0; index < _chapter.Nodes.Count; index++)
            {
                var node = _chapter.Nodes[index];
                var cropPx = IconCropPx[Mathf.Clamp(index, 0, IconCropPx.Length - 1)];
                var iconSprite = CropMapSprite(node.MapPosition, cropPx);
                var visual = new NodeVisual(node, iconSprite);

                var nodeRect = ShellUiFactory.CreateRect(_mapPanel, $"Node{node.Order}");
                nodeRect.anchorMin = new Vector2(node.MapPosition.X, 1f - node.MapPosition.Y);
                nodeRect.anchorMax = new Vector2(node.MapPosition.X, 1f - node.MapPosition.Y);
                nodeRect.pivot = new Vector2(0.5f, 0.5f);
                nodeRect.sizeDelta = new Vector2(210f, 220f);
                nodeRect.anchoredPosition = Vector2.zero;

                var hit = nodeRect.gameObject.AddComponent<Image>();
                hit.sprite = ShellUiFactory.WhiteSprite;
                hit.color = new Color(0f, 0f, 0f, 0f);
                hit.raycastTarget = true;

                var button = nodeRect.gameObject.AddComponent<Button>();
                button.targetGraphic = hit;
                button.transition = Selectable.Transition.None;
                var captured = node;
                button.onClick.AddListener(() => OnNodeClicked(captured));
                ShellUiFactory.AttachTactileSpring(nodeRect);

                // 1. Breathing golden aura halo behind active playable nodes
                var aura = ShellUiFactory.CreateImage(
                    nodeRect,
                    "AuraGlow",
                    ShellUiFactory.SoftGlowSprite,
                    new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0.45f));
                ShellUiFactory.Place(aura.rectTransform, new Vector2(0f, 14f), new Vector2(174f, 174f));
                visual.AuraGlow = aura;

                // 2. Ground drop shadow under lifted medallion
                var shadow = ShellUiFactory.CreateImage(
                    nodeRect,
                    "Shadow",
                    ShellUiFactory.CircleSprite,
                    new Color(0.02f, 0.06f, 0.06f, 0.46f));
                ShellUiFactory.Place(shadow.rectTransform, new Vector2(2f, -34f), new Vector2(106f, 32f));
                visual.ShadowRect = shadow.rectTransform;

                // 3. Dark-jade medallion backing disc
                var backing = ShellUiFactory.CreateImage(
                    nodeRect,
                    "MedallionBase",
                    ShellUiFactory.MedallionDiscSprite,
                    ShellUiFactory.NightInk);
                ShellUiFactory.Place(backing.rectTransform, new Vector2(0f, 14f), new Vector2(112f, 112f));
                visual.MedallionBaseRect = backing.rectTransform;

                // 4. Circular landmark vignette mask
                var maskRect = ShellUiFactory.CreateRect(nodeRect, "IconMask");
                ShellUiFactory.Place(maskRect, new Vector2(0f, 14f), new Vector2(96f, 96f));
                visual.IconMaskRect = maskRect;
                var maskImage = maskRect.gameObject.AddComponent<Image>();
                maskImage.sprite = ShellUiFactory.CircleSprite;
                maskImage.color = Color.white;
                maskImage.raycastTarget = false;
                var mask = maskRect.gameObject.AddComponent<Mask>();
                mask.showMaskGraphic = false;

                var icon = ShellUiFactory.CreateImage(maskRect, "Icon", iconSprite, Color.white);
                ShellUiFactory.Stretch(icon.rectTransform);
                visual.Icon = icon;

                var lockDim = ShellUiFactory.CreateImage(
                    maskRect,
                    "LockDim",
                    ShellUiFactory.CircleSprite,
                    new Color(0.04f, 0.10f, 0.11f, 0.52f));
                ShellUiFactory.Stretch(lockDim.rectTransform);
                visual.LockDim = lockDim;

                var sealOverlayRoot = ShellUiFactory.CreateRect(maskRect, "Lock");
                ShellUiFactory.Stretch(sealOverlayRoot);
                var innerLockRing = ShellUiFactory.CreateImage(
                    sealOverlayRoot,
                    "InnerSealRing",
                    ShellUiFactory.RingSprite,
                    new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.42f));
                ShellUiFactory.Place(innerLockRing.rectTransform, Vector2.zero, new Vector2(62f, 62f));
                var lockLabel = ShellUiFactory.CreateText(
                    sealOverlayRoot,
                    "SealGlyph",
                    "封",
                    26,
                    new Color(ShellUiFactory.Paper.r, ShellUiFactory.Paper.g, ShellUiFactory.Paper.b, 0.85f),
                    TextAnchor.MiddleCenter,
                    FontStyle.Bold);
                ShellUiFactory.Stretch(lockLabel.rectTransform);
                visual.Lock = sealOverlayRoot.gameObject;

                // 5. Imperial concentric double gold bezel ring
                var doubleRing = ShellUiFactory.CreateImage(
                    nodeRect,
                    "GlowRing",
                    ShellUiFactory.DoubleRingSprite,
                    ShellUiFactory.BrightGold);
                ShellUiFactory.Place(doubleRing.rectTransform, new Vector2(0f, 14f), new Vector2(116f, 116f));
                visual.OuterDoubleRing = doubleRing;

                // 6. Top-left carved Cinnabar stage numeral seal (壹..柒)
                var orderSeal = ShellUiFactory.CreateImage(
                    nodeRect,
                    "OrderSeal",
                    ShellUiFactory.SealFrameSprite,
                    ShellUiFactory.Cinnabar);
                ShellUiFactory.Place(orderSeal.rectTransform, new Vector2(-42f, 54f), new Vector2(34f, 34f));
                var orderText = ShellUiFactory.CreateText(
                    orderSeal.rectTransform,
                    "OrderLabel",
                    ShellUiFactory.FormatChineseOrder(node.Order),
                    17,
                    ShellUiFactory.PaperLight,
                    TextAnchor.MiddleCenter,
                    FontStyle.Bold);
                ShellUiFactory.Stretch(orderText.rectTransform);
                visual.OrderSealImage = orderSeal;
                visual.OrderSealText = orderText;

                // 7. Ornate dark-ink & gold-trimmed scroll nameplate below medallion
                var namePlaque = ShellUiFactory.CreateImage(
                    nodeRect,
                    "NameBack",
                    ShellUiFactory.ScrollPlaqueSprite,
                    new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.90f));
                ShellUiFactory.Place(namePlaque.rectTransform, new Vector2(0f, -54f), new Vector2(150f, 36f));
                ShellUiFactory.AddInnerFrame(namePlaque.rectTransform,
                    new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.56f), 3f, 1f);
                visual.NamePlaque = namePlaque;

                var nameLabel = ShellUiFactory.CreateText(
                    namePlaque.rectTransform,
                    $"NodeName{node.Order}",
                    node.DisplayName,
                    20,
                    ShellUiFactory.PaperLight,
                    TextAnchor.MiddleCenter,
                    FontStyle.Bold);
                ShellUiFactory.Stretch(nameLabel.rectTransform);
                visual.NameText = nameLabel;

                // 8. Star rating / playable ribbon pill beneath nameplate
                var statusPill = ShellUiFactory.CreateImage(
                    nodeRect,
                    "StatusPill",
                    ShellUiFactory.ScrollPlaqueSprite,
                    ShellUiFactory.Cinnabar);
                ShellUiFactory.Place(statusPill.rectTransform, new Vector2(0f, -85f), new Vector2(106f, 26f));
                visual.StatusPill = statusPill;

                var starsText = ShellUiFactory.CreateText(
                    nodeRect,
                    "NodeStars",
                    string.Empty,
                    17,
                    ShellUiFactory.BrightGold,
                    TextAnchor.MiddleCenter,
                    FontStyle.Bold);
                ShellUiFactory.Place(starsText.rectTransform, new Vector2(0f, -85f), new Vector2(116f, 26f));
                visual.StarsText = starsText;

                _nodeVisuals.Add(visual);
            }
        }

        /// <summary>Crops the painted map around the node's landmark as its circular vignette.</summary>
        private Sprite CropMapSprite(NormalizedPoint position, int cropPx)
        {
            if (_mapTexture == null)
            {
                return ShellUiFactory.CircleSprite;
            }

            var safeCrop = Mathf.Min(cropPx, Mathf.Min(_mapTexture.width, _mapTexture.height));
            var centerX = position.X * _mapTexture.width;
            var centerY = (1f - position.Y) * _mapTexture.height;
            var half = safeCrop * 0.5f;
            var x = Mathf.Clamp(centerX - half, 0f, _mapTexture.width - safeCrop);
            var y = Mathf.Clamp(centerY - half, 0f, _mapTexture.height - safeCrop);
            var sprite = Sprite.Create(
                _mapTexture, new Rect(x, y, safeCrop, safeCrop), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = $"MapCrop_{safeCrop}";
            return sprite;
        }

        private void OnNodeClicked(CampaignNodeDefinition node)
        {
            if (_progress == null || !_progress.IsUnlocked(node.LevelId))
            {
                ShowToast("此段山卷尚未展开 · 先守前驿以正山名");
                return;
            }

            if (!node.IsPlayable)
            {
                ShowToast("此段山卷尚在修撰 · 敬请期待后续篇章");
                return;
            }

            _cardNode = node;
            if (!ShanhaiTD.Content.Authoring.LevelCatalog.TryCreateLevel(node.LevelId, out var level))
            {
                ShowToast("此段山卷尚无可玩内容");
                return;
            }
            _cardLoadedLevel = level;
            _selectedChallengeMode = BattleChallengeMode.Standard;

            for (var i = 0; i < _nodeVisuals.Count; i++)
            {
                if (_nodeVisuals[i].Node.LevelId == node.LevelId && _cardPreviewIcon != null)
                {
                    _cardPreviewIcon.sprite = _nodeVisuals[i].LandmarkCrop;
                    break;
                }
            }

            if (_cardOrderSealText != null)
            {
                _cardOrderSealText.text = $"第\n{ShellUiFactory.FormatChineseOrder(node.Order)}";
            }

            _cardTitle.text = $"第{node.Order}关 · {node.DisplayName}";
            _cardStory.text = ChineseTextLayout.WrapLines(
                level.StoryLine, ChineseTextLayout.CharsPerLine(620f, 24));
            if (_cardHintText != null)
            {
                _cardHintText.text = string.IsNullOrWhiteSpace(level.TacticalHint)
                    ? $"共 {level.Waves.Count} 波妖潮  ·  初始灵材 {level.StartingGold}"
                    : level.TacticalHint;
            }

            CloseMetaModals();
            SyncLevelCardChallengeMode();
            _dim.SetActive(true);
            _levelCard.gameObject.SetActive(true);
        }

        private void DrawLevelCard()
        {
            var dimImage = ShellUiFactory.CreateImage(
                _root,
                "CardDim",
                ShellUiFactory.WhiteSprite,
                new Color(0.02f, 0.07f, 0.07f, 0.80f));
            _dim = dimImage.gameObject;
            ShellUiFactory.Stretch(dimImage.rectTransform);
            dimImage.rectTransform.offsetMin = new Vector2(-360f, -160f);
            dimImage.rectTransform.offsetMax = new Vector2(360f, 160f);
            dimImage.raycastTarget = true;
            _dim.SetActive(false);

            _levelCard = ShellUiFactory.CreateRect(_root, "LevelCard");
            ShellUiFactory.Place(_levelCard, Vector2.zero, new Vector2(780f, 574f));
            ShellUiFactory.AttachModalPopIn(_levelCard, 0.88f, 0.20f);

            var cardImage = _levelCard.gameObject.AddComponent<Image>();
            cardImage.sprite = ShellUiFactory.ScrollPlaqueSprite;
            cardImage.type = Image.Type.Sliced;
            cardImage.color = ShellUiFactory.PaperLight;
            cardImage.raycastTarget = true;

            ShellUiFactory.AddInnerFrame(_levelCard,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.65f),
                12f, 2f);
            ShellUiFactory.AddCornerOrnaments(_levelCard, ShellUiFactory.Cinnabar, 20f, 32f, 3f);

            var previewFrame = ShellUiFactory.CreateRect(_levelCard, "LandmarkPreviewMask");
            ShellUiFactory.Place(previewFrame, new Vector2(-274f, 184f), new Vector2(98f, 98f));
            var previewMaskImg = previewFrame.gameObject.AddComponent<Image>();
            previewMaskImg.sprite = ShellUiFactory.CircleSprite;
            previewMaskImg.raycastTarget = false;
            var previewMask = previewFrame.gameObject.AddComponent<Mask>();
            previewMask.showMaskGraphic = false;
            _cardPreviewIcon = ShellUiFactory.CreateImage(previewFrame, "PreviewArt", ShellUiFactory.CircleSprite, Color.white);
            ShellUiFactory.Stretch(_cardPreviewIcon.rectTransform);

            var previewBezel = ShellUiFactory.CreateImage(_levelCard, "PreviewBezel",
                ShellUiFactory.DoubleRingSprite, ShellUiFactory.BronzeGold);
            ShellUiFactory.Place(previewBezel.rectTransform, new Vector2(-274f, 184f), new Vector2(112f, 112f));

            var seal = ShellUiFactory.CreateImage(_levelCard, "CardOrderSeal",
                ShellUiFactory.SealFrameSprite, ShellUiFactory.Cinnabar);
            ShellUiFactory.Place(seal.rectTransform, new Vector2(294f, 190f), new Vector2(62f, 62f));
            _cardOrderSealText = ShellUiFactory.CreateText(seal.rectTransform, "Label", "第\n壹", 20,
                ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_cardOrderSealText.rectTransform);

            _cardTitle = ShellUiFactory.CreateText(
                _levelCard, "CardTitle", string.Empty, 36, ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            ShellUiFactory.Place(_cardTitle.rectTransform, new Vector2(24f, 202f), new Vector2(440f, 50f));

            var chapterSub = ShellUiFactory.CreateText(
                _levelCard, "CardChapterTag", "南山五藏卷  ·  青绿山水战局", 18, ShellUiFactory.Cinnabar,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            ShellUiFactory.Place(chapterSub.rectTransform, new Vector2(24f, 158f), new Vector2(440f, 28f));

            var divider = ShellUiFactory.CreateImage(_levelCard, "HeaderDivider", ShellUiFactory.WhiteSprite,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.50f));
            ShellUiFactory.Place(divider.rectTransform, new Vector2(0f, 120f), new Vector2(684f, 2f));

            _cardStory = ShellUiFactory.CreateText(
                _levelCard, "CardStory", string.Empty, 22, ShellUiFactory.Ink, TextAnchor.MiddleCenter);
            ShellUiFactory.Place(_cardStory.rectTransform, new Vector2(0f, 66f), new Vector2(660f, 82f));

            _cardHintText = ShellUiFactory.CreateText(
                _levelCard, "CardHint", string.Empty, 17, ShellUiFactory.MutedInk, TextAnchor.MiddleCenter);
            ShellUiFactory.Place(_cardHintText.rectTransform, new Vector2(0f, 8f), new Vector2(660f, 28f));

            var enemyStrip = ShellUiFactory.CreateImage(
                _levelCard,
                "EnemyPreviewStrip",
                ShellUiFactory.ScrollPlaqueSprite,
                new Color(ShellUiFactory.Paper.r * 0.94f, ShellUiFactory.Paper.g * 0.92f, ShellUiFactory.Paper.b * 0.88f, 1f));
            ShellUiFactory.Place(enemyStrip.rectTransform, new Vector2(0f, -34f), new Vector2(676f, 40f));

            _cardEnemies = ShellUiFactory.CreateText(
                enemyStrip.rectTransform, "CardEnemies", string.Empty, 19, ShellUiFactory.DeepTeal,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_cardEnemies.rectTransform);

            var modeButtons = new[]
            {
                (BattleChallengeMode.Standard, "ModeStandardButton", -228f),
                (BattleChallengeMode.IronTrial, "ModeIronButton", 0f),
                (BattleChallengeMode.LoneSeal, "ModeLoneButton", 228f)
            };
            for (var m = 0; m < modeButtons.Length; m++)
            {
                var capturedMode = modeButtons[m].Item1;
                var modeBtn = ShellUiFactory.CreateButton(
                    _levelCard,
                    modeButtons[m].Item2,
                    BattleChallengeCatalog.GetModeDisplayName(capturedMode),
                    () => SelectChallengeMode(capturedMode),
                    ShellUiFactory.NightInk,
                    ShellUiFactory.PaperLight,
                    19);
                var mRect = modeBtn.GetComponent<RectTransform>();
                ShellUiFactory.Place(mRect, new Vector2(modeButtons[m].Item3, -94f), new Vector2(216f, 46f));
                ShellUiFactory.AddInnerFrame(mRect,
                    new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.58f), 3f, 1.2f);
                _cardModeBgs[m] = modeBtn.GetComponent<Image>();
                _cardModeLabels[m] = modeBtn.GetComponentInChildren<Text>(true);
            }

            _cardModeRuleText = ShellUiFactory.CreateText(
                _levelCard, "CardModeRuleText", string.Empty, 16, ShellUiFactory.Cinnabar,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Place(_cardModeRuleText.rectTransform, new Vector2(0f, -142f), new Vector2(688f, 26f));

            var enter = ShellUiFactory.CreateButton(
                _levelCard, "EnterButton", "进入关卡", () => EnterSelectedLevel(),
                ShellUiFactory.Cinnabar, ShellUiFactory.PaperLight, 27);
            var enterRect = enter.transform as RectTransform;
            ShellUiFactory.Place(enterRect, new Vector2(-156f, -214f), new Vector2(268f, 68f));
            ShellUiFactory.AddInnerFrame(enterRect,
                new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0.80f),
                5f, 1.5f);

            var cancel = ShellUiFactory.CreateButton(
                _levelCard, "CancelButton", "暂缓入卷", () => CloseLevelCard(),
                ShellUiFactory.DeepTeal, ShellUiFactory.PaperLight, 25);
            var cancelRect = cancel.transform as RectTransform;
            ShellUiFactory.Place(cancelRect, new Vector2(156f, -214f), new Vector2(268f, 68f));
            ShellUiFactory.AddInnerFrame(cancelRect,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.55f),
                5f, 1.5f);

            _levelCard.gameObject.SetActive(false);
        }

        private void SelectChallengeMode(BattleChallengeMode mode)
        {
            if (_cardNode == null || _progress == null) return;
            if (!_progress.IsChallengeUnlocked(_cardNode.LevelId, mode))
            {
                ShowToast("需先通关本关「正名正卷」（至少1★）方可解锁试炼模式");
                return;
            }

            _selectedChallengeMode = mode;
            SyncLevelCardChallengeMode();
        }

        private void SyncLevelCardChallengeMode()
        {
            if (_cardNode == null || _cardLoadedLevel == null) return;
            var levelId = _cardNode.LevelId;
            var modes = new[] { BattleChallengeMode.Standard, BattleChallengeMode.IronTrial, BattleChallengeMode.LoneSeal };
            for (var i = 0; i < modes.Length; i++)
            {
                var m = modes[i];
                var unlocked = _progress != null && _progress.IsChallengeUnlocked(levelId, m);
                var cleared = _progress != null && _progress.IsChallengeCleared(levelId, m);
                var active = _selectedChallengeMode == m;
                if (_cardModeBgs[i] != null)
                {
                    _cardModeBgs[i].color = active
                        ? (m == BattleChallengeMode.LoneSeal ? ShellUiFactory.JadeTeal : ShellUiFactory.BrightCinnabar)
                        : (unlocked ? ShellUiFactory.NightInk : ShellUiFactory.PaperShadow);
                }
                if (_cardModeLabels[i] != null)
                {
                    var title = BattleChallengeCatalog.GetModeDisplayName(m);
                    string suffix;
                    if (!unlocked) suffix = " [锁]";
                    else if (m == BattleChallengeMode.Standard)
                    {
                        var st = _progress != null ? _progress.GetBestStars(levelId) : 0;
                        suffix = st > 0 ? $" {st}★" : string.Empty;
                    }
                    else
                    {
                        suffix = cleared ? " ✓" : string.Empty;
                    }
                    _cardModeLabels[i].text = title + suffix;
                    _cardModeLabels[i].color = active ? ShellUiFactory.PaperLight : (unlocked ? ShellUiFactory.BrightGold : ShellUiFactory.MutedInk);
                }
            }

            var waveCount = _selectedChallengeMode == BattleChallengeMode.Standard
                ? _cardLoadedLevel.Waves.Count
                : Mathf.Min(6, _cardLoadedLevel.Waves.Count);
            if (_cardEnemies != null)
            {
                _cardEnemies.text = $"出没异兽：{BuildEnemyPreview(_cardLoadedLevel)}    ·    共 {waveCount} 波";
            }
            if (_cardModeRuleText != null)
            {
                _cardModeRuleText.text = BattleChallengeCatalog.GetModeRuleSummary(_selectedChallengeMode);
            }
        }

        private void EnterSelectedLevel()
        {
            if (_cardNode == null)
            {
                return;
            }

            var selected = _cardNode;
            var mode = _selectedChallengeMode;
            CloseLevelCard();
            if (LevelModeSelected != null)
            {
                LevelModeSelected.Invoke(selected.LevelId, mode);
            }
            else
            {
                LevelSelected?.Invoke(selected.LevelId);
            }
        }

        private void CloseLevelCard()
        {
            _cardNode = null;
            _cardLoadedLevel = null;
            _levelCard.gameObject.SetActive(false);
            _dim.SetActive(false);
        }

        private void CreateToast()
        {
            _toast = new GameObject("Toast", typeof(RectTransform));
            _toast.transform.SetParent(_root, false);
            var toastRect = _toast.GetComponent<RectTransform>();
            toastRect.anchorMin = new Vector2(0.5f, 0f);
            toastRect.anchorMax = new Vector2(0.5f, 0f);
            toastRect.pivot = new Vector2(0.5f, 0f);
            toastRect.anchoredPosition = new Vector2(0f, 34f);
            toastRect.sizeDelta = new Vector2(560f, 56f);

            var image = _toast.AddComponent<Image>();
            image.sprite = ShellUiFactory.ScrollPlaqueSprite;
            image.type = Image.Type.Sliced;
            image.color = new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.92f);
            image.raycastTarget = false;
            ShellUiFactory.AddInnerFrame(toastRect,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.65f), 4f, 1.5f);

            _toastText = ShellUiFactory.CreateText(
                toastRect, "ToastText", string.Empty, 21, ShellUiFactory.BrightGold,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_toastText.rectTransform);
            ShellUiFactory.AttachModalPopIn(toastRect, 0.90f, 0.16f, horizontalUnfurlOnly: true);

            _toast.SetActive(false);
        }

        private void ShowToast(string message)
        {
            _toastText.text = message;
            _toastHideAt = Time.unscaledTime + 2.0f;
            _toast.SetActive(true);
        }

        private static string BuildEnemyPreview(PrototypeLevelDefinition level)
        {
            var kinds = new List<EnemyArchetype>();
            for (var waveIndex = 0; waveIndex < level.Waves.Count; waveIndex++)
            {
                var wave = level.Waves[waveIndex];
                for (var spawnIndex = 0; spawnIndex < wave.Spawns.Count; spawnIndex++)
                {
                    var kind = wave.Spawns[spawnIndex].Kind;
                    if (!kinds.Contains(kind))
                    {
                        kinds.Add(kind);
                    }
                }
            }

            kinds.Sort();
            var names = new string[kinds.Count];
            for (var index = 0; index < kinds.Count; index++)
            {
                names[index] = PrototypeContent.GetEnemyDefinition(kinds[index]).DisplayName;
            }

            return string.Join("、", names);
        }
    }
}
