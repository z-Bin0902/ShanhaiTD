using System;
using System.Collections.Generic;
using ShanhaiTD.Content;

namespace ShanhaiTD.Meta
{
    /// <summary>
    /// Session-in-memory campaign progress: unlocked levels, best scroll-seal rating per level,
    /// Iron Trial / Lone Seal challenge medals, allocated Scroll-Seal Talent Pavilion ranks,
    /// and true-named Shanhai beasts.
    /// </summary>
    public sealed class CampaignProgress
    {
        private readonly HashSet<ContentId> _unlocked;
        private readonly Dictionary<ContentId, int> _bestStars;
        private readonly HashSet<ContentId> _ironTrialCleared;
        private readonly HashSet<ContentId> _loneSealCleared;
        private readonly Dictionary<ScrollTalentId, int> _talentRanks;
        private readonly HashSet<EnemyArchetype> _namedEnemies;

        public event Action Changed;

        public CampaignProgress()
        {
            _unlocked = new HashSet<ContentId>();
            _bestStars = new Dictionary<ContentId, int>();
            _ironTrialCleared = new HashSet<ContentId>();
            _loneSealCleared = new HashSet<ContentId>();
            _talentRanks = new Dictionary<ScrollTalentId, int>();
            _namedEnemies = new HashSet<EnemyArchetype>();
        }

        public bool IsUnlocked(ContentId levelId) => levelId.IsValid && _unlocked.Contains(levelId);

        public int GetBestStars(ContentId levelId)
        {
            if (!levelId.IsValid)
            {
                return 0;
            }

            return _bestStars.TryGetValue(levelId, out var stars) ? stars : 0;
        }

        public bool IsChallengeUnlocked(ContentId levelId, BattleChallengeMode mode)
        {
            if (!levelId.IsValid)
            {
                return false;
            }

            if (mode == BattleChallengeMode.Standard)
            {
                return IsUnlocked(levelId);
            }

            return GetBestStars(levelId) >= 1;
        }

        public bool IsChallengeCleared(ContentId levelId, BattleChallengeMode mode)
        {
            if (!levelId.IsValid)
            {
                return false;
            }

            switch (mode)
            {
                case BattleChallengeMode.IronTrial:
                    return _ironTrialCleared.Contains(levelId);
                case BattleChallengeMode.LoneSeal:
                    return _loneSealCleared.Contains(levelId);
                default:
                    return GetBestStars(levelId) > 0;
            }
        }

        public int CalculateEarnedChallengeSeals(CampaignChapterDefinition chapter)
        {
            if (chapter == null)
            {
                return 0;
            }

            var total = 0;
            for (var index = 0; index < chapter.Nodes.Count; index++)
            {
                var levelId = chapter.Nodes[index].LevelId;
                if (_ironTrialCleared.Contains(levelId)) total++;
                if (_loneSealCleared.Contains(levelId)) total++;
            }

            return total;
        }

        public void Unlock(ContentId levelId)
        {
            if (!levelId.IsValid)
            {
                throw new ArgumentException("An unlocked level requires a valid id.", nameof(levelId));
            }

            _unlocked.Add(levelId);
        }

        /// <summary>
        /// Records one completed Standard battle. A victory keeps the best rating for the level and
        /// unlocks the next node in the chapter; a defeat never unlocks or downgrades.
        /// </summary>
        public void RecordResult(ContentId levelId, bool victory, int stars, CampaignChapterDefinition chapter)
        {
            if (!levelId.IsValid)
            {
                throw new ArgumentException("A recorded level requires a valid id.", nameof(levelId));
            }

            if (stars < 0 || stars > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(stars));
            }

            if (stars > GetBestStars(levelId))
            {
                _bestStars[levelId] = stars;
            }

            if (!victory)
            {
                return;
            }

            _unlocked.Add(levelId);
            var next = FindNextNode(chapter, levelId);
            if (next != null)
            {
                _unlocked.Add(next.LevelId);
            }
        }

        /// <summary>
        /// Mode-aware battle completion recorder: Standard updates 1-3 star ratings and unlocks the
        /// next stage; Iron Trial and Lone Seal award their dedicated Trial Seals upon victory.
        /// </summary>
        public void RecordChallengeResult(
            ContentId levelId,
            BattleChallengeMode mode,
            bool victory,
            int stars,
            CampaignChapterDefinition chapter)
        {
            if (!levelId.IsValid)
            {
                throw new ArgumentException("A recorded level requires a valid id.", nameof(levelId));
            }

            if (mode == BattleChallengeMode.Standard)
            {
                RecordResult(levelId, victory, stars, chapter);
                return;
            }

            if (!victory)
            {
                return;
            }

            _unlocked.Add(levelId);
            var added = mode == BattleChallengeMode.IronTrial
                ? _ironTrialCleared.Add(levelId)
                : _loneSealCleared.Add(levelId);
            if (added)
            {
                Changed?.Invoke();
            }
        }

