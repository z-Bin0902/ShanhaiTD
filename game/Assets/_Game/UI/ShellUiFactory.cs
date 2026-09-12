using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// Runtime factory for the P0 shell UI (main menu and campaign map). The whole shell
    /// is built in code so the diagnostic Boot scene and its strict validation contract
    /// stay untouched. The project runs Input System Only, so the shell uses a single
    /// InputSystemUIInputModule instead of the legacy StandaloneInputModule.
    /// </summary>
    public static class ShellUiFactory
    {
        public static readonly Color DeepTeal = Hex(0x0B3A3B);
        public static readonly Color Ink = Hex(0x17282A);
        public static readonly Color Paper = Hex(0xE7D6B0);
        public static readonly Color PaperShadow = Hex(0xC7B98F);
        public static readonly Color Cinnabar = Hex(0xB5402F);
        public static readonly Color Gold = Hex(0xC9A85D);
        public static readonly Color MutedInk = Hex(0x667170);
        public static readonly Color LockedInk = new Color(0.44f, 0.48f, 0.47f, 1f);

        private static Font _sharedFont;
        private static Sprite _whiteSprite;
        private static Sprite _circleSprite;
        private static Sprite _ringSprite;

        public static Font SharedFont
        {
            get
            {
                if (_sharedFont == null)
                {
                    try
                    {
                        _sharedFont = Font.CreateDynamicFontFromOSFont(new[]
                        {
                            "Noto Sans CJK SC", "Noto Sans CJK", "Noto Sans SC", "Droid Sans Fallback",
                            "sans-serif", "Microsoft YaHei UI", "Arial Unicode MS", "Arial"
                        }, 32);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning($"[Shell] Chinese system font fallback unavailable: {exception.Message}");
                    }
                }

                return _sharedFont;
            }
        }

        public static Sprite WhiteSprite => _whiteSprite ??= CreateSolidSprite("Shell White", Color.white);

        public static Sprite CircleSprite => _circleSprite ??= CreateCircleSprite();

        /// <summary>Annulus (donut) used as a glowing seam around a cut-out map piece.</summary>
        public static Sprite RingSprite => _ringSprite ??= CreateRingSprite();

        /// <summary>Creates the overlay canvas that hosts the main menu and campaign map.</summary>
        public static RectTransform CreateShellCanvas(string rootName)
        {
            var canvasObject = new GameObject(
                rootName,
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            return canvasObject.GetComponent<RectTransform>();
        }

        /// <summary>Ensures exactly one EventSystem driven by the Input System package.</summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemObject.transform.SetParent(null);
        }

        public static RectTransform CreateRect(RectTransform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Centers a rect inside its parent using reference-resolution pixels.</summary>
        public static void Place(RectTransform rect, Vector2 center, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = center;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static Image CreateImage(RectTransform parent, string name, Sprite sprite, Color color)
        {
            var rect = CreateRect(parent, name);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Text CreateText(
            RectTransform parent,
            string name,
            string content,
            int size,
            Color color,
            TextAnchor alignment,
            FontStyle fontStyle = FontStyle.Normal)
        {
            var rect = CreateRect(parent, name);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = SharedFont;
            text.fontSize = Mathf.Max(12, size);
            text.fontStyle = fontStyle;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        public static Button CreateButton(
            RectTransform parent,
            string name,
            string labelText,
            Action onClick,
            Color background,
            Color textColor,
            int fontSize = 22)
        {
            var rect = CreateRect(parent, name);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = WhiteSprite;
            image.type = Image.Type.Simple;
            image.color = background;
            image.raycastTarget = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }

            var labelRect = CreateRect(rect, "Label");
            Stretch(labelRect);
            var label = labelRect.gameObject.AddComponent<Text>();
            label.font = SharedFont;
            label.fontSize = Mathf.Max(12, fontSize);
            label.fontStyle = FontStyle.Bold;
            label.color = textColor;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.text = labelText;
            return button;
        }

        /// <summary>Restricts a rect to the device safe area using normalized anchors.</summary>
        public static void FitToSafeArea(RectTransform rect)
        {
            var safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f)
            {
                safe = new Rect(0f, 0f, Screen.width, Screen.height);
            }

            rect.anchorMin = new Vector2(safe.x / Screen.width, safe.y / Screen.height);
            rect.anchorMax = new Vector2(
                (safe.x + safe.width) / Screen.width,
                (safe.y + safe.height) / Screen.height);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Sprite CreateSolidSprite(string spriteName, Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = spriteName,
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixel(0, 0, color);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateCircleSprite()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Shell Circle",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var radius = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius));
                    var alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius + 0.5f - distance) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateRingSprite()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Shell Ring",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var radius = (size - 1) * 0.5f;
            var inner = radius * 0.62f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var distance = Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius));
                    var alpha = 0f;
                    if (distance <= radius + 0.5f && distance >= inner - 0.5f)
                    {
                        var outer = Mathf.Clamp01(radius + 0.5f - distance) * 2f;
                        var edge = Mathf.Clamp01(distance - (inner - 0.5f)) * 2f;
                        alpha = Mathf.Min(outer, edge);
                    }

                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Color Hex(uint rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f, 1f);
        }
    }
}
