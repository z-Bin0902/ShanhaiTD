using System;
using NUnit.Framework;
using ShanhaiTD.Content;
using ShanhaiTD.Battle;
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

        [Test]
        public void ScrollTalents_SpendEarnedStars_ResetFree_AndTransformBattleStats()
        {
            var progress = new CampaignProgress();
            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            var baseLevel = PrototypeContent.CreateLevelOne();
            var baseBalance = BalanceTable.Default;

            PrototypeLevelDefinition untouchedLevel;
            BalanceTable untouchedBalance;
            ScrollTalentCatalog.ApplyTalents(progress, baseLevel, baseBalance, out untouchedLevel, out untouchedBalance);
            Assert.That(untouchedLevel, Is.SameAs(baseLevel));
            Assert.That(untouchedBalance, Is.SameAs(baseBalance));

            // Earn 6 stars across Level 1 & Level 2
            progress.RecordResult(FirstId, victory: true, stars: 3, chapter);
            progress.RecordResult(SecondId, victory: true, stars: 3, chapter);
            Assert.That(progress.GetAvailableTalentStars(chapter), Is.EqualTo(6));

            // Max SupplyCache (1 + 2 = 3 stars) and DivineSealMastery (1 + 2 = 3 stars)
            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.SupplyCache, chapter), Is.True);
            Assert.That(progress.GetAvailableTalentStars(chapter), Is.EqualTo(5));
            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.SupplyCache, chapter), Is.True);
            Assert.That(progress.GetTalentRank(ScrollTalentId.SupplyCache), Is.EqualTo(2));
            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.SupplyCache, chapter), Is.False, "Rank 2 is max.");

            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.DivineSealMastery, chapter), Is.True);
            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.DivineSealMastery, chapter), Is.True);
            Assert.That(progress.GetAvailableTalentStars(chapter), Is.Zero);
            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.JiNuRapid, chapter), Is.False, "No stars left.");

            PrototypeLevelDefinition boostedLevel;
            BalanceTable boostedBalance;
            ScrollTalentCatalog.ApplyTalents(progress, baseLevel, baseBalance, out boostedLevel, out boostedBalance);
            Assert.That(boostedLevel.StartingGold, Is.EqualTo(baseLevel.StartingGold + 75));
            Assert.That(boostedBalance.SkyfireCooldownScale, Is.EqualTo(0.70f).Within(1e-4f));
            Assert.That(boostedBalance.SkyfireBonusDamage, Is.EqualTo(38));

            var battle = new PrototypeBattle(boostedLevel, balance: boostedBalance);
            Assert.That(battle.Gold, Is.EqualTo(baseLevel.StartingGold + 75));
            Assert.That(battle.EffectiveSkyfireCooldownTicks, Is.EqualTo(210));

            // Free 1-click reset restores all 6 stars
            Assert.That(progress.ResetAllTalents(), Is.True);
            Assert.That(progress.GetTotalSpentTalentStars(), Is.Zero);
            Assert.That(progress.GetAvailableTalentStars(chapter), Is.EqualTo(6));
        }

        [Test]
        public void ScrollTalents_ScaleLevelFourSpecializationsAlongsideBaseTiers()
        {
            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            var progress = new CampaignProgress();
            progress.RecordResult(FirstId, victory: true, stars: 3, chapter);
            progress.RecordResult(SecondId, victory: true, stars: 3, chapter);

            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.JiNuRapid, chapter), Is.True);
            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.JiNuRapid, chapter), Is.True);
            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.SheBingBastion, chapter), Is.True);
            Assert.That(progress.TryUpgradeTalent(ScrollTalentId.SheBingBastion, chapter), Is.True);

            var baseBalance = PrototypeContent.CreateDefaultBalanceTable();
            PrototypeLevelDefinition effectiveLevel;
            BalanceTable effectiveBalance;
            ScrollTalentCatalog.ApplyTalents(progress, PrototypeContent.CreateLevelOne(), baseBalance, out effectiveLevel, out effectiveBalance);

            var baseJiNuB = baseBalance.GetTowerSpecialization(TowerArchetype.JiNu, TowerSpecializationBranch.BranchB);
            var boostedJiNuB = effectiveBalance.GetTowerSpecialization(TowerArchetype.JiNu, TowerSpecializationBranch.BranchB);
            Assert.That(boostedJiNuB.Damage, Is.GreaterThan(baseJiNuB.Damage));
            Assert.That(boostedJiNuB.Range, Is.GreaterThan(baseJiNuB.Range));

            var baseSheBingA = baseBalance.GetTowerSpecialization(TowerArchetype.SheBing, TowerSpecializationBranch.BranchA);
            var boostedSheBingA = effectiveBalance.GetTowerSpecialization(TowerArchetype.SheBing, TowerSpecializationBranch.BranchA);
            Assert.That(boostedSheBingA.GuardMaxHealth, Is.GreaterThan(baseSheBingA.GuardMaxHealth));
            Assert.That(boostedSheBingA.GuardArmor, Is.GreaterThan(baseSheBingA.GuardArmor));
        }

        [Test]
        public void ShanhaiCompendium_AutoNamesClearedStageBeasts_AndRecordsMidRunSlainBeasts()
        {
            var progress = new CampaignProgress();
            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            Assert.That(progress.CountNamedEnemies(), Is.Zero);

            progress.RecordResult(FirstId, victory: true, stars: 2, chapter);
            Assert.That(progress.IsEnemyNamed(EnemyArchetype.MoKui), Is.True);
            Assert.That(progress.IsEnemyNamed(EnemyArchetype.JiaXiao), Is.True);
            Assert.That(progress.IsEnemyNamed(EnemyArchetype.MoYa), Is.False);
            Assert.That(progress.CountNamedEnemies(), Is.EqualTo(4));

            progress.RecordNamedEnemy(EnemyArchetype.MoYa);
            Assert.That(progress.IsEnemyNamed(EnemyArchetype.MoYa), Is.True);
            Assert.That(progress.CountNamedEnemies(), Is.EqualTo(5));
        }

        [Test]
        public void FullSevenStageCampaign_Earns21Stars_Unlocks14TrialSeals_NamesAllSixBeasts_AndResetsCleanly()
        {
            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            var progress = new CampaignProgress();

            Assert.That(ShanhaiCompendiumCatalog.AllBeasts.Count, Is.EqualTo(6));
            Assert.That(ShanhaiCompendiumCatalog.AllCrafts.Count, Is.GreaterThanOrEqualTo(4));

            for (var i = 0; i < chapter.Nodes.Count; i++)
            {
                var levelId = chapter.Nodes[i].LevelId;
                Assert.That(progress.IsChallengeUnlocked(levelId, BattleChallengeMode.IronTrial), Is.False);
                Assert.That(progress.IsChallengeUnlocked(levelId, BattleChallengeMode.LoneSeal), Is.False);
                progress.RecordResult(levelId, victory: true, stars: 3, chapter);
                Assert.That(progress.IsChallengeUnlocked(levelId, BattleChallengeMode.IronTrial), Is.True);
                Assert.That(progress.IsChallengeUnlocked(levelId, BattleChallengeMode.LoneSeal), Is.True);
                progress.RecordChallengeResult(levelId, BattleChallengeMode.IronTrial, victory: true, stars: 0, chapter);
                progress.RecordChallengeResult(levelId, BattleChallengeMode.LoneSeal, victory: true, stars: 0, chapter);
            }

            Assert.That(progress.CalculateEarnedStars(chapter), Is.EqualTo(21));
            Assert.That(progress.CalculateEarnedChallengeSeals(chapter), Is.EqualTo(14));
            Assert.That(progress.IsEnemyNamed(EnemyArchetype.JiuWei), Is.True);
            Assert.That(progress.CountNamedEnemies(), Is.EqualTo(6));

            // 21 earned stars is enough to max out every single talent in the 18-star pavilion with 3 stars left over.
            foreach (ScrollTalentId talentId in Enum.GetValues(typeof(ScrollTalentId)))
            {
                Assert.That(progress.TryUpgradeTalent(talentId, chapter), Is.True);
                Assert.That(progress.TryUpgradeTalent(talentId, chapter), Is.True);
            }
            Assert.That(progress.GetTotalSpentTalentStars(), Is.EqualTo(18));
            Assert.That(progress.GetAvailableTalentStars(chapter), Is.EqualTo(3));

            progress.ResetAllProgress(chapter);
            Assert.That(progress.CalculateEarnedStars(chapter), Is.Zero);
            Assert.That(progress.CalculateEarnedChallengeSeals(chapter), Is.Zero);
            Assert.That(progress.GetTotalSpentTalentStars(), Is.Zero);
            Assert.That(progress.CountNamedEnemies(), Is.Zero);
            Assert.That(progress.IsUnlocked(chapter.Nodes[0].LevelId), Is.True);
            Assert.That(progress.IsUnlocked(chapter.Nodes[1].LevelId), Is.False);
        }
    }
}
