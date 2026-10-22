using NUnit.Framework;
using ShanhaiTD.Content;
using ShanhaiTD.Content.Authoring;
using UnityEngine;

namespace ShanhaiTD.Tests.EditMode
{
    /// <summary>
    /// The chapter asset is what the campaign map actually reads, so its round trip must
    /// preserve node ids, order, playability and map positions.
    /// </summary>
    public sealed class ChapterAssetTests
    {
        [Test]
        public void CopyFromThenToDefinition_PreservesChapterData()
        {
            var source = PrototypeContent.CreateSouthChapterCatalog();
            var asset = ScriptableObject.CreateInstance<ChapterAsset>();
            try
            {
                asset.CopyFrom(source);
                var roundTrip = asset.ToDefinition();

                Assert.That(roundTrip.ChapterId, Is.EqualTo(source.ChapterId));
                Assert.That(roundTrip.DisplayName, Is.EqualTo(source.DisplayName));
                Assert.That(roundTrip.Subtitle, Is.EqualTo(source.Subtitle));
                Assert.That(roundTrip.Nodes.Count, Is.EqualTo(source.Nodes.Count));

                for (var index = 0; index < source.Nodes.Count; index++)
                {
                    var expected = source.Nodes[index];
                    var actual = roundTrip.Nodes[index];
                    Assert.That(actual.LevelId, Is.EqualTo(expected.LevelId));
                    Assert.That(actual.DisplayName, Is.EqualTo(expected.DisplayName));
                    Assert.That(actual.Order, Is.EqualTo(expected.Order));
                    Assert.That(actual.IsPlayable, Is.EqualTo(expected.IsPlayable));
                    Assert.That(actual.MapPosition.X, Is.EqualTo(expected.MapPosition.X).Within(1e-5f));
                    Assert.That(actual.MapPosition.Y, Is.EqualTo(expected.MapPosition.Y).Within(1e-5f));
                }

                Assert.That(ContentValidator.ValidateChapter(roundTrip), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }
    }
}
