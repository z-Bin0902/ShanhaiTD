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

        private readonly Vector2 _mapPanelSize = new Vector2(1440f, 640f);

        private RectTransform _root;
        private CampaignChapterDefinition _chapter;
        private CampaignProgress _progress;
        private RectTransform _mapPanel;
        private readonly List<NodeVisual> _nodeVisuals = new List<NodeVisual>();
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

            public Image Dot { get; set; }

            public GameObject Lock { get; set; }

            public Text NameText { get; set; }

            public Text StarsText { get; set; }
        }

        public void Build(RectTransform parent, CampaignChapterDefinition chapter)
        {
            _chapter = chapter ?? throw new ArgumentNullException(nameof(chapter));
            _root = ShellUiFactory.CreateRect(parent, "CampaignMap");
            ShellUiFactory.FitToSafeArea(_root);

            var backdrop = ShellUiFactory.CreateImage(_root, "Backdrop", ShellUiFactory.WhiteSprite, ShellUiFactory.Paper);
            ShellUiFactory.Stretch(backdrop.rectTransform);

            DrawHeader();
            DrawMapPanel();
            DrawNodes();
            DrawLevelCard();
            CreateToast();
            Hide();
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

                visual.Dot.color = unlocked ? ShellUiFactory.Cinnabar : ShellUiFactory.LockedInk;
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
            var back = ShellUiFactory.CreateButton(
                _root, "BackButton", "⟨ 返回", () => BackRequested?.Invoke(),
                ShellUiFactory.DeepTeal, ShellUiFactory.Paper, 24);
            ShellUiFactory.Place(back.transform as RectTransform, new Vector2(-820f, 440f), new Vector2(180f, 64f));

            var chapterTitle = ShellUiFactory.CreateText(
                _root, "ChapterTitle", _chapter.DisplayName, 44, ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Place(chapterTitle.rectTransform, new Vector2(0f, 440f), new Vector2(700f, 64f));

            var subtitle = ShellUiFactory.CreateText(
                _root, "ChapterSubtitle", _chapter.Subtitle, 24, ShellUiFactory.Cinnabar, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Place(subtitle.rectTransform, new Vector2(0f, 382f), new Vector2(700f, 36f));
        }

        private void DrawMapPanel()
        {
            _mapPanel = ShellUiFactory.CreateRect(_root, "MapPanel");
            ShellUiFactory.Place(_mapPanel, new Vector2(0f, -46f), _mapPanelSize);

            var frame = ShellUiFactory.CreateImage(_mapPanel, "Frame", ShellUiFactory.WhiteSprite, ShellUiFactory.PaperShadow);
            ShellUiFactory.Stretch(frame.rectTransform);

            var inner = ShellUiFactory.CreateImage(_mapPanel, "Inner", ShellUiFactory.WhiteSprite, new Color(0.965f, 0.93f, 0.83f, 1f));
            ShellUiFactory.Stretch(inner.rectTransform);
            inner.rectTransform.offsetMin = new Vector2(10f, 10f);
            inner.rectTransform.offsetMax = new Vector2(-10f, -10f);

            var mountainBand = ShellUiFactory.CreateImage(_mapPanel, "MountainBand", ShellUiFactory.WhiteSprite, new Color(0.08f, 0.16f, 0.16f, 0.08f));
            ShellUiFactory.Place(mountainBand.rectTransform, new Vector2(0f, -190f), new Vector2(_mapPanelSize.x - 20f, 260f));
        }

        private void DrawNodes()
        {
            for (var index = 0; index < _chapter.Nodes.Count; index++)
            {
                var node = _chapter.Nodes[index];
                var visual = new NodeVisual(node);
                var center = new Vector2(
                    (node.MapPosition.X - 0.5f) * _mapPanelSize.x,
                    (node.MapPosition.Y - 0.5f) * _mapPanelSize.y);

                var nodeRect = ShellUiFactory.CreateRect(_mapPanel, $"Node{node.Order}");
                ShellUiFactory.Place(nodeRect, center, new Vector2(88f, 88f));

                var image = nodeRect.gameObject.AddComponent<Image>();
                image.sprite = ShellUiFactory.CircleSprite;
                image.color = ShellUiFactory.LockedInk;
                image.raycastTarget = true;
                visual.Dot = image;

                var button = nodeRect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None;
                var captured = node;
                button.onClick.AddListener(() => OnNodeClicked(captured));

                var lockLabel = ShellUiFactory.CreateText(
                    nodeRect, "Lock", "锁", 30, ShellUiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
                ShellUiFactory.Stretch(lockLabel.rectTransform);
                visual.Lock = lockLabel.gameObject;

                var starsText = ShellUiFactory.CreateText(
                    nodeRect, "NodeStars", string.Empty, 34, ShellUiFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                ShellUiFactory.Place(starsText.rectTransform, new Vector2(0f, -56f), new Vector2(200f, 44f));
                visual.StarsText = starsText;

                var nameLabel = ShellUiFactory.CreateText(
                    _mapPanel, $"NodeName{node.Order}", node.DisplayName, 22, ShellUiFactory.MutedInk, TextAnchor.MiddleCenter);
                ShellUiFactory.Place(nameLabel.rectTransform,
                    new Vector2(center.x, center.y - 84f), new Vector2(200f, 34f));
                visual.NameText = nameLabel;

                _nodeVisuals.Add(visual);
            }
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
            if (!PrototypeContent.TryCreateLevel(node.LevelId, out var level))
            {
                ShowToast("此段山卷尚无可玩内容");
                return;
            }

            _cardTitle.text = $"第{node.Order}关 · {node.DisplayName}";
            _cardStory.text = level.StoryLine;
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
            ShellUiFactory.Place(_levelCard, new Vector2(0f, 0f), new Vector2(680f, 470f));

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
            ShellUiFactory.Place(_cardStory.rectTransform, new Vector2(0f, 46f), new Vector2(600f, 90f));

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
            ShellUiFactory.Place(toastRect, new Vector2(0f, -430f), new Vector2(520f, 60f));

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
