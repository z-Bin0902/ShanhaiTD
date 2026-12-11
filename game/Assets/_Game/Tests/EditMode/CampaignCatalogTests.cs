using System;
using System.Linq;
using NUnit.Framework;
using ShanhaiTD.Content;

namespace ShanhaiTD.Tests.EditMode
{
    public sealed class CampaignCatalogTests
    {
        [Test]
        public void SouthChapter_HasSevenOrderedNodes()
        {
            var chapter = PrototypeContent.CreateSouthChapterCatalog();

            Assert.That(chapter.ChapterId.Value, Is.EqualTo("chapter.south-01"));
            Assert.That(chapter.DisplayName, Is.EqualTo("第一章 · 南山"));
            Assert.That(chapter.Nodes.Count, Is.EqualTo(7));
            Assert.That(chapter.Nodes.Select(node => node.Order), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6, 7 }));
        }

        [Test]
        public void SouthChapter_AllSevenNodesArePlayableInCanonicalOrder()
        {
            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            var playable = chapter.Nodes.Where(node => node.IsPlayable).ToList();

            Assert.That(playable.Count, Is.EqualTo(7));
            Assert.That(playable.Select(n => n.LevelId.Value).ToArray(), Is.EqualTo(new[]
            {
                "level.south-01.juanjiao-yi",
                "level.south-01.zhaoyao-caopo",
                "level.south-01.migu-lin",
                "level.south-01.niuyang-shuikou",
                "level.south-01.lushu-yaogu",
                "level.south-01.qingqiu-sancha",
                "level.south-01.jiuwei-guiqiu"
            }));
            Assert.That(playable.Select(n => n.DisplayName).ToArray(), Is.EqualTo(new[]
            {
                "卷角驿", "招摇草坡", "迷榖林", "杻阳水口", "鹿蜀谣谷", "青丘三岔", "九尾归丘"
            }));
        }

        [Test]
        public void TryCreateLevel_ResolvesAllSevenPlayableNodes()
        {
            var chapter = PrototypeContent.CreateSouthChapterCatalog();

            foreach (var node in chapter.Nodes)
            {
                var exists = PrototypeContent.TryCreateLevel(node.LevelId, out var level);
                Assert.That(exists, Is.True, node.LevelId.Value);
                Assert.That(level, Is.Not.Null);
                Assert.That(level.Id, Is.EqualTo(node.LevelId));
            }
        }

        [Test]
        public void TryCreateLevel_RejectsUnknownIds()
        {
            Assert.That(PrototypeContent.TryCreateLevel(new ContentId("level.south-01.unknown"), out _), Is.False);
            Assert.That(PrototypeContent.TryCreateLevel(ContentId.None, out _), Is.False);
        }

        [Test]
        public void Chapter_RejectsDuplicateNodeIdsAndEmptyNodes()
        {
            Assert.Throws<ArgumentException>(() => new CampaignChapterDefinition(
                new ContentId("chapter.dup"), "重复章", "重复",
                new[]
                {
                    new CampaignNodeDefinition(new ContentId("level.dup.a"), "甲",
                        new NormalizedPoint(0.5f, 0.5f), 1, false),
                    new CampaignNodeDefinition(new ContentId("level.dup.a"), "乙",
                        new NormalizedPoint(0.5f, 0.6f), 2, false)
                }));

            Assert.Throws<ArgumentException>(() => new CampaignChapterDefinition(
                new ContentId("chapter.empty"), "空章", "空",
                Array.Empty<CampaignNodeDefinition>()));
        }
    }
}
