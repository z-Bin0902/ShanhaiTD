using System;
using System.Collections.Generic;

namespace ShanhaiTD.Content
{
    /// <summary>
    /// Structural checks for authored level content and combat balance tables. The immutable
    /// constructors already reject malformed single values; this validator adds the cross-field
    /// rules that a designer can break by editing data and returns every problem at once.
    /// </summary>
    public static class ContentValidator
    {
        public const int MaxSpawnsPerWave = 200;
        public const int MaxWaves = 50;

        public static IReadOnlyList<string> Validate(PrototypeLevelDefinition level)
        {
            var errors = new List<string>();
            if (level == null)
            {
                errors.Add("level is null");
                return errors;
            }

            var prefix = level.Id.IsValid ? level.Id.Value : "<invalid level id>";
            if (!level.Id.IsValid)
            {
                errors.Add("level id is empty");
            }

            if (string.IsNullOrWhiteSpace(level.DisplayName))
            {
                errors.Add($"{prefix}: display name is empty");
            }

            if (string.IsNullOrWhiteSpace(level.StoryLine))
            {
                errors.Add($"{prefix}: story line is empty");
            }

            if (level.StartingGold < 0)
            {
                errors.Add($"{prefix}: starting gold {level.StartingGold} is negative");
            }

            if (level.StartingLives <= 0)
            {
                errors.Add($"{prefix}: starting lives {level.StartingLives} must be positive");
            }

            ValidatePaths(level, prefix, errors);
            ValidateBuildSites(level, prefix, errors);
            ValidateWaves(level, prefix, errors);
            return errors;
        }

        public static IReadOnlyList<string> ValidateAll(IEnumerable<PrototypeLevelDefinition> levels)
        {
            var errors = new List<string>();
            if (levels == null)
            {
                errors.Add("level collection is null");
                return errors;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var level in levels)
            {
                errors.AddRange(Validate(level));
                if (level != null && level.Id.IsValid && !seen.Add(level.Id.Value))
                {
                    errors.Add($"{level.Id.Value}: duplicated level id");
                }
            }

            return errors;
        }

        public static IReadOnlyList<string> ValidateChapter(CampaignChapterDefinition chapter)
        {
            var errors = new List<string>();
            if (chapter == null)
            {
                errors.Add("chapter is null");
                return errors;
            }

            var prefix = chapter.ChapterId.IsValid ? chapter.ChapterId.Value : "<invalid chapter id>";
            if (!chapter.ChapterId.IsValid)
            {
                errors.Add("chapter id is empty");
            }

            if (string.IsNullOrWhiteSpace(chapter.DisplayName))
            {
                errors.Add($"{prefix}: display name is empty");
            }

            if (string.IsNullOrWhiteSpace(chapter.Subtitle))
            {
                errors.Add($"{prefix}: subtitle is empty");
            }

            if (chapter.Nodes == null || chapter.Nodes.Count == 0)
            {
                errors.Add($"{prefix}: chapter has no node");
                return errors;
            }

            var orders = new HashSet<int>();
            var playable = 0;
            for (var index = 0; index < chapter.Nodes.Count; index++)
            {
                var node = chapter.Nodes[index];
                if (node == null)
                {
                    errors.Add($"{prefix}: node {index} is null");
                    continue;
                }

                if (!orders.Add(node.Order))
                {
                    errors.Add($"{prefix}: node '{node.DisplayName}' repeats order {node.Order}");
                }

                if (node.IsPlayable)
                {
                    playable++;
                }
            }

            for (var expected = 1; expected <= chapter.Nodes.Count; expected++)
            {
                if (!orders.Contains(expected))
                {
                    errors.Add($"{prefix}: node order {expected} is missing (orders must run 1..{chapter.Nodes.Count})");
                }
            }

            if (playable == 0)
            {
                errors.Add($"{prefix}: chapter has no playable node");
            }

            return errors;
        }

