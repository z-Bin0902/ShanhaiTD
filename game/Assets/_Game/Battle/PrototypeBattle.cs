using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ShanhaiTD.Content;
using ShanhaiTD.Core;

namespace ShanhaiTD.Battle
{
    public enum PrototypeBattleOutcome
    {
        InProgress,
        Victory,
        Defeat
    }

    /// <summary>A presentation-safe snapshot object for one enemy.</summary>
    public sealed class PrototypeEnemyState
    {
        internal PrototypeEnemyState(
            EntityId id,
            EnemyArchetype kind,
            int maxHealth,
            int pathIndex)
        {
            Id = id;
            Kind = kind;
            MaxHealth = maxHealth;
            Health = maxHealth;
            PathIndex = pathIndex;
            IsAlive = true;
        }

        public EntityId Id { get; }

        public EnemyArchetype Kind { get; }

        /// <summary>Index of the level route this enemy walks (its entry path).</summary>
        public int PathIndex { get; }

        public float PathProgress { get; private set; }

        public int Health { get; private set; }

        public int MaxHealth { get; }

        public bool IsAlive { get; private set; }

        internal double TravelledDistance { get; private set; }

        internal void Advance(double distance, double totalPathLength)
        {
            TravelledDistance = Math.Min(totalPathLength, TravelledDistance + Math.Max(0d, distance));
            PathProgress = totalPathLength <= 0d
                ? 1f
                : (float)Math.Min(1d, TravelledDistance / totalPathLength);
        }

        internal bool TakeDamage(int damage)
        {
            if (!IsAlive || damage <= 0)
            {
                return false;
            }

            Health = Math.Max(0, Health - damage);
            if (Health > 0)
            {
                return false;
            }

            IsAlive = false;
            return true;
        }

        internal void Leak()
        {
            PathProgress = 1f;
            IsAlive = false;
        }
    }

    /// <summary>A presentation-safe snapshot object for one built tower.</summary>
    public sealed class PrototypeTowerState
    {
        internal PrototypeTowerState(int siteIndex, TowerArchetype kind, int buildCost)
        {
            SiteIndex = siteIndex;
            Kind = kind;
            Level = 1;
            TotalInvested = buildCost;
        }

        public int SiteIndex { get; }

        public TowerArchetype Kind { get; }

        public int Level { get; internal set; }

        /// <summary>Build cost plus all upgrade fees spent; the basis for sell refunds.</summary>
        public int TotalInvested { get; internal set; }

        public int CooldownRemainingTicks { get; internal set; }
    }

    /// <summary>
    /// A small, deterministic, engine-independent tower-defense battle. Presentation calls
    /// <see cref="Tick"/> at a fixed rate and renders the exposed read-only state.
    /// </summary>
    public sealed class PrototypeBattle
    {
        public const int MaxTowerLevel = 3;

        private const uint DefaultSeed = 0x5A17u;
        private const double DistanceEpsilon = 1e-9;

        private readonly List<PrototypeEnemyState> _enemies = new List<PrototypeEnemyState>();
        private readonly ReadOnlyCollection<PrototypeEnemyState> _readOnlyEnemies;
        private readonly List<PrototypeTowerState> _towers = new List<PrototypeTowerState>();
        private readonly ReadOnlyCollection<PrototypeTowerState> _readOnlyTowers;
        private readonly double[][] _pathSegmentLengths;
        private readonly double[][] _pathCumulativeLengths;
        private readonly double[] _pathLengths;

        private ulong _nextEntityValue = 1;
        private int _activeWaveIndex = -1;
        private int _nextSpawnIndex;
        private int _spawnDelayRemaining;

        public PrototypeBattle(PrototypeLevelDefinition level, uint seed = DefaultSeed)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            if (level.Paths == null || level.Paths.Count == 0)
            {
                throw new ArgumentException("A battle level requires at least one path.", nameof(level));
            }

            _readOnlyEnemies = _enemies.AsReadOnly();
            _readOnlyTowers = _towers.AsReadOnly();
            Seed = seed;
            Gold = level.StartingGold;
            Lives = level.StartingLives;

            _pathSegmentLengths = new double[level.Paths.Count][];
            _pathCumulativeLengths = new double[level.Paths.Count][];
            _pathLengths = new double[level.Paths.Count];

            for (var pathIndex = 0; pathIndex < level.Paths.Count; pathIndex++)
            {
                var path = level.Paths[pathIndex];
                if (path.Points.Count < 2)
                {
                    throw new ArgumentException("Each level path requires at least two points.", nameof(level));
                }

                var segments = new double[path.Points.Count - 1];
                var cumulative = new double[path.Points.Count];
                var accumulatedLength = 0d;
                for (var index = 0; index < segments.Length; index++)
                {
                    var from = path.Points[index];
                    var to = path.Points[index + 1];
                    var deltaX = (double)to.X - from.X;
                    var deltaY = (double)to.Y - from.Y;
                    var segmentLength = Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));
                    if (segmentLength <= DistanceEpsilon)
                    {
                        throw new ArgumentException("Consecutive path points must be distinct.", nameof(level));
                    }

