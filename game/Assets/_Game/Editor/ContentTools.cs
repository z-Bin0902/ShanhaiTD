using System;
using System.Collections.Generic;
using System.IO;
using ShanhaiTD.Content;
using ShanhaiTD.Content.Authoring;
using UnityEditor;
using UnityEngine;

namespace ShanhaiTD.Editor
{
    /// <summary>
    /// Content authoring entry points: bake the code-authored levels into ScriptableObject
    /// assets under Resources, and validate every level (assets plus the code fallback)
    /// before a build. Both are callable from the menu and from <c>-executeMethod</c>.
    /// </summary>
    public static class ContentTools
    {
        public const string AssetRoot = "Assets/_Game/Resources/Content/Levels";
        public const string ChapterRoot = "Assets/_Game/Resources/Content/Chapters";

        [MenuItem("ShanhaiTD/Content/Bake Level Assets")]
        public static void BakeLevelAssets()
        {
            EnsureFolder(AssetRoot);
            var baked = 0;
            foreach (var levelIdText in LevelCatalog.PlayableLevelIds)
            {
                if (!PrototypeContent.TryCreateLevel(new ContentId(levelIdText), out var level))
                {
                    Debug.LogWarning($"[Content] No code content for '{levelIdText}', skipped.");
                    continue;
                }

                var path = $"{AssetRoot}/{levelIdText}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<LevelAsset>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<LevelAsset>();
                    asset.CopyFrom(level);
                    AssetDatabase.CreateAsset(asset, path);
                }
                else
                {
                    asset.CopyFrom(level);
                    EditorUtility.SetDirty(asset);
                }

                baked++;
                Debug.Log($"[Content] Baked '{levelIdText}' -> {path} " +
                          $"({level.Paths.Count} paths, {level.BuildSites.Count} sites, {level.Waves.Count} waves).");
            }

            BakeChapter();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Content] Baked {baked} level asset(s) plus the chapter catalogue.");
        }

        [MenuItem("ShanhaiTD/Content/Bake Chapter Asset")]
        public static void BakeChapter()
        {
            EnsureFolder(ChapterRoot);
            var chapter = PrototypeContent.CreateSouthChapterCatalog();
            var path = $"{ChapterRoot}/{chapter.ChapterId.Value}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<ChapterAsset>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ChapterAsset>();
                asset.CopyFrom(chapter);
                AssetDatabase.CreateAsset(asset, path);
            }
            else
            {
                asset.CopyFrom(chapter);
                EditorUtility.SetDirty(asset);
            }

            EditorUtility.SetDirty(asset);
            Debug.Log($"[Content] Baked chapter '{chapter.ChapterId.Value}' -> {path} ({chapter.Nodes.Count} nodes).");
        }

        [MenuItem("ShanhaiTD/Content/Validate Levels")]
        public static void ValidateLevels()
        {
            var levels = CollectLevels(out var sources);
            var errors = new List<string>();

            var duplicates = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < levels.Count; index++)
            {
                foreach (var error in ContentValidator.Validate(levels[index]))
                {
                    errors.Add($"{sources[index]}: {error}");
                }

                if (levels[index] != null && levels[index].Id.IsValid && !duplicates.Add(levels[index].Id.Value))
                {
                    errors.Add($"{sources[index]}: duplicated level id '{levels[index].Id.Value}'");
                }
            }

            if (LevelCatalog.TryCreateDefaultChapter(out var chapter))
            {
                foreach (var error in ContentValidator.ValidateChapter(chapter))
                {
                    errors.Add($"chapter: {error}");
                }

                // A playable node without a level asset is the exact failure that the old
                // code fallback used to hide.
                foreach (var node in chapter.Nodes)
                {
                    if (node.IsPlayable && !LevelCatalog.TryLoadLevelAsset(node.LevelId, out _))
                    {
                        errors.Add($"chapter: playable node '{node.DisplayName}' ({node.LevelId}) has no level asset");
                    }
                }
            }
            else
            {
                errors.Add($"chapter: missing {LevelCatalog.ChapterRoot} asset for '{LevelCatalog.DefaultChapterId}'");
            }

            if (errors.Count == 0)
            {
                Debug.Log($"[Content] {levels.Count} level(s) validated, no problems found.");
                return;
            }

            foreach (var error in errors)
            {
                Debug.LogError("[Content] " + error);
            }

            if (Application.isBatchMode)
            {
                throw new InvalidOperationException($"Content validation failed with {errors.Count} problem(s).");
            }
        }

        private static List<PrototypeLevelDefinition> CollectLevels(out List<string> sources)
        {
            var levels = new List<PrototypeLevelDefinition>();
            sources = new List<string>();

            foreach (var levelIdText in LevelCatalog.PlayableLevelIds)
            {
                var levelId = new ContentId(levelIdText);
                if (LevelCatalog.TryLoadLevelAsset(levelId, out var asset))
                {
                    levels.Add(asset.ToDefinition());
                    sources.Add($"asset {AssetDatabase.GetAssetPath(asset)}");
                    continue;
                }

                if (PrototypeContent.TryCreateLevel(levelId, out var level))
                {
                    levels.Add(level);
                    sources.Add($"code {levelIdText}");
                }
            }

            return levels;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parts = folder.Split('/');
            var current = parts[0];
            for (var index = 1; index < parts.Length; index++)
            {
                var next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }

                current = next;
            }
        }
    }
}
