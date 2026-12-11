using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ShanhaiTD.Content
{
    /// <summary>
    /// Immutable tower, guard, enemy and economy balance configuration for deterministic battles.
    /// Authored in <c>BalanceAsset</c> under <c>Resources/Content/Balance</c> so combat tuning
    /// never requires modifying simulation code.
    /// </summary>
    public sealed class TowerBalanceEntry
    {
        private readonly ReadOnlyCollection<TowerLevelStats> _tiers;

        public TowerBalanceEntry(
            TowerDefinition definition,
            IEnumerable<TowerLevelStats> tiers,
            TowerSpecializationDefinition branchA = null,
            TowerSpecializationDefinition branchB = null)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (tiers == null)
            {
                throw new ArgumentNullException(nameof(tiers));
            }

            var copy = new List<TowerLevelStats>(tiers);
            if (copy.Count != 3)
            {
                throw new ArgumentException("A tower balance entry requires exactly 3 upgrade tiers.", nameof(tiers));
            }

            for (var index = 0; index < copy.Count; index++)
            {
                if (copy[index].Level != index + 1)
                {
                    throw new ArgumentException(
                        $"Tower '{definition.Kind}' tier {index} must carry Level={index + 1}.",
                        nameof(tiers));
                }
            }

            var resolvedA = branchA ?? PrototypeContent.CreateDefaultSpecialization(definition.Kind, TowerSpecializationBranch.BranchA);
            var resolvedB = branchB ?? PrototypeContent.CreateDefaultSpecialization(definition.Kind, TowerSpecializationBranch.BranchB);
            if (resolvedA.TowerKind != definition.Kind || resolvedA.Branch != TowerSpecializationBranch.BranchA)
            {
                throw new ArgumentException($"BranchA specialization mismatch for '{definition.Kind}'.", nameof(branchA));
            }

            if (resolvedB.TowerKind != definition.Kind || resolvedB.Branch != TowerSpecializationBranch.BranchB)
            {
                throw new ArgumentException($"BranchB specialization mismatch for '{definition.Kind}'.", nameof(branchB));
            }

            _tiers = copy.AsReadOnly();
            BranchA = resolvedA;
            BranchB = resolvedB;
        }

        public TowerDefinition Definition { get; }

        public IReadOnlyList<TowerLevelStats> Tiers => _tiers;

        public TowerSpecializationDefinition BranchA { get; }

        public TowerSpecializationDefinition BranchB { get; }

        public TowerLevelStats GetTier(int level)
        {
            if (level < 1 || level > _tiers.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            return _tiers[level - 1];
        }

        public TowerSpecializationDefinition GetSpecialization(TowerSpecializationBranch branch)
        {
            switch (branch)
            {
                case TowerSpecializationBranch.BranchA:
                    return BranchA;
                case TowerSpecializationBranch.BranchB:
                    return BranchB;
                default:
                    throw new ArgumentOutOfRangeException(nameof(branch));
            }
        }
    }

    public sealed class BalanceTable
    {
        public const int ExpectedTowerTierCount = 3;

        private readonly TowerBalanceEntry[] _towersByKind;
        private readonly ReadOnlyCollection<TowerBalanceEntry> _towerEntries;
        private readonly GuardLevelStats[] _guardTiers;
        private readonly ReadOnlyCollection<GuardLevelStats> _readOnlyGuardTiers;
        private readonly EnemyDefinition[] _enemiesByKind;
        private readonly ReadOnlyCollection<EnemyDefinition> _enemyEntries;

        public BalanceTable(
            ContentId id,
            string displayName,
            IEnumerable<TowerBalanceEntry> towers,
            IEnumerable<GuardLevelStats> guardTiers,
            IEnumerable<EnemyDefinition> enemies,
            float sellRefundRatio = 0.70f,
            int earlyWaveMinBonus = 4,
            int earlyWaveMaxBonus = 18,
            int earlyWavePerEnemyBonus = 2,
            float skyfireCooldownScale = 1.0f,
            int skyfireBonusDamage = 0,
            float militiaCooldownScale = 1.0f,
            float militiaDurationScale = 1.0f,
            int militiaBonusHealth = 0)
        {
            if (!id.IsValid)
            {
                throw new ArgumentException("A balance table requires a valid id.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A balance table requires a display name.", nameof(displayName));
            }

            if (towers == null)
            {
                throw new ArgumentNullException(nameof(towers));
            }

            if (guardTiers == null)
            {
                throw new ArgumentNullException(nameof(guardTiers));
            }

            if (enemies == null)
            {
                throw new ArgumentNullException(nameof(enemies));
            }

            if (float.IsNaN(sellRefundRatio) || float.IsInfinity(sellRefundRatio) ||
                sellRefundRatio <= 0f || sellRefundRatio > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(sellRefundRatio));
            }

            if (earlyWaveMinBonus < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(earlyWaveMinBonus));
            }

            if (earlyWaveMaxBonus < earlyWaveMinBonus)
            {
                throw new ArgumentOutOfRangeException(nameof(earlyWaveMaxBonus));
            }

            if (earlyWavePerEnemyBonus < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(earlyWavePerEnemyBonus));
            }

            if (float.IsNaN(skyfireCooldownScale) || float.IsInfinity(skyfireCooldownScale) ||
                skyfireCooldownScale <= 0.1f || skyfireCooldownScale > 2.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(skyfireCooldownScale));
            }

            if (skyfireBonusDamage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(skyfireBonusDamage));
            }

            if (float.IsNaN(militiaCooldownScale) || float.IsInfinity(militiaCooldownScale) ||
                militiaCooldownScale <= 0.1f || militiaCooldownScale > 2.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(militiaCooldownScale));
            }

            if (float.IsNaN(militiaDurationScale) || float.IsInfinity(militiaDurationScale) ||
                militiaDurationScale <= 0.2f || militiaDurationScale > 3.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(militiaDurationScale));
            }

            if (militiaBonusHealth < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(militiaBonusHealth));
            }

            var towerKinds = (TowerArchetype[])Enum.GetValues(typeof(TowerArchetype));
            _towersByKind = new TowerBalanceEntry[towerKinds.Length];
            var towerList = new List<TowerBalanceEntry>(towerKinds.Length);
            foreach (var entry in towers)
            {
                if (entry == null)
                {
                    throw new ArgumentException("Tower balance entries cannot contain null.", nameof(towers));
                }

                var slot = (int)entry.Definition.Kind;
                if (slot < 0 || slot >= _towersByKind.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(towers));
                }

                if (_towersByKind[slot] != null)
                {
                    throw new ArgumentException($"Duplicate tower balance entry for '{entry.Definition.Kind}'.", nameof(towers));
                }

                _towersByKind[slot] = entry;
                towerList.Add(entry);
            }

            for (var index = 0; index < _towersByKind.Length; index++)
            {
                if (_towersByKind[index] == null)
                {
                    throw new ArgumentException($"Missing tower balance entry for '{(TowerArchetype)index}'.", nameof(towers));
                }
            }

            var guardList = new List<GuardLevelStats>(guardTiers);
            if (guardList.Count != ExpectedTowerTierCount)
            {
                throw new ArgumentException("Guard balance requires exactly 3 upgrade tiers.", nameof(guardTiers));
            }

            _guardTiers = new GuardLevelStats[ExpectedTowerTierCount];
            for (var index = 0; index < guardList.Count; index++)
            {
                if (guardList[index].Level != index + 1)
                {
                    throw new ArgumentException($"Guard tier {index} must carry Level={index + 1}.", nameof(guardTiers));
                }

                _guardTiers[index] = guardList[index];
            }

            var enemyKinds = (EnemyArchetype[])Enum.GetValues(typeof(EnemyArchetype));
            _enemiesByKind = new EnemyDefinition[enemyKinds.Length];
            var enemyList = new List<EnemyDefinition>(enemyKinds.Length);
            foreach (var enemy in enemies)
            {
                if (enemy == null)
                {
                    throw new ArgumentException("Enemy balance entries cannot contain null.", nameof(enemies));
                }

                var slot = (int)enemy.Kind;
                if (slot < 0 || slot >= _enemiesByKind.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(enemies));
                }

                if (_enemiesByKind[slot] != null)
                {
                    throw new ArgumentException($"Duplicate enemy balance entry for '{enemy.Kind}'.", nameof(enemies));
                }

                _enemiesByKind[slot] = enemy;
                enemyList.Add(enemy);
            }

            for (var index = 0; index < _enemiesByKind.Length; index++)
            {
                if (_enemiesByKind[index] == null)
                {
                    throw new ArgumentException($"Missing enemy balance entry for '{(EnemyArchetype)index}'.", nameof(enemies));
                }
            }

            Id = id;
            DisplayName = displayName;
            SellRefundRatio = sellRefundRatio;
            EarlyWaveMinBonus = earlyWaveMinBonus;
            EarlyWaveMaxBonus = earlyWaveMaxBonus;
            EarlyWavePerEnemyBonus = earlyWavePerEnemyBonus;
            SkyfireCooldownScale = skyfireCooldownScale;
            SkyfireBonusDamage = skyfireBonusDamage;
            MilitiaCooldownScale = militiaCooldownScale;
            MilitiaDurationScale = militiaDurationScale;
            MilitiaBonusHealth = militiaBonusHealth;
            _towerEntries = towerList.AsReadOnly();
            _readOnlyGuardTiers = new ReadOnlyCollection<GuardLevelStats>(_guardTiers);
            _enemyEntries = enemyList.AsReadOnly();
        }

        public static BalanceTable Default => PrototypeContent.DefaultBalance;

        public ContentId Id { get; }

        public string DisplayName { get; }

        public float SellRefundRatio { get; }

        public int EarlyWaveMinBonus { get; }

        public int EarlyWaveMaxBonus { get; }

        public int EarlyWavePerEnemyBonus { get; }

        public float SkyfireCooldownScale { get; }

        public int SkyfireBonusDamage { get; }

        public float MilitiaCooldownScale { get; }

        public float MilitiaDurationScale { get; }

        public int MilitiaBonusHealth { get; }

        public IReadOnlyList<TowerBalanceEntry> Towers => _towerEntries;

        public IReadOnlyList<GuardLevelStats> GuardTiers => _readOnlyGuardTiers;

        public IReadOnlyList<EnemyDefinition> Enemies => _enemyEntries;

        public TowerBalanceEntry GetTowerEntry(TowerArchetype kind)
        {
            var slot = (int)kind;
            if (slot < 0 || slot >= _towersByKind.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            return _towersByKind[slot];
        }

        public TowerDefinition GetTowerDefinition(TowerArchetype kind) => GetTowerEntry(kind).Definition;

        public TowerLevelStats GetTowerStats(TowerArchetype kind, int level) => GetTowerEntry(kind).GetTier(level);

        public TowerSpecializationDefinition GetTowerSpecialization(TowerArchetype kind, TowerSpecializationBranch branch) =>
            GetTowerEntry(kind).GetSpecialization(branch);

        public GuardLevelStats GetGuardStats(int level)
        {
            if (level < 1 || level > _guardTiers.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            return _guardTiers[level - 1];
        }

        public EnemyDefinition GetEnemyDefinition(EnemyArchetype kind)
        {
            var slot = (int)kind;
            if (slot < 0 || slot >= _enemiesByKind.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            return _enemiesByKind[slot];
        }
    }
}
