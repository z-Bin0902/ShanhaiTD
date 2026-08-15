using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ShanhaiTD.Content;

namespace ShanhaiTD.Meta
{
    /// <summary>
    /// Session-in-memory campaign progress: unlocked levels and the best scroll-seal
    /// rating per level. M3 will persist this state to a versioned local save; until
    /// then it lives for the current run only.
    /// </summary>
    public sealed class CampaignProgress
    {
        private readonly HashSet<ContentId> _unlocked;
        private readonly Dictionary<ContentId, int> _bestStars;

        public CampaignProgress()
        {
            _unlocked = new HashSet<ContentId>();
            _bestStars = new Dictionary<ContentId, int>();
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

        public void Unlock(ContentId levelId)
        {
            if (!levelId.IsValid)
            {
                throw new ArgumentException("An unlocked level requires a valid id.", nameof(levelId));
            }

            _unlocked.Add(levelId);
        }

        /// <summary>
        /// Records one completed battle. A victory keeps the best rating for the level and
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
