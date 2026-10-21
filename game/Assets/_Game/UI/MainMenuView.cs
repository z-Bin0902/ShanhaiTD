using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// First screen after boot. It only raises a start request; the AppFlowController
    /// decides where that request leads. uGUI is used here so the greybox battle IMGUI
    /// stays the only IMGUI surface in the project.
    /// </summary>
    public sealed class MainMenuView : MonoBehaviour
    {
        public event Action StartGameRequested;

        private RectTransform _root;
        private Text _scrollCount;

        public void Build(RectTransform parent)
        {
            _root = ShellUiFactory.CreateRect(parent, "MainMenu");
            ShellUiFactory.FitToSafeArea(_root);

            var backdrop = ShellUiFactory.CreateImage(_root, "Backdrop", ShellUiFactory.WhiteSprite, ShellUiFactory.Paper);
            ShellUiFactory.Stretch(backdrop.rectTransform);

            DrawDecorativeRules();
            DrawTitle();
            DrawStartButton();
            DrawFooter();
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
                _root.gameObject.SetActive(true);
            }
        }

        public void Hide()
        {
            if (_root != null)
            {
                _root.gameObject.SetActive(false);
            }
        }

        private void DrawDecorativeRules()
        {
            var top = ShellUiFactory.CreateImage(_root, "TopRule", ShellUiFactory.WhiteSprite, ShellUiFactory.Cinnabar);
            ShellUiFactory.Place(top.rectTransform, new Vector2(0f, 380f), new Vector2(960f, 4f));

            var bottom = ShellUiFactory.CreateImage(_root, "BottomRule", ShellUiFactory.WhiteSprite, ShellUiFactory.Gold);
            ShellUiFactory.Place(bottom.rectTransform, new Vector2(0f, -408f), new Vector2(960f, 4f));
        }

        private void DrawTitle()
        {
            var title = ShellUiFactory.CreateText(
                _root, "Title", "山海·正名", 96, ShellUiFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Place(title.rectTransform, new Vector2(0f, 216f), new Vector2(1100f, 140f));

            var subtitle = ShellUiFactory.CreateText(
                _root, "Subtitle", "五 藏 卷", 42, ShellUiFactory.Cinnabar, TextAnchor.MiddleCenter, FontStyle.Bold);
            ShellUiFactory.Place(subtitle.rectTransform, new Vector2(0f, 108f), new Vector2(700f, 60f));

            var motto = ShellUiFactory.CreateText(
                _root, "Motto", "以名正山，以卷守序", 24, ShellUiFactory.MutedInk, TextAnchor.MiddleCenter);
            ShellUiFactory.Place(motto.rectTransform, new Vector2(0f, 34f), new Vector2(700f, 40f));
        }

        private void DrawStartButton()
        {
            var start = ShellUiFactory.CreateButton(
                _root, "StartButton", "开始游戏", () => StartGameRequested?.Invoke(),
                ShellUiFactory.Cinnabar, ShellUiFactory.Paper, 34);
            ShellUiFactory.Place(start.transform as RectTransform, new Vector2(0f, -96f), new Vector2(360f, 96f));

            var note = ShellUiFactory.CreateText(
                _root, "SettingsNote", "设置将在后续开放", 20, ShellUiFactory.MutedInk, TextAnchor.MiddleCenter);
            ShellUiFactory.Place(note.rectTransform, new Vector2(0f, -222f), new Vector2(520f, 36f));
        }

        private void DrawFooter()
        {
            var version = ShellUiFactory.CreateText(
                _root, "Version", $"v{Application.version}", 18, ShellUiFactory.MutedInk, TextAnchor.MiddleLeft);
            ShellUiFactory.Place(version.rectTransform, new Vector2(-760f, -452f), new Vector2(320f, 30f));

            _scrollCount = ShellUiFactory.CreateText(
                _root, "ScrollCount", "卷印  0", 18, ShellUiFactory.MutedInk, TextAnchor.MiddleRight);
            ShellUiFactory.Place(_scrollCount.rectTransform, new Vector2(760f, -452f), new Vector2(320f, 30f));
        }
    }
}
