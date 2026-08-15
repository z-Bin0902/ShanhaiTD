using System;
using NUnit.Framework;
using ShanhaiTD.Content;
using ShanhaiTD.Meta;

namespace ShanhaiTD.Tests.EditMode
{
    public sealed class MetaProgressTests
    {
        private static readonly ContentId FirstId = new ContentId("level.south-01.juanjiao-yi");
        private static readonly ContentId SecondId = new ContentId("level.south-01.zhaoyao-caopo");

        [Test]
        public void StarRating_DefeatAlwaysEarnsNoStars()
        {
            Assert.That(StarRating.Calculate(false, 20), Is.Zero);
            Assert.That(StarRating.Calculate(false, 12), Is.Zero);
            Assert.That(StarRating.Calculate(false, 0), Is.Zero);
        }

        [Test]
        public void StarRating_VictoryHonorsFortitudeThresholds()
        {
            Assert.That(StarRating.Calculate(true, 0), Is.EqualTo(1));
            Assert.That(StarRating.Calculate(true, 11), Is.EqualTo(1));
            Assert.That(StarRating.Calculate(true, 12), Is.EqualTo(2));
            Assert.That(StarRating.Calculate(true, 17), Is.EqualTo(2));
            Assert.That(StarRating.Calculate(true, 18), Is.EqualTo(3));
            Assert.That(StarRating.Calculate(true, 20), Is.EqualTo(3));
        }

        [Test]
        public void Progress_InitiallyHasNothingUnlocked()
        {
            // A fresh progress is empty; the shell (which knows the chapter) grants the
            // first node on startup. This keeps CampaignProgress free of content knowledge.
            var progress = new CampaignProgress();
            var chapter = PrototypeContent.CreateSouthChapterCatalog();

            for (var index = 0; index < chapter.Nodes.Count; index++)
            {
                Assert.That(progress.IsUnlocked(chapter.Nodes[index].LevelId), Is.False);
                Assert.That(progress.GetBestStars(chapter.Nodes[index].LevelId), Is.Zero);
            }
        }

        [Test]
        public void Progress_VictoryUnlocksTheNextNodeAndKeepsBestStars()
        {
            var progress = new CampaignProgress();
            var chapter = PrototypeContent.CreateSouthChapterCatalog();

            progress.RecordResult(FirstId, victory: true, stars: 2, chapter);

            Assert.That(progress.IsUnlocked(FirstId), Is.True);
            Assert.That(progress.IsUnlocked(SecondId), Is.True, "Victory must unlock the next node.");
            Assert.That(progress.GetBestStars(FirstId), Is.EqualTo(2));

            progress.RecordResult(FirstId, victory: true, stars: 1, chapter);
            Assert.That(progress.GetBestStars(FirstId), Is.EqualTo(2), "A worse rating must not lower the best rating.");

            progress.RecordResult(FirstId, victory: true, stars: 3, chapter);
            Assert.That(progress.GetBestStars(FirstId), Is.EqualTo(3));
        }

        [Test]
        public void Progress_DefeatNeverUnlocksOrDowngrades()
        {
            var progress = new CampaignProgress();
            var chapter = PrototypeContent.CreateSouthChapterCatalog();

            progress.RecordResult(FirstId, victory: true, stars: 1, chapter);
            progress.RecordResult(FirstId, victory: false, stars: 0, chapter);

            Assert.That(progress.IsUnlocked(FirstId), Is.True, "A defeat must not lock a previously cleared level.");
            Assert.That(progress.GetBestStars(FirstId), Is.EqualTo(1), "A defeat must not erase the best rating.");
        }

        [Test]
        public void Progress_RecordsForTheLastNodeUnlocksNothingNew()
        {
            var progress = new CampaignProgress();
            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            var last = chapter.Nodes[chapter.Nodes.Count - 1].LevelId;

            Assert.DoesNotThrow(() => progress.RecordResult(last, victory: true, stars: 3, chapter));
            Assert.That(progress.GetBestStars(last), Is.EqualTo(3));
        }

        [Test]
        public void Progress_RejectsInvalidInputs()
        {
            var progress = new CampaignProgress();
            var chapter = PrototypeContent.CreateSouthChapterCatalog();

            Assert.Throws<ArgumentException>(() => progress.RecordResult(ContentId.None, true, 1, chapter));
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.RecordResult(FirstId, true, 4, chapter));
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.RecordResult(FirstId, true, -1, chapter));
        }
    }
}
