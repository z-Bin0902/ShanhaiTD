using System.Text.RegularExpressions;
using NUnit.Framework;
using ShanhaiTD.Content;
using ShanhaiTD.Content.Authoring;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShanhaiTD.Tests.EditMode
{
    /// <summary>
    /// Guards the "assets are the only runtime source" rule: the catalog must not quietly
    /// fall back to the code-authored levels, and the baked chapter must be the one the
    /// campaign reads.
    /// </summary>
    public sealed class LevelCatalogTests
    {
        [Test]
        public void UnknownLevel_IsRejectedInsteadOfFallingBackToCode()
        {
            LogAssert.Expect(LogType.Error, new Regex("Missing level asset"));

            var loaded = LevelCatalog.TryCreateLevel(new ContentId("level.south-01.not-baked"), out var level);

            Assert.That(loaded, Is.False);
            Assert.That(level, Is.Null);
        }

        [Test]
        public void BakedLevel_LoadsFromAsset()
        {
            var loaded = LevelCatalog.TryCreateLevel(new ContentId("level.south-01.juanjiao-yi"), out var level);

            Assert.That(loaded, Is.True);
            Assert.That(level.Id.Value, Is.EqualTo("level.south-01.juanjiao-yi"));
            Assert.That(level.Waves.Count, Is.EqualTo(10));
        }

        [Test]
        public void BakedChapter_LoadsFromAsset()
        {
            var loaded = LevelCatalog.TryCreateDefaultChapter(out var chapter);

            Assert.That(loaded, Is.True);
            Assert.That(chapter.ChapterId.Value, Is.EqualTo(LevelCatalog.DefaultChapterId));
            Assert.That(chapter.Nodes.Count, Is.EqualTo(7));
            Assert.That(LevelCatalog.GetLevelTitle(new ContentId("level.south-01.zhaoyao-caopo")),
                Is.EqualTo("第2关 · 招摇草坡"));
        }
    }
}
