using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ShanhaiTD.Content;

namespace ShanhaiTD.Tests.EditMode
{
    /// <summary>
    /// Guards the cross-field content rules that the immutable constructors cannot see:
    /// spawns pointing at a missing path, duplicated build sites or wave names, and
    /// duplicate level ids across a catalogue.
    /// </summary>
    public sealed class ContentValidatorTests
    {
        [Test]
        public void AuthoredLevels_PassValidation()
        {
            var errors = ContentValidator.ValidateAll(new[]
            {
                PrototypeContent.CreateLevelOne(),
                PrototypeContent.CreateLevelTwo()
            });

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        [Test]
        public void DuplicateBuildSites_AreReported()
        {
            var source = PrototypeContent.CreateLevelOne();
            var sites = new List<NormalizedPoint>(source.BuildSites) { source.BuildSites[0] };
            var level = new PrototypeLevelDefinition(
                source.Id, source.DisplayName, source.StoryLine, source.StartingGold, source.StartingLives,
                source.Paths, sites, source.Waves, backgroundResource: source.BackgroundResource,
                tacticalHint: source.TacticalHint);

            var errors = ContentValidator.Validate(level);

            Assert.That(errors.Any(e => e.Contains("share the same position")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void DuplicateWaveNames_AreReported()
        {
            var source = PrototypeContent.CreateLevelOne();
            var waves = new List<WaveDefinition>(source.Waves);
            var clone = new WaveDefinition(waves[0].DisplayName, waves[0].Spawns, waves[0].FixedSupply);
            waves.Add(clone);
            var level = new PrototypeLevelDefinition(
                source.Id, source.DisplayName, source.StoryLine, source.StartingGold, source.StartingLives,
                source.Paths, source.BuildSites, waves, backgroundResource: source.BackgroundResource,
                tacticalHint: source.TacticalHint);

            var errors = ContentValidator.Validate(level);

            Assert.That(errors.Any(e => e.Contains("is duplicated")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void RepeatedPathPoint_IsReported()
        {
            var source = PrototypeContent.CreateLevelOne();
            var first = source.Paths[0];
            var points = new List<NormalizedPoint>(first.Points);
            // Non-adjacent duplicate: the path constructor rejects consecutive repeats,
            // but a loop back onto an earlier point is exactly what a designer mistypes.
            points.Add(points[2]);
            var brokenPath = new PrototypePath(first.Id, first.DisplayName, points);
            var paths = new List<PrototypePath>(source.Paths) { brokenPath };
            var level = new PrototypeLevelDefinition(
                source.Id, source.DisplayName, source.StoryLine, source.StartingGold, source.StartingLives,
                paths, source.BuildSites, source.Waves, backgroundResource: source.BackgroundResource,
                tacticalHint: source.TacticalHint);

            var errors = ContentValidator.Validate(level);

            Assert.That(errors.Any(e => e.Contains("repeats point")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void DuplicateLevelIds_AreReported()
        {
            var level = PrototypeContent.CreateLevelOne();

            var errors = ContentValidator.ValidateAll(new[] { level, level });

            Assert.That(errors.Any(e => e.Contains("duplicated level id")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void ChapterWithDuplicateOrder_IsReported()
        {
            var chapter = new CampaignChapterDefinition(
                new ContentId("chapter.test"), "测试章", "测试",
                new[]
                {
                    new CampaignNodeDefinition(new ContentId("level.test.a"), "甲", new NormalizedPoint(0.2f, 0.2f), 1, true),
                    new CampaignNodeDefinition(new ContentId("level.test.b"), "乙", new NormalizedPoint(0.4f, 0.4f), 1, false)
                });

            var errors = ContentValidator.ValidateChapter(chapter);

            Assert.That(errors.Any(e => e.Contains("repeats order 1")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void ChapterWithoutPlayableNode_IsReported()
        {
            var chapter = new CampaignChapterDefinition(
                new ContentId("chapter.test"), "测试章", "测试",
                new[]
                {
                    new CampaignNodeDefinition(new ContentId("level.test.a"), "甲", new NormalizedPoint(0.2f, 0.2f), 1, false)
                });

            var errors = ContentValidator.ValidateChapter(chapter);

            Assert.That(errors.Any(e => e.Contains("no playable node")), Is.True, string.Join("\n", errors));
        }
    }
}
