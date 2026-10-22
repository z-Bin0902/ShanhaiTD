using System.Linq;
using NUnit.Framework;
using ShanhaiTD.Presentation;

namespace ShanhaiTD.Tests.EditMode
{
    /// <summary>
    /// The 20:9 story-card bug was a text measurement problem, so the wrap helper gets its
    /// own tests: fixed width, punctuation never starts a line, existing breaks survive.
    /// </summary>
    public sealed class ChineseTextLayoutTests
    {
        [Test]
        public void WrapLines_BreaksAtBudget_AndNeverStartsWithPunctuation()
        {
            const string text = "卷上此处一片空白，驿道旁却炊烟未绝。先守住残卷，再查明是谁抹去了村名。";

            var wrapped = ChineseTextLayout.WrapLines(text, 22);
            var lines = wrapped.Split('\n');

            Assert.That(lines.Length, Is.GreaterThan(1));
            foreach (var line in lines)
            {
                Assert.That(line, Is.Not.Empty);
                Assert.That("，。、；：！？）》」』…".IndexOf(line[0]), Is.LessThan(0),
                    $"line must not start with punctuation: '{line}'");
            }

            Assert.That(string.Concat(lines), Is.EqualTo(text), "wrapping must not drop characters");
            Assert.That(lines.Take(2).All(l => l.Length <= 22), Is.True, "each line must fit the budget");
        }

        [Test]
        public void WrapLines_PreservesExistingNewlines()
        {
            var wrapped = ChineseTextLayout.WrapLines("第一行\n第二行", 20);

            Assert.That(wrapped, Is.EqualTo("第一行\n第二行"));
        }

        [Test]
        public void WrapLines_LeavesShortTextUntouched()
        {
            Assert.That(ChineseTextLayout.WrapLines("山门", 20), Is.EqualTo("山门"));
        }

        [Test]
        public void CharsPerLine_UsesWidthAndFontSize()
        {
            Assert.That(ChineseTextLayout.CharsPerLine(600f, 26), Is.EqualTo(22));
            Assert.That(ChineseTextLayout.CharsPerLine(0f, 26), Is.EqualTo(0));
            Assert.That(ChineseTextLayout.CharsPerLine(600f, 0), Is.EqualTo(0));
        }
    }
}