                    segments[index] = segmentLength;
                    accumulatedLength += segmentLength;
                    cumulative[index + 1] = accumulatedLength;
                }

                _pathSegmentLengths[pathIndex] = segments;
                _pathCumulativeLengths[pathIndex] = cumulative;
                _pathLengths[pathIndex] = accumulatedLength;
            }

            if (Lives <= 0)
            {
                Lives = 0;
                Outcome = PrototypeBattleOutcome.Defeat;
            }
            else if (TotalWaves == 0)
            {
                Outcome = PrototypeBattleOutcome.Victory;
            }
        }

        public PrototypeLevelDefinition Level { get; }

        public uint Seed { get; }

        public IReadOnlyList<PrototypeEnemyState> Enemies => _readOnlyEnemies;

        public IReadOnlyList<PrototypeTowerState> Towers => _readOnlyTowers;

        public int Gold { get; private set; }

        public int Lives { get; private set; }

        /// <summary>One-based number of the most recently started wave; zero before battle start.</summary>
        public int CurrentWaveNumber { get; private set; }

        public int TotalWaves => Level.Waves.Count;

        public bool CanStartWave => Outcome == PrototypeBattleOutcome.InProgress
            && !IsWaveActive
            && CurrentWaveNumber < TotalWaves;

        public bool IsWaveActive { get; private set; }

        public PrototypeBattleOutcome Outcome { get; private set; }

        public static int GetTowerCost(TowerArchetype kind)
        {
            return PrototypeContent.GetTowerDefinition(kind).Cost;
        }

        public bool TryBuildTower(int siteIndex, TowerArchetype kind)
        {
            if (Outcome != PrototypeBattleOutcome.InProgress
                || siteIndex < 0
                || siteIndex >= Level.BuildSites.Count)
            {
                return false;
            }

            TowerDefinition definition;
            try
            {
                definition = PrototypeContent.GetTowerDefinition(kind);
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }

            for (var index = 0; index < _towers.Count; index++)
            {
                if (_towers[index].SiteIndex == siteIndex)
                {
                    return false;
                }
            }

            if (definition.Cost < 0 || Gold < definition.Cost)
            {
                return false;
            }

            Gold -= definition.Cost;
            _towers.Add(new PrototypeTowerState(siteIndex, kind, definition.Cost));
            return true;
        }

        /// <summary>
        /// Upgrades the tower on a site to its next tier. Rejected at max level, when the
        /// site is empty, or when the upgrade cost exceeds the current gold.
        /// </summary>
        public bool TryUpgradeTower(int siteIndex)
        {
            if (Outcome != PrototypeBattleOutcome.InProgress
                || siteIndex < 0
                || siteIndex >= Level.BuildSites.Count)
            {
                return false;
            }

            var tower = FindTowerAt(siteIndex);
            if (tower == null || tower.Level >= MaxTowerLevel)
            {
                return false;
            }

            var currentStats = PrototypeContent.GetTowerStats(tower.Kind, tower.Level);
            if (currentStats.UpgradeCost <= 0 || Gold < currentStats.UpgradeCost)
            {
                return false;
            }

            Gold -= currentStats.UpgradeCost;
            tower.TotalInvested += currentStats.UpgradeCost;
            tower.Level++;
            return true;
        }

        /// <summary>
        /// Removes the tower on a site and refunds 70% of the total invested gold.
        /// Returns the refund, or -1 when the site is empty or invalid.
        /// </summary>
        public int SellTower(int siteIndex)
        {
            if (Outcome != PrototypeBattleOutcome.InProgress
                || siteIndex < 0
                || siteIndex >= Level.BuildSites.Count)
            {
                return -1;
            }

            var tower = FindTowerAt(siteIndex);
            if (tower == null)
            {
                return -1;
            }

            var refund = (int)(tower.TotalInvested * 0.7);
            Gold += refund;
            _towers.Remove(tower);
            return refund;
        }

        public bool TryStartNextWave()
        {
            if (!CanStartWave)
            {
                return false;
            }

            _activeWaveIndex = CurrentWaveNumber;
            CurrentWaveNumber++;
            _nextSpawnIndex = 0;
            IsWaveActive = true;

            var wave = Level.Waves[_activeWaveIndex];
            _spawnDelayRemaining = wave.Spawns.Count == 0 ? 0 : wave.Spawns[0].DelayTicks;
            return true;
        }

        public void Tick()
        {
            if (Outcome != PrototypeBattleOutcome.InProgress)
            {
                return;
            }

            if (IsWaveActive)
            {
                SpawnEnemiesDueThisTick();
            }

            UpdateTowers();
            MoveEnemiesAndResolveLeaks();

            if (Outcome == PrototypeBattleOutcome.Defeat)
            {
                return;
            }

            ResolveWaveCompletion();
        }

        private void SpawnEnemiesDueThisTick()
        {
            var wave = Level.Waves[_activeWaveIndex];
            if (_nextSpawnIndex >= wave.Spawns.Count)
            {
                return;
            }

            if (_spawnDelayRemaining > 0)
            {
                _spawnDelayRemaining--;
                return;
            }

            // Consecutive zero-delay entries intentionally arrive together and preserve authoring order.
            while (_nextSpawnIndex < wave.Spawns.Count && _spawnDelayRemaining == 0)
            {
                var spawn = wave.Spawns[_nextSpawnIndex];
                SpawnEnemy(spawn.Kind, spawn.PathIndex);
                _nextSpawnIndex++;

                if (_nextSpawnIndex < wave.Spawns.Count)
                {
                    _spawnDelayRemaining = wave.Spawns[_nextSpawnIndex].DelayTicks;
                }
            }
        }

        private void SpawnEnemy(EnemyArchetype kind, int pathIndex)
        {
            var definition = PrototypeContent.GetEnemyDefinition(kind);
            if (_nextEntityValue == 0)
            {
                throw new InvalidOperationException("The prototype battle exhausted its entity id space.");
            }

            _enemies.Add(new PrototypeEnemyState(
                new EntityId(_nextEntityValue++),
                kind,
                definition.MaxHealth,
                pathIndex));
        }

        private void UpdateTowers()
        {
            for (var towerIndex = 0; towerIndex < _towers.Count; towerIndex++)
            {
                var tower = _towers[towerIndex];
                if (tower.CooldownRemainingTicks > 0)
                {
                    tower.CooldownRemainingTicks--;
                }

                if (tower.CooldownRemainingTicks > 0)
                {
                    continue;
                }

                var towerStats = PrototypeContent.GetTowerStats(tower.Kind, tower.Level);
                var target = FindClosestToExitTarget(tower, towerStats.Range);
                if (target == null)
                {
                    continue;
                }

                if (tower.Kind == TowerArchetype.SuiHuo && towerStats.SplashRadius > 0f)
                {
                    ApplySplashDamage(target, towerStats);
                }
                else
                {
                    ApplyTowerDamage(target, towerStats);
                }

                tower.CooldownRemainingTicks = Math.Max(1, towerStats.CooldownTicks);
            }
        }

        private PrototypeEnemyState FindClosestToExitTarget(PrototypeTowerState tower, float range)
        {
            var towerPosition = Level.BuildSites[tower.SiteIndex];
            var rangeSquared = (double)range * range;
            PrototypeEnemyState best = null;

            for (var index = 0; index < _enemies.Count; index++)
            {
                var candidate = _enemies[index];
                if (!candidate.IsAlive
                    || DistanceSquared(towerPosition, candidate.PathIndex, candidate.PathProgress) > rangeSquared + DistanceEpsilon)
                {
                    continue;
                }

                if (best == null
                    || candidate.PathProgress > best.PathProgress
                    || (candidate.PathProgress.Equals(best.PathProgress) && candidate.Id.CompareTo(best.Id) < 0))
                {
                    best = candidate;
                }
            }

            return best;
        }

        private void ApplySplashDamage(PrototypeEnemyState primary, TowerLevelStats tower)
        {
            var center = GetPathPosition(primary.PathIndex, primary.PathProgress);
            var splashRadiusSquared = (double)tower.SplashRadius * tower.SplashRadius;
            for (var index = 0; index < _enemies.Count; index++)
            {
                var candidate = _enemies[index];
                if (!candidate.IsAlive)
                {
                    continue;
                }

                var candidatePosition = GetPathPosition(candidate.PathIndex, candidate.PathProgress);
                var deltaX = (double)candidatePosition.X - center.X;
                var deltaY = (double)candidatePosition.Y - center.Y;
                if ((deltaX * deltaX) + (deltaY * deltaY) <= splashRadiusSquared + DistanceEpsilon)
                {
                    ApplyTowerDamage(candidate, tower);
                }
            }
        }

        private void ApplyTowerDamage(PrototypeEnemyState enemy, TowerLevelStats tower)
        {
            var enemyDefinition = PrototypeContent.GetEnemyDefinition(enemy.Kind);
            var piercing = Math.Max(0f, Math.Min(1f, tower.ArmorPiercing));
            var remainingArmor = enemyDefinition.Armor * (1f - piercing);
            var damage = Math.Max(1, (int)Math.Floor(tower.Damage - remainingArmor));
            if (enemy.TakeDamage(damage))
            {
                Gold += enemyDefinition.Bounty;
            }
        }

        private void MoveEnemiesAndResolveLeaks()
        {
            for (var enemyIndex = 0; enemyIndex < _enemies.Count; enemyIndex++)
            {
                var enemy = _enemies[enemyIndex];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                var definition = PrototypeContent.GetEnemyDefinition(enemy.Kind);
                var speedMultiplier = GetBarracksSlowMultiplier(enemy);
                enemy.Advance(definition.SpeedPerTick * speedMultiplier, _pathLengths[enemy.PathIndex]);
                if (enemy.PathProgress < 1f)
                {
                    continue;
                }

                enemy.Leak();
                Lives = Math.Max(0, Lives - definition.LeakDamage);
                if (Lives == 0)
                {
                    Outcome = PrototypeBattleOutcome.Defeat;
                    return;
                }
            }
        }

        private float GetBarracksSlowMultiplier(PrototypeEnemyState enemy)
        {
            var multiplier = 1f;
            for (var towerIndex = 0; towerIndex < _towers.Count; towerIndex++)
            {
                var tower = _towers[towerIndex];
                if (tower.Kind != TowerArchetype.SheBing)
                {
                    continue;
                }

                var stats = PrototypeContent.GetTowerStats(tower.Kind, tower.Level);
                var towerPosition = Level.BuildSites[tower.SiteIndex];
                var rangeSquared = (double)stats.Range * stats.Range;
                if (DistanceSquared(towerPosition, enemy.PathIndex, enemy.PathProgress) <= rangeSquared + DistanceEpsilon)
                {
                    multiplier = Math.Min(multiplier, Math.Max(0f, Math.Min(1f, stats.SlowMultiplier)));
                }
            }

            return multiplier;
        }

        private void ResolveWaveCompletion()
        {
            if (!IsWaveActive)
            {
                return;
            }

            var wave = Level.Waves[_activeWaveIndex];
            if (_nextSpawnIndex < wave.Spawns.Count || HasLivingEnemies())
            {
                return;
            }

            IsWaveActive = false;
            _activeWaveIndex = -1;
            _nextSpawnIndex = 0;
            _spawnDelayRemaining = 0;

            // Fixed supply is the ~30% non-enemy share of the economy; awarding it on wave
            // clear keeps the pacing readable and prevents early snowball failure.
            if (wave.FixedSupply > 0)
            {
                Gold += wave.FixedSupply;
            }

            if (CurrentWaveNumber >= TotalWaves)
            {
                Outcome = PrototypeBattleOutcome.Victory;
            }
        }

        private bool HasLivingEnemies()
        {
            for (var index = 0; index < _enemies.Count; index++)
            {
                if (_enemies[index].IsAlive)
                {
                    return true;
                }
            }

            return false;
        }

        private PrototypeTowerState FindTowerAt(int siteIndex)
        {
            for (var index = 0; index < _towers.Count; index++)
            {
                if (_towers[index].SiteIndex == siteIndex)
                {
                    return _towers[index];
                }
            }

            return null;
        }

        private double DistanceSquared(NormalizedPoint point, int pathIndex, float pathProgress)
        {
            var pathPosition = GetPathPosition(pathIndex, pathProgress);
            var deltaX = (double)point.X - pathPosition.X;
            var deltaY = (double)point.Y - pathPosition.Y;
            return (deltaX * deltaX) + (deltaY * deltaY);
        }

        private NormalizedPoint GetPathPosition(int pathIndex, float progress)
        {
            var points = Level.Paths[pathIndex].Points;
            if (progress <= 0f)
            {
                return points[0];
            }

            if (progress >= 1f)
            {
                return points[points.Count - 1];
            }

            var segments = _pathSegmentLengths[pathIndex];
            var cumulative = _pathCumulativeLengths[pathIndex];
            var distance = progress * _pathLengths[pathIndex];
            for (var segmentIndex = 0; segmentIndex < segments.Length; segmentIndex++)
            {
                var segmentEnd = cumulative[segmentIndex + 1];
                if (distance > segmentEnd && segmentIndex < segments.Length - 1)
                {
                    continue;
                }

                var from = points[segmentIndex];
                var to = points[segmentIndex + 1];
                var segmentProgress = (distance - cumulative[segmentIndex]) / segments[segmentIndex];
                return new NormalizedPoint(
                    (float)(from.X + ((to.X - from.X) * segmentProgress)),
                    (float)(from.Y + ((to.Y - from.Y) * segmentProgress)));
            }

            return points[points.Count - 1];
        }
    }
}
