using System;
using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Content.Authoring
{
    /// <summary>
    /// Resolves a level id to its authored asset, falling back to the code-authored
    /// definitions in <see cref="PrototypeContent"/> while a level has not been baked yet.
    /// Keeping both paths lets the prototype ship before every level has an asset, and
    /// lets <c>ShanhaiTD/Content/Bake Level Assets</c> migrate one level at a time.
    /// </summary>
    public static class LevelCatalog
    {
        public const string ResourceRoot = "Content/Levels";

        /// <summary>Levels the campaign advertises as playable; used by the bake and validate tools.</summary>
        public static readonly string[] PlayableLevelIds =
        {
            "level.south-01.juanjiao-yi",
            "level.south-01.zhaoyao-caopo"
        };

        public static string ResourcePath(ContentId levelId) => ResourceRoot + "/" + levelId.Value;

        public static bool TryLoadAsset(ContentId levelId, out LevelAsset asset)
        {
            asset = null;
            if (!levelId.IsValid)
            {
                return false;
            }

            asset = Resources.Load<LevelAsset>(ResourcePath(levelId));
            return asset != null;
        }

        public static bool TryCreateLevel(ContentId levelId, out PrototypeLevelDefinition level)
        {
            if (TryLoadAsset(levelId, out var asset))
            {
                try
                {
                    level = asset.ToDefinition();
                    Debug.Log($"[Content] Level '{levelId}' loaded from {ResourcePath(levelId)}.");
                    return true;
                }
                catch (Exception exception)
                {
                    // A broken asset must not take the whole build down silently: log loudly,
                    // then fall back to the authored default so the campaign still boots.
                    Debug.LogError($"[Content] Level asset '{levelId}' is malformed, using code content: {exception.Message}");
                }
            }

            return PrototypeContent.TryCreateLevel(levelId, out level);
        }
    }
}