        public static IReadOnlyList<string> ValidateBalance(BalanceTable balance)
        {
            var errors = new List<string>();
            if (balance == null)
            {
                errors.Add("balance table is null");
                return errors;
            }

            var prefix = balance.Id.IsValid ? balance.Id.Value : "<invalid balance id>";
            if (!balance.Id.IsValid)
            {
                errors.Add("balance id is empty");
            }

            if (string.IsNullOrWhiteSpace(balance.DisplayName))
            {
                errors.Add($"{prefix}: display name is empty");
            }

            foreach (TowerArchetype kind in Enum.GetValues(typeof(TowerArchetype)))
            {
                var def = balance.GetTowerDefinition(kind);
                var l1 = balance.GetTowerStats(kind, 1);
                var l2 = balance.GetTowerStats(kind, 2);
                var l3 = balance.GetTowerStats(kind, 3);

                if (def.Damage != l1.Damage
                    || Math.Abs(def.Range - l1.Range) > 1e-5f
                    || def.CooldownTicks != l1.CooldownTicks
                    || Math.Abs(def.SplashRadius - l1.SplashRadius) > 1e-5f
                    || Math.Abs(def.ArmorPiercing - l1.ArmorPiercing) > 1e-5f
                    || Math.Abs(def.SlowMultiplier - l1.SlowMultiplier) > 1e-5f)
                {
                    errors.Add($"{prefix}: tower '{kind}' definition does not match tier 1 stats");
                }

                if (l1.UpgradeCost <= 0 || l2.UpgradeCost <= 0)
                {
                    errors.Add($"{prefix}: tower '{kind}' tier 1 and tier 2 must define positive upgrade costs");
                }

                if (l3.UpgradeCost != 0)
                {
                    errors.Add($"{prefix}: tower '{kind}' max tier 3 must carry UpgradeCost=0 (got {l3.UpgradeCost})");
                }

                if (l2.Damage < l1.Damage || l3.Damage < l2.Damage)
                {
                    errors.Add($"{prefix}: tower '{kind}' damage regresses across tiers ({l1.Damage}->{l2.Damage}->{l3.Damage})");
                }

                if (l2.Range + 1e-5f < l1.Range || l3.Range + 1e-5f < l2.Range)
                {
                    errors.Add($"{prefix}: tower '{kind}' range regresses across tiers ({l1.Range:0.###}->{l2.Range:0.###}->{l3.Range:0.###})");
                }

                var entry = balance.GetTowerEntry(kind);
                foreach (var spec in new[] { entry.BranchA, entry.BranchB })
                {
                    if (spec == null)
                    {
                        errors.Add($"{prefix}: tower '{kind}' has a null Level-4 specialization");
                        continue;
                    }

                    if (spec.SpecializationCost <= 0)
                    {
                        errors.Add($"{prefix}: tower '{kind}' specialization '{spec.Branch}' must define positive cost");
                    }

                    if (spec.Damage < l3.Damage)
                    {
                        errors.Add($"{prefix}: tower '{kind}' specialization '{spec.DisplayName}' damage ({spec.Damage}) regresses below Lv.3 ({l3.Damage})");
                    }

                    if (spec.Range + 1e-5f < l3.Range)
                    {
                        errors.Add($"{prefix}: tower '{kind}' specialization '{spec.DisplayName}' range ({spec.Range:0.###}) regresses below Lv.3 ({l3.Range:0.###})");
                    }

                    if (spec.SkillCooldownTicks < 30)
                    {
                        errors.Add($"{prefix}: tower '{kind}' specialization '{spec.DisplayName}' skill cooldown ({spec.SkillCooldownTicks}) must be at least 1 second (30 ticks)");
                    }
                }

                if (entry.BranchA != null && entry.BranchB != null && entry.BranchA.SkillKind == entry.BranchB.SkillKind)
                {
                    errors.Add($"{prefix}: tower '{kind}' BranchA and BranchB must unlock distinct tower skills");
                }
            }

            var g1 = balance.GetGuardStats(1);
            var g2 = balance.GetGuardStats(2);
            var g3 = balance.GetGuardStats(3);
            if (g2.MaxHealth < g1.MaxHealth || g3.MaxHealth < g2.MaxHealth)
            {
                errors.Add($"{prefix}: guard maxHealth regresses across tiers ({g1.MaxHealth}->{g2.MaxHealth}->{g3.MaxHealth})");
            }

            if (g2.Armor < g1.Armor || g3.Armor < g2.Armor)
            {
                errors.Add($"{prefix}: guard armor regresses across tiers ({g1.Armor}->{g2.Armor}->{g3.Armor})");
            }

            if (g2.RespawnDurationTicks > g1.RespawnDurationTicks || g3.RespawnDurationTicks > g2.RespawnDurationTicks)
            {
                errors.Add($"{prefix}: guard respawn duration increases on higher tiers ({g1.RespawnDurationTicks}->{g2.RespawnDurationTicks}->{g3.RespawnDurationTicks})");
            }

            return errors;
        }

