using System;
using System.Collections.Generic;
using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Content.Authoring
{
    /// <summary>
    /// Designer-facing ScriptableObject for one battle. It stores the same data as
    /// <see cref="PrototypeLevelDefinition"/> but in Unity-serializable arrays, so a level
    /// can be edited in the Inspector and reviewed in a diff. Runtime code keeps using the
    /// immutable definition; <see cref="ToDefinition"/> performs the conversion.
    /// </summary>
    [CreateAssetMenu(menuName = "ShanhaiTD/Level", fileName = "Level")]
    public sealed class LevelAsset : ScriptableObject
    {
        [Serializable]
        public struct PointData
        {
            public float x;
            public float y;
        }

        [Serializable]
        public struct PathData
        {
            public string id;
            public string displayName;
            public PointData[] points;
        }

        [Serializable]
        public struct SpawnData
        {
            public EnemyArchetype kind;
            public int delayTicks;
            public int pathIndex;
        }

        [Serializable]
        public struct WaveData
        {
            public string displayName;
            public int fixedSupply;
            public SpawnData[] spawns;
        }

        [Serializable]
        public struct LandmarkData
        {
            public string id;
            public BattlefieldLandmarkKind kind;
            public string displayName;
            public string actionLabel;
            public string summary;
            public PointData position;
            public int goldCost;
            public int cooldownTicks;
            public bool isOneTimePermanent;
            public float effectRadius;
            public int effectPower;
            public int bonusGold;
        }

        [Header("Identity")]
        [SerializeField] private string levelId = "level.south-01.example";
        [SerializeField] private string displayName = "示例关";
        [TextArea(2, 5)]
        [SerializeField] private string storyLine = "卷上此处一片空白。";
        [TextArea(1, 3)]
        [SerializeField] private string tacticalHint = "先择塔落印，再启妖潮";
        [SerializeField] private string backgroundResource = "Art/Battle/bg_juanjiao_v3";

        [Header("Economy")]
        [SerializeField] private int startingGold = 300;
        [SerializeField] private int startingLives = 20;

        [Header("Layout")]
        [SerializeField] private PathData[] paths = Array.Empty<PathData>();
        [SerializeField] private PointData[] buildSites = Array.Empty<PointData>();
        [SerializeField] private LandmarkData[] landmarks = Array.Empty<LandmarkData>();

        [Header("Waves")]
        [SerializeField] private WaveData[] waves = Array.Empty<WaveData>();

        public string LevelId => levelId;

        /// <summary>Builds the immutable runtime definition. Throws when the asset is malformed.</summary>
        public PrototypeLevelDefinition ToDefinition()
        {
            var runtimePaths = new PrototypePath[paths?.Length ?? 0];
            for (var index = 0; index < runtimePaths.Length; index++)
            {
                var path = paths[index];
                runtimePaths[index] = new PrototypePath(
                    new ContentId(path.id),
                    path.displayName,
                    ToPoints(path.points));
            }

            var runtimeSites = new NormalizedPoint[buildSites?.Length ?? 0];
            for (var index = 0; index < runtimeSites.Length; index++)
            {
                runtimeSites[index] = new NormalizedPoint(buildSites[index].x, buildSites[index].y);
            }

            var runtimeWaves = new WaveDefinition[waves?.Length ?? 0];
            for (var index = 0; index < runtimeWaves.Length; index++)
            {
                var wave = waves[index];
                var spawns = new EnemySpawnDefinition[wave.spawns?.Length ?? 0];
                for (var spawnIndex = 0; spawnIndex < spawns.Length; spawnIndex++)
                {
                    var spawn = wave.spawns[spawnIndex];
                    spawns[spawnIndex] = new EnemySpawnDefinition(spawn.kind, spawn.delayTicks, spawn.pathIndex);
                }

                runtimeWaves[index] = new WaveDefinition(wave.displayName, spawns, wave.fixedSupply);
            }

            IReadOnlyList<BattlefieldLandmarkDefinition> resolvedLandmarks;
            if (landmarks != null && landmarks.Length > 0)
            {
                var arr = new BattlefieldLandmarkDefinition[landmarks.Length];
                for (var i = 0; i < landmarks.Length; i++)
                {
                    var lm = landmarks[i];
                    arr[i] = new BattlefieldLandmarkDefinition(
                        new ContentId(lm.id),
                        lm.kind,
                        lm.displayName,
                        lm.actionLabel,
                        lm.summary,
                        new NormalizedPoint(lm.position.x, lm.position.y),
                        lm.goldCost,
                        lm.cooldownTicks,
                        lm.isOneTimePermanent,
                        lm.effectRadius,
                        lm.effectPower,
                        lm.bonusGold);
                }
                resolvedLandmarks = arr;
            }
            else
            {
                resolvedLandmarks = ResolveDefaultLandmarks(levelId);
            }

            return new PrototypeLevelDefinition(
                new ContentId(levelId),
                displayName,
                storyLine,
                startingGold,
                startingLives,
                runtimePaths,
                runtimeSites,
                runtimeWaves,
                backgroundResource: string.IsNullOrEmpty(backgroundResource) ? null : backgroundResource,
                tacticalHint: tacticalHint,
                landmarks: resolvedLandmarks);
        }

        /// <summary>Replaces this asset's data with a runtime definition (used by the bake menu).</summary>
        public void CopyFrom(PrototypeLevelDefinition level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            levelId = level.Id.Value;
            displayName = level.DisplayName;
            storyLine = level.StoryLine;
            tacticalHint = level.TacticalHint;
            backgroundResource = level.BackgroundResource ?? string.Empty;
            startingGold = level.StartingGold;
            startingLives = level.StartingLives;

            paths = new PathData[level.Paths.Count];
            for (var index = 0; index < paths.Length; index++)
            {
                var path = level.Paths[index];
                var points = new PointData[path.Points.Count];
                for (var pointIndex = 0; pointIndex < points.Length; pointIndex++)
                {
                    points[pointIndex] = new PointData { x = path.Points[pointIndex].X, y = path.Points[pointIndex].Y };
                }

                paths[index] = new PathData { id = path.Id.Value, displayName = path.DisplayName, points = points };
            }

            buildSites = new PointData[level.BuildSites.Count];
            for (var index = 0; index < buildSites.Length; index++)
            {
                buildSites[index] = new PointData { x = level.BuildSites[index].X, y = level.BuildSites[index].Y };
            }

            landmarks = new LandmarkData[level.Landmarks.Count];
            for (var index = 0; index < landmarks.Length; index++)
            {
                var lm = level.Landmarks[index];
                landmarks[index] = new LandmarkData
                {
                    id = lm.Id.Value,
                    kind = lm.Kind,
                    displayName = lm.DisplayName,
                    actionLabel = lm.ActionLabel,
                    summary = lm.Summary,
                    position = new PointData { x = lm.Position.X, y = lm.Position.Y },
                    goldCost = lm.GoldCost,
                    cooldownTicks = lm.CooldownTicks,
                    isOneTimePermanent = lm.IsOneTimePermanent,
                    effectRadius = lm.EffectRadius,
                    effectPower = lm.EffectPower,
                    bonusGold = lm.BonusGold
                };
            }

            waves = new WaveData[level.Waves.Count];
            for (var index = 0; index < waves.Length; index++)
            {
                var wave = level.Waves[index];
                var spawns = new SpawnData[wave.Spawns.Count];
                for (var spawnIndex = 0; spawnIndex < spawns.Length; spawnIndex++)
                {
                    var spawn = wave.Spawns[spawnIndex];
                    spawns[spawnIndex] = new SpawnData
                    {
                        kind = spawn.Kind,
                        delayTicks = spawn.DelayTicks,
                        pathIndex = spawn.PathIndex
                    };
                }

                waves[index] = new WaveData
                {
                    displayName = wave.DisplayName,
                    fixedSupply = wave.FixedSupply,
                    spawns = spawns
                };
            }
        }

        private static IEnumerable<NormalizedPoint> ToPoints(PointData[] source)
        {
            var points = new NormalizedPoint[source?.Length ?? 0];
            for (var index = 0; index < points.Length; index++)
            {
                points[index] = new NormalizedPoint(source[index].x, source[index].y);
            }

            return points;
        }

        private static IReadOnlyList<BattlefieldLandmarkDefinition> ResolveDefaultLandmarks(string id)
        {
            if (PrototypeContent.TryCreateLevel(new ContentId(id), out var authored))
            {
                return authored.Landmarks;
            }
            return Array.Empty<BattlefieldLandmarkDefinition>();
        }
    }
}
