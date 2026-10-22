using System;
using System.Collections.Generic;
using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Content.Authoring
{
    /// <summary>
    /// Designer-facing catalogue for one campaign chapter. Mirrors
    /// <see cref="CampaignChapterDefinition"/> but stores Unity-serializable nodes so the
    /// map can be reordered and positioned without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "ShanhaiTD/Chapter", fileName = "Chapter")]
    public sealed class ChapterAsset : ScriptableObject
    {
        [Serializable]
        public struct NodeData
        {
            public string levelId;
            public string displayName;
            public float x;
            public float y;
            public int order;
            public bool isPlayable;
        }

        [Header("Identity")]
        [SerializeField] private string chapterId = "chapter.south-01";
        [SerializeField] private string displayName = "第一章 · 南山";
        [SerializeField] private string subtitle = "青丘失字";

        [Header("Nodes (map order)")]
        [SerializeField] private NodeData[] nodes = Array.Empty<NodeData>();

        public string ChapterId => chapterId;

        public CampaignChapterDefinition ToDefinition()
        {
            var definitions = new CampaignNodeDefinition[nodes?.Length ?? 0];
            for (var index = 0; index < definitions.Length; index++)
            {
                var node = nodes[index];
                definitions[index] = new CampaignNodeDefinition(
                    new ContentId(node.levelId),
                    node.displayName,
                    new NormalizedPoint(node.x, node.y),
                    node.order,
                    node.isPlayable);
            }

            return new CampaignChapterDefinition(
                new ContentId(chapterId), displayName, subtitle, definitions);
        }

        public void CopyFrom(CampaignChapterDefinition chapter)
        {
            if (chapter == null)
            {
                throw new ArgumentNullException(nameof(chapter));
            }

            chapterId = chapter.ChapterId.Value;
            displayName = chapter.DisplayName;
            subtitle = chapter.Subtitle;

            nodes = new NodeData[chapter.Nodes.Count];
            for (var index = 0; index < nodes.Length; index++)
            {
                var node = chapter.Nodes[index];
                nodes[index] = new NodeData
                {
                    levelId = node.LevelId.Value,
                    displayName = node.DisplayName,
                    x = node.MapPosition.X,
                    y = node.MapPosition.Y,
                    order = node.Order,
                    isPlayable = node.IsPlayable
                };
            }
        }

        /// <summary>True when the node list references the given level.</summary>
        public bool Contains(string levelId)
        {
            if (nodes == null)
            {
                return false;
            }

            for (var index = 0; index < nodes.Length; index++)
            {
                if (string.Equals(nodes[index].levelId, levelId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
