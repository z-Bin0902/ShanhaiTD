using System;
using System.Collections.Generic;
using ShanhaiTD.Content;
using ShanhaiTD.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// First-chapter campaign map. Node visuals and click behaviour are driven by the
    /// session progress: locked nodes show a seal, unlocked nodes are selectable, and the
    /// best scroll-seal rating is shown under a cleared level. Playable nodes raise a
    /// level-selected request; locked or not-yet-authored nodes only show a hint.
    /// </summary>
    public sealed class CampaignMapView : MonoBehaviour
    {
        public event Action<ContentId> LevelSelected;

        public event Action BackRequested;

        // The painted campaign map (art_bg_campaign_south01) is the map itself. The panel
        // is a letterboxed transparent container (painting aspect) so nodes sit directly
        // on the art at their authored map positions on any device aspect.
        private RectTransform _root;
        private CampaignChapterDefinition _chapter;
        private CampaignProgress _progress;
        /// <summary>Aspect of the painted map texture; the map panel is letterboxed to it.</summary>
        private float _contentAspect = 16f / 9f;
        private RectTransform _mapPanel;
        private readonly List<NodeVisual> _nodeVisuals = new List<NodeVisual>();
        private Texture2D _mapTexture;

        // Each level icon is a circular crop of the painted map around its circled
        // landmark. The crop size follows the size of the hand-drawn circle on the art.
        private static readonly int[] IconCropPx = { 180, 150, 160, 140, 150, 150, 140 };
        private GameObject _dim;
        private RectTransform _levelCard;
        private Text _cardTitle;
        private Text _cardStory;
        private Text _cardEnemies;
        private CampaignNodeDefinition _cardNode;
        private GameObject _toast;
        private Text _toastText;
        private float _toastHideAt;

        private sealed class NodeVisual
        {
            public NodeVisual(CampaignNodeDefinition node)
            {
                Node = node;
            }

            public CampaignNodeDefinition Node { get; }

            /// <summary>Glowing seam around the cut-out piece (the level marker).</summary>
            public Image Ring { get; set; }

            /// <summary>Circular crop of the painted map (the circled landmark itself).</summary>
            public Image Icon { get; set; }

            public Image LockDim { get; set; }

            public GameObject Lock { get; set; }

            public Text NameText { get; set; }

            public Text StarsText { get; set; }
        }

        public void Build(RectTransform parent, CampaignChapterDefinition chapter)
        {
            _chapter = chapter ?? throw new ArgumentNullException(nameof(chapter));
            _root = ShellUiFactory.CreateRect(parent, "CampaignMap");
            ShellUiFactory.FitToSafeArea(_root);

            // Art backdrop: the hand-painted campaign map image (2.5D oblique view of the
            // Southern Mountains) fills the screen behind the nodes. Falls back to the
            // paper color if the art asset is missing. The map area keeps the painting's
            // authored aspect (contain/letterbox, mirroring the battle view) so wide
            // phones cannot stretch the artwork into ellipses.
            var artBackdrop = Resources.Load<Sprite>("Art/art_bg_campaign_south01");
            _mapTexture = artBackdrop != null ? artBackdrop.texture : null;
            var contentAspect = _mapTexture != null
                ? (float)_mapTexture.width / Mathf.Max(1, _mapTexture.height)
                : 16f / 9f;
            _contentAspect = contentAspect;
            var backdrop = ShellUiFactory.CreateImage(_root, "Backdrop",
                artBackdrop != null ? artBackdrop : ShellUiFactory.WhiteSprite,
                artBackdrop != null ? Color.white : ShellUiFactory.Paper);
            FitToAspect(backdrop.rectTransform, contentAspect);

            DrawHeader();
            DrawMapPanel();
            DrawNodes();
            DrawLevelCard();
            CreateToast();
            Hide();
        }

        /// <summary>Fits a rect inside its parent with the given content aspect (contain).</summary>
        private static void FitToAspect(RectTransform rect, float contentAspect)
        {
            var safe = Screen.safeArea;
            var parentAspect = safe.height > 0f ? safe.width / safe.height : 16f / 9f;
            if (parentAspect > contentAspect)
            {
                // Parent is wider than the painting: pillarbox left/right.
                var widthFraction = contentAspect / parentAspect;
                rect.anchorMin = new Vector2((1f - widthFraction) * 0.5f, 0f);
                rect.anchorMax = new Vector2((1f + widthFraction) * 0.5f, 1f);
            }
            else
            {
                // Parent is taller: letterbox top/bottom.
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
            if (_toast != null && _toast.activeSelf && Time.unscaledTime >= _toastHideAt)
            {
                _toast.SetActive(false);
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
            _cardNode = null;
        }

        public void Hide()
        {
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
            }
        }

        /// <summary>Re-renders every node from the given progress (unlock state and best stars).</summary>
        public void RefreshProgress(CampaignProgress progress)
        {
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            for (var index = 0; index < _nodeVisuals.Count; index++)
            {
                var visual = _nodeVisuals[index];
                var unlocked = progress.IsUnlocked(visual.Node.LevelId);
                var stars = progress.GetBestStars(visual.Node.LevelId);

                if (visual.Ring != null)
                {
                    visual.Ring.color = unlocked
                        ? new Color(0.92f, 0.78f, 0.42f, 0.9f)
                        : new Color(0.44f, 0.48f, 0.47f, 0.55f);
                }
                if (visual.LockDim != null)
                {
                    visual.LockDim.enabled = !unlocked;
                }
                if (visual.Lock != null)
                {
                    visual.Lock.SetActive(!unlocked);
                }
                visual.NameText.color = unlocked ? ShellUiFactory.Ink : ShellUiFactory.MutedInk;
                visual.NameText.fontStyle = unlocked ? FontStyle.Bold : FontStyle.Normal;

                if (visual.StarsText != null)
                {
                    visual.StarsText.text = stars > 0 ? new string('★', stars) : string.Empty;
                    visual.StarsText.gameObject.SetActive(stars > 0);
                }
            }
        }

        private void DrawHeader()
        {
            // Anchor-based positioning so header scales with every screen.
            var back = ShellUiFactory.CreateButton(
                _root, "BackButton", "⟨ 返回", () => BackRequested?.Invoke(),
                ShellUiFactory.DeepTeal, ShellUiFactory.Paper, 24);
            var backRect = back.transform as RectTransform;
            backRect.anchorMin = new Vector2(0f, 1f);
            backRect.anchorMax = new Vector2(0f, 1f);
            backRect.pivot = new Vector2(0f, 1f);
            backRect.anchoredPosition = new Vector2(20f, -20f);
            backRect.sizeDelta = new Vector2(180f, 64f);

            var chapterTitle = ShellUiFactory.CreateText(
                _root, "ChapterTitle", _chapter.DisplayName, 44, ShellUiFactory.Ink,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var titleRect = chapterTitle.rectTransform;
            titleRect.anchorMin = new Vector2(0.3f, 1f);
            titleRect.anchorMax = new Vector2(0.7f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -16f);
            titleRect.sizeDelta = new Vector2(0f, 64f);

            var subtitle = ShellUiFactory.CreateText(
                _root, "ChapterSubtitle", _chapter.Subtitle, 24, ShellUiFactory.Cinnabar,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var subRect = subtitle.rectTransform;
            subRect.anchorMin = new Vector2(0.3f, 1f);
            subRect.anchorMax = new Vector2(0.7f, 1f);
            subRect.pivot = new Vector2(0.5f, 1f);
            subRect.anchoredPosition = new Vector2(0f, -82f);
            subRect.sizeDelta = new Vector2(0f, 36f);
        }

        private void DrawMapPanel()
        {
            // Transparent container matching the painting's letterboxed area: nodes are
            // placed at authored map positions directly on the art, and their fraction
            // anchors track the same rect as the backdrop so they can never drift.
            _mapPanel = ShellUiFactory.CreateRect(_root, "MapPanel");
            FitToAspect(_mapPanel, _contentAspect);
        }

        private void DrawNodes()
        {
            // Texture dimensions — used to convert crop pixels to screen-fraction
            // so icons scale proportionally with every device resolution.
            var texW = _mapTexture != null ? _mapTexture.width : 1672;
            var texH = _mapTexture != null ? _mapTexture.height : 941;

            for (var index = 0; index < _chapter.Nodes.Count; index++)
            {
                var node = _chapter.Nodes[index];
                var visual = new NodeVisual(node);

                // Anchor the node at the exact landmark position on the stretched
                // background.  Texture Y=0 is top, UI Y=0 is bottom → flip.
                var nodeRect = ShellUiFactory.CreateRect(_mapPanel, $"Node{node.Order}");
                nodeRect.anchorMin = new Vector2(node.MapPosition.X, 1f - node.MapPosition.Y);
                nodeRect.anchorMax = new Vector2(node.MapPosition.X, 1f - node.MapPosition.Y);
                nodeRect.pivot = new Vector2(0.5f, 0.5f);
                nodeRect.sizeDelta = new Vector2(300f, 300f);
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

                // --- Cut-out landmark icon ---
                // The crop is a square of `cropPx` texture pixels around the landmark.
                // Its on-screen size is proportional to how much of the stretched
                // background it covers, so it matches the terrain underneath exactly.
                var cropPx = IconCropPx[Mathf.Clamp(index, 0, IconCropPx.Length - 1)];
                var fracX = (float)cropPx / texW;
                var fracY = (float)cropPx / texH;
                var liftScale = 1.10f;
                var iconFracX = fracX * liftScale;
                var iconFracY = fracY * liftScale;

                var iconSprite = CropMapSprite(node.MapPosition, cropPx);

                // "Hole" — the dark depression left in the background when the piece
                // is lifted.  Slightly smaller than the icon so the shadow of the
                // lifted piece falls into it.
                var hole = ShellUiFactory.CreateImage(
                    nodeRect, "Hole", ShellUiFactory.CircleSprite,
                    new Color(0.01f, 0.04f, 0.04f, 0.40f));
                hole.rectTransform.anchorMin = new Vector2(0.5f - fracX * 0.52f, 0.5f - fracY * 0.52f);
                hole.rectTransform.anchorMax = new Vector2(0.5f + fracX * 0.52f, 0.5f + fracY * 0.52f);
                hole.rectTransform.offsetMin = Vector2.zero;
                hole.rectTransform.offsetMax = Vector2.zero;
                hole.raycastTarget = false;

                // Glowing seam ring — marks the cut edge.
                var ring = ShellUiFactory.CreateImage(
                    nodeRect, "GlowRing", ShellUiFactory.RingSprite,
                    new Color(0.92f, 0.78f, 0.42f, 0.9f));
                ring.rectTransform.anchorMin = new Vector2(0.5f - iconFracX * 0.5f, 0.5f - iconFracY * 0.5f);
                ring.rectTransform.anchorMax = new Vector2(0.5f + iconFracX * 0.5f, 0.5f + iconFracY * 0.5f);
                ring.rectTransform.offsetMin = Vector2.zero;
                ring.rectTransform.offsetMax = Vector2.zero;
                visual.Ring = ring;

                // Circular mask clips the crop to a round piece.
                var maskRect = ShellUiFactory.CreateRect(nodeRect, "IconMask");
                maskRect.anchorMin = new Vector2(0.5f - iconFracX * 0.5f, 0.5f - iconFracY * 0.5f);
                maskRect.anchorMax = new Vector2(0.5f + iconFracX * 0.5f, 0.5f + iconFracY * 0.5f);
                maskRect.offsetMin = Vector2.zero;
                maskRect.offsetMax = Vector2.zero;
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
                    maskRect, "LockDim", ShellUiFactory.CircleSprite,
                    new Color(0.05f, 0.10f, 0.10f, 0.62f));
                ShellUiFactory.Stretch(lockDim.rectTransform);
                visual.LockDim = lockDim;

                var lockLabel = ShellUiFactory.CreateText(
                    maskRect, "Lock", "锁", 40, ShellUiFactory.Paper,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                ShellUiFactory.Stretch(lockLabel.rectTransform);
                visual.Lock = lockLabel.gameObject;

                // Soft ground shadow — compressed vertically to sell the "lifted" feel.
                var shadow = ShellUiFactory.CreateImage(
                    nodeRect, "Shadow", ShellUiFactory.CircleSprite,
                    new Color(0.02f, 0.06f, 0.06f, 0.30f));
                shadow.rectTransform.anchorMin = new Vector2(
                    0.5f - iconFracX * 0.48f, 0.5f - iconFracY * 0.48f - 0.06f);
                shadow.rectTransform.anchorMax = new Vector2(
                    0.5f + iconFracX * 0.48f, 0.5f + iconFracY * 0.48f - 0.06f);
                shadow.rectTransform.offsetMin = Vector2.zero;
                shadow.rectTransform.offsetMax = Vector2.zero;
                shadow.rectTransform.localScale = new Vector3(1f, 0.28f, 1f);
                shadow.raycastTarget = false;

                // Paper name tag below the floating piece.
                var nameY = -iconFracY * 0.5f - 0.08f;
                var nameBack = ShellUiFactory.CreateImage(
                    nodeRect, "NameBack", ShellUiFactory.WhiteSprite,
                    new Color(0.906f, 0.839f, 0.690f, 0.92f));
                nameBack.rectTransform.anchorMin = new Vector2(0.5f - 0.07f, 0.5f + nameY - 0.018f);
                nameBack.rectTransform.anchorMax = new Vector2(0.5f + 0.07f, 0.5f + nameY + 0.018f);
                nameBack.rectTransform.offsetMin = Vector2.zero;
                nameBack.rectTransform.offsetMax = Vector2.zero;

                var nameLabel = ShellUiFactory.CreateText(
                    nodeRect, $"NodeName{node.Order}", node.DisplayName, 21,
                    ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                nameLabel.rectTransform.anchorMin = nameBack.rectTransform.anchorMin;
                nameLabel.rectTransform.anchorMax = nameBack.rectTransform.anchorMax;
                nameLabel.rectTransform.offsetMin = Vector2.zero;
                nameLabel.rectTransform.offsetMax = Vector2.zero;
                visual.NameText = nameLabel;

                var starsText = ShellUiFactory.CreateText(
                    nodeRect, "NodeStars", string.Empty, 22, ShellUiFactory.Gold,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                starsText.rectTransform.anchorMin = new Vector2(
                    nameBack.rectTransform.anchorMin.x, nameBack.rectTransform.anchorMin.y - 0.035f);
                starsText.rectTransform.anchorMax = new Vector2(
                    nameBack.rectTransform.anchorMax.x, nameBack.rectTransform.anchorMax.y - 0.035f);
                starsText.rectTransform.offsetMin = Vector2.zero;
                starsText.rectTransform.offsetMax = Vector2.zero;
                visual.StarsText = starsText;

                _nodeVisuals.Add(visual);
            }
        }

        /// <summary>Crops the painted map around the node's circled landmark as its icon.</summary>
        private Sprite CropMapSprite(NormalizedPoint position, int cropPx)
        {
            if (_mapTexture == null)
            {
                return ShellUiFactory.CircleSprite;
            }

            // Image file Y=0 is top; Unity Texture2D/Sprite Y=0 is bottom → flip.
            var centerX = position.X * _mapTexture.width;
            var centerY = (1f - position.Y) * _mapTexture.height;
            var half = cropPx * 0.5f;
            var x = Mathf.Clamp(centerX - half, 0f, _mapTexture.width - cropPx);
            var y = Mathf.Clamp(centerY - half, 0f, _mapTexture.height - cropPx);
            var sprite = Sprite.Create(
                _mapTexture, new Rect(x, y, cropPx, cropPx), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = $"MapCrop_{cropPx}";
            return sprite;
        }

        private void OnNodeClicked(CampaignNodeDefinition node)
        {
            if (_progress == null || !_progress.IsUnlocked(node.LevelId))
            {
                ShowToast("此段山卷尚未展开");
                return;
            }

            if (!node.IsPlayable)
            {
                ShowToast("此段山卷尚无可玩内容");
                return;
            }

            _cardNode = node;
            if (!ShanhaiTD.Content.Authoring.LevelCatalog.TryCreateLevel(node.LevelId, out var level))
            {
                ShowToast("此段山卷尚无可玩内容");
                return;
            }

            _cardTitle.text = $"第{node.Order}关 · {node.DisplayName}";
            _cardStory.text = ShanhaiTD.Presentation.ChineseTextLayout.WrapLines(
                level.StoryLine, ShanhaiTD.Presentation.ChineseTextLayout.CharsPerLine(600f, 26));
            _cardEnemies.text = "当前敌情：" + BuildEnemyPreview(level);
            _dim.SetActive(true);
            _levelCard.gameObject.SetActive(true);
        }

        private void DrawLevelCard()
        {
            _dim = ShellUiFactory.CreateImage(_root, "CardDim", ShellUiFactory.WhiteSprite, new Color(0.02f, 0.07f, 0.07f, 0.78f)).gameObject;
            ShellUiFactory.Stretch(_dim.GetComponent<RectTransform>());
            _dim.GetComponent<Image>().raycastTarget = true;
            _dim.SetActive(false);

            _levelCard = ShellUiFactory.CreateRect(_root, "LevelCard");
            _levelCard.anchorMin = new Vector2(0.5f, 0.5f);
            _levelCard.anchorMax = new Vector2(0.5f, 0.5f);
            _levelCard.pivot = new Vector2(0.5f, 0.5f);
            _levelCard.sizeDelta = new Vector2(680f, 470f);
            _levelCard.anchoredPosition = Vector2.zero;

            var cardImage = _levelCard.gameObject.AddComponent<Image>();
            cardImage.sprite = ShellUiFactory.WhiteSprite;
            cardImage.color = ShellUiFactory.Paper;
            cardImage.raycastTarget = true;

            var topRule = ShellUiFactory.CreateImage(_levelCard, "TopRule", ShellUiFactory.WhiteSprite, ShellUiFactory.Cinnabar);
            ShellUiFactory.Place(topRule.rectTransform, new Vector2(0f, 214f), new Vector2(600f, 5f));

            var bottomRule = ShellUiFactory.CreateImage(_levelCard, "BottomRule", ShellUiFactory.WhiteSprite, ShellUiFactory.Gold);
            ShellUiFactory.Place(bottomRule.rectTransform, new Vector2(0f, -214f), new Vector2(600f, 5f));

            _cardTitle = ShellUiFactory.CreateText(
                _levelCard, "CardTitle", string.Empty, 40, ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Place(_cardTitle.rectTransform, new Vector2(0f, 150f), new Vector2(620f, 60f));

            _cardStory = ShellUiFactory.CreateText(
                _levelCard, "CardStory", string.Empty, 26, ShellUiFactory.Ink, TextAnchor.MiddleCenter);
            // Story lines are ~40 CJK characters. uGUI's own wrapping puts the trailing
            // punctuation at the start of the next line, and without wrapping the centred
            // text runs outside the card; wrap explicitly and keep the style unwrapped.
            _cardStory.horizontalOverflow = HorizontalWrapMode.Overflow;
            _cardStory.verticalOverflow = VerticalWrapMode.Overflow;
            ShellUiFactory.Place(_cardStory.rectTransform, new Vector2(0f, 44f), new Vector2(600f, 96f));

            _cardEnemies = ShellUiFactory.CreateText(
                _levelCard, "CardEnemies", string.Empty, 24, ShellUiFactory.MutedInk, TextAnchor.MiddleCenter);
            ShellUiFactory.Place(_cardEnemies.rectTransform, new Vector2(0f, -42f), new Vector2(600f, 44f));

            var enter = ShellUiFactory.CreateButton(
                _levelCard, "EnterButton", "进入关卡", () => EnterSelectedLevel(),
                ShellUiFactory.Cinnabar, ShellUiFactory.Paper, 28);
            ShellUiFactory.Place(enter.transform as RectTransform, new Vector2(-150f, -150f), new Vector2(250f, 72f));

            var cancel = ShellUiFactory.CreateButton(
                _levelCard, "CancelButton", "取消", () => CloseLevelCard(),
                ShellUiFactory.DeepTeal, ShellUiFactory.Paper, 28);
            ShellUiFactory.Place(cancel.transform as RectTransform, new Vector2(150f, -150f), new Vector2(250f, 72f));

            _levelCard.gameObject.SetActive(false);
        }

        private void EnterSelectedLevel()
        {
            if (_cardNode == null)
            {
                return;
            }

            var selected = _cardNode;
            CloseLevelCard();
            LevelSelected?.Invoke(selected.LevelId);
        }

        private void CloseLevelCard()
        {
            _cardNode = null;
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
            toastRect.anchoredPosition = new Vector2(0f, 60f);
            toastRect.sizeDelta = new Vector2(520f, 60f);

            var image = _toast.AddComponent<Image>();
            image.sprite = ShellUiFactory.WhiteSprite;
            image.color = ShellUiFactory.DeepTeal;
            image.raycastTarget = false;

            _toastText = ShellUiFactory.CreateText(
                toastRect, "ToastText", string.Empty, 22, ShellUiFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_toastText.rectTransform);

            _toast.SetActive(false);
        }

        private void ShowToast(string message)
        {
            _toastText.text = message;
            _toastHideAt = Time.unscaledTime + 1.8f;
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
