using System;
using System.Collections.Generic;
using ShanhaiTD.Battle;
using ShanhaiTD.Content;
using ShanhaiTD.Content.Authoring;
using ShanhaiTD.Meta;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    public sealed partial class CampaignMapView
    {
        private sealed class TalentCardVisual
        {
            public ScrollTalentDefinition Definition;
            public RectTransform Root;
            public Image SealDisc;
            public Text RankBadgeText;
            public Text RankOneText;
            public Text RankTwoText;
            public Button UpgradeButton;
            public Image UpgradeButtonBg;
            public Text UpgradeButtonLabel;
        }

        private sealed class CompendiumListRow
        {
            public RectTransform Root;
            public Button Button;
            public Image Background;
            public Text TitleText;
            public Text StatusText;
        }

        private Button _talentOpenButton;
        private Image _talentOpenBadgeDot;
        private Text _talentOpenButtonLabel;
        private Button _compendiumOpenButton;
        private Text _compendiumOpenButtonLabel;

        // Talent Pavilion Modal
        private RectTransform _talentModal;
        private Text _talentAvailableStarsText;
        private readonly List<TalentCardVisual> _talentCards = new List<TalentCardVisual>(6);
        private Button _talentResetButton;
        private Image _talentResetButtonBg;
        private Text _talentResetButtonLabel;

        // Shanhai Compendium Modal
        private RectTransform _compendiumModal;
        private Text _compendiumProgressText;
        private Button _tabBeastsButton;
        private Image _tabBeastsBg;
        private Text _tabBeastsLabel;
        private Button _tabCraftsButton;
        private Image _tabCraftsBg;
        private Text _tabCraftsLabel;
        private bool _compendiumShowingCrafts;
        private int _selectedBeastIndex;
        private int _selectedCraftIndex;

        private RectTransform _beastListContainer;
        private RectTransform _craftListContainer;
        private readonly List<CompendiumListRow> _beastRows = new List<CompendiumListRow>(6);
        private readonly List<CompendiumListRow> _craftRows = new List<CompendiumListRow>(6);

        private RectTransform _beastShowcaseRoot;
        private RawImage _beastPortraitImage;
        private GameObject _beastNamedStamp;
        private Text _beastTitleText;
        private Text _beastTagText;
        private Text _beastHabitatText;
        private Text _beastStatsText;

        private RectTransform _craftShowcaseRoot;
        private Text _craftTitleText;
        private Text _craftRoleText;
        private RectTransform _craftTowerTiersRoot;
        private readonly RawImage[] _craftTowerTierIcons = new RawImage[3];
        private readonly Text[] _craftTowerTierLabels = new Text[3];
        private RectTransform _craftSkillSealRoot;
        private Image _craftSkillSealDisc;
        private Text _craftSkillSealGlyph;
        private Text _craftSkillStatsText;

        private Text _compendiumTacticalHeader;
        private Text _compendiumTacticalBody;
        private Text _compendiumLoreHeader;
        private Text _compendiumLoreBody;

        private Texture2D _cachedTowerAtlas;
        private readonly Dictionary<string, Texture2D> _cachedBeastAtlases =
            new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        private void BuildMetaHeaderButtons()
        {
            // Left-mid: 《山海正名录》 button next to Return button
            _compendiumOpenButton = ShellUiFactory.CreateButton(
                _root,
                "CompendiumOpenButton",
                "正名录 · 0/6",
                OpenCompendium,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.90f),
                ShellUiFactory.PaperLight,
                20);
            var compRect = _compendiumOpenButton.GetComponent<RectTransform>();
            compRect.anchorMin = new Vector2(0f, 1f);
            compRect.anchorMax = new Vector2(0f, 1f);
            compRect.pivot = new Vector2(0f, 1f);
            compRect.anchoredPosition = new Vector2(220f, -16f);
            compRect.sizeDelta = new Vector2(186f, 56f);
            ShellUiFactory.AddInnerFrame(compRect,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.72f), 5f, 1.5f);
            _compendiumOpenButtonLabel = _compendiumOpenButton.GetComponentInChildren<Text>(true);

            // Right-mid: 「卷印天赋阁」 button next to HeaderStarsPlaque
            _talentOpenButton = ShellUiFactory.CreateButton(
                _root,
                "TalentPavilionOpenButton",
                "天赋阁 · ★0",
                OpenTalentPavilion,
                ShellUiFactory.Cinnabar,
                ShellUiFactory.PaperLight,
                20);
            var talentRect = _talentOpenButton.GetComponent<RectTransform>();
            talentRect.anchorMin = new Vector2(1f, 1f);
            talentRect.anchorMax = new Vector2(1f, 1f);
            talentRect.pivot = new Vector2(1f, 1f);
            talentRect.anchoredPosition = new Vector2(-294f, -16f);
            talentRect.sizeDelta = new Vector2(194f, 56f);
            ShellUiFactory.AddInnerFrame(talentRect,
                new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0.80f),
                5f, 1.5f);
            _talentOpenButtonLabel = _talentOpenButton.GetComponentInChildren<Text>(true);

            _talentOpenBadgeDot = ShellUiFactory.CreateImage(
                talentRect,
                "AvailableStarDot",
                ShellUiFactory.MedallionDiscSprite,
                ShellUiFactory.BrightGold);
            _talentOpenBadgeDot.rectTransform.anchorMin = new Vector2(1f, 1f);
            _talentOpenBadgeDot.rectTransform.anchorMax = new Vector2(1f, 1f);
            _talentOpenBadgeDot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _talentOpenBadgeDot.rectTransform.anchoredPosition = new Vector2(-6f, -6f);
            _talentOpenBadgeDot.rectTransform.sizeDelta = new Vector2(18f, 18f);
            _talentOpenBadgeDot.gameObject.SetActive(false);
        }

        private void BuildMetaModals()
        {
            BuildTalentPavilionModal();
            BuildCompendiumModal();
        }

        private void BuildTalentPavilionModal()
        {
            _talentModal = ShellUiFactory.CreateRect(_root, "TalentPavilionModal");
            ShellUiFactory.Place(_talentModal, Vector2.zero, new Vector2(1140f, 704f));
            ShellUiFactory.AttachModalPopIn(_talentModal, 0.90f, 0.20f);

            var bg = _talentModal.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.ScrollPlaqueSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ShellUiFactory.PaperLight;
            bg.raycastTarget = true;

            ShellUiFactory.AddInnerFrame(_talentModal,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.65f),
                12f, 2f);
            ShellUiFactory.AddCornerOrnaments(_talentModal, ShellUiFactory.Cinnabar, 20f, 32f, 3f);

            var seal = ShellUiFactory.CreateImage(_talentModal, "HeaderSeal",
                ShellUiFactory.SealFrameSprite, ShellUiFactory.Cinnabar);
            SetModalTopLeft(seal.rectTransform, 36f, 26f, 62f, 62f);
            var sealLabel = ShellUiFactory.CreateText(seal.rectTransform, "Glyph", "研\n印", 20,
                ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(sealLabel.rectTransform);

            var title = ShellUiFactory.CreateText(_talentModal, "Title", "卷印天赋阁", 34,
                ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetModalTopLeft(title.rectTransform, 114f, 22f, 360f, 42f);

            var sub = ShellUiFactory.CreateText(_talentModal, "Subtitle",
                "以通关卷印研习百工与正名神通  ·  随时可免费洗印重配", 18,
                ShellUiFactory.MutedInk, TextAnchor.MiddleLeft);
            SetModalTopLeft(sub.rectTransform, 114f, 64f, 560f, 28f);

            var balancePlaque = ShellUiFactory.CreateImage(_talentModal, "AvailableStarsPlaque",
                ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.NightInk);
            balancePlaque.rectTransform.anchorMin = new Vector2(1f, 1f);
            balancePlaque.rectTransform.anchorMax = new Vector2(1f, 1f);
            balancePlaque.rectTransform.pivot = new Vector2(1f, 1f);
            balancePlaque.rectTransform.anchoredPosition = new Vector2(-36f, -30f);
            balancePlaque.rectTransform.sizeDelta = new Vector2(316f, 54f);
            ShellUiFactory.AddInnerFrame(balancePlaque.rectTransform,
                new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0.72f),
                4f, 1.5f);

            _talentAvailableStarsText = ShellUiFactory.CreateText(
                balancePlaque.rectTransform,
                "TalentAvailableStarsText",
                "可用卷印  ★ 0  （已得 0）",
                20,
                ShellUiFactory.BrightGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Stretch(_talentAvailableStarsText.rectTransform);

            var divider = ShellUiFactory.CreateImage(_talentModal, "TopDivider", ShellUiFactory.WhiteSprite,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.45f));
            SetModalTopLeft(divider.rectTransform, 36f, 102f, 1068f, 2f);

            _talentCards.Clear();
            var allTalents = ScrollTalentCatalog.All;
            const float startX = 36f;
            const float startY = 118f;
            const float cardW = 344f;
            const float cardH = 232f;
            const float gapX = 18f;
            const float gapY = 16f;

            for (var index = 0; index < allTalents.Count; index++)
            {
                var def = allTalents[index];
                var col = index % 3;
                var row = index / 3;
                var x = startX + col * (cardW + gapX);
                var y = startY + row * (cardH + gapY);
                _talentCards.Add(CreateTalentCard(def, x, y, cardW, cardH));
            }

            _talentResetButton = ShellUiFactory.CreateButton(
                _talentModal,
                "TalentResetButton",
                "洗印重研（退还全部卷印）",
                OnResetTalentsClicked,
                ShellUiFactory.JadeTeal,
                ShellUiFactory.PaperLight,
                21);
            var resetRect = _talentResetButton.GetComponent<RectTransform>();
            resetRect.anchorMin = new Vector2(0f, 0f);
            resetRect.anchorMax = new Vector2(0f, 0f);
            resetRect.pivot = new Vector2(0f, 0f);
            resetRect.anchoredPosition = new Vector2(36f, 26f);
            resetRect.sizeDelta = new Vector2(316f, 58f);
            ShellUiFactory.AddInnerFrame(resetRect,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.65f), 4f, 1.5f);
            _talentResetButtonBg = _talentResetButton.GetComponent<Image>();
            _talentResetButtonLabel = _talentResetButton.GetComponentInChildren<Text>(true);

            var closeBtn = ShellUiFactory.CreateButton(
                _talentModal,
                "TalentCloseButton",
                "合卷返回",
                CloseMetaModals,
                ShellUiFactory.DeepTeal,
                ShellUiFactory.PaperLight,
                23);
            var closeRect = closeBtn.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 0f);
            closeRect.anchorMax = new Vector2(1f, 0f);
            closeRect.pivot = new Vector2(1f, 0f);
            closeRect.anchoredPosition = new Vector2(-36f, 26f);
            closeRect.sizeDelta = new Vector2(236f, 58f);
            ShellUiFactory.AddInnerFrame(closeRect,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.65f), 4f, 1.5f);

            _talentModal.gameObject.SetActive(false);
        }

        private TalentCardVisual CreateTalentCard(
            ScrollTalentDefinition def,
            float x,
            float topY,
            float width,
            float height)
        {
            var card = ShellUiFactory.CreateRect(_talentModal, $"TalentCard_{def.PersistenceKey}");
            SetModalTopLeft(card, x, topY, width, height);

            var cardBg = card.gameObject.AddComponent<Image>();
            cardBg.sprite = ShellUiFactory.ScrollPlaqueSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = ShellUiFactory.Paper;
            cardBg.raycastTarget = false;

            ShellUiFactory.AddInnerFrame(card,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.48f),
                5f, 1.2f);

            var disc = ShellUiFactory.CreateImage(card, "SealDisc",
                ShellUiFactory.MedallionDiscSprite, ShellUiFactory.NightInk);
            SetModalTopLeft(disc.rectTransform, 14f, 14f, 50f, 50f);
            ShellUiFactory.AttachTactileSpring(disc);
            var rim = ShellUiFactory.CreateImage(disc.rectTransform, "Rim",
                ShellUiFactory.DoubleRingSprite, ShellUiFactory.BrightGold);
            ShellUiFactory.Stretch(rim.rectTransform);
            var glyph = ShellUiFactory.CreateText(disc.rectTransform, "Glyph", def.SealGlyph, 23,
                ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(glyph.rectTransform);

            var nameText = ShellUiFactory.CreateText(card, "Name", def.DisplayName, 22,
                ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetModalTopLeft(nameText.rectTransform, 74f, 13f, 150f, 28f);

            var rankBadge = ShellUiFactory.CreateText(card, $"TalentRankText_{def.PersistenceKey}",
                "◇ ◇ 未点印", 15, ShellUiFactory.MutedInk, TextAnchor.MiddleRight, FontStyle.Bold);
            SetModalTopLeft(rankBadge.rectTransform, width - 126f, 14f, 112f, 26f);

            var roleText = ShellUiFactory.CreateText(card, "Role", def.RoleSubtitle, 15,
                ShellUiFactory.MutedInk, TextAnchor.MiddleLeft);
            SetModalTopLeft(roleText.rectTransform, 74f, 41f, width - 88f, 22f);

            var rule = ShellUiFactory.CreateImage(card, "Divider", ShellUiFactory.WhiteSprite,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.32f));
            SetModalTopLeft(rule.rectTransform, 14f, 70f, width - 28f, 1.5f);

            var rank1Text = ShellUiFactory.CreateText(card, "RankOneSummary", def.RankOneSummary, 14,
                ShellUiFactory.MutedInk, TextAnchor.MiddleLeft);
            rank1Text.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetModalTopLeft(rank1Text.rectTransform, 14f, 76f, width - 28f, 44f);

            var rank2Text = ShellUiFactory.CreateText(card, "RankTwoSummary", def.RankTwoSummary, 14,
                ShellUiFactory.MutedInk, TextAnchor.MiddleLeft);
            rank2Text.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetModalTopLeft(rank2Text.rectTransform, 14f, 122f, width - 28f, 44f);

            var capturedId = def.Id;
            var upgradeBtn = ShellUiFactory.CreateButton(
                card,
                $"TalentUpgradeButton_{def.PersistenceKey}",
                "点印研习 · 耗 1★",
                () => OnUpgradeTalentClicked(capturedId),
                ShellUiFactory.BrightCinnabar,
                ShellUiFactory.PaperLight,
                18);
            var btnRect = upgradeBtn.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.5f, 0f);
            btnRect.anchorMax = new Vector2(0.5f, 0f);
            btnRect.pivot = new Vector2(0.5f, 0f);
            btnRect.anchoredPosition = new Vector2(0f, 12f);
            btnRect.sizeDelta = new Vector2(width - 28f, 44f);

            return new TalentCardVisual
            {
                Definition = def,
                Root = card,
                SealDisc = disc,
                RankBadgeText = rankBadge,
                RankOneText = rank1Text,
                RankTwoText = rank2Text,
                UpgradeButton = upgradeBtn,
                UpgradeButtonBg = upgradeBtn.GetComponent<Image>(),
                UpgradeButtonLabel = upgradeBtn.GetComponentInChildren<Text>(true)
            };
        }

        private void BuildCompendiumModal()
        {
            _compendiumModal = ShellUiFactory.CreateRect(_root, "CompendiumModal");
            ShellUiFactory.Place(_compendiumModal, Vector2.zero, new Vector2(1160f, 712f));
            ShellUiFactory.AttachModalPopIn(_compendiumModal, 0.90f, 0.20f);

            var bg = _compendiumModal.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.ScrollPlaqueSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ShellUiFactory.PaperLight;
            bg.raycastTarget = true;

            ShellUiFactory.AddInnerFrame(_compendiumModal,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.65f),
                12f, 2f);
            ShellUiFactory.AddCornerOrnaments(_compendiumModal, ShellUiFactory.Cinnabar, 20f, 32f, 3f);

            var seal = ShellUiFactory.CreateImage(_compendiumModal, "HeaderSeal",
                ShellUiFactory.SealFrameSprite, ShellUiFactory.Cinnabar);
            SetModalTopLeft(seal.rectTransform, 36f, 24f, 62f, 62f);
            var sealText = ShellUiFactory.CreateText(seal.rectTransform, "Glyph", "正\n名", 20,
                ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(sealText.rectTransform);

            var title = ShellUiFactory.CreateText(_compendiumModal, "Title", "山海正名录", 34,
                ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetModalTopLeft(title.rectTransform, 114f, 20f, 320f, 42f);

            _compendiumProgressText = ShellUiFactory.CreateText(_compendiumModal, "CompendiumProgressText",
                "南山异兽正名：0 / 6    ·    百工神通：6 / 6", 18,
                ShellUiFactory.Cinnabar, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetModalTopLeft(_compendiumProgressText.rectTransform, 114f, 62f, 520f, 28f);

            _tabBeastsButton = ShellUiFactory.CreateButton(
                _compendiumModal,
                "CompendiumTabBeastsButton",
                "异兽正名卷",
                () => SwitchCompendiumTab(false),
                ShellUiFactory.BrightCinnabar,
                ShellUiFactory.PaperLight,
                20);
            var tabBeastsRect = _tabBeastsButton.GetComponent<RectTransform>();
            tabBeastsRect.anchorMin = new Vector2(1f, 1f);
            tabBeastsRect.anchorMax = new Vector2(1f, 1f);
            tabBeastsRect.pivot = new Vector2(1f, 1f);
            tabBeastsRect.anchoredPosition = new Vector2(-236f, -30f);
            tabBeastsRect.sizeDelta = new Vector2(188f, 52f);
            _tabBeastsBg = _tabBeastsButton.GetComponent<Image>();
            _tabBeastsLabel = _tabBeastsButton.GetComponentInChildren<Text>(true);

            _tabCraftsButton = ShellUiFactory.CreateButton(
                _compendiumModal,
                "CompendiumTabCraftsButton",
                "百工神通卷",
                () => SwitchCompendiumTab(true),
                ShellUiFactory.NightInk,
                ShellUiFactory.PaperLight,
                20);
            var tabCraftsRect = _tabCraftsButton.GetComponent<RectTransform>();
            tabCraftsRect.anchorMin = new Vector2(1f, 1f);
            tabCraftsRect.anchorMax = new Vector2(1f, 1f);
            tabCraftsRect.pivot = new Vector2(1f, 1f);
            tabCraftsRect.anchoredPosition = new Vector2(-36f, -30f);
            tabCraftsRect.sizeDelta = new Vector2(188f, 52f);
            _tabCraftsBg = _tabCraftsButton.GetComponent<Image>();
            _tabCraftsLabel = _tabCraftsButton.GetComponentInChildren<Text>(true);

            var topRule = ShellUiFactory.CreateImage(_compendiumModal, "TopDivider", ShellUiFactory.WhiteSprite,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.45f));
            SetModalTopLeft(topRule.rectTransform, 36f, 100f, 1088f, 2f);

            // Left Directory Column (302 x 510)
            var directoryRail = ShellUiFactory.CreateImage(_compendiumModal, "DirectoryRail",
                ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.NightInk);
            SetModalTopLeft(directoryRail.rectTransform, 36f, 114f, 302f, 510f);
            ShellUiFactory.AddInnerFrame(directoryRail.rectTransform,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.55f), 5f, 1.2f);

            _beastListContainer = ShellUiFactory.CreateRect(directoryRail.rectTransform, "BeastDirectoryList");
            ShellUiFactory.Stretch(_beastListContainer);
            _beastRows.Clear();
            var beasts = ShanhaiCompendiumCatalog.AllBeasts;
            for (var index = 0; index < beasts.Count; index++)
            {
                var captured = index;
                _beastRows.Add(CreateCompendiumDirectoryRow(
                    _beastListContainer,
                    $"CompendiumBeastItem_{beasts[index].PersistenceKey}",
                    topY: 12f + index * 81f,
                    height: 73f,
                    onClick: () =>
                    {
                        _selectedBeastIndex = captured;
                        SyncCompendiumModal();
                    }));
            }

            _craftListContainer = ShellUiFactory.CreateRect(directoryRail.rectTransform, "CraftDirectoryList");
            ShellUiFactory.Stretch(_craftListContainer);
            _craftRows.Clear();
            var crafts = ShanhaiCompendiumCatalog.AllCrafts;
            for (var index = 0; index < crafts.Count; index++)
            {
                var captured = index;
                _craftRows.Add(CreateCompendiumDirectoryRow(
                    _craftListContainer,
                    $"CompendiumCraftItem_{crafts[index].Kind}",
                    topY: 14f + index * 81f,
                    height: 73f,
                    onClick: () =>
                    {
                        _selectedCraftIndex = captured;
                        SyncCompendiumModal();
                    }));
            }

            // Right Detail Leaf (770 x 510)
            var detailPage = ShellUiFactory.CreateImage(_compendiumModal, "DetailScrollLeaf",
                ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.Paper);
            SetModalTopLeft(detailPage.rectTransform, 354f, 114f, 770f, 510f);
            ShellUiFactory.AddInnerFrame(detailPage.rectTransform,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.45f),
                6f, 1.2f);

            BuildBeastShowcase(detailPage.rectTransform);
            BuildCraftShowcase(detailPage.rectTransform);

            // Middle Tactical Panel
            var tacBox = ShellUiFactory.CreateImage(detailPage.rectTransform, "TacticalSection",
                ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.PaperLight);
            SetModalTopLeft(tacBox.rectTransform, 20f, 224f, 730f, 118f);
            _compendiumTacticalHeader = ShellUiFactory.CreateText(tacBox.rectTransform,
                "CompendiumTacticalHeaderText", "【破阵要诀】", 18,
                ShellUiFactory.Cinnabar, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetModalTopLeft(_compendiumTacticalHeader.rectTransform, 16f, 10f, 360f, 26f);

            _compendiumTacticalBody = ShellUiFactory.CreateText(tacBox.rectTransform,
                "CompendiumTacticalBodyText", string.Empty, 18,
                ShellUiFactory.Ink, TextAnchor.UpperLeft);
            _compendiumTacticalBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetModalTopLeft(_compendiumTacticalBody.rectTransform, 18f, 40f, 694f, 68f);

            // Bottom Shanhai Lore Panel
            var loreBox = ShellUiFactory.CreateImage(detailPage.rectTransform, "LoreSection",
                ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.PaperLight);
            SetModalTopLeft(loreBox.rectTransform, 20f, 352f, 730f, 140f);
            _compendiumLoreHeader = ShellUiFactory.CreateText(loreBox.rectTransform,
                "CompendiumLoreHeaderText", "【南山正名考】", 18,
                ShellUiFactory.DeepTeal, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetModalTopLeft(_compendiumLoreHeader.rectTransform, 16f, 10f, 420f, 26f);

            _compendiumLoreBody = ShellUiFactory.CreateText(loreBox.rectTransform,
                "CompendiumLoreBodyText", string.Empty, 18,
                ShellUiFactory.Ink, TextAnchor.UpperLeft);
            _compendiumLoreBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetModalTopLeft(_compendiumLoreBody.rectTransform, 18f, 40f, 694f, 88f);

            // Footer Close Button
            var closeBtn = ShellUiFactory.CreateButton(
                _compendiumModal,
                "CompendiumCloseButton",
                "合卷归匣",
                CloseMetaModals,
                ShellUiFactory.DeepTeal,
                ShellUiFactory.PaperLight,
                22);
            var closeRect = closeBtn.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 0f);
            closeRect.anchorMax = new Vector2(1f, 0f);
            closeRect.pivot = new Vector2(1f, 0f);
            closeRect.anchoredPosition = new Vector2(-36f, 22f);
            closeRect.sizeDelta = new Vector2(236f, 54f);
            ShellUiFactory.AddInnerFrame(closeRect,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.65f), 4f, 1.5f);

            _compendiumModal.gameObject.SetActive(false);
        }

        private static CompendiumListRow CreateCompendiumDirectoryRow(
            RectTransform parent,
            string objectName,
            float topY,
            float height,
            Action onClick)
        {
            var row = ShellUiFactory.CreateRect(parent, objectName);
            SetModalTopLeft(row, 14f, topY, 274f, height);

            var bg = row.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.ScrollPlaqueSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ShellUiFactory.Ink;
            bg.raycastTarget = true;

            var btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick?.Invoke());
            ShellUiFactory.AttachTactileSpring(row);

            var titleText = ShellUiFactory.CreateText(row, "RowTitle", string.Empty, 21,
                ShellUiFactory.PaperLight, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetModalTopLeft(titleText.rectTransform, 16f, 8f, 168f, 30f);

            var statusText = ShellUiFactory.CreateText(row, "RowStatus", string.Empty, 14,
                ShellUiFactory.BrightGold, TextAnchor.MiddleLeft);
            SetModalTopLeft(statusText.rectTransform, 16f, 40f, 242f, 24f);

            return new CompendiumListRow
            {
                Root = row,
                Button = btn,
                Background = bg,
                TitleText = titleText,
                StatusText = statusText
            };
        }

        private void BuildBeastShowcase(RectTransform detailParent)
        {
            _beastShowcaseRoot = ShellUiFactory.CreateRect(detailParent, "CompendiumBeastShowcase");
            SetModalTopLeft(_beastShowcaseRoot, 20f, 16f, 730f, 198f);

            var portraitBacking = ShellUiFactory.CreateImage(_beastShowcaseRoot, "PortraitMedallion",
                ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.NightInk);
            SetModalTopLeft(portraitBacking.rectTransform, 4f, 8f, 182f, 182f);
            ShellUiFactory.AddInnerFrame(portraitBacking.rectTransform, ShellUiFactory.Gold, 5f, 1.5f);

            var rawRect = ShellUiFactory.CreateRect(portraitBacking.rectTransform, "BeastPortraitRawImage");
            ShellUiFactory.Place(rawRect, Vector2.zero, new Vector2(156f, 156f));
            _beastPortraitImage = rawRect.gameObject.AddComponent<RawImage>();
            _beastPortraitImage.raycastTarget = false;

            var stamp = ShellUiFactory.CreateImage(portraitBacking.rectTransform, "CompendiumNamedStamp",
                ShellUiFactory.SealFrameSprite, ShellUiFactory.BrightCinnabar);
            stamp.rectTransform.anchorMin = new Vector2(1f, 1f);
            stamp.rectTransform.anchorMax = new Vector2(1f, 1f);
            stamp.rectTransform.pivot = new Vector2(1f, 1f);
            stamp.rectTransform.anchoredPosition = new Vector2(-8f, -8f);
            stamp.rectTransform.sizeDelta = new Vector2(44f, 56f);
            var stampLabel = ShellUiFactory.CreateText(stamp.rectTransform, "StampText", "已\n正名", 14,
                ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(stampLabel.rectTransform);
            _beastNamedStamp = stamp.gameObject;

            _beastTitleText = ShellUiFactory.CreateText(_beastShowcaseRoot, "BeastDetailTitleText",
                string.Empty, 32, ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetModalTopLeft(_beastTitleText.rectTransform, 206f, 12f, 500f, 44f);

            _beastTagText = ShellUiFactory.CreateText(_beastShowcaseRoot, "BeastDetailTagText",
                string.Empty, 19, ShellUiFactory.DeepTeal, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetModalTopLeft(_beastTagText.rectTransform, 206f, 58f, 500f, 28f);

            _beastHabitatText = ShellUiFactory.CreateText(_beastShowcaseRoot, "BeastDetailHabitatText",
                string.Empty, 17, ShellUiFactory.Cinnabar, TextAnchor.MiddleLeft);
            SetModalTopLeft(_beastHabitatText.rectTransform, 206f, 92f, 500f, 26f);

            var statsStrip = ShellUiFactory.CreateImage(_beastShowcaseRoot, "BeastStatsPlaque",
                ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.PaperLight);
            SetModalTopLeft(statsStrip.rectTransform, 206f, 130f, 514f, 54f);
            _beastStatsText = ShellUiFactory.CreateText(statsStrip.rectTransform, "BeastDetailStatsText",
                string.Empty, 17, ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _beastStatsText.rectTransform.anchorMin = Vector2.zero;
            _beastStatsText.rectTransform.anchorMax = Vector2.one;
            _beastStatsText.rectTransform.offsetMin = new Vector2(14f, 0f);
            _beastStatsText.rectTransform.offsetMax = new Vector2(-14f, 0f);
        }

        private void BuildCraftShowcase(RectTransform detailParent)
        {
            _craftShowcaseRoot = ShellUiFactory.CreateRect(detailParent, "CompendiumCraftShowcase");
            SetModalTopLeft(_craftShowcaseRoot, 20f, 16f, 730f, 198f);

            _craftTitleText = ShellUiFactory.CreateText(_craftShowcaseRoot, "CraftDetailTitleText",
                string.Empty, 30, ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetModalTopLeft(_craftTitleText.rectTransform, 6f, 2f, 260f, 38f);

            _craftRoleText = ShellUiFactory.CreateText(_craftShowcaseRoot, "CraftDetailRoleText",
                string.Empty, 18, ShellUiFactory.Cinnabar, TextAnchor.MiddleRight, FontStyle.Bold);
            SetModalTopLeft(_craftRoleText.rectTransform, 280f, 6f, 444f, 32f);

            // 3-tier tower architectural progression view
            _craftTowerTiersRoot = ShellUiFactory.CreateRect(_craftShowcaseRoot, "CraftTowerTiersRoot");
            SetModalTopLeft(_craftTowerTiersRoot, 0f, 44f, 730f, 150f);
            var tierNumerals = new[] { "壹阶", "贰阶", "叁阶" };
            for (var tierIdx = 0; tierIdx < 3; tierIdx++)
            {
                var card = ShellUiFactory.CreateImage(_craftTowerTiersRoot, $"CraftTowerTierCard_{tierIdx + 1}",
                    ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.NightInk);
                SetModalTopLeft(card.rectTransform, 4f + tierIdx * 246f, 2f, 230f, 146f);
                ShellUiFactory.AddInnerFrame(card.rectTransform,
                    new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.55f), 4f, 1f);

                var iconRect = ShellUiFactory.CreateRect(card.rectTransform, "TierIcon");
                SetModalTopLeft(iconRect, 8f, 12f, 96f, 96f);
                var raw = iconRect.gameObject.AddComponent<RawImage>();
                raw.raycastTarget = false;
                _craftTowerTierIcons[tierIdx] = raw;

                var tierBadge = ShellUiFactory.CreateText(card.rectTransform, "TierHeader",
                    tierNumerals[tierIdx], 18, ShellUiFactory.BrightGold, TextAnchor.MiddleLeft, FontStyle.Bold);
                SetModalTopLeft(tierBadge.rectTransform, 110f, 14f, 112f, 26f);

                var statsLabel = ShellUiFactory.CreateText(card.rectTransform, "TierStats",
                    string.Empty, 14, ShellUiFactory.PaperLight, TextAnchor.UpperLeft);
                statsLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
                SetModalTopLeft(statsLabel.rectTransform, 110f, 44f, 114f, 94f);
                _craftTowerTierLabels[tierIdx] = statsLabel;
            }

            // Active skill medallion showcase
            _craftSkillSealRoot = ShellUiFactory.CreateRect(_craftShowcaseRoot, "CraftSkillSealRoot");
            SetModalTopLeft(_craftSkillSealRoot, 0f, 44f, 730f, 150f);

            var sealBacking = ShellUiFactory.CreateImage(_craftSkillSealRoot, "SealCard",
                ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.NightInk);
            SetModalTopLeft(sealBacking.rectTransform, 4f, 4f, 142f, 142f);
            ShellUiFactory.AddInnerFrame(sealBacking.rectTransform, ShellUiFactory.Gold, 4f, 1.5f);

            _craftSkillSealDisc = ShellUiFactory.CreateImage(sealBacking.rectTransform, "Disc",
                ShellUiFactory.MedallionDiscSprite, ShellUiFactory.BrightCinnabar);
            ShellUiFactory.Place(_craftSkillSealDisc.rectTransform, Vector2.zero, new Vector2(96f, 96f));
            var ring = ShellUiFactory.CreateImage(_craftSkillSealDisc.rectTransform, "Ring",
                ShellUiFactory.DoubleRingSprite, ShellUiFactory.BrightGold);
            ShellUiFactory.Stretch(ring.rectTransform);
            _craftSkillSealGlyph = ShellUiFactory.CreateText(_craftSkillSealDisc.rectTransform, "Glyph",
                "火", 40, ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(_craftSkillSealGlyph.rectTransform);

            var skillStatsBox = ShellUiFactory.CreateImage(_craftSkillSealRoot, "SkillStatsBox",
                ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.PaperLight);
            SetModalTopLeft(skillStatsBox.rectTransform, 164f, 12f, 560f, 126f);
            _craftSkillStatsText = ShellUiFactory.CreateText(skillStatsBox.rectTransform, "CraftDetailStatsText",
                string.Empty, 18, ShellUiFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            _craftSkillStatsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _craftSkillStatsText.rectTransform.anchorMin = Vector2.zero;
            _craftSkillStatsText.rectTransform.anchorMax = Vector2.one;
            _craftSkillStatsText.rectTransform.offsetMin = new Vector2(18f, 10f);
            _craftSkillStatsText.rectTransform.offsetMax = new Vector2(-18f, -10f);

            _craftShowcaseRoot.gameObject.SetActive(false);
        }

        public void OpenTalentPavilion()
        {
            if (_talentModal == null)
            {
                return;
            }

            _cardNode = null;
            if (_levelCard != null) _levelCard.gameObject.SetActive(false);
            if (_compendiumModal != null) _compendiumModal.gameObject.SetActive(false);
            if (_dim != null) _dim.SetActive(true);
            _talentModal.gameObject.SetActive(true);
            SyncTalentPavilionModal();
        }

        public void OpenCompendium()
        {
            if (_compendiumModal == null)
            {
                return;
            }

            _cardNode = null;
            if (_levelCard != null) _levelCard.gameObject.SetActive(false);
            if (_talentModal != null) _talentModal.gameObject.SetActive(false);
            if (_dim != null) _dim.SetActive(true);
            _compendiumModal.gameObject.SetActive(true);
            SyncCompendiumModal();
        }

        private void SwitchCompendiumTab(bool showCrafts)
        {
            _compendiumShowingCrafts = showCrafts;
            SyncCompendiumModal();
        }

        private void CloseMetaModals()
        {
            if (_talentModal != null) _talentModal.gameObject.SetActive(false);
            if (_compendiumModal != null) _compendiumModal.gameObject.SetActive(false);
            if (_dim != null && (_levelCard == null || !_levelCard.gameObject.activeSelf))
            {
                _dim.SetActive(false);
            }
        }

        private void OnUpgradeTalentClicked(ScrollTalentId talentId)
        {
            if (_progress == null)
            {
                return;
            }

            var def = ScrollTalentCatalog.GetDefinition(talentId);
            if (_progress.TryUpgradeTalent(talentId, _chapter))
            {
                for (var i = 0; i < _talentCards.Count; i++)
                {
                    if (_talentCards[i].Definition.Id == talentId && _talentCards[i].SealDisc != null)
                    {
                        _talentCards[i].SealDisc.GetComponent<UiTactileSpring>()?.TriggerBounce(1.24f);
                        break;
                    }
                }
                var newRank = _progress.GetTalentRank(talentId);
                var numeral = newRank == 1 ? "壹阶" : "贰阶圆满";
                ShowToast($"「{def.DisplayName}」已点印晋升至{numeral}");
                if (_toast != null) _toast.transform.SetAsLastSibling();
                RefreshMetaHeaderAndModals();
            }
            else
            {
                ShowToast("可用卷印不足 · 通关关卡获取更多星印");
                if (_toast != null) _toast.transform.SetAsLastSibling();
            }
        }

        private void OnResetTalentsClicked()
        {
            if (_progress == null)
            {
                return;
            }

            if (_progress.ResetAllTalents())
            {
                ShowToast("已洗去全部旧印 · 卷印星数悉数归还");
                if (_toast != null) _toast.transform.SetAsLastSibling();
                RefreshMetaHeaderAndModals();
            }
        }

        private void RefreshMetaHeaderAndModals()
        {
            if (_progress == null)
            {
                return;
            }

            var availStars = _progress.GetAvailableTalentStars(_chapter);
            var namedCount = _progress.CountNamedEnemies();
            var totalBeasts = ShanhaiCompendiumCatalog.AllBeasts.Count;

            if (_talentOpenButtonLabel != null)
            {
                _talentOpenButtonLabel.text = $"天赋阁 · ★{availStars}";
            }

            if (_talentOpenBadgeDot != null)
            {
                _talentOpenBadgeDot.gameObject.SetActive(availStars > 0);
            }

            if (_compendiumOpenButtonLabel != null)
            {
                _compendiumOpenButtonLabel.text = $"正名录 · {namedCount}/{totalBeasts}";
            }

            if (_talentModal != null && _talentModal.gameObject.activeSelf)
            {
                SyncTalentPavilionModal();
            }

            if (_compendiumModal != null && _compendiumModal.gameObject.activeSelf)
            {
                SyncCompendiumModal();
            }
        }

        private void SyncTalentPavilionModal()
        {
            if (_progress == null || _talentModal == null)
            {
                return;
            }

            var earned = _progress.CalculateEarnedStars(_chapter);
            var spent = _progress.GetTotalSpentTalentStars();
            var available = Math.Max(0, earned - spent);

            _talentAvailableStarsText.text = $"可用卷印  ★ {available}  （已得 {earned}）";

            for (var index = 0; index < _talentCards.Count; index++)
            {
                var card = _talentCards[index];
                var rank = _progress.GetTalentRank(card.Definition.Id);
                var nextCost = ScrollTalentDefinition.GetNextRankCost(rank);
                var maxed = rank >= ScrollTalentDefinition.MaxRank;
                var canUpgrade = !maxed && available >= nextCost;

                card.SealDisc.color = maxed
                    ? ShellUiFactory.BrightCinnabar
                    : (rank == 1 ? ShellUiFactory.JadeTeal : ShellUiFactory.NightInk);

                card.RankBadgeText.text = maxed ? "◆ ◆ 贰阶圆满" : (rank == 1 ? "◆ ◇ 壹阶" : "◇ ◇ 未点印");
                card.RankBadgeText.color = maxed
                    ? ShellUiFactory.Cinnabar
                    : (rank == 1 ? ShellUiFactory.JadeTeal : ShellUiFactory.MutedInk);

                card.RankOneText.color = rank >= 1 ? ShellUiFactory.DeepTeal : ShellUiFactory.MutedInk;
                card.RankOneText.fontStyle = rank >= 1 ? FontStyle.Bold : FontStyle.Normal;

                card.RankTwoText.color = rank >= 2 ? ShellUiFactory.Cinnabar : ShellUiFactory.MutedInk;
                card.RankTwoText.fontStyle = rank >= 2 ? FontStyle.Bold : FontStyle.Normal;

                card.UpgradeButton.interactable = canUpgrade;
                if (maxed)
                {
                    card.UpgradeButtonLabel.text = "已臻圆满";
                    card.UpgradeButtonBg.color = ShellUiFactory.JadeTeal;
                    card.UpgradeButtonLabel.color = ShellUiFactory.BrightGold;
                }
                else if (canUpgrade)
                {
                    card.UpgradeButtonLabel.text = $"点印研习 · 耗 {nextCost}★";
                    card.UpgradeButtonBg.color = ShellUiFactory.BrightCinnabar;
                    card.UpgradeButtonLabel.color = ShellUiFactory.PaperLight;
                }
                else
                {
                    card.UpgradeButtonLabel.text = $"需 {nextCost}★ 卷印";
                    card.UpgradeButtonBg.color = ShellUiFactory.PaperShadow;
                    card.UpgradeButtonLabel.color = ShellUiFactory.Ink;
                }
            }

            var canReset = spent > 0;
            _talentResetButton.interactable = canReset;
            _talentResetButtonBg.color = canReset ? ShellUiFactory.JadeTeal : ShellUiFactory.PaperShadow;
            _talentResetButtonLabel.color = canReset ? ShellUiFactory.PaperLight : ShellUiFactory.MutedInk;
        }

        private void SyncCompendiumModal()
        {
            if (_progress == null || _compendiumModal == null)
            {
                return;
            }

            var beasts = ShanhaiCompendiumCatalog.AllBeasts;
            var crafts = ShanhaiCompendiumCatalog.AllCrafts;
            var namedCount = _progress.CountNamedEnemies();
            _compendiumProgressText.text = $"南山异兽已正名：{namedCount} / {beasts.Count}    ·    百工神通：{crafts.Count} / {crafts.Count}";

            _tabBeastsBg.color = !_compendiumShowingCrafts ? ShellUiFactory.BrightCinnabar : ShellUiFactory.NightInk;
            _tabBeastsLabel.color = !_compendiumShowingCrafts ? ShellUiFactory.PaperLight : ShellUiFactory.PaperShadow;
            _tabCraftsBg.color = _compendiumShowingCrafts ? ShellUiFactory.BrightCinnabar : ShellUiFactory.NightInk;
            _tabCraftsLabel.color = _compendiumShowingCrafts ? ShellUiFactory.PaperLight : ShellUiFactory.PaperShadow;

            _beastListContainer.gameObject.SetActive(!_compendiumShowingCrafts);
            _craftListContainer.gameObject.SetActive(_compendiumShowingCrafts);
            _beastShowcaseRoot.gameObject.SetActive(!_compendiumShowingCrafts);
            _craftShowcaseRoot.gameObject.SetActive(_compendiumShowingCrafts);

            BalanceTable baseBalance;
            if (!LevelCatalog.TryCreateDefaultBalance(out baseBalance))
            {
                baseBalance = BalanceTable.Default;
            }

            PrototypeLevelDefinition dummyLevel;
            if (!LevelCatalog.TryCreateLevel(new ContentId("level.south-01.juanjiao-yi"), out dummyLevel))
            {
                dummyLevel = PrototypeContent.CreateLevelOne();
            }

            PrototypeLevelDefinition effectiveLevel;
            BalanceTable effectiveBalance;
            ScrollTalentCatalog.ApplyTalents(_progress, dummyLevel, baseBalance, out effectiveLevel, out effectiveBalance);

            if (!_compendiumShowingCrafts)
            {
                for (var i = 0; i < _beastRows.Count && i < beasts.Count; i++)
                {
                    var b = beasts[i];
                    var named = _progress.IsEnemyNamed(b.Kind);
                    var selected = i == _selectedBeastIndex;
                    _beastRows[i].Background.color = selected ? ShellUiFactory.JadeTeal : ShellUiFactory.Ink;
                    _beastRows[i].TitleText.text = b.DisplayName;
                    _beastRows[i].TitleText.color = selected ? ShellUiFactory.BrightGold : ShellUiFactory.PaperLight;
                    _beastRows[i].StatusText.text = named ? "朱批已正名" : "墨影待正名";
                    _beastRows[i].StatusText.color = named ? ShellUiFactory.BrightGold : ShellUiFactory.PaperShadow;
                }

                var entry = beasts[Mathf.Clamp(_selectedBeastIndex, 0, beasts.Count - 1)];
                var isNamed = _progress.IsEnemyNamed(entry.Kind);
                var def = effectiveBalance.GetEnemyDefinition(entry.Kind);

                string resPath;
                var uv = PaintedEnemyAnimator.GetPortraitUvRect(entry.Kind, out resPath);
                var tex = LoadCachedBeastTexture(resPath);
                _beastPortraitImage.texture = tex != null ? tex : ShellUiFactory.WhiteSprite.texture;
                _beastPortraitImage.uvRect = uv;
                _beastPortraitImage.color = isNamed ? Color.white : new Color(0.08f, 0.12f, 0.13f, 0.94f);
                _beastNamedStamp.SetActive(isNamed);

                _beastTitleText.text = isNamed ? $"{entry.DisplayName}  ·  真名归卷" : $"{entry.DisplayName}  ·  墨影残录";
                _beastTagText.text = entry.TitleTag;
                _beastHabitatText.text = entry.HabitatStage;

                var armorLabel = def.Armor >= 8 ? $"{def.Armor}（重甲）" : (def.Armor > 0 ? $"{def.Armor}（轻甲）" : "0（无甲）");
                var moveLabel = entry.Kind == EnemyArchetype.JiuWei ? "首领威行" : (entry.IsFlying ? "凌空飞越" :
                                (def.SpeedPerTick >= 0.0040f ? "迅捷突进" :
                                (def.SpeedPerTick <= 0.0020f ? "沉重缓行" : "山道常速")));
                _beastStatsText.text =
                    $"气血 {def.MaxHealth}    ·    护甲 {armorLabel}    ·    行进 {moveLabel}    ·    赏金 +{def.Bounty} 灵材";

                _compendiumTacticalHeader.text = "【破阵要诀】";
                _compendiumTacticalBody.text = entry.CounterAdvice;
                _compendiumLoreHeader.text = isNamed ? "【南山正名考】" : "【残卷墨迹 · 击溃或通关后正名】";
                _compendiumLoreBody.text = isNamed ? entry.ShanhaiLore : entry.UnverifiedFragment;
            }
            else
            {
                for (var i = 0; i < _craftRows.Count && i < crafts.Count; i++)
                {
                    var c = crafts[i];
                    var selected = i == _selectedCraftIndex;
                    _craftRows[i].Background.color = selected ? ShellUiFactory.JadeTeal : ShellUiFactory.Ink;
                    _craftRows[i].TitleText.text = $"{c.SealGlyph} · {c.DisplayName}";
                    _craftRows[i].TitleText.color = selected ? ShellUiFactory.BrightGold : ShellUiFactory.PaperLight;
                    _craftRows[i].StatusText.text = c.RoleTag;
                    _craftRows[i].StatusText.color = ShellUiFactory.PaperShadow;
                }

                var craft = crafts[Mathf.Clamp(_selectedCraftIndex, 0, crafts.Count - 1)];
                _craftTitleText.text = craft.DisplayName;
                _craftRoleText.text = craft.RoleTag;

                if (craft.TowerArchetype.HasValue)
                {
                    _craftTowerTiersRoot.gameObject.SetActive(true);
                    _craftSkillSealRoot.gameObject.SetActive(false);

                    var kind = craft.TowerArchetype.Value;
                    var towerDef = effectiveBalance.GetTowerDefinition(kind);
                    if (_cachedTowerAtlas == null)
                    {
                        _cachedTowerAtlas = Resources.Load<Texture2D>(PaintedTowerCrew.BaseResource);
                    }

                    for (var tier = 1; tier <= 3; tier++)
                    {
                        var icon = _craftTowerTierIcons[tier - 1];
                        icon.texture = _cachedTowerAtlas != null ? _cachedTowerAtlas : ShellUiFactory.WhiteSprite.texture;
                        icon.uvRect = PaintedTowerCrew.GetBaseUvRect(kind, tier);

                        var tStats = effectiveBalance.GetTowerStats(kind, tier);
                        var costText = tier == 1 ? $"建造 {towerDef.Cost}" : $"升阶 {effectiveBalance.GetTowerStats(kind, tier - 1).UpgradeCost}";
                        if (kind == TowerArchetype.SheBing)
                        {
                            var gStats = effectiveBalance.GetGuardStats(tier);
                            _craftTowerTierLabels[tier - 1].text =
                                $"{costText}\n气血 {gStats.MaxHealth} · 甲 {gStats.Armor}\n矛伤 {tStats.Damage}";
                        }
                        else
                        {
                            var rangePct = Mathf.RoundToInt(tStats.Range * 100f);
                            _craftTowerTierLabels[tier - 1].text =
                                $"{costText}\n伤害 {tStats.Damage}\n射程 {rangePct}%";
                        }
                    }
                }
                else
                {
                    _craftTowerTiersRoot.gameObject.SetActive(false);
                    _craftSkillSealRoot.gameObject.SetActive(true);

                    var isSkyfire = craft.Kind == CompendiumCraftKind.SkillSkyfire;
                    _craftSkillSealDisc.color = isSkyfire ? ShellUiFactory.BrightCinnabar : ShellUiFactory.JadeTeal;
                    _craftSkillSealGlyph.text = craft.SealGlyph;

                    var ticksPerLiveSec = 30f * FirstBattleController.LiveBattlePaceScale;
                    if (isSkyfire)
                    {
                        var cdSec = Mathf.RoundToInt((PrototypeBattle.SkyfireCooldownTicks * effectiveBalance.SkyfireCooldownScale) / ticksPerLiveSec);
                        var baseDmg = PrototypeBattle.SkyfireBaseDamage + effectiveBalance.SkyfireBonusDamage;
                        _craftSkillStatsText.text =
                            $"当前回气：约 {cdSec} 秒（1× 实战）    ·    初波伤害：{baseDmg}（随波次递增，无视护甲）\n" +
                            "附加神效：对范围内幸存异兽施加「碎甲」，令全军箭塔与社兵打出 100% 无减免伤害！";
                    }
                    else
                    {
                        var cdSec = Mathf.RoundToInt((PrototypeBattle.MilitiaCooldownTicks * effectiveBalance.MilitiaCooldownScale) / ticksPerLiveSec);
                        var durSec = Mathf.RoundToInt((PrototypeBattle.MilitiaLifetimeTicks * effectiveBalance.MilitiaDurationScale) / ticksPerLiveSec);
                        var baseHp = 96 + effectiveBalance.MilitiaBonusHealth;
                        _craftSkillStatsText.text =
                            $"当前回气：约 {cdSec} 秒（1× 实战）    ·    驻守时长：约 {durSec} 秒\n" +
                            $"义勇编制：双人持矛小队（初波单兵气血 {baseHp}、护甲 3，随波次同步成长）";
                    }
                }

                _compendiumTacticalHeader.text = "【布阵协同】";
                _compendiumTacticalBody.text = craft.TacticalAdvice;
                _compendiumLoreHeader.text = "【百工神通考】";
                _compendiumLoreBody.text = craft.CraftLore;
            }
        }

        private Texture2D LoadCachedBeastTexture(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath))
            {
                return null;
            }

            Texture2D tex;
            if (_cachedBeastAtlases.TryGetValue(resourcePath, out tex) && tex != null)
            {
                return tex;
            }

            tex = Resources.Load<Texture2D>(resourcePath);
            _cachedBeastAtlases[resourcePath] = tex;
            return tex;
        }

        private static void SetModalTopLeft(RectTransform rect, float x, float topY, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -topY);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
