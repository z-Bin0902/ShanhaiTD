using System;
using System.IO;
using NUnit.Framework;
using ShanhaiTD.Content;
using ShanhaiTD.Meta;
using ShanhaiTD.UI;

namespace ShanhaiTD.Tests.EditMode
{
    public sealed class CampaignProgressStoreTests
    {
        private string _testDirectory;
        private CampaignChapterDefinition _chapter;
        private CampaignProgressStore _store;

        [SetUp]
        public void SetUp()
        {
            _testDirectory = Path.Combine(
                Path.GetTempPath(),
                "ShanhaiTD",
                "SaveTests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_testDirectory);
            _chapter = PrototypeContent.CreateSouthChapterCatalog();
            _store = new CampaignProgressStore(_testDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_testDirectory))
            {
                Directory.Delete(_testDirectory, true);
            }
        }

        [Test]
        public void NoSave_ReturnsFreshProgressWithFirstLevelUnlocked()
        {
            var progress = _store.LoadOrCreate(_chapter);

            Assert.That(progress.IsUnlocked(_chapter.Nodes[0].LevelId), Is.True);
            Assert.That(progress.IsUnlocked(_chapter.Nodes[1].LevelId), Is.False);
            Assert.That(CampaignProgressStore.CalculateTotalStars(progress, _chapter), Is.Zero);
        }

        [Test]
        public void SaveThenLoad_PreservesStarsAndUnlockedLevel()
        {
            var progress = CreateCompletedFirstLevel(3);

            Assert.That(_store.Save(progress, _chapter), Is.True);
            var loaded = new CampaignProgressStore(_testDirectory).LoadOrCreate(_chapter);

            Assert.That(loaded.GetBestStars(_chapter.Nodes[0].LevelId), Is.EqualTo(3));
            Assert.That(loaded.IsUnlocked(_chapter.Nodes[1].LevelId), Is.True);
            Assert.That(CampaignProgressStore.CalculateTotalStars(loaded, _chapter), Is.EqualTo(3));
        }

        [Test]
        public void SecondSave_KeepsPreviousValidProgressAsBackup()
        {
            Assert.That(_store.Save(CreateCompletedFirstLevel(1), _chapter), Is.True);
            Assert.That(_store.Save(CreateCompletedFirstLevel(3), _chapter), Is.True);
            File.WriteAllText(_store.SavePath, "{ broken main");

            var recovered = _store.LoadOrCreate(_chapter);

            Assert.That(File.Exists(_store.BackupPath), Is.True);
            Assert.That(recovered.GetBestStars(_chapter.Nodes[0].LevelId), Is.EqualTo(1));
            Assert.That(recovered.IsUnlocked(_chapter.Nodes[1].LevelId), Is.True);
        }

        [Test]
        public void CorruptMainAndBackup_ReturnFreshProgressWithoutThrowing()
        {
            File.WriteAllText(_store.SavePath, "not-json");
            File.WriteAllText(_store.BackupPath, "also-not-json");

            CampaignProgress loaded = null;
            Assert.DoesNotThrow(() => loaded = _store.LoadOrCreate(_chapter));

            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.IsUnlocked(_chapter.Nodes[0].LevelId), Is.True);
            Assert.That(loaded.IsUnlocked(_chapter.Nodes[1].LevelId), Is.False);
            Assert.That(loaded.GetBestStars(_chapter.Nodes[0].LevelId), Is.Zero);
        }

        [Test]
        public void LeftoverTemporaryFile_DoesNotOverrideValidMainSave()
        {
            Assert.That(_store.Save(CreateCompletedFirstLevel(2), _chapter), Is.True);
            File.WriteAllText(_store.TemporaryPath, "{ interrupted write");

            var loaded = _store.LoadOrCreate(_chapter);

            Assert.That(loaded.GetBestStars(_chapter.Nodes[0].LevelId), Is.EqualTo(2));
        }

        [Test]
        public void UnknownOrDuplicateEntries_AreRejected()
        {
            var invalidJson =
                "{\"version\":1,\"levels\":[" +
                "{\"levelId\":\"unknown.level\",\"unlocked\":true,\"bestStars\":3}," +
                "{\"levelId\":\"unknown.level\",\"unlocked\":true,\"bestStars\":2}]}";
            File.WriteAllText(_store.SavePath, invalidJson);

            var loaded = _store.LoadOrCreate(_chapter);

            Assert.That(loaded.IsUnlocked(_chapter.Nodes[0].LevelId), Is.True);
            Assert.That(CampaignProgressStore.CalculateTotalStars(loaded, _chapter), Is.Zero);
        }

        [Test]
        public void SaveThenLoad_PreservesTalentsAndNamedBeasts_AndSupportsLegacyV1Json()
        {
            var progress = CreateCompletedFirstLevel(3);
            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.JiNuRapid, _chapter), Is.True);
            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.JiNuRapid, _chapter), Is.True);
            progress.RecordNamedEnemy(EnemyArchetype.MoYa);

            Assert.That(_store.Save(progress, _chapter), Is.True);
            var reloaded = new CampaignProgressStore(_testDirectory).LoadOrCreate(_chapter);
            Assert.That(reloaded.GetTalentRank(ScrollTalentId.JiNuRapid), Is.EqualTo(2));
            Assert.That(reloaded.GetAvailableTalentStars(_chapter), Is.Zero);
            Assert.That(reloaded.IsEnemyNamed(EnemyArchetype.MoYa), Is.True);

            // Legacy v1 JSON without talents or namedBeasts fields must still load cleanly
            var legacyJson =
                "{\"version\":1,\"levels\":[" +
                "{\"levelId\":\"level.south-01.juanjiao-yi\",\"unlocked\":true,\"bestStars\":2}]}";
            File.WriteAllText(_store.SavePath, legacyJson);
            var legacyLoaded = new CampaignProgressStore(_testDirectory).LoadOrCreate(_chapter);
            Assert.That(legacyLoaded.GetBestStars(_chapter.Nodes[0].LevelId), Is.EqualTo(2));
            Assert.That(legacyLoaded.GetTotalSpentTalentStars(), Is.Zero);
        }


        [Test]
        public void SaveThenLoad_PreservesIronTrialAndLoneSealChallengeFlags()
        {
            var progress = CreateCompletedFirstLevel(3);
            var firstId = _chapter.Nodes[0].LevelId;
            progress.RecordChallengeResult(firstId, BattleChallengeMode.IronTrial, victory: true, stars: 0, _chapter);
            progress.RecordChallengeResult(firstId, BattleChallengeMode.LoneSeal, victory: true, stars: 0, _chapter);

            Assert.That(_store.Save(progress, _chapter), Is.True);
            var reloaded = new CampaignProgressStore(_testDirectory).LoadOrCreate(_chapter);

            Assert.That(reloaded.IsChallengeCleared(firstId, BattleChallengeMode.IronTrial), Is.True);
            Assert.That(reloaded.IsChallengeCleared(firstId, BattleChallengeMode.LoneSeal), Is.True);
            Assert.That(reloaded.CalculateEarnedChallengeSeals(_chapter), Is.EqualTo(2));
        }

        private CampaignProgress CreateCompletedFirstLevel(int stars)
        {
            var progress = new CampaignProgress();
            progress.Unlock(_chapter.Nodes[0].LevelId);
            progress.RecordResult(_chapter.Nodes[0].LevelId, true, stars, _chapter);
            return progress;
        }
    }
}
