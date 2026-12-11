using NUnit.Framework;
using ShanhaiTD.Content;
using ShanhaiTD.Content.Authoring;
using UnityEngine;

namespace ShanhaiTD.Tests.EditMode
{
    /// <summary>
    /// The asset is the designer-facing copy of a level; the round trip must preserve every
    /// field the runtime definition exposes, otherwise a baked level quietly diverges.
    /// </summary>
    public sealed class LevelAssetTests
    {
        [Test]
        public void CopyFromThenToDefinition_PreservesLevelData()
        {
            var source = PrototypeContent.CreateLevelTwo();
            var asset = ScriptableObject.CreateInstance<LevelAsset>();
            try
            {
                asset.CopyFrom(source);
                var roundTrip = asset.ToDefinition();

                Assert.That(roundTrip.Id, Is.EqualTo(source.Id));
                Assert.That(roundTrip.DisplayName, Is.EqualTo(source.DisplayName));
                Assert.That(roundTrip.StoryLine, Is.EqualTo(source.StoryLine));
                Assert.That(roundTrip.TacticalHint, Is.EqualTo(source.TacticalHint));
                Assert.That(roundTrip.BackgroundResource, Is.EqualTo(source.BackgroundResource));
                Assert.That(roundTrip.StartingGold, Is.EqualTo(source.StartingGold));
                Assert.That(roundTrip.StartingLives, Is.EqualTo(source.StartingLives));
                Assert.That(roundTrip.Paths.Count, Is.EqualTo(source.Paths.Count));
                Assert.That(roundTrip.BuildSites.Count, Is.EqualTo(source.BuildSites.Count));
                Assert.That(roundTrip.Waves.Count, Is.EqualTo(source.Waves.Count));
                Assert.That(roundTrip.Landmarks.Count, Is.EqualTo(source.Landmarks.Count));

                for (var waveIndex = 0; waveIndex < source.Waves.Count; waveIndex++)
                {
                    Assert.That(roundTrip.Waves[waveIndex].DisplayName, Is.EqualTo(source.Waves[waveIndex].DisplayName));
                    Assert.That(roundTrip.Waves[waveIndex].FixedSupply, Is.EqualTo(source.Waves[waveIndex].FixedSupply));
                    Assert.That(roundTrip.Waves[waveIndex].Spawns.Count, Is.EqualTo(source.Waves[waveIndex].Spawns.Count));
                }

                Assert.That(ContentValidator.Validate(roundTrip), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }
        [Test]
        public void PlayableLevelAssets_PreserveLandmarksAndNineSites()
        {
            foreach (var idText in LevelCatalog.PlayableLevelIds)
            {
                Assert.That(LevelCatalog.TryLoadLevelAsset(new ContentId(idText), out var asset), Is.True, idText);
                var def = asset.ToDefinition();
                Assert.That(def.BuildSites.Count, Is.InRange(8, 9), idText + " must expose 8..9 spacious sites.");
                Assert.That(PrototypeContent.TryCreateLevel(new ContentId(idText), out var authored), Is.True, idText);
                Assert.That(def.Waves.Count, Is.EqualTo(authored.Waves.Count), idText);
                Assert.That(def.Paths.Count, Is.EqualTo(authored.Paths.Count), idText);
                Assert.That(def.BackgroundResource, Is.EqualTo(authored.BackgroundResource), idText);
                Assert.That(def.Landmarks.Count, Is.EqualTo(2), idText + " must expose 2 interactive landmarks.");
                Assert.That(ContentValidator.Validate(def), Is.Empty, idText);
            }
        }
    }
}
