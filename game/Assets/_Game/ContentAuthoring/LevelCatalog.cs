using System;
using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Content.Authoring
{
    /// <summary>
    /// Runtime entry point for authored content. Levels and the chapter catalogue are read
    /// from <c>Resources/Content</c>; there is intentionally no silent fallback to the
    /// code-authored fixtures, because "the asset did not load" used to look exactly like
    /// "the level works". Missing content is reported as an error and the caller refuses to
    /// start a battle.
    /// </summary>
    public static class LevelCatalog
    {
        public const string LevelRoot = "Content/Levels";
        public const string ChapterRoot = "Content/Chapters";
        public const string DefaultChapterId = "chapter.south-01";

        /// <summary>Levels the campaign advertises as playable; used by the bake and validate tools.</summary>
        public static readonly string[] PlayableLevelIds =
        {
            "level.south-01.juanjiao-yi",
            "level.south-01.zhaoyao-caopo"
        };

        public static string LevelPath(ContentId levelId) => LevelRoot + "/" + levelId.Value;

        public static string ChapterPath(ContentId chapterId) => ChapterRoot + "/" + chapterId.Value;

        public static bool TryLoadLevelAsset(ContentId levelId, out LevelAsset asset)
        {
            asset = null;
            if (!levelId.IsValid)
            {
                return false;
            }

            asset = Resources.Load<LevelAsset>(LevelPath(levelId));
            return asset != null;
        }

        public static bool TryCreateLevel(ContentId levelId, out PrototypeLevelDefinition level)
        {
            level = null;
            if (!TryLoadLevelAsset(levelId, out var asset))
            {
                Debug.LogError($"[Content] Missing level asset '{LevelPath(levelId)}'; the level cannot start.");
                return false;
            }

            try
            {
                level = asset.ToDefinition();
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Content] Level asset '{levelId}' is malformed: {exception.Message}");
                return false;
            }
        }

        public static bool TryLoadChapterAsset(ContentId chapterId, out ChapterAsset asset)
        {
            asset = null;
            if (!chapterId.IsValid)
            {
                return false;
            }

            asset = Resources.Load<ChapterAsset>(ChapterPath(chapterId));
            return asset != null;
        }

        public static bool TryCreateChapter(ContentId chapterId, out CampaignChapterDefinition chapter)
        {
            chapter = null;
            if (!TryLoadChapterAsset(chapterId, out var asset))
            {
                Debug.LogError($"[Content] Missing chapter asset '{ChapterPath(chapterId)}'.");
                return false;
            }

            try
            {
                chapter = asset.ToDefinition();
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Content] Chapter asset '{chapterId}' is malformed: {exception.Message}");
                return false;
            }
        }

        public static bool TryCreateDefaultChapter(out CampaignChapterDefinition chapter) =>
            TryCreateChapter(new ContentId(DefaultChapterId), out chapter);

        /// <summary>Display title such as "第2关 · 招摇草坡"; falls back to the raw id when unknown.</summary>
        public static string GetLevelTitle(ContentId levelId)
        {
            if (TryCreateDefaultChapter(out var chapter))
            {
                foreach (var node in chapter.Nodes)
                {
                    if (node.LevelId == levelId)
                    {
                        return $"第{node.Order}关 · {node.DisplayName}";
                    }
                }
            }

            return levelId.IsValid ? levelId.Value : "<invalid level>";
        }
    }
}
