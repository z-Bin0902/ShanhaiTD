using System;
using ShanhaiTD.Content;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>Immutable snapshot passed to the result screen for one finished battle.</summary>
    public sealed class BattleResultData
    {
        public BattleResultData(
            ContentId levelId,
            bool victory,
            int livesRemaining,
            int livesMax,
            int stars,
            BattleChallengeMode challengeMode = BattleChallengeMode.Standard,
            bool bossEscaped = false)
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
            ChallengeMode = challengeMode;
            BossEscaped = bossEscaped;
        }

        public ContentId LevelId { get; }

        public bool Victory { get; }

        public int LivesRemaining { get; }

        public int LivesMax { get; }

        public int Stars { get; }

        public BattleChallengeMode ChallengeMode { get; }

        public bool BossEscaped { get; }
    }

    /// <summary>
    /// Unified victory/defeat result scroll card framed over the misty Qinglv-Shanshui mountain backdrop,
    /// supporting Standard 1-3 star ceremony, Iron Trial / Lone Seal medals, and the South Chapter Finale epilogue.
    /// </summary>
    public sealed class BattleResultView : MonoBehaviour
    {
        public event Action RetryRequested;

        public event Action BackRequested;

        public event Action ContinueRequested;

        private RectTransform _root;
        private Image _haloImage;
        private Image _sealBack;
        private readonly Image[] _starBurstRings = new Image[3];
        private float _shownRealtime = -10f;
        private bool _shownVictory;
        private int _shownStars;
        private Text _sealText;
        private Text _titleText;
        private Text _starsText;
        private Text _detailText;
        private GameObject _epiloguePlaque;
        private Text _epilogueText;
        private GameObject _retryButton;
        private GameObject _continueButton;
        private RectTransform _backButtonRect;
        private Text _continueLabel;
        private Text _levelNameText;

        public void Build(RectTransform parent)
        {
            _root = ShellUiFactory.CreateRect(parent, "BattleResult");
            ShellUiFactory.FitToSafeArea(_root);

            var fullBleed = ShellUiFactory.CreateRect(_root, "ResultFullBleed");
            ShellUiFactory.Stretch(fullBleed);
            fullBleed.offsetMin = new Vector2(-360f, -160f);
            fullBleed.offsetMax = new Vector2(360f, 160f);

            var darkBase = fullBleed.gameObject.AddComponent<Image>();
            darkBase.sprite = ShellUiFactory.WhiteSprite;
            darkBase.color = ShellUiFactory.NightInk;
            darkBase.raycastTarget = true;

            var menuArt = Resources.Load<Sprite>("Art/art_bg_main_menu");
            if (menuArt != null)
            {
                var artBg = ShellUiFactory.CreateImage(
                    fullBleed,
                    "Backdrop",
                    menuArt,
                    new Color(0.32f, 0.42f, 0.40f, 0.44f));
                ShellUiFactory.Stretch(artBg.rectTransform);
            }

            var halo = ShellUiFactory.CreateImage(
                _root,
                "ResultGlow",
                ShellUiFactory.SoftGlowSprite,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.30f));
            ShellUiFactory.Place(halo.rectTransform, Vector2.zero, new Vector2(1140f, 700f));
            _haloImage = halo;

            var card = ShellUiFactory.CreateImage(
                _root,
                "ResultScrollCard",
                ShellUiFactory.ScrollPlaqueSprite,
                ShellUiFactory.PaperLight);
            var cardRect = card.rectTransform;
            ShellUiFactory.Place(cardRect, Vector2.zero, new Vector2(920f, 590f));
            ShellUiFactory.AttachModalPopIn(cardRect, 0.88f, 0.22f);
            ShellUiFactory.AddInnerFrame(cardRect,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.68f),
                12f, 2f);
            ShellUiFactory.AddCornerOrnaments(cardRect, ShellUiFactory.Cinnabar, 20f, 34f, 3f);

            _sealBack = ShellUiFactory.CreateImage(
                cardRect,
                "SealBack",
                ShellUiFactory.SealFrameSprite,
                ShellUiFactory.Cinnabar);
            ShellUiFactory.Place(_sealBack.rectTransform, new Vector2(-334f, 164f), new Vector2(124f, 124f));

            _sealText = ShellUiFactory.CreateText(
                _sealBack.rectTransform,
                "Seal",
                "守\n成",
                48,
                ShellUiFactory.PaperLight,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Stretch(_sealText.rectTransform);

            _levelNameText = ShellUiFactory.CreateText(
                cardRect,
                "LevelName",
                string.Empty,
                25,
                ShellUiFactory.Cinnabar,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Place(_levelNameText.rectTransform, new Vector2(0f, 218f), new Vector2(620f, 40f));

            _titleText = ShellUiFactory.CreateText(
                cardRect,
                "Title",
                string.Empty,
                50,
                ShellUiFactory.Ink,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Place(_titleText.rectTransform, new Vector2(0f, 152f), new Vector2(680f, 70f));

            var starRibbon = ShellUiFactory.CreateImage(
                cardRect,
                "StarShowcasePlaque",
                ShellUiFactory.ScrollPlaqueSprite,
                ShellUiFactory.NightInk);
            ShellUiFactory.Place(starRibbon.rectTransform, new Vector2(0f, 42f), new Vector2(490f, 102f));
            ShellUiFactory.AddInnerFrame(starRibbon.rectTransform,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.62f),
                6f, 1.5f);

            for (var s = 0; s < _starBurstRings.Length; s++)
            {
                var ring = ShellUiFactory.CreateImage(
                    starRibbon.rectTransform,
                    $"StarBurstRing_{s}",
                    ShellUiFactory.DoubleRingSprite,
                    new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0f));
                ShellUiFactory.Place(ring.rectTransform, new Vector2((s - 1) * 92f, 2f), new Vector2(88f, 88f));
                ring.gameObject.SetActive(false);
                _starBurstRings[s] = ring;
            }

            _starsText = ShellUiFactory.CreateText(
                starRibbon.rectTransform,
                "Stars",
                string.Empty,
                64,
                ShellUiFactory.BrightGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Stretch(_starsText.rectTransform);

            _detailText = ShellUiFactory.CreateText(
                cardRect,
                "Detail",
                string.Empty,
                22,
                ShellUiFactory.Ink,
                TextAnchor.MiddleCenter);
            ShellUiFactory.Place(_detailText.rectTransform, new Vector2(0f, -52f), new Vector2(780f, 48f));

            var epilogueImg = ShellUiFactory.CreateImage(
                cardRect,
                "FinaleEpiloguePlaque",
                ShellUiFactory.ScrollPlaqueSprite,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.92f));
            ShellUiFactory.Place(epilogueImg.rectTransform, new Vector2(0f, -112f), new Vector2(772f, 58f));
            ShellUiFactory.AddInnerFrame(epilogueImg.rectTransform, ShellUiFactory.BrightGold, 4f, 1.5f);
            _epilogueText = ShellUiFactory.CreateText(
                epilogueImg.rectTransform,
                "FinaleEpilogueText",
                "《南山全卷 · 正名礼成》 青丘朱印重镌，九尾讹火尽化白金瑞光，南山七驿山泽永归五藏卷！",
                18,
                ShellUiFactory.BrightGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Stretch(_epilogueText.rectTransform);
            _epiloguePlaque = epilogueImg.gameObject;
            _epiloguePlaque.SetActive(false);

            _retryButton = BuildButton(
                cardRect,
                "RetryButton",
                "再战一次",
                () => RetryRequested?.Invoke(),
                new Vector2(-176f, -204f),
                ShellUiFactory.Cinnabar,
                ShellUiFactory.BrightGold);

            _continueButton = BuildButton(
                cardRect,
                "ContinueButton",
                "前往下一关",
                () => ContinueRequested?.Invoke(),
                new Vector2(-176f, -204f),
                ShellUiFactory.Cinnabar,
                ShellUiFactory.BrightGold);
            _continueLabel = _continueButton.GetComponentInChildren<Text>();

            var backGo = BuildButton(
                cardRect,
                "BackButton",
                "返回南山",
                () => BackRequested?.Invoke(),
                new Vector2(176f, -204f),
                ShellUiFactory.DeepTeal,
                ShellUiFactory.Gold);
            _backButtonRect = backGo.GetComponent<RectTransform>();

            Hide();
        }

        public void Show(BattleResultData data, string nextLevelName = null)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            var isFinale = string.Equals(data.LevelId.Value, "level.south-01.jiuwei-guiqiu", StringComparison.Ordinal);
            var baseTitle = ShanhaiTD.Content.Authoring.LevelCatalog.GetLevelTitle(data.LevelId);
            _levelNameText.text = data.ChallengeMode == BattleChallengeMode.Standard
                ? baseTitle
                : $"{baseTitle} · {BattleChallengeCatalog.GetModeDisplayName(data.ChallengeMode)}";

            if (data.ChallengeMode == BattleChallengeMode.IronTrial)
            {
                _titleText.text = data.Victory ? "铁血无漏 · 朱印铭功" : "铁血折戟 · 试炼未竟";
                _sealBack.color = data.Victory ? ShellUiFactory.BrightCinnabar : ShellUiFactory.DeepTeal;
                _sealText.text = data.Victory ? "铁\n血" : "惜\n败";
                _starsText.text = data.Victory ? "◆ 铁血朱印 ◆" : "未 获 朱 印";
                _starsText.fontSize = data.Victory ? 44 : 36;
                _starsText.color = data.Victory ? ShellUiFactory.BrightGold : ShellUiFactory.PaperShadow;
                _detailText.text = data.Victory
                    ? "零漏怪击溃六波精锐强敌（气血+15%）  ·  已永久授予本关「铁血朱印」"
                    : "铁血试炼仅容1点气数  ·  善用卷印天赋与古迹神通再次挑战";
            }
            else if (data.ChallengeMode == BattleChallengeMode.LoneSeal)
            {
                _titleText.text = data.Victory ? "百工破限 · 金章归匣" : "孤印受挫 · 绝境未破";
                _sealBack.color = data.Victory ? ShellUiFactory.JadeTeal : ShellUiFactory.DeepTeal;
                _sealText.text = data.Victory ? "孤\n印" : "惜\n败";
                _starsText.text = data.Victory ? "◈ 孤印金章 ◈" : "未 获 金 章";
                _starsText.fontSize = data.Victory ? 44 : 36;
                _starsText.color = data.Victory ? ShellUiFactory.BrightGold : ShellUiFactory.PaperShadow;
                _detailText.text = data.Victory
                    ? "仅凭叁阶百工零漏破阵  ·  已永久授予本关「孤印金章」"
                    : "孤印绝境禁用肆阶专精且仅1点气数  ·  调整四塔协同再试锋芒";
            }
            else
            {
                _titleText.text = data.Victory
                    ? (isFinale ? "九尾归正 · 南山礼成" : "墨迹重明 · 山名归卷")
                    : "卷面破损 · 村落隐去";
                _sealBack.color = data.Victory ? ShellUiFactory.Cinnabar : ShellUiFactory.DeepTeal;
                _sealText.text = data.Victory ? (isFinale ? "礼\n成" : "守\n成") : "残\n卷";
                _starsText.text = data.Victory
                    ? $"{new string('★', data.Stars)} {new string('☆', 3 - data.Stars)}".Trim()
                    : "未 获 卷 印";
                _starsText.fontSize = data.Victory ? 64 : 38;
                _starsText.color = data.Victory ? ShellUiFactory.BrightGold : ShellUiFactory.PaperShadow;
                _detailText.text = data.Victory
                    ? $"卷面完整度  {data.LivesRemaining} / {data.LivesMax}    ·    此段山道已载入五藏卷"
                    : $"卷面完整度  {data.LivesRemaining} / {data.LivesMax}    ·    调整四塔阵位与波次节奏，再守一次残卷";
            }

            if (data.BossEscaped)
            {
                _titleText.text = "九尾越关 · 正名未成";
                _detailText.text = $"卷面完整度  {data.LivesRemaining} / {data.LivesMax}    ·    须在九尾越过山门前将其击败";
            }

            if (_epiloguePlaque != null)
            {
                _epiloguePlaque.SetActive(data.Victory && isFinale);
            }

            _retryButton.SetActive(!data.Victory);
            _continueButton.SetActive(data.Victory && !string.IsNullOrEmpty(nextLevelName));
            _continueLabel.text = $"前往{nextLevelName}";
            if (_backButtonRect != null)
            {
                var hasLeftButton = _retryButton.activeSelf || _continueButton.activeSelf;
                _backButtonRect.anchoredPosition = new Vector2(hasLeftButton ? 176f : 0f, -204f);
            }
            _shownRealtime = Time.unscaledTime;
            _shownVictory = data.Victory;
            _shownStars = data.ChallengeMode == BattleChallengeMode.Standard ? Mathf.Clamp(data.Stars, 0, 3) : (data.Victory ? 3 : 0);
            for (var i = 0; i < _starBurstRings.Length; i++)
            {
                if (_starBurstRings[i] != null)
                {
                    _starBurstRings[i].gameObject.SetActive(false);
                }
            }
            _root.gameObject.SetActive(true);
            AnimateResultCeremony();
        }

        private void LateUpdate()
        {
            if (_root != null && _root.gameObject.activeSelf)
            {
                AnimateResultCeremony();
            }
        }

        private void AnimateResultCeremony()
        {
            if (ExperienceSettings.ReducedMotion)
            {
                if (_sealBack != null)
                {
                    _sealBack.rectTransform.localScale = Vector3.one;
                    _sealBack.rectTransform.localRotation = Quaternion.identity;
                }
                if (_starsText != null)
                {
                    _starsText.rectTransform.localScale = Vector3.one;
                }
                return;
            }

            var elapsed = Mathf.Max(0f, Time.unscaledTime - _shownRealtime);

            if (_haloImage != null)
            {
                var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.2f);
                var hc = _shownVictory ? ShellUiFactory.BrightGold : ShellUiFactory.JadeTeal;
                hc.a = _shownVictory ? Mathf.Lerp(0.24f, 0.44f, pulse) : Mathf.Lerp(0.14f, 0.26f, pulse);
                _haloImage.color = hc;
                var hs = Mathf.Lerp(0.97f, 1.05f, pulse);
                _haloImage.rectTransform.localScale = new Vector3(hs, hs, 1f);
            }

            if (_sealBack != null)
            {
                if (elapsed < 0.06f)
                {
                    _sealBack.rectTransform.localScale = new Vector3(1.68f, 1.68f, 1f);
                    _sealBack.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -10f);
                }
                else if (elapsed < 0.22f)
                {
                    var p = (elapsed - 0.06f) / 0.16f;
                    var eased = p * p;
                    var s = Mathf.Lerp(1.68f, 0.91f, eased);
                    _sealBack.rectTransform.localScale = new Vector3(s, s, 1f);
                    _sealBack.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-10f, 2f, eased));
                }
                else if (elapsed < 0.36f)
                {
                    var p = (elapsed - 0.22f) / 0.14f;
                    var s = Mathf.Lerp(0.91f, 1f, 1f - ((1f - p) * (1f - p)));
                    _sealBack.rectTransform.localScale = new Vector3(s, s, 1f);
                    _sealBack.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(2f, 0f, p));
                }
                else
                {
                    _sealBack.rectTransform.localScale = Vector3.one;
                    _sealBack.rectTransform.localRotation = Quaternion.identity;
                }
            }

            if (_starsText != null)
            {
                var starScale = 1f;
                if (_shownVictory && _shownStars > 0)
                {
                    for (var i = 0; i < _starBurstRings.Length; i++)
                    {
                        var ring = _starBurstRings[i];
                        if (ring == null) continue;
                        var slamStart = 0.18f + (i * 0.16f);
                        var ringAge = elapsed - slamStart;
                        var active = i < _shownStars && ringAge >= 0f && ringAge < 0.38f;
                        if (ring.gameObject.activeSelf != active)
                        {
                            ring.gameObject.SetActive(active);
                        }
                        if (active)
                        {
                            var rp = ringAge / 0.38f;
                            var rs = Mathf.Lerp(0.45f, 1.55f, 1f - Mathf.Pow(1f - rp, 2.5f));
                            ring.rectTransform.localScale = new Vector3(rs, rs, 1f);
                            ring.color = new Color(
                                ShellUiFactory.BrightGold.r,
                                ShellUiFactory.BrightGold.g,
                                ShellUiFactory.BrightGold.b,
                                (1f - rp) * 0.92f);
                        }
                        if (i < _shownStars && ringAge >= 0f && ringAge < 0.16f)
                        {
                            starScale = Mathf.Max(starScale, 1f + 0.19f * Mathf.Sin((ringAge / 0.16f) * Mathf.PI));
                        }
                    }
                }
                _starsText.rectTransform.localScale = new Vector3(starScale, starScale, 1f);
            }
        }

        public void Hide()
        {
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
            }
        }

        private static GameObject BuildButton(
            RectTransform parent,
            string name,
            string label,
            Action click,
            Vector2 position,
            Color bg,
            Color trim)
        {
            var button = ShellUiFactory.CreateButton(
                parent, name, label, () => click?.Invoke(), bg, ShellUiFactory.PaperLight, 27);
            var rect = button.transform as RectTransform;
            ShellUiFactory.Place(rect, position, new Vector2(304f, 78f));
            ShellUiFactory.AddInnerFrame(rect, new Color(trim.r, trim.g, trim.b, 0.72f), 5f, 1.5f);
            return button.gameObject;
        }
    }
}
