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

    /// <summary>Presentation cues emitted by the deterministic combat simulation.</summary>
    public enum PrototypeCombatEventKind
    {
        TowerFired,
        SoldierAttacked,
        EnemyCounterattacked,
        EnemyHit,
        EnemyDied,
        SoldierHit,
        SoldierDied
    }

    /// <summary>
    /// An immutable combat cue. Positions are captured when the event occurs so presentation can
    /// build delayed projectiles and impacts without depending on later entity movement.
    /// </summary>
    public readonly struct PrototypeCombatEvent
    {
        internal PrototypeCombatEvent(
            PrototypeCombatEventKind kind,
            int tickNumber,
            EntityId sourceEntityId,
            EntityId targetEntityId,
            int towerSiteIndex,
            TowerArchetype? towerKind,
            NormalizedPoint sourcePosition,
            NormalizedPoint targetPosition,
            int damage,
            float range,
            float splashRadius)
        {
            Kind = kind;
            TickNumber = tickNumber;
            SourceEntityId = sourceEntityId;
            TargetEntityId = targetEntityId;
            TowerSiteIndex = towerSiteIndex;
            TowerKind = towerKind;
            SourcePosition = sourcePosition;
            TargetPosition = targetPosition;
            Damage = damage;
            Range = range;
            SplashRadius = splashRadius;
        }

        public PrototypeCombatEventKind Kind { get; }

        public int TickNumber { get; }

        public EntityId SourceEntityId { get; }

        public EntityId TargetEntityId { get; }

        /// <summary>The firing tower's build-site index, or -1 for entity-to-entity events.</summary>
        public int TowerSiteIndex { get; }

        public TowerArchetype? TowerKind { get; }

        public NormalizedPoint SourcePosition { get; }

        public NormalizedPoint TargetPosition { get; }

        /// <summary>Damage actually applied to the target after mitigation and overkill clamping.</summary>
        public int Damage { get; }

        public float Range { get; }

        public float SplashRadius { get; }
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

    /// <summary>A presentation-safe snapshot for one guard fielded by a barracks.</summary>
    public sealed class PrototypeGuardState
    {
        internal PrototypeGuardState(
            EntityId id,
            int siteIndex,
            int slotIndex,
            int pathIndex,
            float rallyPathProgress,
            NormalizedPoint rallyPosition,
            int level,
            int maxHealth,
            int armor,
            int attackDamage,
            int attackCooldownTicks,
            int respawnDurationTicks)
        {
            Id = id;
            SiteIndex = siteIndex;
            SlotIndex = slotIndex;
            PathIndex = pathIndex;
            RallyPathProgress = rallyPathProgress;
            RallyPosition = rallyPosition;
            Position = rallyPosition;
            Level = level;
            MaxHealth = maxHealth;
            Health = maxHealth;
            Armor = armor;
            AttackDamage = attackDamage;
            AttackCooldownTicks = attackCooldownTicks;
            RespawnDurationTicks = respawnDurationTicks;
            IsAlive = true;
        }

        public EntityId Id { get; }

        public int SiteIndex { get; }

        public int SlotIndex { get; }

        public int PathIndex { get; private set; }

        public float RallyPathProgress { get; private set; }

        public NormalizedPoint RallyPosition { get; private set; }

        internal void SetRally(int pathIndex, float rallyPathProgress, NormalizedPoint rallyPosition)
        {
            PathIndex = pathIndex;
            RallyPathProgress = rallyPathProgress;
            RallyPosition = rallyPosition;
            if (!IsEngaged)
            {
                Position = rallyPosition;
            }
        }

        /// <summary>The current logical contact point; it is the rally point while idle.</summary>
        public NormalizedPoint Position { get; private set; }

        public int Level { get; private set; }

        public int Health { get; private set; }

        public int MaxHealth { get; private set; }

        public int Armor { get; private set; }

        public int AttackDamage { get; private set; }

        public int AttackCooldownTicks { get; private set; }

        public int AttackCooldownRemainingTicks { get; private set; }

        public int RespawnDurationTicks { get; private set; }

        public int RespawnRemainingTicks { get; private set; }

        public bool IsAlive { get; private set; }

        public EntityId TargetEnemyId { get; private set; }

        public bool IsEngaged => IsAlive && TargetEnemyId.IsValid;

        internal int EnemyAttackCooldownRemainingTicks { get; private set; }

        internal void ApplyLevel(
            int level,
            int maxHealth,
            int armor,
            int attackDamage,
            int attackCooldownTicks,
            int respawnDurationTicks)
        {
            var missingHealth = Math.Max(0, MaxHealth - Health);
            Level = level;
            MaxHealth = maxHealth;
            Armor = armor;
            AttackDamage = attackDamage;
            AttackCooldownTicks = attackCooldownTicks;
            RespawnDurationTicks = respawnDurationTicks;
            if (IsAlive)
            {
                Health = Math.Max(1, MaxHealth - missingHealth);
            }
            else
            {
                RespawnRemainingTicks = Math.Min(RespawnRemainingTicks, RespawnDurationTicks);
            }
        }

        internal void TickCooldowns()
        {
            if (AttackCooldownRemainingTicks > 0)
            {
                AttackCooldownRemainingTicks--;
            }

            if (EnemyAttackCooldownRemainingTicks > 0)
            {
                EnemyAttackCooldownRemainingTicks--;
            }
        }

        internal void Engage(EntityId enemyId, NormalizedPoint contactPosition)
        {
            TargetEnemyId = enemyId;
            Position = contactPosition;
        }

        internal void ReleaseTarget()
        {
            TargetEnemyId = EntityId.None;
            Position = RallyPosition;
            EnemyAttackCooldownRemainingTicks = 0;
        }

        internal void StartAttackCooldown()
        {
            AttackCooldownRemainingTicks = Math.Max(1, AttackCooldownTicks);
        }

        internal void StartEnemyAttackCooldown(int ticks)
        {
            EnemyAttackCooldownRemainingTicks = Math.Max(1, ticks);
        }

        internal void TakeDamage(int rawDamage)
        {
            if (!IsAlive || rawDamage <= 0)
            {
                return;
            }

            Health = Math.Max(0, Health - Math.Max(1, rawDamage - Armor));
            if (Health > 0)
            {
                return;
            }

            IsAlive = false;
            RespawnRemainingTicks = RespawnDurationTicks;
            AttackCooldownRemainingTicks = 0;
            ReleaseTarget();
        }

        internal void TickRespawn()
        {
            if (IsAlive)
            {
                return;
            }

            if (RespawnRemainingTicks > 0)
            {
                RespawnRemainingTicks--;
            }

            if (RespawnRemainingTicks > 0)
            {
                return;
            }

            IsAlive = true;
            Health = MaxHealth;
            Position = RallyPosition;
            TargetEnemyId = EntityId.None;
            AttackCooldownRemainingTicks = 0;
            EnemyAttackCooldownRemainingTicks = 0;
        }
    }

    /// <summary>
    /// A small, deterministic, engine-independent tower-defense battle. Presentation calls
    /// <see cref="Tick"/> at a fixed rate and renders the exposed read-only state.
    /// </summary>
    public sealed class PrototypeBattle
    {
        public const int MaxTowerLevel = 3;

        public const int GuardsPerBarracks = 3;

        /// <summary>Compatibility constant retained for older presentation/tests; aura slow is no longer used.</summary>
        public const float MinSlowMultiplierFloor = 0.5f;

        private const uint DefaultSeed = 0x5A17u;
        private const double DistanceEpsilon = 1e-9;
        private const double BattlefieldAspectYScale = 9d / 16d;
        public const double MaxBarracksRallyRadius = 0.24d;
        private const double GuardEngagementRadius = 0.070d;
        private const double GuardFormationSpacing = 0.017d;
        private const int EnemyMeleeCooldownTicks = 24;

        private readonly List<PrototypeEnemyState> _enemies = new List<PrototypeEnemyState>();
        private readonly List<PrototypeEnemyState> _livingEnemies = new List<PrototypeEnemyState>();
        private readonly ReadOnlyCollection<PrototypeEnemyState> _readOnlyLivingEnemies;
        private readonly Dictionary<EntityId, PrototypeEnemyState> _enemyById =
            new Dictionary<EntityId, PrototypeEnemyState>();
        private readonly List<PrototypeEnemyState> _splashCandidates = new List<PrototypeEnemyState>(16);
        private readonly ReadOnlyCollection<PrototypeEnemyState> _readOnlyEnemies;
        private readonly List<PrototypeTowerState> _towers = new List<PrototypeTowerState>();
        private readonly ReadOnlyCollection<PrototypeTowerState> _readOnlyTowers;
        private readonly List<PrototypeGuardState> _guards = new List<PrototypeGuardState>();
        private readonly ReadOnlyCollection<PrototypeGuardState> _readOnlyGuards;
        private readonly List<PrototypeCombatEvent> _combatEvents = new List<PrototypeCombatEvent>();
        private readonly ReadOnlyCollection<PrototypeCombatEvent> _readOnlyCombatEvents;
        private readonly double[][] _pathSegmentLengths;
        private readonly double[][] _pathCumulativeLengths;
        private readonly double[] _pathLengths;

        private ulong _nextEntityValue = 1;
        private ulong _nextGuardEntityValue = ulong.MaxValue;
        private int _activeWaveIndex = -1;
        private int _nextSpawnIndex;
        private int _spawnDelayRemaining;

        public PrototypeBattle(
            PrototypeLevelDefinition level,
            uint seed = DefaultSeed,
            BalanceTable balance = null)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            if (level.Paths == null || level.Paths.Count == 0)
            {
                throw new ArgumentException("A battle level requires at least one path.", nameof(level));
            }

            Balance = balance ?? BalanceTable.Default;
            _readOnlyEnemies = _enemies.AsReadOnly();
            _readOnlyLivingEnemies = _livingEnemies.AsReadOnly();
            _readOnlyTowers = _towers.AsReadOnly();
            _readOnlyGuards = _guards.AsReadOnly();
            _readOnlyCombatEvents = _combatEvents.AsReadOnly();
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
                    var deltaY = ((double)to.Y - from.Y) * BattlefieldAspectYScale;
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

        public BalanceTable Balance { get; }

        public uint Seed { get; }

        public IReadOnlyList<PrototypeEnemyState> Enemies => _readOnlyEnemies;

        /// <summary>Compact hot-path view containing only currently living enemies in spawn order.</summary>
        public IReadOnlyList<PrototypeEnemyState> LivingEnemies => _readOnlyLivingEnemies;

        public int LivingEnemyCount => _livingEnemies.Count;

        public IReadOnlyList<PrototypeTowerState> Towers => _readOnlyTowers;

        public IReadOnlyList<PrototypeGuardState> Guards => _readOnlyGuards;

        /// <summary>
        /// Ordered presentation cues accumulated since the last explicit clear or consume call.
        /// Calling <see cref="Tick"/> never clears this collection.
        /// </summary>
        public IReadOnlyList<PrototypeCombatEvent> CombatEvents => _readOnlyCombatEvents;

        public int TickNumber { get; private set; }

        public int Gold { get; private set; }

        public int Lives { get; private set; }

        /// <summary>One-based number of the most recently started wave; zero before battle start.</summary>
        public int CurrentWaveNumber { get; private set; }

        public int TotalWaves => Level.Waves.Count;

        public bool CanStartWave => Outcome == PrototypeBattleOutcome.InProgress
            && !IsWaveActive
            && CurrentWaveNumber < TotalWaves;

        /// <summary>
        /// True when the active wave has finished spawning all entries, living enemies remain on
        /// the field, and at least one subsequent wave can be called early for bonus supply.
        /// </summary>
        public bool CanCallWaveEarly => Outcome == PrototypeBattleOutcome.InProgress
            && IsWaveActive
            && CurrentWaveNumber < TotalWaves
            && _activeWaveIndex >= 0
            && _nextSpawnIndex >= Level.Waves[_activeWaveIndex].Spawns.Count
            && HasLivingEnemies();

        public bool IsWaveActive { get; private set; }

        public PrototypeBattleOutcome Outcome { get; private set; }

        public void ClearCombatEvents()
        {
            _combatEvents.Clear();
        }

        /// <summary>Returns a stable event batch and removes those events from the pending queue.</summary>
        public PrototypeCombatEvent[] ConsumeCombatEvents()
        {
            if (_combatEvents.Count == 0)
            {
                return Array.Empty<PrototypeCombatEvent>();
            }

            var events = _combatEvents.ToArray();
            _combatEvents.Clear();
            return events;
        }

        /// <summary>
        /// Drains pending combat events into a caller-owned reusable list without allocating an array.
        /// </summary>
        public int ConsumeCombatEvents(List<PrototypeCombatEvent> destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            destination.Clear();
            var count = _combatEvents.Count;
            if (count == 0)
            {
                return 0;
            }

            destination.AddRange(_combatEvents);
            _combatEvents.Clear();
            return count;
        }

        public int GetBuildCost(TowerArchetype kind) => Balance.GetTowerDefinition(kind).Cost;

        public static int GetTowerCost(TowerArchetype kind)
        {
            return BalanceTable.Default.GetTowerDefinition(kind).Cost;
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
                definition = Balance.GetTowerDefinition(kind);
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
            var tower = new PrototypeTowerState(siteIndex, kind, definition.Cost);
            _towers.Add(tower);
            if (kind == TowerArchetype.SheBing)
            {
                SpawnGuardsForTower(tower);
            }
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

            var currentStats = Balance.GetTowerStats(tower.Kind, tower.Level);
            if (currentStats.UpgradeCost <= 0 || Gold < currentStats.UpgradeCost)
            {
                return false;
            }

            Gold -= currentStats.UpgradeCost;
            tower.TotalInvested += currentStats.UpgradeCost;
            tower.Level++;
            if (tower.Kind == TowerArchetype.SheBing)
            {
                RefreshGuardsForTower(tower);
            }
            return true;
        }

        /// <summary>
        /// Removes the tower on a site and refunds the configured share of the total invested gold.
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

            var ratio = Math.Round(Balance.SellRefundRatio, 4);
            var refund = (int)Math.Floor((tower.TotalInvested * ratio) + DistanceEpsilon);
            Gold += refund;
            _towers.Remove(tower);
            RemoveGuardsAtSite(siteIndex);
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

        /// <summary>
        /// Calls the next wave before current enemies are cleared, immediately settling the
        /// outgoing wave's fixed supply plus an early-drum bonus proportional to remaining threats.
        /// </summary>
        public bool TryCallWaveEarly(out int bonusGold)
        {
            bonusGold = 0;
            if (!CanCallWaveEarly)
            {
                return false;
            }

            var outgoingWave = Level.Waves[_activeWaveIndex];
            if (outgoingWave.FixedSupply > 0)
            {
                Gold += outgoingWave.FixedSupply;
            }

            var livingCount = _livingEnemies.Count;
            bonusGold = Math.Min(
                Balance.EarlyWaveMaxBonus,
                Math.Max(Balance.EarlyWaveMinBonus, livingCount * Balance.EarlyWavePerEnemyBonus));
            Gold += bonusGold;

            _activeWaveIndex = CurrentWaveNumber;
            CurrentWaveNumber++;
            _nextSpawnIndex = 0;
            IsWaveActive = true;
            var nextWave = Level.Waves[_activeWaveIndex];
            _spawnDelayRemaining = nextWave.Spawns.Count == 0 ? 0 : nextWave.Spawns[0].DelayTicks;
            return true;
        }

        /// <summary>
        /// Projects a player-chosen point onto the nearest road segment within barracks command
        /// radius and repositions that barracks' three guards around the new rally anchor.
        /// </summary>
        public bool TrySetRallyPoint(int siteIndex, NormalizedPoint desiredPoint)
        {
            if (Outcome != PrototypeBattleOutcome.InProgress
                || siteIndex < 0
                || siteIndex >= Level.BuildSites.Count)
            {
                return false;
            }

            var tower = FindTowerAt(siteIndex);
            if (tower == null || tower.Kind != TowerArchetype.SheBing)
            {
                return false;
            }

            var towerSite = Level.BuildSites[siteIndex];
            FindClosestRallyPoint(
                desiredPoint,
                out var pathIndex,
                out var pathProgress,
                out var projectedPosition,
                out var tangentX,
                out var tangentY);

            var distFromTowerSq = MetricDistanceSquared(
                (double)towerSite.X - projectedPosition.X,
                (double)towerSite.Y - projectedPosition.Y);
            if (distFromTowerSq > (MaxBarracksRallyRadius * MaxBarracksRallyRadius) + DistanceEpsilon)
            {
                return false;
            }

            for (var index = 0; index < _guards.Count; index++)
            {
                var guard = _guards[index];
                if (guard.SiteIndex != siteIndex)
                {
                    continue;
                }

                var slotPos = OffsetGuardRallyPosition(projectedPosition, tangentX, tangentY, guard.SlotIndex);
                guard.ReleaseTarget();
                guard.SetRally(pathIndex, pathProgress, slotPos);
            }

            return true;
        }

        public void Tick()
        {
            if (Outcome != PrototypeBattleOutcome.InProgress)
            {
                return;
            }

            TickNumber++;

            if (IsWaveActive)
            {
                SpawnEnemiesDueThisTick();
            }

            UpdateGuards();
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
            var definition = Balance.GetEnemyDefinition(kind);
            if (_nextEntityValue == 0)
            {
                throw new InvalidOperationException("The prototype battle exhausted its entity id space.");
            }

            var enemy = new PrototypeEnemyState(
                new EntityId(_nextEntityValue++),
                kind,
                definition.MaxHealth,
                pathIndex);
            _enemies.Add(enemy);
            _livingEnemies.Add(enemy);
            _enemyById[enemy.Id] = enemy;
        }

        private void SpawnGuardsForTower(PrototypeTowerState tower)
        {
            FindClosestRallyPoint(
                Level.BuildSites[tower.SiteIndex],
                out var pathIndex,
                out var pathProgress,
                out var projectedPosition,
                out var tangentX,
                out var tangentY);
            GetGuardLevelStats(
                tower.Level,
                out var maxHealth,
                out var armor,
                out var attackDamage,
                out var attackCooldownTicks,
                out var respawnDurationTicks);

            for (var slotIndex = 0; slotIndex < GuardsPerBarracks; slotIndex++)
            {
                if (_nextGuardEntityValue == 0 || _nextGuardEntityValue <= _nextEntityValue)
                {
                    throw new InvalidOperationException("The prototype battle exhausted its guard entity id space.");
                }

                var rallyPosition = OffsetGuardRallyPosition(projectedPosition, tangentX, tangentY, slotIndex);
                _guards.Add(new PrototypeGuardState(
                    new EntityId(_nextGuardEntityValue--),
                    tower.SiteIndex,
                    slotIndex,
                    pathIndex,
                    pathProgress,
                    rallyPosition,
                    tower.Level,
                    maxHealth,
                    armor,
                    attackDamage,
                    attackCooldownTicks,
                    respawnDurationTicks));
            }
        }

        private void RefreshGuardsForTower(PrototypeTowerState tower)
        {
            GetGuardLevelStats(
                tower.Level,
                out var maxHealth,
                out var armor,
                out var attackDamage,
                out var attackCooldownTicks,
                out var respawnDurationTicks);
            for (var index = 0; index < _guards.Count; index++)
            {
                var guard = _guards[index];
                if (guard.SiteIndex == tower.SiteIndex)
                {
                    guard.ApplyLevel(
                        tower.Level,
                        maxHealth,
                        armor,
                        attackDamage,
                        attackCooldownTicks,
                        respawnDurationTicks);
                }
            }
        }

        private void RemoveGuardsAtSite(int siteIndex)
        {
            for (var index = _guards.Count - 1; index >= 0; index--)
            {
                if (_guards[index].SiteIndex == siteIndex)
                {
                    _guards.RemoveAt(index);
                }
            }
        }

        private void GetGuardLevelStats(
            int level,
            out int maxHealth,
            out int armor,
            out int attackDamage,
            out int attackCooldownTicks,
            out int respawnDurationTicks)
        {
            var towerStats = Balance.GetTowerStats(TowerArchetype.SheBing, level);
            var guardStats = Balance.GetGuardStats(level);
            attackDamage = towerStats.Damage;
            attackCooldownTicks = towerStats.CooldownTicks;
            maxHealth = guardStats.MaxHealth;
            armor = guardStats.Armor;
            respawnDurationTicks = guardStats.RespawnDurationTicks;
        }

        private void UpdateGuards()
        {
            for (var guardIndex = 0; guardIndex < _guards.Count; guardIndex++)
            {
                var guard = _guards[guardIndex];
                if (!guard.IsAlive)
                {
                    guard.TickRespawn();
                    continue;
                }

                guard.TickCooldowns();
                var target = FindEnemyById(guard.TargetEnemyId);
                if (!CanGuardEngage(guard, target))
                {
                    guard.ReleaseTarget();
                    target = FindGuardTarget(guard);
                }

                if (target == null)
                {
                    continue;
                }

                guard.Engage(target.Id, GetPathPosition(target.PathIndex, target.PathProgress));
                if (guard.AttackCooldownRemainingTicks == 0)
                {
                    ApplyGuardDamage(target, guard);
                    guard.StartAttackCooldown();
                }

                if (!target.IsAlive)
                {
                    guard.ReleaseTarget();
                    continue;
                }

                if (guard.EnemyAttackCooldownRemainingTicks == 0)
                {
                    ApplyEnemyCounterattack(target, guard);
                    if (guard.IsAlive)
                    {
                        guard.StartEnemyAttackCooldown(EnemyMeleeCooldownTicks);
                    }
                }
            }
        }

        public PrototypeEnemyState FindEnemyById(EntityId id)
        {
            if (!id.IsValid)
            {
                return null;
            }

            return _enemyById.TryGetValue(id, out var enemy) ? enemy : null;
        }

        private bool CanGuardEngage(PrototypeGuardState guard, PrototypeEnemyState enemy)
        {
            return enemy != null
                && enemy.IsAlive
                && enemy.Kind != EnemyArchetype.MoYa
                && DistanceSquared(guard.RallyPosition, enemy.PathIndex, enemy.PathProgress)
                    <= (GuardEngagementRadius * GuardEngagementRadius) + DistanceEpsilon;
        }

        private PrototypeEnemyState FindGuardTarget(PrototypeGuardState guard)
        {
            PrototypeEnemyState best = null;
            for (var index = 0; index < _livingEnemies.Count; index++)
            {
                var candidate = _livingEnemies[index];
                if (!CanGuardEngage(guard, candidate) || IsEnemyAssignedToAnotherGuard(candidate.Id, guard.Id))
                {
                    continue;
                }

                if (HasExitPriority(candidate, best))
                {
                    best = candidate;
                }
            }

            return best;
        }

        private bool IsEnemyAssignedToAnotherGuard(EntityId enemyId, EntityId guardId)
        {
            for (var index = 0; index < _guards.Count; index++)
            {
                var other = _guards[index];
                if (other.Id != guardId && other.IsAlive && other.TargetEnemyId == enemyId)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyGuardDamage(PrototypeEnemyState enemy, PrototypeGuardState guard)
        {
            var enemyDefinition = Balance.GetEnemyDefinition(enemy.Kind);
            var towerStats = Balance.GetTowerStats(TowerArchetype.SheBing, guard.Level);
            var piercing = Math.Max(0f, Math.Min(1f, towerStats.ArmorPiercing));
            var remainingArmor = enemyDefinition.Armor * (1f - piercing);
            var damage = Math.Min(enemy.Health, Math.Max(1, (int)Math.Floor(guard.AttackDamage - remainingArmor)));
            var targetPosition = GetPathPosition(enemy.PathIndex, enemy.PathProgress);
            AddCombatEvent(
                PrototypeCombatEventKind.SoldierAttacked,
                guard.Id,
                enemy.Id,
                guard.Position,
                targetPosition,
                damage);
            var killed = enemy.TakeDamage(damage);
            AddCombatEvent(
                PrototypeCombatEventKind.EnemyHit,
                guard.Id,
                enemy.Id,
                guard.Position,
                targetPosition,
                damage);
            if (killed)
            {
                _livingEnemies.Remove(enemy);
                Gold += enemyDefinition.Bounty;
                AddCombatEvent(
                    PrototypeCombatEventKind.EnemyDied,
                    guard.Id,
                    enemy.Id,
                    guard.Position,
                    targetPosition,
                    damage);
            }
        }

        private void ApplyEnemyCounterattack(PrototypeEnemyState enemy, PrototypeGuardState guard)
        {
            var sourcePosition = GetPathPosition(enemy.PathIndex, enemy.PathProgress);
            var targetPosition = guard.Position;
            var rawDamage = Balance.GetEnemyDefinition(enemy.Kind).MeleeDamage;
            var damage = Math.Min(guard.Health, Math.Max(1, rawDamage - guard.Armor));
            AddCombatEvent(
                PrototypeCombatEventKind.EnemyCounterattacked,
                enemy.Id,
                guard.Id,
                sourcePosition,
                targetPosition,
                damage);
            guard.TakeDamage(rawDamage);
            AddCombatEvent(
                PrototypeCombatEventKind.SoldierHit,
                enemy.Id,
                guard.Id,
                sourcePosition,
                targetPosition,
                damage);
            if (!guard.IsAlive)
            {
                AddCombatEvent(
                    PrototypeCombatEventKind.SoldierDied,
                    enemy.Id,
                    guard.Id,
                    sourcePosition,
                    targetPosition,
                    damage);
            }
        }

        private void UpdateTowers()
        {
            for (var towerIndex = 0; towerIndex < _towers.Count; towerIndex++)
            {
                var tower = _towers[towerIndex];
                if (tower.Kind == TowerArchetype.SheBing)
                {
                    // Barracks damage is dealt by its guards at their contact point.
                    tower.CooldownRemainingTicks = 0;
                    continue;
                }

                if (tower.CooldownRemainingTicks > 0)
                {
                    tower.CooldownRemainingTicks--;
                }

                if (tower.CooldownRemainingTicks > 0)
                {
                    continue;
                }

                var towerStats = Balance.GetTowerStats(tower.Kind, tower.Level);
                var target = FindClosestToExitTarget(tower, towerStats.Range);
                if (target == null)
                {
                    continue;
                }

                var targetPosition = GetPathPosition(target.PathIndex, target.PathProgress);
                var primaryDamage = CalculateTowerDamage(target, towerStats);
                AddCombatEvent(
                    PrototypeCombatEventKind.TowerFired,
                    EntityId.None,
                    target.Id,
                    Level.BuildSites[tower.SiteIndex],
                    targetPosition,
                    primaryDamage,
                    tower.SiteIndex,
                    tower.Kind,
                    towerStats.Range,
                    towerStats.SplashRadius);

                if (tower.Kind == TowerArchetype.SuiHuo && towerStats.SplashRadius > 0f)
                {
                    ApplySplashDamage(target, towerStats, tower);
                }
                else
                {
                    ApplyTowerDamage(target, towerStats, tower);
                }

                tower.CooldownRemainingTicks = Math.Max(1, towerStats.CooldownTicks);
            }
        }

        private PrototypeEnemyState FindClosestToExitTarget(PrototypeTowerState tower, float range)
        {
            var towerPosition = Level.BuildSites[tower.SiteIndex];
            var rangeSquared = (double)range * range;
            PrototypeEnemyState best = null;

            for (var index = 0; index < _livingEnemies.Count; index++)
            {
                var candidate = _livingEnemies[index];
                if (!candidate.IsAlive
                    || (tower.Kind == TowerArchetype.SuiHuo && candidate.Kind == EnemyArchetype.MoYa)
                    || DistanceSquared(towerPosition, candidate.PathIndex, candidate.PathProgress) > rangeSquared + DistanceEpsilon)
                {
                    continue;
                }

                if (HasExitPriority(candidate, best))
                {
                    best = candidate;
                }
            }

            return best;
        }

        private bool HasExitPriority(PrototypeEnemyState candidate, PrototypeEnemyState current)
        {
            if (current == null) return true;

            // Route percentages cannot be compared across roads of different lengths.
            // Use the authoritative travelled distance, not its rounded display fraction.
            var candidateRemaining = _pathLengths[candidate.PathIndex] - candidate.TravelledDistance;
            var currentRemaining = _pathLengths[current.PathIndex] - current.TravelledDistance;
            var difference = candidateRemaining - currentRemaining;
            return difference < -DistanceEpsilon
                || (Math.Abs(difference) <= DistanceEpsilon && candidate.Id.CompareTo(current.Id) < 0);
        }

        private void ApplySplashDamage(
            PrototypeEnemyState primary,
            TowerLevelStats towerStats,
            PrototypeTowerState tower)
        {
            var center = GetPathPosition(primary.PathIndex, primary.PathProgress);
            var splashRadiusSquared = (double)towerStats.SplashRadius * towerStats.SplashRadius;
            _splashCandidates.Clear();
            for (var index = 0; index < _livingEnemies.Count; index++)
            {
                var candidate = _livingEnemies[index];
                if (!candidate.IsAlive || (tower.Kind == TowerArchetype.SuiHuo && candidate.Kind == EnemyArchetype.MoYa))
                {
                    continue;
                }

                var candidatePosition = GetPathPosition(candidate.PathIndex, candidate.PathProgress);
                var deltaX = (double)candidatePosition.X - center.X;
                var deltaY = ((double)candidatePosition.Y - center.Y) * BattlefieldAspectYScale;
                if ((deltaX * deltaX) + (deltaY * deltaY) <= splashRadiusSquared + DistanceEpsilon)
                {
                    _splashCandidates.Add(candidate);
                }
            }

            for (var index = 0; index < _splashCandidates.Count; index++)
            {
                ApplyTowerDamage(_splashCandidates[index], towerStats, tower);
            }
            _splashCandidates.Clear();
        }

        private void ApplyTowerDamage(
            PrototypeEnemyState enemy,
            TowerLevelStats towerStats,
            PrototypeTowerState tower)
        {
            var enemyDefinition = Balance.GetEnemyDefinition(enemy.Kind);
            var damage = CalculateTowerDamage(enemy, towerStats);
            var targetPosition = GetPathPosition(enemy.PathIndex, enemy.PathProgress);
            var killed = enemy.TakeDamage(damage);
            AddCombatEvent(
                PrototypeCombatEventKind.EnemyHit,
                EntityId.None,
                enemy.Id,
                Level.BuildSites[tower.SiteIndex],
                targetPosition,
                damage,
                tower.SiteIndex,
                tower.Kind,
                towerStats.Range,
                towerStats.SplashRadius);
            if (killed)
            {
                _livingEnemies.Remove(enemy);
                Gold += enemyDefinition.Bounty;
                AddCombatEvent(
                    PrototypeCombatEventKind.EnemyDied,
                    EntityId.None,
                    enemy.Id,
                    Level.BuildSites[tower.SiteIndex],
                    targetPosition,
                    damage,
                    tower.SiteIndex,
                    tower.Kind,
                    towerStats.Range,
                    towerStats.SplashRadius);
            }
        }

        private int CalculateTowerDamage(PrototypeEnemyState enemy, TowerLevelStats tower)
        {
            var enemyDefinition = Balance.GetEnemyDefinition(enemy.Kind);
            var piercing = Math.Max(0f, Math.Min(1f, tower.ArmorPiercing));
            var remainingArmor = enemyDefinition.Armor * (1f - piercing);
            return Math.Min(enemy.Health, Math.Max(1, (int)Math.Floor(tower.Damage - remainingArmor)));
        }

        private void AddCombatEvent(
            PrototypeCombatEventKind kind,
            EntityId sourceEntityId,
            EntityId targetEntityId,
            NormalizedPoint sourcePosition,
            NormalizedPoint targetPosition,
            int damage,
            int towerSiteIndex = -1,
            TowerArchetype? towerKind = null,
            float range = 0f,
            float splashRadius = 0f)
        {
            _combatEvents.Add(new PrototypeCombatEvent(
                kind,
                TickNumber,
                sourceEntityId,
                targetEntityId,
                towerSiteIndex,
                towerKind,
                sourcePosition,
                targetPosition,
                damage,
                range,
                splashRadius));
        }

        private void MoveEnemiesAndResolveLeaks()
        {
            for (var enemyIndex = 0; enemyIndex < _livingEnemies.Count;)
            {
                var enemy = _livingEnemies[enemyIndex];
                if (!enemy.IsAlive)
                {
                    _livingEnemies.RemoveAt(enemyIndex);
                    continue;
                }

                if (IsEnemyBlocked(enemy.Id))
                {
                    enemyIndex++;
                    continue;
                }

                var definition = Balance.GetEnemyDefinition(enemy.Kind);
                enemy.Advance(definition.SpeedPerTick, _pathLengths[enemy.PathIndex]);
                if (enemy.PathProgress < 1f)
                {
                    enemyIndex++;
                    continue;
                }

                enemy.Leak();
                _livingEnemies.RemoveAt(enemyIndex);
                Lives = Math.Max(0, Lives - definition.LeakDamage);
                if (Lives == 0)
                {
                    Outcome = PrototypeBattleOutcome.Defeat;
                    return;
                }
            }
        }

        private bool IsEnemyBlocked(EntityId enemyId)
        {
            for (var index = 0; index < _guards.Count; index++)
            {
                var guard = _guards[index];
                if (guard.IsAlive && guard.TargetEnemyId == enemyId)
                {
                    return true;
                }
            }

            return false;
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

        private bool HasLivingEnemies() => _livingEnemies.Count > 0;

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

        private void FindClosestRallyPoint(
            NormalizedPoint site,
            out int bestPathIndex,
            out float bestPathProgress,
            out NormalizedPoint bestPosition,
            out double bestTangentX,
            out double bestTangentY)
        {
            bestPathIndex = 0;
            bestPathProgress = 0f;
            bestPosition = Level.Paths[0].Points[0];
            bestTangentX = 1d;
            bestTangentY = 0d;
            var bestDistanceSquared = double.MaxValue;

            for (var pathIndex = 0; pathIndex < Level.Paths.Count; pathIndex++)
            {
                var points = Level.Paths[pathIndex].Points;
                for (var segmentIndex = 0; segmentIndex < points.Count - 1; segmentIndex++)
                {
                    var from = points[segmentIndex];
                    var to = points[segmentIndex + 1];
                    var deltaX = (double)to.X - from.X;
                    var deltaY = ((double)to.Y - from.Y) * BattlefieldAspectYScale;
                    var segmentLengthSquared = (deltaX * deltaX) + (deltaY * deltaY);
                    var fromToSiteX = (double)site.X - from.X;
                    var fromToSiteY = ((double)site.Y - from.Y) * BattlefieldAspectYScale;
                    var along = Math.Max(0d, Math.Min(1d,
                        ((fromToSiteX * deltaX) + (fromToSiteY * deltaY)) / segmentLengthSquared));
                    var projectedX = from.X + (((double)to.X - from.X) * along);
                    var projectedY = from.Y + (((double)to.Y - from.Y) * along);
                    var distanceSquared = MetricDistanceSquared(
                        (double)site.X - projectedX,
                        (double)site.Y - projectedY);
                    if (distanceSquared >= bestDistanceSquared - DistanceEpsilon)
                    {
                        continue;
                    }

                    var segmentLength = _pathSegmentLengths[pathIndex][segmentIndex];
                    bestDistanceSquared = distanceSquared;
                    bestPathIndex = pathIndex;
                    bestPathProgress = (float)((_pathCumulativeLengths[pathIndex][segmentIndex]
                        + (segmentLength * along)) / _pathLengths[pathIndex]);
                    bestPosition = new NormalizedPoint((float)projectedX, (float)projectedY);
                    bestTangentX = deltaX / segmentLength;
                    bestTangentY = deltaY / segmentLength;
                }
            }
        }

        private static NormalizedPoint OffsetGuardRallyPosition(
            NormalizedPoint center,
            double tangentX,
            double tangentY,
            int slotIndex)
        {
            double offsetX;
            double offsetY;
            switch (slotIndex)
            {
                case 0:
                    offsetX = -tangentY * GuardFormationSpacing;
                    offsetY = tangentX * GuardFormationSpacing;
                    break;
                case 1:
                    offsetX = tangentY * GuardFormationSpacing;
                    offsetY = -tangentX * GuardFormationSpacing;
                    break;
                default:
                    offsetX = -tangentX * GuardFormationSpacing;
                    offsetY = -tangentY * GuardFormationSpacing;
                    break;
            }

            return new NormalizedPoint(
                (float)Math.Max(0d, Math.Min(1d, center.X + offsetX)),
                (float)Math.Max(0d, Math.Min(1d, center.Y + (offsetY / BattlefieldAspectYScale))));
        }

        private double DistanceSquared(NormalizedPoint point, int pathIndex, float pathProgress)
        {
            var pathPosition = GetPathPosition(pathIndex, pathProgress);
            var deltaX = (double)point.X - pathPosition.X;
            var deltaY = (double)point.Y - pathPosition.Y;
            return MetricDistanceSquared(deltaX, deltaY);
        }

        private static double MetricDistanceSquared(double deltaX, double deltaY)
        {
            var scaledY = deltaY * BattlefieldAspectYScale;
            return (deltaX * deltaX) + (scaledY * scaledY);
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
