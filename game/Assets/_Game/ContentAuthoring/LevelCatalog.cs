using System;
using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Content.Authoring
{
    /// <summary>
    /// Runtime entry point for authored content. Levels, the chapter catalogue and the combat
    /// balance table are read from <c>Resources/Content</c>; there is intentionally no silent
    /// fallback to code-authored fixtures so missing content is caught immediately.
    /// </summary>
    public static class LevelCatalog
    {
        public const string LevelRoot = "Content/Levels";
        public const string ChapterRoot = "Content/Chapters";
        public const string BalanceRoot = "Content/Balance";
        public const string DefaultChapterId = "chapter.south-01";
        public const string DefaultBalanceId = "balance.default";

        /// <summary>All seven South Mountains levels advertised as playable in v1.0.0.</summary>
        public static readonly string[] PlayableLevelIds =
        {
            "level.south-01.juanjiao-yi",
            "level.south-01.zhaoyao-caopo",
            "level.south-01.migu-lin",
            "level.south-01.niuyang-shuikou",
            "level.south-01.lushu-yaogu",
            "level.south-01.qingqiu-sancha",
            "level.south-01.jiuwei-guiqiu"
        };

        public static string LevelPath(ContentId levelId) => LevelRoot + "/" + levelId.Value;

        public static string ChapterPath(ContentId chapterId) => ChapterRoot + "/" + chapterId.Value;

        public static string BalancePath(ContentId balanceId) => BalanceRoot + "/" + balanceId.Value;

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

        public static bool TryLoadBalanceAsset(ContentId balanceId, out BalanceAsset asset)
        {
            asset = null;
            if (!balanceId.IsValid)
            {
                return false;
            }

            asset = Resources.Load<BalanceAsset>(BalancePath(balanceId));
            return asset != null;
        }

        public static bool TryCreateBalance(ContentId balanceId, out BalanceTable balance)
        {
            balance = null;
            if (!TryLoadBalanceAsset(balanceId, out var asset))
            {
                Debug.LogError($"[Content] Missing balance asset '{BalancePath(balanceId)}'.");
                return false;
            }

            try
            {
                balance = asset.ToDefinition();
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Content] Balance asset '{balanceId}' is malformed: {exception.Message}");
                return false;
            }
        }

        public static bool TryCreateDefaultBalance(out BalanceTable balance) =>
            TryCreateBalance(new ContentId(DefaultBalanceId), out balance);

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
