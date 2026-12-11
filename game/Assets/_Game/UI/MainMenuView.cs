using System;
using ShanhaiTD.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// Title screen rendered as a Song-dynasty Qinglv-Shanshui (mineral blue-green) mountain-and-mist
    /// scroll painting with a translucent Xuan-paper &amp; gold-filigree central title plaque,
    /// standalone Settings modal (audio, reduced motion, 2-step save reset), and 3-page Tactical Guide.
    /// </summary>
    public sealed class MainMenuView : MonoBehaviour
    {
        private const float PaintingAspect = 16f / 9f;

        public event Action StartGameRequested;

        public event Action ResetSaveRequested;

        private RectTransform _root;
        private RectTransform _paintingRect;
        private RectTransform _plaqueRect;
        private RectTransform _heroSealRect;
        private Image _mistHaloImage;
        private Image _startGlowImage;
        private Text _scrollCount;
        private float _appliedAspect = -1f;

        // Standalone Settings & Tactical Guide modals
        private GameObject _modalDim;
        private RectTransform _settingsModal;
        private Text _soundLabel;
        private Slider _soundSlider;
        private Text _ambienceLabel;
        private Slider _ambienceSlider;
        private Text _motionLabel;
        private GameObject _resetAskButton;
        private GameObject _resetConfirmRow;
        private bool _suppressSliders;

        private RectTransform _guideModal;
        private readonly Image[] _guideTabBgs = new Image[3];
        private Text _guideHeadingText;
        private Text _guideBodyText;

        public void Build(RectTransform parent)
        {
            _root = ShellUiFactory.CreateRect(parent, "MainMenu");
            ShellUiFactory.FitToSafeArea(_root);

            // Full-bleed overscanned mount so 20:9+ notched phone screens never show side bars.
            var fullBleed = ShellUiFactory.CreateRect(_root, "FullBleedMount");
            ShellUiFactory.Stretch(fullBleed);
            fullBleed.offsetMin = new Vector2(-360f, -160f);
            fullBleed.offsetMax = new Vector2(360f, 160f);

            var baseTone = fullBleed.gameObject.AddComponent<Image>();
            baseTone.sprite = ShellUiFactory.WhiteSprite;
            baseTone.color = ShellUiFactory.Paper;
            baseTone.raycastTarget = false;

            var menuArt = Resources.Load<Sprite>("Art/art_bg_main_menu");
            var backdrop = ShellUiFactory.CreateImage(
                fullBleed,
                "Backdrop",
                menuArt != null ? menuArt : ShellUiFactory.WhiteSprite,
                menuArt != null ? Color.white : ShellUiFactory.Paper);
            _paintingRect = backdrop.rectTransform;
            ShellUiFactory.Stretch(_paintingRect);

            // Soft top and bottom scroll mounting silk borders
            var topSilk = ShellUiFactory.CreateImage(fullBleed, "TopSilkTrim", ShellUiFactory.WhiteSprite,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.42f));
            topSilk.rectTransform.anchorMin = new Vector2(0f, 1f);
            topSilk.rectTransform.anchorMax = new Vector2(1f, 1f);
            topSilk.rectTransform.pivot = new Vector2(0.5f, 1f);
            topSilk.rectTransform.sizeDelta = new Vector2(0f, 22f);

            var bottomSilk = ShellUiFactory.CreateImage(fullBleed, "BottomSilkTrim", ShellUiFactory.WhiteSprite,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.55f));
            bottomSilk.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomSilk.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomSilk.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomSilk.rectTransform.sizeDelta = new Vector2(0f, 28f);

            BuildCenterScrollPlaque();
            BuildStartSection();
            BuildFooter();
            BuildMainMenuModals();
            RefreshPaintingCover();
        }

        private void LateUpdate()
        {
            if (_root != null && _root.gameObject.activeSelf)
            {
                RefreshPaintingCover();
                AnimateLivingScroll();
            }
        }

        private void AnimateLivingScroll()
        {
            if (ExperienceSettings.ReducedMotion)
            {
                if (_paintingRect != null)
                {
                    _paintingRect.localScale = Vector3.one;
                    _paintingRect.anchoredPosition = Vector2.zero;
                }
                if (_plaqueRect != null)
                {
                    _plaqueRect.anchoredPosition = new Vector2(0f, 146f);
                }
                if (_heroSealRect != null)
                {
                    _heroSealRect.localRotation = Quaternion.identity;
                }
                return;
            }

            var t = Time.unscaledTime;
            if (_paintingRect != null)
            {
                var zoom = 1.032f + 0.012f * Mathf.Sin(t * 0.34f);
                _paintingRect.localScale = new Vector3(zoom, zoom, 1f);
                _paintingRect.anchoredPosition = new Vector2(
                    Mathf.Sin(t * 0.24f) * 14f,
                    Mathf.Cos(t * 0.19f) * 8f);
            }

            if (_plaqueRect != null)
            {
                _plaqueRect.anchoredPosition = new Vector2(0f, 146f + Mathf.Sin(t * 1.35f) * 4.2f);
            }

            if (_heroSealRect != null)
            {
                _heroSealRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.15f + 0.5f) * 1.4f);
            }

            if (_startGlowImage != null)
            {
                var pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.8f);
                var c = _startGlowImage.color;
                c.a = Mathf.Lerp(0.26f, 0.52f, pulse);
                _startGlowImage.color = c;
                var gs = Mathf.Lerp(0.96f, 1.06f, pulse);
                _startGlowImage.rectTransform.localScale = new Vector3(gs, gs, 1f);
            }

            if (_mistHaloImage != null)
            {
                var mistPulse = 0.5f + 0.5f * Mathf.Sin(t * 0.95f);
                var mc = _mistHaloImage.color;
                mc.a = Mathf.Lerp(0.60f, 0.80f, mistPulse);
                _mistHaloImage.color = mc;
            }
        }

        public void SetScrollCount(int stars)
        {
            if (_scrollCount != null)
            {
                _scrollCount.text = $"卷印  {Mathf.Max(0, stars)}";
            }
        }

        public void Show()
        {
            if (_root != null)
            {
                _appliedAspect = -1f;
                CloseModals();
                _root.gameObject.SetActive(true);
                RefreshPaintingCover();
            }
        }

        public void Hide()
        {
            if (_root != null)
            {
                CloseModals();
                _root.gameObject.SetActive(false);
            }
        }

        private void BuildCenterScrollPlaque()
        {
            var mistHalo = ShellUiFactory.CreateImage(
                _root,
                "CenterMistHalo",
                ShellUiFactory.SoftGlowSprite,
                new Color(ShellUiFactory.PaperLight.r, ShellUiFactory.PaperLight.g, ShellUiFactory.PaperLight.b, 0.72f));
            ShellUiFactory.Place(mistHalo.rectTransform, new Vector2(0f, 118f), new Vector2(1060f, 540f));
            _mistHaloImage = mistHalo;

            var plaque = ShellUiFactory.CreateImage(
                _root,
                "TitleScrollPlaque",
                ShellUiFactory.ScrollPlaqueSprite,
                new Color(ShellUiFactory.PaperLight.r, ShellUiFactory.PaperLight.g, ShellUiFactory.PaperLight.b, 0.84f));
            _plaqueRect = plaque.rectTransform;
            ShellUiFactory.Place(_plaqueRect, new Vector2(0f, 146f), new Vector2(860f, 340f));
            ShellUiFactory.AttachModalPopIn(_plaqueRect, 0.91f, 0.26f);
            ShellUiFactory.AddInnerFrame(plaque.rectTransform,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.55f),
                10f, 2f);
            ShellUiFactory.AddCornerOrnaments(plaque.rectTransform, ShellUiFactory.Cinnabar, 18f, 32f, 3f);

            var seal = ShellUiFactory.CreateImage(
                plaque.rectTransform,
                "HeroSeal",
                ShellUiFactory.SealFrameSprite,
                ShellUiFactory.Cinnabar);
            _heroSealRect = seal.rectTransform;
            ShellUiFactory.Place(_heroSealRect, new Vector2(-302f, 44f), new Vector2(86f, 86f));
            var sealLabel = ShellUiFactory.CreateText(
                seal.rectTransform,
                "SealLabel",
                "山\n海",
                28,
                ShellUiFactory.PaperLight,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Stretch(sealLabel.rectTransform);

            var titleShadow = ShellUiFactory.CreateText(
                plaque.rectTransform,
                "TitleShadow",
                "山海·正名",
                92,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.35f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Place(titleShadow.rectTransform, new Vector2(28f, 41f), new Vector2(660f, 128f));

            var title = ShellUiFactory.CreateText(
                plaque.rectTransform,
                "Title",
                "山海·正名",
                92,
                ShellUiFactory.Ink,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Place(title.rectTransform, new Vector2(26f, 44f), new Vector2(660f, 128f));

            var leftRule = ShellUiFactory.CreateImage(plaque.rectTransform, "LeftRule", ShellUiFactory.WhiteSprite, ShellUiFactory.BronzeGold);
            ShellUiFactory.Place(leftRule.rectTransform, new Vector2(-210f, -46f), new Vector2(140f, 2f));

            var rightRule = ShellUiFactory.CreateImage(plaque.rectTransform, "RightRule", ShellUiFactory.WhiteSprite, ShellUiFactory.BronzeGold);
            ShellUiFactory.Place(rightRule.rectTransform, new Vector2(210f, -46f), new Vector2(140f, 2f));

            var subTag = ShellUiFactory.CreateImage(
                plaque.rectTransform,
                "SubtitleBadge",
                ShellUiFactory.ScrollPlaqueSprite,
                ShellUiFactory.DeepTeal);
            ShellUiFactory.Place(subTag.rectTransform, new Vector2(0f, -46f), new Vector2(236f, 46f));
            ShellUiFactory.AddInnerFrame(subTag.rectTransform,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.65f), 4f, 1.5f);

            var subtitle = ShellUiFactory.CreateText(
                subTag.rectTransform,
                "Subtitle",
                "五 藏 卷",
                27,
                ShellUiFactory.BrightGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            ShellUiFactory.Stretch(subtitle.rectTransform);

            var motto = ShellUiFactory.CreateText(
                plaque.rectTransform,
                "Motto",
                "以名正山  ·  以卷守序  ·  南山全卷正式版",
                22,
                ShellUiFactory.Ink,
                TextAnchor.MiddleCenter);
            ShellUiFactory.Place(motto.rectTransform, new Vector2(0f, -114f), new Vector2(680f, 36f));
        }

        private void BuildStartSection()
        {
            var btnGlow = ShellUiFactory.CreateImage(
                _root,
                "StartGlow",
                ShellUiFactory.SoftGlowSprite,
                new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0.38f));
            ShellUiFactory.Place(btnGlow.rectTransform, new Vector2(0f, -138f), new Vector2(520f, 190f));
            _startGlowImage = btnGlow;

            var outerShadow = ShellUiFactory.CreateImage(
                _root,
                "StartButtonFrame",
                ShellUiFactory.ScrollPlaqueSprite,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.85f));
            ShellUiFactory.Place(outerShadow.rectTransform, new Vector2(0f, -138f), new Vector2(404f, 112f));

            var start = ShellUiFactory.CreateButton(
                _root,
                "StartButton",
                "开始游戏",
                () => StartGameRequested?.Invoke(),
                ShellUiFactory.Cinnabar,
                ShellUiFactory.PaperLight,
                34);
            var startRect = start.transform as RectTransform;
            ShellUiFactory.Place(startRect, new Vector2(0f, -138f), new Vector2(384f, 96f));
            ShellUiFactory.AddInnerFrame(startRect,
                new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0.82f),
                7f, 2f);
            ShellUiFactory.AddCornerOrnaments(startRect, ShellUiFactory.BrightGold, 11f, 18f, 2f);

            // Flanking commercial utility buttons: Tactical Guide & Mountain Settings
            var guideBtn = ShellUiFactory.CreateButton(
                _root,
                "MainMenuGuideButton",
                "守卷指南",
                OpenGuideModal,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.86f),
                ShellUiFactory.PaperLight,
                22);
            var guideRect = guideBtn.GetComponent<RectTransform>();
            ShellUiFactory.Place(guideRect, new Vector2(-118f, -246f), new Vector2(204f, 52f));
            ShellUiFactory.AddInnerFrame(guideRect,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.65f), 4f, 1.5f);

            var settingsBtn = ShellUiFactory.CreateButton(
                _root,
                "MainMenuSettingsButton",
                "山间设置",
                OpenSettingsModal,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.86f),
                ShellUiFactory.PaperLight,
                22);
            var settingsRect = settingsBtn.GetComponent<RectTransform>();
            ShellUiFactory.Place(settingsRect, new Vector2(118f, -246f), new Vector2(204f, 52f));
            ShellUiFactory.AddInnerFrame(settingsRect,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.65f), 4f, 1.5f);
        }

        private void BuildFooter()
        {
            var leftPill = ShellUiFactory.CreateImage(
                _root,
                "VersionPlaque",
                ShellUiFactory.ScrollPlaqueSprite,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.76f));
            leftPill.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftPill.rectTransform.anchorMax = new Vector2(0f, 0f);
            leftPill.rectTransform.pivot = new Vector2(0f, 0f);
            leftPill.rectTransform.anchoredPosition = new Vector2(24f, 20f);
            leftPill.rectTransform.sizeDelta = new Vector2(256f, 46f);
            ShellUiFactory.AddInnerFrame(leftPill.rectTransform,
                new Color(ShellUiFactory.Gold.r, ShellUiFactory.Gold.g, ShellUiFactory.Gold.b, 0.45f), 4f, 1.5f);

            var version = ShellUiFactory.CreateText(
                leftPill.rectTransform,
                "Version",
                $"南山全卷 · v{Application.version}",
                18,
                ShellUiFactory.Paper,
                TextAnchor.MiddleCenter);
            ShellUiFactory.Stretch(version.rectTransform);

            var rightPill = ShellUiFactory.CreateImage(
                _root,
                "ScrollCountPlaque",
                ShellUiFactory.ScrollPlaqueSprite,
                new Color(ShellUiFactory.NightInk.r, ShellUiFactory.NightInk.g, ShellUiFactory.NightInk.b, 0.84f));
            rightPill.rectTransform.anchorMin = new Vector2(1f, 0f);
            rightPill.rectTransform.anchorMax = new Vector2(1f, 0f);
            rightPill.rectTransform.pivot = new Vector2(1f, 0f);
            rightPill.rectTransform.anchoredPosition = new Vector2(-24f, 20f);
            rightPill.rectTransform.sizeDelta = new Vector2(220f, 46f);
            ShellUiFactory.AddInnerFrame(rightPill.rectTransform,
                new Color(ShellUiFactory.BrightGold.r, ShellUiFactory.BrightGold.g, ShellUiFactory.BrightGold.b, 0.65f),
                4f, 1.5f);

            var sealDot = ShellUiFactory.CreateImage(
                rightPill.rectTransform,
                "SealDot",
                ShellUiFactory.SealFrameSprite,
                ShellUiFactory.Cinnabar);
            sealDot.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            sealDot.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            sealDot.rectTransform.pivot = new Vector2(0f, 0.5f);
            sealDot.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            sealDot.rectTransform.sizeDelta = new Vector2(26f, 26f);
            var starGlyph = ShellUiFactory.CreateText(sealDot.rectTransform, "Glyph", "印", 15,
                ShellUiFactory.PaperLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Stretch(starGlyph.rectTransform);

            _scrollCount = ShellUiFactory.CreateText(
                rightPill.rectTransform,
                "ScrollCount",
                "卷印  0",
                21,
                ShellUiFactory.BrightGold,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            _scrollCount.rectTransform.anchorMin = new Vector2(0f, 0f);
            _scrollCount.rectTransform.anchorMax = new Vector2(1f, 1f);
            _scrollCount.rectTransform.offsetMin = new Vector2(36f, 0f);
            _scrollCount.rectTransform.offsetMax = new Vector2(-10f, 0f);
        }

        private void BuildMainMenuModals()
        {
            var dimImg = ShellUiFactory.CreateImage(
                _root,
                "MainMenuModalDim",
                ShellUiFactory.WhiteSprite,
                new Color(0.02f, 0.07f, 0.07f, 0.82f));
            ShellUiFactory.Stretch(dimImg.rectTransform);
            dimImg.rectTransform.offsetMin = new Vector2(-360f, -160f);
            dimImg.rectTransform.offsetMax = new Vector2(360f, 160f);
            dimImg.raycastTarget = true;
            _modalDim = dimImg.gameObject;
            _modalDim.SetActive(false);

            BuildSettingsModal();
            BuildGuideModal();
        }

        private void BuildSettingsModal()
        {
            _settingsModal = ShellUiFactory.CreateRect(_root, "MainMenuSettingsModal");
            ShellUiFactory.Place(_settingsModal, Vector2.zero, new Vector2(580f, 470f));
            ShellUiFactory.AttachModalPopIn(_settingsModal, 0.90f, 0.20f);
            var bg = _settingsModal.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.ScrollPlaqueSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ShellUiFactory.PaperLight;
            bg.raycastTarget = true;
            ShellUiFactory.AddInnerFrame(_settingsModal,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.65f),
                10f, 2f);
            ShellUiFactory.AddCornerOrnaments(_settingsModal, ShellUiFactory.Cinnabar, 16f, 26f, 2.5f);

            var title = ShellUiFactory.CreateText(_settingsModal, "SettingsTitle", "山间设置 · 卷宗管理", 30,
                ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetTopLeft(_settingsModal, title.rectTransform, 30f, 22f, 520f, 42f);

            _soundLabel = ShellUiFactory.CreateText(_settingsModal, "MenuSoundLabel", "战斗音效    65%", 19,
                ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetTopLeft(_settingsModal, _soundLabel.rectTransform, 50f, 80f, 480f, 28f);
            _soundSlider = CreateSlider(_settingsModal, "MenuSoundSlider", 112f, v =>
            {
                if (_suppressSliders) return;
                ExperienceSettings.SoundVolume = v;
                SyncSettingsControls();
            });

            _ambienceLabel = ShellUiFactory.CreateText(_settingsModal, "MenuAmbienceLabel", "山间环境声    25%", 19,
                ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetTopLeft(_settingsModal, _ambienceLabel.rectTransform, 50f, 152f, 480f, 28f);
            _ambienceSlider = CreateSlider(_settingsModal, "MenuAmbienceSlider", 184f, v =>
            {
                if (_suppressSliders) return;
                ExperienceSettings.AmbienceVolume = v;
                SyncSettingsControls();
            });

            var motionBtn = ShellUiFactory.CreateButton(_settingsModal, "MenuReducedMotionButton", "精简装饰动效：关",
                () =>
                {
                    ExperienceSettings.ReducedMotion = !ExperienceSettings.ReducedMotion;
                    ExperienceSettings.Save();
                    SyncSettingsControls();
                },
                ShellUiFactory.DeepTeal, ShellUiFactory.PaperLight, 19);
            SetTopLeft(_settingsModal, motionBtn.GetComponent<RectTransform>(), 50f, 228f, 480f, 46f);
            _motionLabel = motionBtn.GetComponentInChildren<Text>(true);

            // 2-step confirmed save reset
            var resetBtn = ShellUiFactory.CreateButton(_settingsModal, "ResetSaveButton", "重置卷宗存档（星章/天赋/正名录）",
                () =>
                {
                    _resetAskButton.SetActive(false);
                    _resetConfirmRow.SetActive(true);
                },
                ShellUiFactory.PaperShadow, ShellUiFactory.Ink, 18);
            SetTopLeft(_settingsModal, resetBtn.GetComponent<RectTransform>(), 50f, 290f, 480f, 48f);
            _resetAskButton = resetBtn.gameObject;

            var confirmRoot = ShellUiFactory.CreateRect(_settingsModal, "ResetConfirmRow");
            SetTopLeft(_settingsModal, confirmRoot, 50f, 290f, 480f, 48f);
            var cancelReset = ShellUiFactory.CreateButton(confirmRoot, "CancelResetSaveButton", "保留当前存档",
                () =>
                {
                    _resetConfirmRow.SetActive(false);
                    _resetAskButton.SetActive(true);
                },
                ShellUiFactory.JadeTeal, ShellUiFactory.PaperLight, 18);
            SetTopLeft(confirmRoot, cancelReset.GetComponent<RectTransform>(), 0f, 0f, 232f, 48f);

            var doReset = ShellUiFactory.CreateButton(confirmRoot, "ConfirmResetSaveButton", "确认清空重修",
                () =>
                {
                    ResetSaveRequested?.Invoke();
                    _resetConfirmRow.SetActive(false);
                    _resetAskButton.SetActive(true);
                },
                ShellUiFactory.BrightCinnabar, ShellUiFactory.PaperLight, 18);
            SetTopLeft(confirmRoot, doReset.GetComponent<RectTransform>(), 248f, 0f, 232f, 48f);
            _resetConfirmRow = confirmRoot.gameObject;
            _resetConfirmRow.SetActive(false);

            var closeBtn = ShellUiFactory.CreateButton(_settingsModal, "CloseSettingsButton", "保存并合卷",
                () =>
                {
                    ExperienceSettings.Save();
                    CloseModals();
                },
                ShellUiFactory.Cinnabar, ShellUiFactory.PaperLight, 22);
            SetTopLeft(_settingsModal, closeBtn.GetComponent<RectTransform>(), 160f, 382f, 260f, 56f);

            _settingsModal.gameObject.SetActive(false);
        }

        private void BuildGuideModal()
        {
            _guideModal = ShellUiFactory.CreateRect(_root, "MainMenuGuideModal");
            ShellUiFactory.Place(_guideModal, Vector2.zero, new Vector2(840f, 510f));
            ShellUiFactory.AttachModalPopIn(_guideModal, 0.90f, 0.20f);
            var bg = _guideModal.gameObject.AddComponent<Image>();
            bg.sprite = ShellUiFactory.ScrollPlaqueSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ShellUiFactory.PaperLight;
            bg.raycastTarget = true;
            ShellUiFactory.AddInnerFrame(_guideModal,
                new Color(ShellUiFactory.BronzeGold.r, ShellUiFactory.BronzeGold.g, ShellUiFactory.BronzeGold.b, 0.65f),
                10f, 2f);
            ShellUiFactory.AddCornerOrnaments(_guideModal, ShellUiFactory.Cinnabar, 16f, 28f, 2.5f);

            var title = ShellUiFactory.CreateText(_guideModal, "GuideTitle", "《山海·正名》守卷战术总纲", 30,
                ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            SetTopLeft(_guideModal, title.rectTransform, 40f, 20f, 760f, 42f);

            var tabs = new[] { "一 · 百工四塔与专精", "二 · 神通与山川古迹", "三 · 三阶试炼与九尾" };
            for (var i = 0; i < 3; i++)
            {
                var captured = i;
                var btn = ShellUiFactory.CreateButton(_guideModal, $"MainMenuGuideTab_{i}", tabs[i],
                    () => SwitchGuideTab(captured), ShellUiFactory.DeepTeal, ShellUiFactory.PaperLight, 18);
                SetTopLeft(_guideModal, btn.GetComponent<RectTransform>(), 42f + i * 258f, 74f, 240f, 44f);
                _guideTabBgs[i] = btn.GetComponent<Image>();
            }

            var page = ShellUiFactory.CreateImage(_guideModal, "GuidePage",
                ShellUiFactory.ScrollPlaqueSprite, ShellUiFactory.Paper);
            SetTopLeft(_guideModal, page.rectTransform, 42f, 130f, 756f, 290f);

            _guideHeadingText = ShellUiFactory.CreateText(page.rectTransform, "GuideHeading", string.Empty, 22,
                ShellUiFactory.Cinnabar, TextAnchor.MiddleLeft, FontStyle.Bold);
            SetTopLeft(page.rectTransform, _guideHeadingText.rectTransform, 24f, 16f, 708f, 32f);

            _guideBodyText = ShellUiFactory.CreateText(page.rectTransform, "GuideBody", string.Empty, 19,
                ShellUiFactory.Ink, TextAnchor.UpperLeft);
            _guideBodyText.lineSpacing = 1.28f;
            SetTopLeft(page.rectTransform, _guideBodyText.rectTransform, 24f, 56f, 708f, 218f);

            var closeBtn = ShellUiFactory.CreateButton(_guideModal, "CloseGuideButton", "领悟合卷",
                CloseModals, ShellUiFactory.Cinnabar, ShellUiFactory.PaperLight, 22);
            SetTopLeft(_guideModal, closeBtn.GetComponent<RectTransform>(), 290f, 434f, 260f, 54f);

            _guideModal.gameObject.SetActive(false);
        }

        private void OpenSettingsModal()
        {
            _guideModal.gameObject.SetActive(false);
            _resetConfirmRow.SetActive(false);
            _resetAskButton.SetActive(true);
            SyncSettingsControls();
            _modalDim.SetActive(true);
            _settingsModal.gameObject.SetActive(true);
        }

        private void OpenGuideModal()
        {
            _settingsModal.gameObject.SetActive(false);
            SwitchGuideTab(0);
            _modalDim.SetActive(true);
            _guideModal.gameObject.SetActive(true);
        }

        private void CloseModals()
        {
            if (_settingsModal != null) _settingsModal.gameObject.SetActive(false);
            if (_guideModal != null) _guideModal.gameObject.SetActive(false);
            if (_modalDim != null) _modalDim.SetActive(false);
        }

        private void SyncSettingsControls()
        {
            var sPct = Mathf.RoundToInt(ExperienceSettings.SoundVolume * 100f);
            var aPct = Mathf.RoundToInt(ExperienceSettings.AmbienceVolume * 100f);
            if (_soundLabel != null) _soundLabel.text = $"战斗音效    {sPct}%";
            if (_ambienceLabel != null) _ambienceLabel.text = $"山间环境声    {aPct}%";
            if (_motionLabel != null)
            {
                _motionLabel.text = ExperienceSettings.ReducedMotion ? "精简装饰动效：开" : "精简装饰动效：关";
            }

            _suppressSliders = true;
            if (_soundSlider != null) _soundSlider.value = ExperienceSettings.SoundVolume;
            if (_ambienceSlider != null) _ambienceSlider.value = ExperienceSettings.AmbienceVolume;
            _suppressSliders = false;
        }

        private void SwitchGuideTab(int idx)
        {
            var tab = Mathf.Clamp(idx, 0, 2);
            for (var i = 0; i < 3; i++)
            {
                if (_guideTabBgs[i] != null)
                {
                    _guideTabBgs[i].color = i == tab ? ShellUiFactory.BrightCinnabar : ShellUiFactory.DeepTeal;
                }
            }

            if (tab == 0)
            {
                _guideHeadingText.text = "【百工四塔克制与肆阶甲/乙双宗转职】";
                _guideBodyText.text =
                    "· 机弩台（速射防空）：应对飞行「墨鸦」与疾行「山獐、疾猿」的核心防线。\n" +
                    "· 燧火台（爆燃清群）：抛射赤焰火球重创密集陆行妖潮，与社兵聚敌配合最佳。\n" +
                    "· 司灵台（贯甲克重）：100%无视护甲且可对空，专破高甲「甲魈」与终章首领。\n" +
                    "· 社兵营（驻守拦路）：三名甲士封锁咽喉，轻触「调集结点」可迁驻双路交汇处。\n" +
                    "· 叁阶圆满后可择甲/乙分宗晋升肆阶（如破云神臂楼、太虚破妄坛），习得独立绝技！";
            }
            else if (tab == 1)
            {
                _guideHeadingText.text = "【正名双神通、击鼓催阵与山川可交互古迹】";
                _guideBodyText.text =
                    "· 朱批天火：全图无视距离落印，空地通杀并施加「碎甲」，令全军箭矢打出满伤！\n" +
                    "· 山社义勇：轻触山道急召双人持矛乡勇拦路，灵活补防突袭疾猿或牵制重敌。\n" +
                    "· 击鼓催阵：波次出怪完毕后轻触路径鼓印提前引波，立获额外灵材军资。\n" +
                    "· 山川古迹：七关皆设专属古迹（古钟震晕、烽燧永续扩程、迷榖落金、古碑周期碎甲），轻触即可助战。";
            }
            else
            {
                _guideHeadingText.text = "【南山七驿、三阶挑战模式与终章首领·讹火九尾】";
                _guideBodyText.text =
                    "· 卷印天赋阁与正名录：通关七驿最高可获 21★ 星章，足以点满全部六脉卷印天赋！\n" +
                    "· 铁血试炼 & 孤印绝境：正卷≥1★后开启！仅1点气数（零漏怪），分别挑战+15%强敌与限升叁阶绝境，全章共设 14 枚试炼印章。\n" +
                    "· 讹火九尾（第七关《九尾归丘》终章首领）：一阶施放「浊墨狐火障」治疗群兽并灼烧社兵；半血觉醒「九尾怒焰」加速并召双路墨鸦，破甲与防空缺一不可！";
            }
        }

        private static Slider CreateSlider(RectTransform parent, string name, float topY, Action<float> onChanged)
        {
            var sliderRect = ShellUiFactory.CreateRect(parent, name);
            SetTopLeft(parent, sliderRect, 50f, topY, 480f, 24f);

            var track = ShellUiFactory.CreateImage(sliderRect, "Background", ShellUiFactory.WhiteSprite, ShellUiFactory.PaperShadow);
            track.rectTransform.anchorMin = new Vector2(0f, 0.32f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.68f);
            track.rectTransform.offsetMin = Vector2.zero;
            track.rectTransform.offsetMax = Vector2.zero;

            var fillArea = ShellUiFactory.CreateRect(sliderRect, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.32f);
            fillArea.anchorMax = new Vector2(1f, 0.68f);
            fillArea.offsetMin = Vector2.zero;
            fillArea.offsetMax = Vector2.zero;

            var fill = ShellUiFactory.CreateImage(fillArea, "Fill", ShellUiFactory.WhiteSprite, ShellUiFactory.JadeTeal);
            ShellUiFactory.Stretch(fill.rectTransform);

            var handleArea = ShellUiFactory.CreateRect(sliderRect, "Handle Slide Area");
            ShellUiFactory.Stretch(handleArea);
            var handle = ShellUiFactory.CreateImage(handleArea, "Handle", ShellUiFactory.CircleSprite, ShellUiFactory.BrightCinnabar);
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
            if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }

        private static void SetTopLeft(RectTransform unusedParent, RectTransform rect, float x, float topY, float w, float h)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -topY);
            rect.sizeDelta = new Vector2(w, h);
        }

        private void RefreshPaintingCover()
        {
            if (_paintingRect == null)
            {
                return;
            }

            var w = Mathf.Max(1f, Screen.width);
            var h = Mathf.Max(1f, Screen.height);
            var aspect = w / h;
            if (Mathf.Abs(aspect - _appliedAspect) < 0.001f)
            {
                return;
            }

            _appliedAspect = aspect;
            if (aspect >= PaintingAspect)
            {
                var halfY = (aspect / PaintingAspect) * 0.5f;
                _paintingRect.anchorMin = new Vector2(0f, 0.5f - halfY);
                _paintingRect.anchorMax = new Vector2(1f, 0.5f + halfY);
            }
            else
            {
                var halfX = (PaintingAspect / aspect) * 0.5f;
                _paintingRect.anchorMin = new Vector2(0.5f - halfX, 0f);
                _paintingRect.anchorMax = new Vector2(0.5f + halfX, 1f);
            }

            _paintingRect.offsetMin = Vector2.zero;
            _paintingRect.offsetMax = Vector2.zero;
        }
    }
}
