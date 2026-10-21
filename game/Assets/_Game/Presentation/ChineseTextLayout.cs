using System.Text;

namespace ShanhaiTD.Presentation
{
    /// <summary>
    /// Layout helpers for Chinese prose drawn with IMGUI or legacy uGUI Text.
    /// Both text systems measure bold CJK glyphs narrower than they render, and uGUI also
    /// breaks a line before a trailing punctuation mark; wrapping here keeps the card
    /// layout exact on wide (20:9) screens.
    /// </summary>
    public static class ChineseTextLayout
    {
        private const string ClosingPunctuation = "，。、；：！？）》」』…";

        /// <summary>
        /// Breaks prose into lines of at most <paramref name="maxCharsPerLine"/> characters,
        /// preferring a break immediately after punctuation and never starting a line with it.
        /// Existing newlines are preserved.
        /// </summary>
        public static string WrapLines(string text, int maxCharsPerLine)
        {
            if (string.IsNullOrEmpty(text) || maxCharsPerLine < 2)
            {
                return text ?? string.Empty;
            }

            var builder = new StringBuilder(text.Length + (text.Length / maxCharsPerLine) + 2);
            var lineStart = 0;
            var index = 0;
            while (index < text.Length)
            {
                if (text[index] == '\n')
                {
                    builder.Append(text, lineStart, index - lineStart);
                    builder.Append('\n');
                    index++;
                    lineStart = index;
                    continue;
                }

                if (index - lineStart >= maxCharsPerLine)
                {
                    var breakAt = index;
                    for (var probe = index - 1; probe > lineStart && probe > index - 6; probe--)
                    {
                        if (ClosingPunctuation.IndexOf(text[probe]) >= 0)
                        {
                            breakAt = probe + 1;
                            break;
                        }
                    }

                    builder.Append(text, lineStart, breakAt - lineStart);
                    builder.Append('\n');
                    lineStart = breakAt;
                    continue;
                }

                index++;
            }

            builder.Append(text, lineStart, text.Length - lineStart);
            return builder.ToString();
        }

        /// <summary>Characters per line for a given pixel width and font size.</summary>
        public static int CharsPerLine(float width, int fontSize)
        {
            if (width <= 1f || fontSize <= 0)
            {
                return 0;
            }

            // 1.03 keeps a little slack for bold/kerning variance between dynamic fonts.
            return UnityEngine.Mathf.Max(2, UnityEngine.Mathf.FloorToInt(width / (fontSize * 1.03f)));
        }
    }
}
