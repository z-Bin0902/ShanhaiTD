using System;
using ShanhaiTD.Content;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>Immutable snapshot passed to the result screen for one finished battle.</summary>
    public sealed class BattleResultData
    {
        public BattleResultData(ContentId levelId, bool victory, int livesRemaining, int livesMax, int stars)
        {
            if (!levelId.IsValid)
            {
                throw new ArgumentException("A result requires a level id.", nameof(levelId));
            }

            LevelId = levelId;
            Victory = victory;
            LivesRemaining = livesRemaining;
            LivesMax = livesMax;
            Stars = stars;
        }

        public ContentId LevelId { get; }

        public bool Victory { get; }

        public int LivesRemaining { get; }

        public int LivesMax { get; }

        public int Stars { get; }
    }

    /// <summary>
    /// The unified result screen for both victory and defeat. It only renders the data it
    /// is given and raises navigation requests; the AppFlowController owns all transitions.
    /// </summary>
    public sealed class BattleResultView : MonoBehaviour
    {
        public event Action RetryRequested;

        public event Action BackRequested;

        public event Action ContinueRequested;

        private RectTransform _root;
        private Text _sealText;
        private Text _titleText;
        private Text _starsText;
        private Text _detailText;
        private GameObject _retryButton;
        private GameObject _continueButton;
        private Text _continueLabel;
        private Text _levelNameText;

        public void Build(RectTransform parent)
        {
            _root = ShellUiFactory.CreateRect(parent, "BattleResult");
            ShellUiFactory.FitToSafeArea(_root);

            var backdrop = ShellUiFactory.CreateImage(_root, "Backdrop", ShellUiFactory.WhiteSprite, ShellUiFactory.Paper);
            ShellUiFactory.Stretch(backdrop.rectTransform);

            var topRule = ShellUiFactory.CreateImage(_root, "TopRule", ShellUiFactory.WhiteSprite, ShellUiFactory.Cinnabar);
            ShellUiFactory.Place(topRule.rectTransform, new Vector2(0f, 350f), new Vector2(860f, 5f));

            var bottomRule = ShellUiFactory.CreateImage(_root, "BottomRule", ShellUiFactory.WhiteSprite, ShellUiFactory.Gold);
            ShellUiFactory.Place(bottomRule.rectTransform, new Vector2(0f, -350f), new Vector2(860f, 5f));

            var sealBack = ShellUiFactory.CreateImage(_root, "SealBack", ShellUiFactory.WhiteSprite, ShellUiFactory.Cinnabar);
            ShellUiFactory.Place(sealBack.rectTransform, new Vector2(-620f, 120f), new Vector2(150f, 150f));

            _sealText = ShellUiFactory.CreateText(
                sealBack.rectTransform, "Seal", "守\n成", 72, ShellUiFactory.Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_sealText.rectTransform);

            _levelNameText = ShellUiFactory.CreateText(
                _root, "LevelName", string.Empty, 30, ShellUiFactory.MutedInk, TextAnchor.MiddleCenter);
            ShellUiFactory.Place(_levelNameText.rectTransform, new Vector2(0f, 230f), new Vector2(700f, 44f));

            _titleText = ShellUiFactory.CreateText(
                _root, "Title", string.Empty, 56, ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Place(_titleText.rectTransform, new Vector2(0f, 150f), new Vector2(760f, 80f));

            _starsText = ShellUiFactory.CreateText(
                _root, "Stars", string.Empty, 84, ShellUiFactory.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Place(_starsText.rectTransform, new Vector2(0f, 26f), new Vector2(760f, 110f));

            _detailText = ShellUiFactory.CreateText(
                _root, "Detail", string.Empty, 26, ShellUiFactory.Ink, TextAnchor.MiddleCenter);
            ShellUiFactory.Place(_detailText.rectTransform, new Vector2(0f, -96f), new Vector2(760f, 70f));

            // Events are referenced through lambdas so the closure reads the event field
            // at click time, after AppFlowController subscribed during Awake.
            _retryButton = BuildButton("RetryButton", "再战一次", () => RetryRequested?.Invoke(), new Vector2(-190f, -232f));
            _continueButton = BuildButton("ContinueButton", "前往下一关", () => ContinueRequested?.Invoke(), new Vector2(-190f, -232f));
            _continueLabel = _continueButton.GetComponentInChildren<Text>();
            BuildButton("BackButton", "返回南山", () => BackRequested?.Invoke(), new Vector2(190f, -232f));

            Hide();
        }

        public void Show(BattleResultData data, string nextLevelName = null)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            _levelNameText.text = ShanhaiTD.Content.Authoring.LevelCatalog.GetLevelTitle(data.LevelId);
            _titleText.text = data.Victory ? "墨迹重明" : "卷面破损，村落隐去";
            _sealText.text = data.Victory ? "守\n成" : "残\n卷";
            _starsText.text = data.Victory ? $"{new string('★', data.Stars)}{new string('☆', 3 - data.Stars)}"
                : "未获卷印";
            _detailText.text = data.Victory
                ? $"卷面完整度 {data.LivesRemaining} / {data.LivesMax}"
                : $"卷面完整度 {data.LivesRemaining} / {data.LivesMax} · 调整塔位与波次，再守一次残卷";
            _retryButton.SetActive(!data.Victory);
            _continueButton.SetActive(data.Victory && !string.IsNullOrEmpty(nextLevelName));
            _continueLabel.text = $"前往{nextLevelName}";
            _root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
            }
        }

        private GameObject BuildButton(string name, string label, Action click, Vector2 position)
        {
            var button = ShellUiFactory.CreateButton(
                _root, name, label, () => click?.Invoke(), ShellUiFactory.Cinnabar, ShellUiFactory.Paper, 30);
            ShellUiFactory.Place(button.transform as RectTransform, position, new Vector2(300f, 84f));
            return button.gameObject;
        }

    }
}
