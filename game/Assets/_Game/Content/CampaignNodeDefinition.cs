using System;

namespace ShanhaiTD.Content
{
    /// <summary>One selectable entry on the campaign map. This is catalogue data only:
    /// it never carries path, tower or wave information. Whether the current build
    /// actually offers playable content for a node is tracked by <see cref="IsPlayable"/>.</summary>
    public sealed class CampaignNodeDefinition
    {
        public CampaignNodeDefinition(
            ContentId levelId,
            string displayName,
            NormalizedPoint mapPosition,
            int order,
            bool isPlayable)
        {
            if (!levelId.IsValid)
            {
                throw new ArgumentException("A campaign node requires a level id.", nameof(levelId));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A campaign node requires a display name.", nameof(displayName));
            }

            if (order <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(order));
            }

            LevelId = levelId;
            DisplayName = displayName;
            MapPosition = mapPosition;
            Order = order;
            IsPlayable = isPlayable;
        }

        public ContentId LevelId { get; }

        public string DisplayName { get; }

        /// <summary>Normalized position inside the map panel used by the campaign map view.</summary>
        public NormalizedPoint MapPosition { get; }

        public int Order { get; }

        /// <summary>True only when the current build can start a battle for this node.</summary>
        public bool IsPlayable { get; }
    }
}