        public void RestoreChallengeClear(ContentId levelId, BattleChallengeMode mode)
        {
            if (!levelId.IsValid)
            {
                return;
            }

            if (mode == BattleChallengeMode.IronTrial)
            {
                _ironTrialCleared.Add(levelId);
            }
            else if (mode == BattleChallengeMode.LoneSeal)
            {
                _loneSealCleared.Add(levelId);
            }
        }

        public int CalculateEarnedStars(CampaignChapterDefinition chapter)
        {
            if (chapter == null)
            {
                return 0;
            }

            var total = 0;
            for (var index = 0; index < chapter.Nodes.Count; index++)
            {
                total += GetBestStars(chapter.Nodes[index].LevelId);
            }

            return total;
        }

        public int GetTalentRank(ScrollTalentId talentId) =>
            _talentRanks.TryGetValue(talentId, out var rank) ? rank : 0;

        public int GetTotalSpentTalentStars()
        {
            var spent = 0;
            foreach (var pair in _talentRanks)
            {
                spent += ScrollTalentDefinition.GetCumulativeStarCost(pair.Value);
            }

            return spent;
        }

        public int GetAvailableTalentStars(CampaignChapterDefinition chapter) =>
            Math.Max(0, CalculateEarnedStars(chapter) - GetTotalSpentTalentStars());

        public bool CanUpgradeTalent(ScrollTalentId talentId, CampaignChapterDefinition chapter)
        {
            if (chapter == null)
            {
                return false;
            }

            var currentRank = GetTalentRank(talentId);
            if (currentRank >= ScrollTalentDefinition.MaxRank)
            {
                return false;
            }

            var cost = ScrollTalentDefinition.GetNextRankCost(currentRank);
            return cost > 0 && GetAvailableTalentStars(chapter) >= cost;
        }

        public bool TryUpgradeTalent(ScrollTalentId talentId, CampaignChapterDefinition chapter)
        {
            if (!CanUpgradeTalent(talentId, chapter))
            {
                return false;
            }

            _talentRanks[talentId] = GetTalentRank(talentId) + 1;
            Changed?.Invoke();
            return true;
        }

        public bool ResetAllTalents()
        {
            if (GetTotalSpentTalentStars() == 0 && _talentRanks.Count == 0)
            {
                return false;
            }

            _talentRanks.Clear();
            Changed?.Invoke();
            return true;
        }

        public void ResetAllProgress(CampaignChapterDefinition chapter)
        {
            _unlocked.Clear();
            _bestStars.Clear();
            _ironTrialCleared.Clear();
            _loneSealCleared.Clear();
            _talentRanks.Clear();
            _namedEnemies.Clear();
            if (chapter != null && chapter.Nodes.Count > 0)
            {
                _unlocked.Add(chapter.Nodes[0].LevelId);
            }

            Changed?.Invoke();
        }

        public void RestoreTalentRank(ScrollTalentId talentId, int rank)
        {
            var clamped = rank < 0 ? 0 : (rank > ScrollTalentDefinition.MaxRank ? ScrollTalentDefinition.MaxRank : rank);
            if (clamped == 0)
            {
                _talentRanks.Remove(talentId);
            }
            else
            {
                _talentRanks[talentId] = clamped;
            }
        }

        public bool RecordNamedEnemy(EnemyArchetype kind, bool notify = true)
        {
            if (!_namedEnemies.Add(kind))
            {
                return false;
            }

            if (notify)
            {
                Changed?.Invoke();
            }

            return true;
        }

        public bool IsExplicitlyNamedEnemy(EnemyArchetype kind) => _namedEnemies.Contains(kind);

        public void RecordNamedEnemies(IEnumerable<EnemyArchetype> kinds, bool notify = true)
        {
            var previousCount = _namedEnemies.Count;
            _namedEnemies.UnionWith(kinds);
            if (notify && _namedEnemies.Count != previousCount)
            {
                Changed?.Invoke();
            }
        }

        public bool IsEnemyNamed(EnemyArchetype kind)
        {
            if (_namedEnemies.Contains(kind))
            {
                return true;
            }

            var entry = ShanhaiCompendiumCatalog.GetBeastEntry(kind);
            return entry.PrimaryUnlockLevelId.IsValid && GetBestStars(entry.PrimaryUnlockLevelId) > 0;
        }

        public int CountNamedEnemies()
        {
            var count = 0;
            var all = ShanhaiCompendiumCatalog.AllBeasts;
            for (var index = 0; index < all.Count; index++)
            {
                if (IsEnemyNamed(all[index].Kind))
                {
                    count++;
                }
            }

            return count;
        }

        private static CampaignNodeDefinition FindNextNode(CampaignChapterDefinition chapter, ContentId levelId)
        {
            if (chapter == null)
            {
                return null;
            }

            var nodes = chapter.Nodes;
            for (var index = 0; index < nodes.Count - 1; index++)
            {
                if (nodes[index].LevelId == levelId)
                {
                    return nodes[index + 1];
                }
            }

            return null;
        }
    }
}
