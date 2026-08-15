using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ShanhaiTD.Content
{
    /// <summary>Ordered catalogue of campaign nodes for one chapter. Like every catalogue
    /// type, it describes what content the current build contains; unlock state belongs
    /// to the future save system, not here.</summary>
    public sealed class CampaignChapterDefinition
    {
        private readonly ReadOnlyCollection<CampaignNodeDefinition> _nodes;

        public CampaignChapterDefinition(
            ContentId chapterId,
            string displayName,
            string subtitle,
            IEnumerable<CampaignNodeDefinition> nodes)
        {
            if (!chapterId.IsValid)
            {
                throw new ArgumentException("A chapter requires an id.", nameof(chapterId));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A chapter requires a display name.", nameof(displayName));
            }

            if (string.IsNullOrWhiteSpace(subtitle))
            {
                throw new ArgumentException("A chapter requires a subtitle.", nameof(subtitle));
            }

            if (nodes == null)
            {
                throw new ArgumentNullException(nameof(nodes));
            }

            var copy = new List<CampaignNodeDefinition>(nodes);
            if (copy.Count == 0)
            {
                throw new ArgumentException("A chapter requires at least one node.", nameof(nodes));
            }

            for (var index = 0; index < copy.Count; index++)
            {
                if (copy[index] == null)
                {
                    throw new ArgumentException("Chapter nodes cannot contain null entries.", nameof(nodes));
                }
            }

            var seen = new HashSet<ContentId>();
            for (var index = 0; index < copy.Count; index++)
            {
                if (!seen.Add(copy[index].LevelId))
                {
                    throw new ArgumentException(
                        $"Duplicate node id in chapter '{chapterId}': {copy[index].LevelId}.",
                        nameof(nodes));
                }
            }

            ChapterId = chapterId;
            DisplayName = displayName;
            Subtitle = subtitle;
            _nodes = copy.AsReadOnly();
        }

        public ContentId ChapterId { get; }

        public string DisplayName { get; }

        public string Subtitle { get; }

        public IReadOnlyList<CampaignNodeDefinition> Nodes => _nodes;
    }
}
