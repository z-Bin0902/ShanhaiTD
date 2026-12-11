using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// Runtime factory for the shell and battle UI in unified Song-dynasty Qinglv-Shanshui
    /// (mineral blue-green scroll painting) style. Built in code so the diagnostic Boot
    /// scene and its strict validation contract stay untouched.
    /// </summary>
    public static class ShellUiFactory
    {
        public static readonly Color NightInk = Hex(0x071B1C);
        public static readonly Color DeepTeal = Hex(0x0B3A3B);
        public static readonly Color JadeTeal = Hex(0x165150);
        public static readonly Color Ink = Hex(0x17282A);
        public static readonly Color Paper = Hex(0xE7D6B0);
        public static readonly Color PaperLight = Hex(0xF3E7CA);
        public static readonly Color PaperShadow = Hex(0xC7B98F);
        public static readonly Color Cinnabar = Hex(0xB5402F);
        public static readonly Color BrightCinnabar = Hex(0xD94B35);
        public static readonly Color Gold = Hex(0xC9A85D);
        public static readonly Color BrightGold = Hex(0xF2C65E);
        public static readonly Color BronzeGold = Hex(0x8C6E37);
        public static readonly Color MutedInk = Hex(0x667170);
        public static readonly Color LockedInk = new Color(0.44f, 0.48f, 0.47f, 1f);

        private static Font _sharedFont;
        private static Sprite _whiteSprite;
        private static Sprite _circleSprite;
        private static Sprite _ringSprite;
        private static Sprite _doubleRingSprite;
        private static Sprite _medallionDiscSprite;
        private static Sprite _softGlowSprite;
        private static Sprite _sealFrameSprite;
        private static Sprite _scrollPlaqueSprite;

        public static Font SharedFont => _sharedFont = ShanhaiTD.Presentation.ChineseGameFont.Shared;

        public static Sprite WhiteSprite => _whiteSprite ??= CreateSolidSprite("Shell White", Color.white);

        public static Sprite CircleSprite => _circleSprite ??= CreateCircleSprite();

        /// <summary>Annulus (donut) used as a glowing seam around a map marker or ground ring.</summary>
        public static Sprite RingSprite => _ringSprite ??= CreateRingSprite();

        /// <summary>Concentric imperial double ring (thick outer rim + fine inner hairline) for stage medallions.</summary>
        public static Sprite DoubleRingSprite => _doubleRingSprite ??= CreateDoubleRingSprite();

        /// <summary>Shaded circular medallion disc with subtle beveled rim highlight.</summary>
        public static Sprite MedallionDiscSprite => _medallionDiscSprite ??= CreateMedallionDiscSprite();

        /// <summary>Smooth radial aura glow behind active campaign landmarks and primary seals.</summary>
        public static Sprite SoftGlowSprite => _softGlowSprite ??= CreateSoftGlowSprite();

        /// <summary>9-sliced traditional square carved stone-seal frame.</summary>
        public static Sprite SealFrameSprite => _sealFrameSprite ??= CreateSealFrameSprite();

        /// <summary>9-sliced classical scroll plaque with double border and notched corners.</summary>
        public static Sprite ScrollPlaqueSprite => _scrollPlaqueSprite ??= CreateScrollPlaqueSprite();

        /// <summary>Creates the overlay canvas that hosts the menus, battlefield view, HUD and result screen.</summary>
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

        /// <summary>Ensures exactly one EventSystem driven by the Input System package with mobile-friendly tap slop.</summary>
        public static void EnsureEventSystem()
        {
            var current = EventSystem.current;
            if (current == null)
            {
                var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystemObject.transform.SetParent(null);
                current = eventSystemObject.GetComponent<EventSystem>();
            }

            if (current != null)
            {
                var dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
                current.pixelDragThreshold = Mathf.Clamp(Mathf.RoundToInt(dpi * 0.11f), 14, 64);
            }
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
            image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// Adds classical L-shaped gold-filigree corner brackets and an optional inner hairline rule
        /// inside a scroll card or HUD plaque. All decorative pieces disable raycastTarget.
        /// </summary>
        public static void AddCornerOrnaments(
            RectTransform panel,
            Color color,
            float inset = 12f,
            float armLength = 26f,
            float thickness = 2.5f)
        {
            BuildCorner(panel, "CornerTL", new Vector2(0f, 1f), new Vector2(inset, -inset), new Vector2(1f, -1f), color, armLength, thickness);
            BuildCorner(panel, "CornerTR", new Vector2(1f, 1f), new Vector2(-inset, -inset), new Vector2(-1f, -1f), color, armLength, thickness);
            BuildCorner(panel, "CornerBL", new Vector2(0f, 0f), new Vector2(inset, inset), new Vector2(1f, 1f), color, armLength, thickness);
            BuildCorner(panel, "CornerBR", new Vector2(1f, 0f), new Vector2(-inset, inset), new Vector2(-1f, 1f), color, armLength, thickness);
        }

        private static void BuildCorner(
            RectTransform parent,
            string name,
            Vector2 anchor,
            Vector2 pos,
            Vector2 dir,
            Color color,
            float arm,
            float thick)
        {
            var h = CreateImage(parent, name + "_H", WhiteSprite, color);
            h.rectTransform.anchorMin = anchor;
            h.rectTransform.anchorMax = anchor;
            h.rectTransform.pivot = new Vector2(dir.x > 0f ? 0f : 1f, dir.y > 0f ? 0f : 1f);
            h.rectTransform.anchoredPosition = pos;
            h.rectTransform.sizeDelta = new Vector2(arm, thick);

            var v = CreateImage(parent, name + "_V", WhiteSprite, color);
            v.rectTransform.anchorMin = anchor;
            v.rectTransform.anchorMax = anchor;
            v.rectTransform.pivot = new Vector2(dir.x > 0f ? 0f : 1f, dir.y > 0f ? 0f : 1f);
            v.rectTransform.anchoredPosition = pos;
            v.rectTransform.sizeDelta = new Vector2(thick, arm);
        }

        /// <summary>Adds a subtle inner gold trim frame around a button or plaque.</summary>
        public static void AddInnerFrame(RectTransform parent, Color frameColor, float inset = 5f, float thickness = 1.5f)
        {
            var top = CreateImage(parent, "FrameTop", WhiteSprite, frameColor);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.offsetMin = new Vector2(inset, -inset - thickness);
            top.rectTransform.offsetMax = new Vector2(-inset, -inset);

            var bottom = CreateImage(parent, "FrameBottom", WhiteSprite, frameColor);
            bottom.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottom.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottom.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottom.rectTransform.offsetMin = new Vector2(inset, inset);
            bottom.rectTransform.offsetMax = new Vector2(-inset, inset + thickness);

            var left = CreateImage(parent, "FrameLeft", WhiteSprite, frameColor);
            left.rectTransform.anchorMin = new Vector2(0f, 0f);
            left.rectTransform.anchorMax = new Vector2(0f, 1f);
            left.rectTransform.pivot = new Vector2(0f, 0.5f);
            left.rectTransform.offsetMin = new Vector2(inset, inset);
            left.rectTransform.offsetMax = new Vector2(inset + thickness, -inset);

            var right = CreateImage(parent, "FrameRight", WhiteSprite, frameColor);
            right.rectTransform.anchorMin = new Vector2(1f, 0f);
            right.rectTransform.anchorMax = new Vector2(1f, 1f);
            right.rectTransform.pivot = new Vector2(1f, 0.5f);
            right.rectTransform.offsetMin = new Vector2(-inset - thickness, inset);
            right.rectTransform.offsetMax = new Vector2(-inset, -inset);
        }

        public static string FormatChineseOrder(int order)
        {
            return order switch
            {
                1 => "壹",
                2 => "贰",
                3 => "叁",
                4 => "肆",
                5 => "伍",
                6 => "陆",
                7 => "柒",
                8 => "捌",
                9 => "玖",
                10 => "拾",
                _ => order.ToString()
            };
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
            rect.gameObject.AddComponent<UiTactileSpring>();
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

        public static UiTactileSpring AttachTactileSpring(Component target)
        {
            if (target == null) return null;
            var existing = target.GetComponent<UiTactileSpring>();
            return existing != null ? existing : target.gameObject.AddComponent<UiTactileSpring>();
        }

        public static UiModalPopIn AttachModalPopIn(
            Component target,
            float initialScale = 0.86f,
            float duration = 0.20f,
            bool horizontalUnfurlOnly = false)
        {
            if (target == null) return null;
            var pop = target.GetComponent<UiModalPopIn>();
            if (pop == null)
            {
                pop = target.gameObject.AddComponent<UiModalPopIn>();
            }

            pop.InitialScale = initialScale;
            pop.Duration = duration;
            pop.HorizontalUnfurlOnly = horizontalUnfurlOnly;
            return pop;
        }

        /// <summary>Restricts a rect to the device safe area using normalized anchors.</summary>
        public static void FitToSafeArea(RectTransform rect)
        {
            var width = Mathf.Max(1f, Screen.width);
            var height = Mathf.Max(1f, Screen.height);
            var safe = Screen.safeArea;
            if (safe.width <= 0f || safe.height <= 0f)
            {
                safe = new Rect(0f, 0f, width, height);
            }

            rect.anchorMin = new Vector2(
                Mathf.Clamp01(safe.x / width),
                Mathf.Clamp01(safe.y / height));
            rect.anchorMax = new Vector2(
                Mathf.Clamp01((safe.x + safe.width) / width),
                Mathf.Clamp01((safe.y + safe.height) / height));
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

        private static Sprite CreateDoubleRingSprite()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Shell Double Ring",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var outerR1 = center * 0.98f;
            var outerR0 = center * 0.85f;
            var innerR1 = center * 0.77f;
            var innerR0 = center * 0.72f;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    var aOuter = BandAlpha(d, outerR0, outerR1);
                    var aInner = BandAlpha(d, innerR0, innerR1) * 0.82f;
                    var alpha = Mathf.Clamp01(Mathf.Max(aOuter, aInner));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateMedallionDiscSprite()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Shell Medallion Disc",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var radius = center * 0.96f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    var alpha = Mathf.Clamp01(radius + 0.5f - d);
                    var t = Mathf.Clamp01(d / radius);
                    // Subtle top-lit radial sheen
                    var topBias = Mathf.Clamp01((y - center) / radius) * 0.12f;
                    var shade = Mathf.Clamp01(0.84f + (1f - t) * 0.16f + topBias);
                    var b = (byte)Mathf.RoundToInt(shade * 255f);
                    pixels[y * size + x] = new Color32(b, b, b, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateSoftGlowSprite()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Shell Soft Glow",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var t = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center);
                    var falloff = Mathf.Pow(1f - t, 2.2f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(falloff * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateSealFrameSprite()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Shell Seal Frame",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    var alpha = 1f;
                    var shade = 0.94f;
                    if (edge < 2)
                    {
                        alpha = edge == 0 ? 0.35f : 0.92f;
                    }
                    else if (edge >= 6 && edge <= 8)
                    {
                        // Inner carved relief groove
                        shade = 1f;
                        alpha = 0.72f;
                    }

                    var b = (byte)Mathf.RoundToInt(shade * 255f);
                    pixels[y * size + x] = new Color32(b, b, b, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(14f, 14f, 14f, 14f));
        }

        private static Sprite CreateScrollPlaqueSprite()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Shell Scroll Plaque",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Min(x, size - 1 - x);
                    var dy = Mathf.Min(y, size - 1 - y);
                    var corner = dx + dy;
                    if (corner < 10)
                    {
                        var ca = Mathf.Clamp01((corner - 8.5f) * 0.8f);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(ca * 255f));
                        continue;
                    }

                    var edge = Mathf.Min(dx, dy);
                    var shade = 0.96f;
                    if (edge <= 2 || corner <= 12)
                    {
                        shade = 1f;
                    }
                    else if (edge == 6)
                    {
                        shade = 0.86f;
                    }

                    var b = (byte)Mathf.RoundToInt(shade * 255f);
                    pixels[y * size + x] = new Color32(b, b, b, 255);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(20f, 20f, 20f, 20f));
        }

        private static float BandAlpha(float distance, float inner, float outer)
        {
            if (distance < inner - 1f || distance > outer + 1f)
            {
                return 0f;
            }

            var inRamp = Mathf.Clamp01(distance - (inner - 0.75f));
            var outRamp = Mathf.Clamp01((outer + 0.75f) - distance);
            return Mathf.Min(inRamp, outRamp);
        }

        private static Color Hex(uint rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f, 1f);
        }
    }
}
