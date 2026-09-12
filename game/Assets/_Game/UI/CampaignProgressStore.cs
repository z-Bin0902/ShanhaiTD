using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ShanhaiTD.Content;
using ShanhaiTD.Meta;
using UnityEngine;

namespace ShanhaiTD.UI
{
    /// <summary>
    /// Versioned local persistence for the current campaign chapter.
    /// The store keeps one previous valid save as a recovery copy.
    /// </summary>
    public sealed class CampaignProgressStore
    {
        public const int CurrentVersion = 1;

        private const string SaveFileName = "campaign-progress-v1.json";
        private const string BackupSuffix = ".bak";
        private const string TemporarySuffix = ".tmp";

        private readonly string _rootDirectory;

        public CampaignProgressStore(string rootDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
            {
                throw new ArgumentException("A save root directory is required.", nameof(rootDirectory));
            }

            _rootDirectory = Path.GetFullPath(rootDirectory);
            SavePath = Path.Combine(_rootDirectory, SaveFileName);
            BackupPath = SavePath + BackupSuffix;
            TemporaryPath = SavePath + TemporarySuffix;
        }

        public string SavePath { get; }

        public string BackupPath { get; }

        public string TemporaryPath { get; }

        public CampaignProgress LoadOrCreate(CampaignChapterDefinition chapter)
        {
            ValidateChapter(chapter);

            if (TryLoad(SavePath, chapter, out var progress))
            {
                return progress;
            }

            if (TryLoad(BackupPath, chapter, out progress))
            {
                Debug.LogWarning("[Save] Main campaign save was unavailable; recovered the backup.");
                return progress;
            }

            return CreateDefaultProgress(chapter);
        }

        public bool Save(CampaignProgress progress, CampaignChapterDefinition chapter)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            ValidateChapter(chapter);

            try
            {
                Directory.CreateDirectory(_rootDirectory);
                var data = CreateSaveData(progress, chapter);
                var json = JsonUtility.ToJson(data, true);
                WriteTemporaryFile(json);

                if (!File.Exists(SavePath))
                {
                    File.Move(TemporaryPath, SavePath);
                    return true;
                }

                // Never replace a known-good backup with a corrupt main file.
                if (TryLoad(SavePath, chapter, out _))
                {
                    File.Copy(SavePath, BackupPath, true);
                }

                PublishTemporaryFile();
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                Debug.LogWarning($"[Save] Campaign progress could not be saved: {exception.Message}");
                return false;
            }
            finally
            {
                TryDeleteTemporaryFile();
            }
        }

        public static int CalculateTotalStars(
            CampaignProgress progress,
            CampaignChapterDefinition chapter)
        {
            if (progress == null || chapter == null)
            {
                return 0;
            }

            var total = 0;
            for (var index = 0; index < chapter.Nodes.Count; index++)
            {
                total += progress.GetBestStars(chapter.Nodes[index].LevelId);
            }

            return total;
        }

        private static CampaignProgress CreateDefaultProgress(
            CampaignChapterDefinition chapter)
        {
            var progress = new CampaignProgress();
            if (chapter.Nodes.Count > 0)
            {
                progress.Unlock(chapter.Nodes[0].LevelId);
            }

            return progress;
        }

        private static SaveDataV1 CreateSaveData(
            CampaignProgress progress,
            CampaignChapterDefinition chapter)
        {
            var entries = new LevelProgressEntry[chapter.Nodes.Count];
            for (var index = 0; index < chapter.Nodes.Count; index++)
            {
                var levelId = chapter.Nodes[index].LevelId;
                entries[index] = new LevelProgressEntry
                {
                    levelId = levelId.Value,
                    unlocked = progress.IsUnlocked(levelId),
                    bestStars = progress.GetBestStars(levelId)
                };
            }

            return new SaveDataV1
            {
                version = CurrentVersion,
                levels = entries
            };
        }

        private bool TryLoad(
            string path,
            CampaignChapterDefinition chapter,
            out CampaignProgress progress)
        {
            progress = null;
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                var json = File.ReadAllText(path, Encoding.UTF8);
                var data = JsonUtility.FromJson<SaveDataV1>(json);
                return TryRestoreProgress(data, chapter, out progress);
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is ArgumentException ||
                exception is NotSupportedException)
            {
                return false;
            }
        }

        private static bool TryRestoreProgress(
            SaveDataV1 data,
            CampaignChapterDefinition chapter,
            out CampaignProgress progress)
        {
            progress = null;
            if (data == null || data.version != CurrentVersion || data.levels == null)
            {
                return false;
            }

            var knownLevels = new Dictionary<string, ContentId>(StringComparer.Ordinal);
            for (var index = 0; index < chapter.Nodes.Count; index++)
            {
                var levelId = chapter.Nodes[index].LevelId;
                knownLevels.Add(levelId.Value, levelId);
            }

            var seenLevels = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < data.levels.Length; index++)
            {
                var entry = data.levels[index];
                if (entry == null ||
                    string.IsNullOrWhiteSpace(entry.levelId) ||
                    !knownLevels.ContainsKey(entry.levelId) ||
                    !seenLevels.Add(entry.levelId) ||
                    entry.bestStars < 0 ||
                    entry.bestStars > 3 ||
                    (entry.bestStars > 0 && !entry.unlocked))
                {
                    return false;
                }
            }

            progress = CreateDefaultProgress(chapter);
            for (var index = 0; index < data.levels.Length; index++)
            {
                var entry = data.levels[index];
                var levelId = knownLevels[entry.levelId];
                if (entry.unlocked)
                {
                    progress.Unlock(levelId);
                }

                if (entry.bestStars > 0)
                {
                    // Restore the rating without applying progression side effects.
                    progress.RecordResult(levelId, false, entry.bestStars, chapter);
                }
            }

            return true;
        }

        private void WriteTemporaryFile(string json)
        {
            using var stream = new FileStream(
                TemporaryPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None);
            using var writer = new StreamWriter(
                stream,
                new UTF8Encoding(false),
                1024,
                true);
            writer.Write(json);
            writer.Flush();
            stream.Flush(true);
        }

        private void PublishTemporaryFile()
        {
            try
            {
                File.Replace(TemporaryPath, SavePath, null);
            }
            catch (PlatformNotSupportedException)
            {
                File.Copy(TemporaryPath, SavePath, true);
                File.Delete(TemporaryPath);
            }
            catch (IOException)
            {
                File.Copy(TemporaryPath, SavePath, true);
                File.Delete(TemporaryPath);
            }
        }

        private void TryDeleteTemporaryFile()
        {
            try
            {
                if (File.Exists(TemporaryPath))
                {
                    File.Delete(TemporaryPath);
                }
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[Save] Temporary save cleanup failed: {exception.Message}");
            }
        }

        private static void ValidateChapter(CampaignChapterDefinition chapter)
        {
            if (chapter == null)
            {
                throw new ArgumentNullException(nameof(chapter));
            }

            if (chapter.Nodes.Count == 0)
            {
                throw new ArgumentException("A saved chapter requires at least one node.", nameof(chapter));
            }
        }

        [Serializable]
        private sealed class SaveDataV1
        {
            public int version;
            public LevelProgressEntry[] levels;
        }

        [Serializable]
        private sealed class LevelProgressEntry
        {
            public string levelId;
            public bool unlocked;
            public int bestStars;
        }
    }
}