        private static void ValidatePaths(PrototypeLevelDefinition level, string prefix, List<string> errors)
        {
            if (level.Paths == null || level.Paths.Count == 0)
            {
                errors.Add($"{prefix}: no enemy path");
                return;
            }

            for (var pathIndex = 0; pathIndex < level.Paths.Count; pathIndex++)
            {
                var path = level.Paths[pathIndex];
                if (path == null)
                {
                    errors.Add($"{prefix}: path {pathIndex} is null");
                    continue;
                }

                if (!path.Id.IsValid)
                {
                    errors.Add($"{prefix}: path {pathIndex} has an empty id");
                }

                if (string.IsNullOrWhiteSpace(path.DisplayName))
                {
                    errors.Add($"{prefix}: path {pathIndex} has an empty name");
                }

                if (path.Points == null || path.Points.Count < 2)
                {
                    errors.Add($"{prefix}: path {pathIndex} needs at least two points");
                    continue;
                }

                // The constructor only rejects *consecutive* duplicates, so a path that loops
                // back onto an earlier point still needs a review: it usually means a typo.
                for (var pointIndex = 0; pointIndex < path.Points.Count; pointIndex++)
                {
                    for (var otherIndex = pointIndex + 1; otherIndex < path.Points.Count; otherIndex++)
                    {
                        var first = path.Points[pointIndex];
                        var second = path.Points[otherIndex];
                        if (Math.Abs(first.X - second.X) < 1e-5f && Math.Abs(first.Y - second.Y) < 1e-5f)
                        {
                            errors.Add($"{prefix}: path {pathIndex} repeats point {pointIndex} at {otherIndex} " +
                                       $"({first.X:0.###},{first.Y:0.###})");
                        }
                    }
                }
            }
        }

        private static void ValidateBuildSites(PrototypeLevelDefinition level, string prefix, List<string> errors)
        {
            if (level.BuildSites == null || level.BuildSites.Count == 0)
            {
                errors.Add($"{prefix}: no build site");
                return;
            }

            for (var first = 0; first < level.BuildSites.Count; first++)
            {
                for (var second = first + 1; second < level.BuildSites.Count; second++)
                {
                    var a = level.BuildSites[first];
                    var b = level.BuildSites[second];
                    if (Math.Abs(a.X - b.X) < 1e-4f && Math.Abs(a.Y - b.Y) < 1e-4f)
                    {
                        errors.Add($"{prefix}: build sites {first} and {second} share the same position");
                    }
                }
            }
        }

        private static void ValidateWaves(PrototypeLevelDefinition level, string prefix, List<string> errors)
        {
            if (level.Waves == null || level.Waves.Count == 0)
            {
                errors.Add($"{prefix}: no wave");
                return;
            }

            if (level.Waves.Count > MaxWaves)
            {
                errors.Add($"{prefix}: {level.Waves.Count} waves exceed the supported maximum {MaxWaves}");
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            for (var waveIndex = 0; waveIndex < level.Waves.Count; waveIndex++)
            {
                var wave = level.Waves[waveIndex];
                if (wave == null)
                {
                    errors.Add($"{prefix}: wave {waveIndex} is null");
                    continue;
                }

                var label = string.IsNullOrWhiteSpace(wave.DisplayName) ? $"#{waveIndex}" : wave.DisplayName;
                if (string.IsNullOrWhiteSpace(wave.DisplayName))
                {
                    errors.Add($"{prefix}: wave {waveIndex} has an empty name");
                }
                else if (!names.Add(wave.DisplayName))
                {
                    errors.Add($"{prefix}: wave name '{label}' is duplicated");
                }

                if (wave.FixedSupply < 0)
                {
                    errors.Add($"{prefix}: wave '{label}' has negative supply {wave.FixedSupply}");
                }

                if (wave.Spawns == null || wave.Spawns.Count == 0)
                {
                    errors.Add($"{prefix}: wave '{label}' has no spawn");
                    continue;
                }

                if (wave.Spawns.Count > MaxSpawnsPerWave)
                {
                    errors.Add($"{prefix}: wave '{label}' has {wave.Spawns.Count} spawns, above {MaxSpawnsPerWave}");
                }

                for (var spawnIndex = 0; spawnIndex < wave.Spawns.Count; spawnIndex++)
                {
                    var spawn = wave.Spawns[spawnIndex];
                    if (spawn.DelayTicks < 0)
                    {
                        errors.Add($"{prefix}: wave '{label}' spawn {spawnIndex} has negative delay {spawn.DelayTicks}");
                    }

                    if (spawn.PathIndex < 0 || spawn.PathIndex >= level.Paths.Count)
                    {
                        errors.Add($"{prefix}: wave '{label}' spawn {spawnIndex} targets path {spawn.PathIndex}, " +
                                   $"but the level has {level.Paths.Count} path(s)");
                    }
                }
            }
        }
    }
}
