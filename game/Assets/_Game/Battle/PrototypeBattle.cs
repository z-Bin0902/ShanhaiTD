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

    /// <summary>Player-triggered tactical scroll seals available during live combat.</summary>
    public enum PrototypeActiveSkillKind
    {
        SkyfireSeal = 0,
        MilitiaCall = 1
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
        SoldierDied,
        SkyfireCast,
        MilitiaSummoned,
        TowerSkillTriggered,
        LandmarkTriggered,
        BossSkillTriggered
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
            : this(
                kind,
                tickNumber,
                sourceEntityId,
                targetEntityId,
                towerSiteIndex,
                towerKind,
                sourcePosition,
                targetPosition,
                damage,
                range,
                splashRadius,
                TowerSpecializationSkillKind.None)
        {
        }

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
            float splashRadius,
            TowerSpecializationSkillKind towerSkillKind)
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
            TowerSkillKind = towerSkillKind;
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

        public TowerSpecializationSkillKind TowerSkillKind { get; }
    }

    /// <summary>A presentation-safe snapshot object for one enemy.</summary>
    public sealed class PrototypeEnemyState
    {
        internal PrototypeEnemyState(
            EntityId id,
            EnemyArchetype kind,
            int maxHealth,
            int baseArmor,
            int pathIndex)
        {
            Id = id;
            Kind = kind;
            MaxHealth = maxHealth;
            BaseArmor = baseArmor;
            Health = maxHealth;
            PathIndex = pathIndex;
            IsAlive = true;
            BossPulseTimerTicks = kind == EnemyArchetype.JiuWei ? 165 : 0;
        }

        public EntityId Id { get; }

        public EnemyArchetype Kind { get; }

        /// <summary>Index of the level route this enemy walks (its entry path).</summary>
        public int PathIndex { get; }

        public float PathProgress { get; private set; }

        public int Health { get; private set; }

        public int MaxHealth { get; }

        public bool IsAlive { get; private set; }

        /// <summary>Remaining ticks during which Skyfire Seal strips 100% of this enemy's armor for all attackers.</summary>
        public int ArmorSunderRemainingTicks { get; private set; }

        /// <summary>Remaining ticks of the armor-pierced exposure mark applied when SiLing penetrates armor.</summary>
        public int ArmorBreakMarkRemainingTicks { get; private set; }

        /// <summary>True while this enemy's armor is completely sundered for all towers and guards.</summary>
        public bool IsArmorSundered => IsAlive && ArmorSunderRemainingTicks > 0;

        public int BaseArmor { get; }

        public int EffectiveArmor => IsArmorSundered ? 0 : BaseArmor;

        public bool HasArmorPierceMark => IsAlive && ArmorBreakMarkRemainingTicks > 0;

        public int SlowRemainingTicks { get; private set; }

        public float ActiveSlowMultiplier { get; private set; } = 1f;

        public int StunRemainingTicks { get; private set; }

        public int BurnRemainingTicks { get; private set; }

        public int BurnDamagePerPulse { get; private set; }

        internal int BurnSourceSiteIndex { get; private set; } = -1;

        public bool IsSlowed => IsAlive && SlowRemainingTicks > 0 && ActiveSlowMultiplier < 0.999f;

        public bool IsStunned => IsAlive && StunRemainingTicks > 0;

        public bool IsBurning => IsAlive && BurnRemainingTicks > 0;

        public bool IsBoss => Kind == EnemyArchetype.JiuWei;

        public bool IsBossEnraged { get; private set; }

        internal int BossPulseTimerTicks { get; set; }

        internal double TravelledDistance { get; private set; }

        internal void ApplyArmorSunder(int durationTicks)
        {
            if (IsAlive && BaseArmor > 0 && durationTicks > ArmorSunderRemainingTicks)
            {
                ArmorSunderRemainingTicks = durationTicks;
            }
        }

        internal void MarkArmorPierced(int durationTicks)
        {
            if (IsAlive && BaseArmor > 0 && durationTicks > ArmorBreakMarkRemainingTicks)
            {
                ArmorBreakMarkRemainingTicks = durationTicks;
            }
        }

        internal void ApplySlow(float multiplier, int durationTicks)
        {
            if (!IsAlive || durationTicks <= 0)
            {
                return;
            }

            var clamped = Math.Max(0.15f, Math.Min(1f, multiplier));
            if (clamped >= 0.999f)
            {
                return;
            }

            if (SlowRemainingTicks <= 0 || clamped <= ActiveSlowMultiplier)
            {
                ActiveSlowMultiplier = clamped;
                SlowRemainingTicks = Math.Max(SlowRemainingTicks, durationTicks);
            }
        }

        internal void ApplyStun(int durationTicks)
        {
            if (!IsAlive || durationTicks <= 0) return;
            var capped = IsBoss ? Math.Min(durationTicks, 18) : durationTicks;
            if (capped > StunRemainingTicks)
            {
                StunRemainingTicks = capped;
            }
        }

        internal int Heal(int amount)
        {
            if (!IsAlive || amount <= 0) return 0;
            var before = Health;
            Health = Math.Min(MaxHealth, Health + amount);
            return Health - before;
        }

        internal void TriggerBossEnrage()
        {
            if (!IsAlive) return;
            IsBossEnraged = true;
            SlowRemainingTicks = 0;
            ActiveSlowMultiplier = 1f;
            StunRemainingTicks = 0;
        }

        internal void ApplyBurn(int damagePerPulse, int durationTicks, int sourceSiteIndex)
        {
            if (!IsAlive || damagePerPulse <= 0 || durationTicks <= 0)
            {
                return;
            }

            if (damagePerPulse >= BurnDamagePerPulse || BurnRemainingTicks <= 0)
            {
                BurnDamagePerPulse = damagePerPulse;
                BurnSourceSiteIndex = sourceSiteIndex;
            }

            BurnRemainingTicks = Math.Max(BurnRemainingTicks, durationTicks);
        }

        internal bool TickStatusesAndCheckBurnPulse()
        {
            if (ArmorSunderRemainingTicks > 0)
            {
                ArmorSunderRemainingTicks--;
            }

            if (ArmorBreakMarkRemainingTicks > 0)
            {
                ArmorBreakMarkRemainingTicks--;
            }

            if (StunRemainingTicks > 0)
            {
                StunRemainingTicks--;
            }

            if (SlowRemainingTicks > 0)
            {
                SlowRemainingTicks--;
                if (SlowRemainingTicks == 0)
                {
                    ActiveSlowMultiplier = 1f;
                }
            }

            if (BurnRemainingTicks > 0)
            {
                BurnRemainingTicks--;
                var firePulse = BurnDamagePerPulse > 0 && (BurnRemainingTicks % 15) == 0;
                if (BurnRemainingTicks == 0 && !firePulse)
                {
                    BurnDamagePerPulse = 0;
                    BurnSourceSiteIndex = -1;
                }

                return firePulse;
            }

            return false;
        }

        internal void Advance(double distance, double totalPathLength)
        {
            TravelledDistance = Math.Min(totalPathLength, TravelledDistance + Math.Max(0d, distance));
            PathProgress = totalPathLength <= 0d
                ? 1f
                : (float)Math.Min(1d, TravelledDistance / totalPathLength);
        }

        internal void Rewind(double distance, double totalPathLength)
        {
            var effectiveDistance = IsBoss ? Math.Max(0d, distance) * 0.35d : Math.Max(0d, distance);
            TravelledDistance = Math.Max(0d, TravelledDistance - effectiveDistance);
            PathProgress = totalPathLength <= 0d
                ? 0f
                : (float)Math.Max(0d, Math.Min(1d, TravelledDistance / totalPathLength));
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

            ClearStatusesOnExit();
            return true;
        }

        internal void Leak()
        {
            PathProgress = 1f;
            ClearStatusesOnExit();
        }

        private void ClearStatusesOnExit()
        {
            IsAlive = false;
            ArmorSunderRemainingTicks = 0;
            ArmorBreakMarkRemainingTicks = 0;
            SlowRemainingTicks = 0;
            ActiveSlowMultiplier = 1f;
            StunRemainingTicks = 0;
            BurnRemainingTicks = 0;
            BurnDamagePerPulse = 0;
            BurnSourceSiteIndex = -1;
        }
    }

    /// <summary>Live runtime state of one clickable environmental landmark on the battlefield.</summary>
    public sealed class PrototypeLandmarkState
    {
        internal PrototypeLandmarkState(int index, BattlefieldLandmarkDefinition definition)
        {
            Index = index;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }

        public int Index { get; }
        public BattlefieldLandmarkDefinition Definition { get; }
        public bool IsActivated { get; internal set; }
        public int CooldownRemainingTicks { get; internal set; }

        public bool IsReadyToTrigger =>
            (!Definition.IsOneTimePermanent && CooldownRemainingTicks <= 0) ||
            (Definition.IsOneTimePermanent && !IsActivated);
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

        public TowerSpecializationBranch Specialization { get; internal set; }

        public bool IsSpecialized => Specialization != TowerSpecializationBranch.None;

        /// <summary>Build cost plus all upgrade and specialization fees spent; the basis for sell refunds.</summary>
        public int TotalInvested { get; internal set; }

        public int CooldownRemainingTicks { get; internal set; }

        /// <summary>Remaining ticks on this tower's Level-4 specialization skill cooldown.</summary>
        public int SkillCooldownRemainingTicks { get; internal set; }

        /// <summary>Configured full duration in ticks of this tower's Level-4 specialization skill cooldown.</summary>
        public int SkillCooldownDurationTicks { get; internal set; }
    }

    /// <summary>A presentation-safe snapshot for one guard fielded by a barracks.</summary>
    public sealed class PrototypeGuardState
    {
        public const int SummonedMilitiaSiteIndex = -2;
        private readonly NormalizedPoint _spawnPosition;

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
            int respawnDurationTicks,
            int lifetimeTicks = 0,
            NormalizedPoint? spawnPosition = null)
        {
            Id = id;
            SiteIndex = siteIndex;
            SlotIndex = slotIndex;
            PathIndex = pathIndex;
            RallyPathProgress = rallyPathProgress;
            RallyPosition = rallyPosition;
            _spawnPosition = spawnPosition ?? rallyPosition;
            PreviousPosition = Position = _spawnPosition;
            Level = level;
            MaxHealth = maxHealth;
            Health = maxHealth;
            Armor = armor;
            AttackDamage = attackDamage;
            AttackCooldownTicks = attackCooldownTicks;
            RespawnDurationTicks = respawnDurationTicks;
            TotalLifetimeTicks = Math.Max(0, lifetimeTicks);
            RemainingLifetimeTicks = TotalLifetimeTicks;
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
        }

        public NormalizedPoint PreviousPosition { get; private set; }

        public NormalizedPoint Position { get; internal set; }

        public int Level { get; private set; }

        public int Health { get; private set; }

        public int MaxHealth { get; private set; }

        public TowerSpecializationBranch Specialization { get; private set; }

        public int Armor { get; private set; }

        public int BonusArmor { get; private set; }

        public int BonusArmorRemainingTicks { get; private set; }

        public int EffectiveArmor => Armor + (BonusArmorRemainingTicks > 0 ? BonusArmor : 0);

        public int AttackDamage { get; private set; }

        public int AttackCooldownTicks { get; private set; }

        public int AttackCooldownRemainingTicks { get; private set; }

        public int RespawnDurationTicks { get; private set; }

        public int RespawnRemainingTicks { get; private set; }

        public bool IsAlive { get; private set; }

        public bool IsSummonedMilitia => SiteIndex == SummonedMilitiaSiteIndex;

        public int TotalLifetimeTicks { get; }

        public int RemainingLifetimeTicks { get; private set; }

        internal EntityId AssignedEnemyId { get; private set; }

        public EntityId TargetEnemyId => IsEngaged ? AssignedEnemyId : EntityId.None;

        public bool IsEngaged { get; private set; }

        internal int EnemyAttackCooldownRemainingTicks { get; private set; }

        internal void ApplyLevel(
            int level,
            int maxHealth,
            int armor,
            int attackDamage,
            int attackCooldownTicks,
            int respawnDurationTicks,
            TowerSpecializationBranch specialization = TowerSpecializationBranch.None)
        {
            var missingHealth = Math.Max(0, MaxHealth - Health);
            Level = level;
            Specialization = specialization;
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

        internal int Heal(int amount)
        {
            if (!IsAlive || amount <= 0)
            {
                return 0;
            }

            var before = Health;
            Health = Math.Min(MaxHealth, Health + amount);
            return Health - before;
        }

        internal void ApplyBonusArmor(int bonusArmor, int durationTicks)
        {
            if (!IsAlive || bonusArmor <= 0 || durationTicks <= 0)
            {
                return;
            }

            BonusArmor = Math.Max(BonusArmor, bonusArmor);
            BonusArmorRemainingTicks = Math.Max(BonusArmorRemainingTicks, durationTicks);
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

            if (BonusArmorRemainingTicks > 0)
            {
                BonusArmorRemainingTicks--;
                if (BonusArmorRemainingTicks == 0)
                {
                    BonusArmor = 0;
                }
            }
        }

        internal void BeginMovementTick() => PreviousPosition = Position;

        internal void TrackTarget(EntityId enemyId, bool withinReach)
        {
            AssignedEnemyId = enemyId;
            IsEngaged = withinReach;
        }

        internal void ReleaseTarget()
        {
            AssignedEnemyId = EntityId.None;
            IsEngaged = false;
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

            Health = Math.Max(0, Health - Math.Max(1, rawDamage - EffectiveArmor));
            if (Health > 0)
            {
                return;
            }

            IsAlive = false;
            RespawnRemainingTicks = IsSummonedMilitia ? 0 : RespawnDurationTicks;
            RemainingLifetimeTicks = 0;
            AttackCooldownRemainingTicks = 0;
            BonusArmor = 0;
            BonusArmorRemainingTicks = 0;
            ReleaseTarget();
        }

        internal bool TickTemporaryLifetime()
        {
            if (!IsSummonedMilitia)
            {
                return false;
            }

            if (!IsAlive)
            {
                return true;
            }

            if (RemainingLifetimeTicks > 0)
            {
                RemainingLifetimeTicks--;
            }

            if (RemainingLifetimeTicks > 0)
            {
                return false;
            }

            IsAlive = false;
            Health = 0;
            AttackCooldownRemainingTicks = 0;
            BonusArmor = 0;
            BonusArmorRemainingTicks = 0;
            ReleaseTarget();
            return true;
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
            PreviousPosition = Position = _spawnPosition;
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

        public const int SpecializedTowerLevel = 4;

        public const int GuardsPerBarracks = 3;

        /// <summary>Compatibility constant retained for older presentation/tests; aura slow is no longer used.</summary>
        public const float MinSlowMultiplierFloor = 0.5f;

        private const uint DefaultSeed = 0x5A17u;
        private const double DistanceEpsilon = 1e-9;
        private const double BattlefieldAspectYScale = 9d / 16d;
        public const double MaxBarracksRallyRadius = 0.24d;
        public const int SkyfireCooldownTicks = 300;
        public const float SkyfireRadius = 0.125f;
        public const int SkyfireBaseDamage = 88;
        public const int SkyfirePerWaveDamage = 8;
        public const int SkyfireArmorSunderTicks = 180;
        public const int MilitiaCooldownTicks = 240;
        public const int MilitiaCount = 2;
        public const int MilitiaLifetimeTicks = 270;
        public const int MaxActiveSummonedMilitia = 4;
        public const double MaxMilitiaSnapRadius = 0.24d;
        public const int SkyfireEventSiteTag = -2;
        public const int BossPulseEventSiteTag = -10;
        public const int BossEnrageEventSiteTag = -11;
        private const double GuardEngagementRadius = 0.070d;
        private const double GuardMarchPerTick = 0.62d * BattlefieldAspectYScale / BattleClock.TicksPerSecond;
        private const double GuardFormationSpacing = 0.017d;
        private const int EnemyMeleeCooldownTicks = 24;

        private readonly List<PrototypeEnemyState> _enemies = new List<PrototypeEnemyState>();
        private readonly List<PrototypeEnemyState> _livingEnemies = new List<PrototypeEnemyState>();
        private readonly List<PrototypeEnemyState> _skillCandidates = new List<PrototypeEnemyState>(16);
        private readonly List<PrototypeLandmarkState> _landmarks = new List<PrototypeLandmarkState>(4);
        private readonly ReadOnlyCollection<PrototypeLandmarkState> _readOnlyLandmarks;
        private float _globalRangeMultiplier = 1f;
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
            if (Level.Landmarks != null)
            {
                for (var lmIdx = 0; lmIdx < Level.Landmarks.Count; lmIdx++)
                {
                    if (Level.Landmarks[lmIdx] != null)
                    {
                        _landmarks.Add(new PrototypeLandmarkState(lmIdx, Level.Landmarks[lmIdx]));
                    }
                }
            }
            _readOnlyLandmarks = _landmarks.AsReadOnly();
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

        public IReadOnlyList<PrototypeLandmarkState> Landmarks => _readOnlyLandmarks;

        public float GlobalRangeMultiplier => _globalRangeMultiplier;

        public bool IsSpecializationAllowed => Level.MaxAllowedTowerLevel >= SpecializedTowerLevel;

        public PrototypeEnemyState FindActiveBoss()
        {
            PrototypeEnemyState best = null;
            for (var index = 0; index < _livingEnemies.Count; index++)
            {
                var cand = _livingEnemies[index];
                if (cand.IsAlive && cand.IsBoss)
                {
                    if (best == null || cand.PathProgress > best.PathProgress)
                    {
                        best = cand;
                    }
                }
            }
            return best;
        }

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

        public bool BossEscaped { get; private set; }

        public int SkyfireCooldownRemainingTicks { get; private set; }

        public int MilitiaCooldownRemainingTicks { get; private set; }

        public int GetSkillCooldownRemainingTicks(PrototypeActiveSkillKind kind) =>
            kind == PrototypeActiveSkillKind.SkyfireSeal
                ? SkyfireCooldownRemainingTicks
                : MilitiaCooldownRemainingTicks;

        public int EffectiveSkyfireCooldownTicks =>
            Math.Max(60, (int)Math.Round(SkyfireCooldownTicks * Balance.SkyfireCooldownScale));

        public int EffectiveMilitiaCooldownTicks =>
            Math.Max(60, (int)Math.Round(MilitiaCooldownTicks * Balance.MilitiaCooldownScale));

        public int EffectiveMilitiaLifetimeTicks =>
            Math.Max(60, (int)Math.Round(MilitiaLifetimeTicks * Balance.MilitiaDurationScale));

        public int GetEffectiveSkillCooldownDurationTicks(PrototypeActiveSkillKind kind) =>
            kind == PrototypeActiveSkillKind.SkyfireSeal
                ? EffectiveSkyfireCooldownTicks
                : EffectiveMilitiaCooldownTicks;

        public static int GetSkillCooldownDurationTicks(PrototypeActiveSkillKind kind) =>
            kind == PrototypeActiveSkillKind.SkyfireSeal
                ? SkyfireCooldownTicks
                : MilitiaCooldownTicks;

        public bool CanCastSkill(PrototypeActiveSkillKind kind) =>
            Outcome == PrototypeBattleOutcome.InProgress && GetSkillCooldownRemainingTicks(kind) == 0;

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
        /// Ascends a Level-3 tower into one of its two Level-4 master specializations (Branch A or Branch B),
        /// unlocking its specialized combat profile and independent-cooldown tower skill.
        /// </summary>
        public bool TrySpecializeTower(int siteIndex, TowerSpecializationBranch branch)
        {
            if (Outcome != PrototypeBattleOutcome.InProgress
                || Level.MaxAllowedTowerLevel < SpecializedTowerLevel
                || siteIndex < 0
                || siteIndex >= Level.BuildSites.Count
                || (branch != TowerSpecializationBranch.BranchA && branch != TowerSpecializationBranch.BranchB))
            {
                return false;
            }

            var tower = FindTowerAt(siteIndex);
            if (tower == null || tower.Level != MaxTowerLevel || tower.IsSpecialized)
            {
                return false;
            }

            var spec = Balance.GetTowerSpecialization(tower.Kind, branch);
            if (spec.SpecializationCost <= 0 || Gold < spec.SpecializationCost)
            {
                return false;
            }

            Gold -= spec.SpecializationCost;
            tower.TotalInvested += spec.SpecializationCost;
            tower.Level = SpecializedTowerLevel;
            tower.Specialization = branch;
            tower.SkillCooldownDurationTicks = spec.SkillCooldownTicks;
            tower.SkillCooldownRemainingTicks = 0;

            if (tower.Kind == TowerArchetype.SheBing)
            {
                RefreshGuardsForTower(tower);
            }

            return true;
        }

        public TowerLevelStats GetEffectiveTowerStats(PrototypeTowerState tower)
        {
            if (tower == null)
            {
                throw new ArgumentNullException(nameof(tower));
            }

            var raw = tower.IsSpecialized
                ? Balance.GetTowerSpecialization(tower.Kind, tower.Specialization).CombatStats
                : Balance.GetTowerStats(tower.Kind, tower.Level);
            if (_globalRangeMultiplier <= 1.0001f)
            {
                return raw;
            }

            var boostedRange = Math.Min(0.95f, raw.Range * _globalRangeMultiplier);
            return new TowerLevelStats(
                raw.Level,
                raw.Damage,
                boostedRange,
                raw.CooldownTicks,
                raw.SplashRadius,
                raw.ArmorPiercing,
                raw.SlowMultiplier,
                raw.UpgradeCost);
        }

        public bool TryInteractLandmark(int landmarkIndex)
        {
            if (Outcome != PrototypeBattleOutcome.InProgress || landmarkIndex < 0 || landmarkIndex >= _landmarks.Count)
            {
                return false;
            }

            var lm = _landmarks[landmarkIndex];
            var def = lm.Definition;
            if (!lm.IsReadyToTrigger || Gold < def.GoldCost)
            {
                return false;
            }

            if (def.GoldCost > 0)
            {
                Gold -= def.GoldCost;
            }

            if (def.BonusGold > 0)
            {
                Gold += def.BonusGold;
            }

            lm.IsActivated = true;
            lm.CooldownRemainingTicks = def.CooldownTicks;
            ExecuteLandmarkEffect(lm);
            return true;
        }

        private void ExecuteLandmarkEffect(PrototypeLandmarkState lm)
        {
            var def = lm.Definition;
            AddCombatEvent(
                PrototypeCombatEventKind.LandmarkTriggered,
                EntityId.None,
                EntityId.None,
                def.Position,
                def.Position,
                def.EffectPower,
                lm.Index,
                null,
                def.EffectRadius,
                def.EffectRadius);

            switch (def.Kind)
            {
                case BattlefieldLandmarkKind.BellPavilion:
                {
                    CollectEnemiesWithinRadius(def.Position, def.EffectRadius, includeFlying: true, _skillCandidates);
                    for (var i = 0; i < _skillCandidates.Count; i++)
                    {
                        var victim = _skillCandidates[i];
                        victim.ApplyStun(39);
                        ApplyNeutralLandmarkDamage(victim, def.EffectPower, def.Position);
                    }
                    _skillCandidates.Clear();
                    break;
                }

                case BattlefieldLandmarkKind.SignalBeacon:
                {
                    var bonusScale = 1f + (def.EffectPower / 100f);
                    if (bonusScale > _globalRangeMultiplier)
                    {
                        _globalRangeMultiplier = bonusScale;
                    }
                    break;
                }

                case BattlefieldLandmarkKind.MiguSacredTree:
                {
                    CollectEnemiesWithinRadius(def.Position, def.EffectRadius, includeFlying: true, _skillCandidates);
                    for (var i = 0; i < _skillCandidates.Count; i++)
                    {
                        var victim = _skillCandidates[i];
                        victim.ApplySlow(0.55f, 90);
                        ApplyNeutralLandmarkDamage(victim, def.EffectPower, def.Position);
                    }
                    _skillCandidates.Clear();
                    break;
                }

                case BattlefieldLandmarkKind.ZhaoyaoRuneStele:
                {
                    CollectEnemiesWithinRadius(def.Position, def.EffectRadius, includeFlying: true, _skillCandidates);
                    for (var i = 0; i < _skillCandidates.Count; i++)
                    {
                        var victim = _skillCandidates[i];
                        victim.ApplyArmorSunder(105);
                        ApplyNeutralLandmarkDamage(victim, def.EffectPower, def.Position);
                    }
                    _skillCandidates.Clear();
                    break;
                }
            }
        }

        private void ApplyNeutralLandmarkDamage(PrototypeEnemyState enemy, int trueDamage, NormalizedPoint origin)
        {
            if (enemy == null || !enemy.IsAlive || trueDamage <= 0) return;
            var enemyDef = Balance.GetEnemyDefinition(enemy.Kind);
            var applied = Math.Min(enemy.Health, Math.Max(1, trueDamage));
            var targetPos = GetPathPosition(enemy.PathIndex, enemy.PathProgress);
            var killed = enemy.TakeDamage(applied);
            AddCombatEvent(PrototypeCombatEventKind.EnemyHit, EntityId.None, enemy.Id, origin, targetPos, applied);
            if (killed)
            {
                _livingEnemies.Remove(enemy);
                Gold += enemyDef.Bounty;
                AddCombatEvent(PrototypeCombatEventKind.EnemyDied, EntityId.None, enemy.Id, origin, targetPos, applied);
            }
        }

        private void UpdateLandmarks()
        {
            for (var i = 0; i < _landmarks.Count; i++)
            {
                var lm = _landmarks[i];
                if (lm.CooldownRemainingTicks > 0)
                {
                    lm.CooldownRemainingTicks--;
                }

                // Awakened Zhaoyao Rune Stele pulses automatically whenever enemies enter its radius!
                if (lm.IsActivated &&
                    lm.Definition.Kind == BattlefieldLandmarkKind.ZhaoyaoRuneStele &&
                    lm.CooldownRemainingTicks <= 0 &&
                    _livingEnemies.Count > 0)
                {
                    CollectEnemiesWithinRadius(lm.Definition.Position, lm.Definition.EffectRadius, includeFlying: true, _skillCandidates);
                    var hasTarget = _skillCandidates.Count > 0;
                    _skillCandidates.Clear();
                    if (hasTarget)
                    {
                        lm.CooldownRemainingTicks = Math.Max(60, lm.Definition.CooldownTicks);
                        ExecuteLandmarkEffect(lm);
                    }
                }
            }
        }

        public double GetEffectiveBarracksRallyRadius(PrototypeTowerState tower)
        {
            if (tower != null && tower.Kind == TowerArchetype.SheBing && tower.IsSpecialized)
            {
                var spec = Balance.GetTowerSpecialization(TowerArchetype.SheBing, tower.Specialization);
                return Math.Max(MaxBarracksRallyRadius, spec.Range);
            }

            return MaxBarracksRallyRadius;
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
            var maxRallyRadius = GetEffectiveBarracksRallyRadius(tower);
            if (distFromTowerSq > (maxRallyRadius * maxRallyRadius) + DistanceEpsilon)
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

        /// <summary>
        /// Strikes all living ground and airborne enemies inside <see cref="SkyfireRadius"/> around
        /// <paramref name="targetPoint"/> with armor-ignoring celestial fire and sunders surviving
        /// targets' armor for <see cref="SkyfireArmorSunderTicks"/>.
        /// </summary>
        public bool TryCastSkyfire(NormalizedPoint targetPoint, out int enemiesHit)
        {
            enemiesHit = 0;
            if (!CanCastSkill(PrototypeActiveSkillKind.SkyfireSeal)
                || float.IsNaN(targetPoint.X) || float.IsInfinity(targetPoint.X)
                || float.IsNaN(targetPoint.Y) || float.IsInfinity(targetPoint.Y))
            {
                return false;
            }

            var center = new NormalizedPoint(
                (float)Math.Max(0d, Math.Min(1d, targetPoint.X)),
                (float)Math.Max(0d, Math.Min(1d, targetPoint.Y)));
            SkyfireCooldownRemainingTicks = EffectiveSkyfireCooldownTicks;

            var radiusSq = (double)SkyfireRadius * SkyfireRadius;
            _splashCandidates.Clear();
            for (var index = 0; index < _livingEnemies.Count; index++)
            {
                var candidate = _livingEnemies[index];
                if (!candidate.IsAlive)
                {
                    continue;
                }

                if (DistanceSquared(center, candidate.PathIndex, candidate.PathProgress) <= radiusSq + DistanceEpsilon)
                {
                    _splashCandidates.Add(candidate);
                }
            }

            enemiesHit = _splashCandidates.Count;
            AddCombatEvent(
                PrototypeCombatEventKind.SkyfireCast,
                EntityId.None,
                EntityId.None,
                center,
                center,
                enemiesHit,
                SkyfireEventSiteTag,
                null,
                SkyfireRadius,
                SkyfireRadius);

            var rawDamage = SkyfireBaseDamage + Balance.SkyfireBonusDamage + (Math.Max(0, CurrentWaveNumber - 1) * SkyfirePerWaveDamage);
            for (var index = 0; index < _splashCandidates.Count; index++)
            {
                var enemy = _splashCandidates[index];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                var enemyDef = Balance.GetEnemyDefinition(enemy.Kind);
                var targetPosition = GetPathPosition(enemy.PathIndex, enemy.PathProgress);
                var appliedDamage = Math.Min(enemy.Health, Math.Max(1, rawDamage));
                enemy.ApplyArmorSunder(SkyfireArmorSunderTicks);
                var killed = enemy.TakeDamage(appliedDamage);
                AddCombatEvent(
                    PrototypeCombatEventKind.EnemyHit,
                    EntityId.None,
                    enemy.Id,
                    center,
                    targetPosition,
                    appliedDamage,
                    SkyfireEventSiteTag,
                    null,
                    SkyfireRadius,
                    SkyfireRadius);
                if (killed)
                {
                    _livingEnemies.Remove(enemy);
                    Gold += enemyDef.Bounty;
                    AddCombatEvent(
                        PrototypeCombatEventKind.EnemyDied,
                        EntityId.None,
                        enemy.Id,
                        center,
                        targetPosition,
                        appliedDamage,
                        SkyfireEventSiteTag,
                        null,
                        SkyfireRadius,
                        SkyfireRadius);
                }
            }

            _splashCandidates.Clear();
            ResolveWaveCompletion();
            return true;
        }

        /// <summary>
        /// Projects <paramref name="desiredPoint"/> onto the closest road within
        /// <see cref="MaxMilitiaSnapRadius"/> and deploys two temporary mountain-shrine spear militia.
        /// </summary>
        public bool TrySummonMilitia(NormalizedPoint desiredPoint, out NormalizedPoint snappedRoadPoint)
        {
            snappedRoadPoint = default;
            if (!CanCastSkill(PrototypeActiveSkillKind.MilitiaCall)
                || float.IsNaN(desiredPoint.X) || float.IsInfinity(desiredPoint.X)
                || float.IsNaN(desiredPoint.Y) || float.IsInfinity(desiredPoint.Y))
            {
                return false;
            }

            var clamped = new NormalizedPoint(
                (float)Math.Max(0d, Math.Min(1d, desiredPoint.X)),
                (float)Math.Max(0d, Math.Min(1d, desiredPoint.Y)));
            FindClosestRallyPoint(
                clamped,
                out var pathIndex,
                out var pathProgress,
                out snappedRoadPoint,
                out var tangentX,
                out var tangentY);

            var snapDistSq = MetricDistanceSquared(
                (double)clamped.X - snappedRoadPoint.X,
                (double)clamped.Y - snappedRoadPoint.Y);
            if (snapDistSq > (MaxMilitiaSnapRadius * MaxMilitiaSnapRadius) + DistanceEpsilon)
            {
                return false;
            }

            MilitiaCooldownRemainingTicks = EffectiveMilitiaCooldownTicks;

            var activeSummoned = 0;
            for (var index = 0; index < _guards.Count; index++)
            {
                if (_guards[index].IsSummonedMilitia)
                {
                    activeSummoned++;
                }
            }

            while (activeSummoned + MilitiaCount > MaxActiveSummonedMilitia)
            {
                var removed = false;
                for (var index = 0; index < _guards.Count; index++)
                {
                    if (_guards[index].IsSummonedMilitia)
                    {
                        _guards[index].ReleaseTarget();
                        _guards.RemoveAt(index);
                        activeSummoned--;
                        removed = true;
                        break;
                    }
                }

                if (!removed)
                {
                    break;
                }
            }

            var waveTierOffset = Math.Max(0, CurrentWaveNumber - 1);
            var militiaLevel = Math.Min(MaxTowerLevel, 1 + (waveTierOffset / 4));
            var militiaMaxHealth = 96 + Balance.MilitiaBonusHealth + (waveTierOffset * 10);
            const int militiaArmor = 3;
            var militiaAttack = 11 + waveTierOffset;
            const int militiaCooldown = 22;

            for (var slotIndex = 0; slotIndex < MilitiaCount; slotIndex++)
            {
                if (_nextGuardEntityValue == 0 || _nextGuardEntityValue <= _nextEntityValue)
                {
                    throw new InvalidOperationException("The prototype battle exhausted its guard entity id space.");
                }

                var rallyPosition = OffsetGuardRallyPosition(snappedRoadPoint, tangentX, tangentY, slotIndex);
                _guards.Add(new PrototypeGuardState(
                    new EntityId(_nextGuardEntityValue--),
                    PrototypeGuardState.SummonedMilitiaSiteIndex,
                    slotIndex,
                    pathIndex,
                    pathProgress,
                    rallyPosition,
                    militiaLevel,
                    militiaMaxHealth,
                    militiaArmor,
                    militiaAttack,
                    militiaCooldown,
                    respawnDurationTicks: 0,
                    lifetimeTicks: EffectiveMilitiaLifetimeTicks));
            }

            AddCombatEvent(
                PrototypeCombatEventKind.MilitiaSummoned,
                EntityId.None,
                EntityId.None,
                snappedRoadPoint,
                snappedRoadPoint,
                MilitiaCount,
                PrototypeGuardState.SummonedMilitiaSiteIndex);
            return true;
        }

        public void Tick()
        {
            if (Outcome != PrototypeBattleOutcome.InProgress)
            {
                return;
            }

            TickNumber++;

            if (SkyfireCooldownRemainingTicks > 0)
            {
                SkyfireCooldownRemainingTicks--;
            }

            if (MilitiaCooldownRemainingTicks > 0)
            {
                MilitiaCooldownRemainingTicks--;
            }

            for (var index = 0; index < _livingEnemies.Count; index++)
            {
                var enemy = _livingEnemies[index];
                if (enemy.TickStatusesAndCheckBurnPulse() && enemy.IsAlive)
                {
                    var burnDmg = Math.Min(enemy.Health, Math.Max(1, enemy.BurnDamagePerPulse));
                    var burnSite = enemy.BurnSourceSiteIndex;
                    var burnSourcePos = burnSite >= 0 && burnSite < Level.BuildSites.Count
                        ? Level.BuildSites[burnSite]
                        : GetPathPosition(enemy.PathIndex, enemy.PathProgress);
                    var targetPos = GetPathPosition(enemy.PathIndex, enemy.PathProgress);
                    var killed = enemy.TakeDamage(burnDmg);
                    AddCombatEvent(
                        PrototypeCombatEventKind.EnemyHit,
                        EntityId.None,
                        enemy.Id,
                        burnSourcePos,
                        targetPos,
                        burnDmg,
                        burnSite,
                        TowerArchetype.SuiHuo);
                    if (killed)
                    {
                        _livingEnemies.RemoveAt(index);
                        index--;
                        var def = Balance.GetEnemyDefinition(enemy.Kind);
                        Gold += def.Bounty;
                        AddCombatEvent(
                            PrototypeCombatEventKind.EnemyDied,
                            EntityId.None,
                            enemy.Id,
                            burnSourcePos,
                            targetPos,
                            burnDmg,
                            burnSite,
                            TowerArchetype.SuiHuo);
                    }
                }
            }

            if (IsWaveActive)
            {
                SpawnEnemiesDueThisTick();
            }

            UpdateLandmarks();
            UpdateBossAbilities();
            UpdateGuards();
            UpdateTowers();
            MoveEnemiesAndResolveLeaks();

            if (Outcome == PrototypeBattleOutcome.Defeat)
            {
                return;
            }

            ResolveWaveCompletion();
        }

        private void UpdateBossAbilities()
        {
            for (var index = 0; index < _livingEnemies.Count; index++)
            {
                var boss = _livingEnemies[index];
                if (!boss.IsAlive || !boss.IsBoss)
                {
                    continue;
                }

                var bossPos = GetPathPosition(boss.PathIndex, boss.PathProgress);

                // Phase-2 Awakening at <= 50% HP: 九尾怒焰 (speed surge + twin MoYa escorts + guard scorch)
                if (!boss.IsBossEnraged && boss.Health <= (boss.MaxHealth / 2))
                {
                    boss.TriggerBossEnrage();
                    AddCombatEvent(
                        PrototypeCombatEventKind.BossSkillTriggered,
                        boss.Id,
                        EntityId.None,
                        bossPos,
                        bossPos,
                        2,
                        BossEnrageEventSiteTag,
                        null,
                        0.18f,
                        0.18f);

                    ScorchGuardsNear(boss, bossPos, 0.115f, 16);

                    var routeA = 0;
                    var routeB = Level.Paths.Count > 1 ? 1 : 0;
                    var escortA = SpawnBossEscort(EnemyArchetype.MoYa, routeA, Math.Max(0d, boss.PathProgress * 0.62d));
                    var escortB = SpawnBossEscort(EnemyArchetype.MoYa, routeB, Math.Max(0d, boss.PathProgress * 0.56d));
                    _ = escortA;
                    _ = escortB;
                }

                if (boss.BossPulseTimerTicks > 0)
                {
                    boss.BossPulseTimerTicks--;
                }

                // Periodic Fox-Fire Barrier Pulse: 浊墨狐火障 (rallies nearby beasts & scorches blocking guards)
                if (boss.BossPulseTimerTicks <= 0)
                {
                    boss.BossPulseTimerTicks = boss.IsBossEnraged ? 180 : 225;
                    var healedAllies = 0;
                    var allyRadiusSq = (0.165d * 0.165d) + DistanceEpsilon;
                    for (var otherIdx = 0; otherIdx < _livingEnemies.Count; otherIdx++)
                    {
                        var ally = _livingEnemies[otherIdx];
                        if (!ally.IsAlive || ally.Id == boss.Id)
                        {
                            continue;
                        }

                        if (DistanceSquared(bossPos, ally.PathIndex, ally.PathProgress) <= allyRadiusSq)
                        {
                            if (ally.Heal(42) > 0)
                            {
                                healedAllies++;
                            }
                        }
                    }

                    var scorched = ScorchGuardsNear(boss, bossPos, 0.095f, 13);
                    AddCombatEvent(
                        PrototypeCombatEventKind.BossSkillTriggered,
                        boss.Id,
                        EntityId.None,
                        bossPos,
                        bossPos,
                        Math.Max(1, healedAllies + scorched),
                        BossPulseEventSiteTag,
                        null,
                        0.15f,
                        0.15f);
                }
            }
        }

        private PrototypeEnemyState SpawnBossEscort(EnemyArchetype kind, int pathIndex, double initialProgress)
        {
            var clampedPath = Math.Max(0, Math.Min(Level.Paths.Count - 1, pathIndex));
            var definition = Balance.GetEnemyDefinition(kind);
            if (_nextEntityValue == 0)
            {
                throw new InvalidOperationException("The prototype battle exhausted its entity id space.");
            }

            var escort = new PrototypeEnemyState(
                new EntityId(_nextEntityValue++),
                kind,
                definition.MaxHealth,
                definition.Armor,
                clampedPath);
            if (initialProgress > 0d)
            {
                var clampedProg = Math.Max(0d, Math.Min(0.72d, initialProgress));
                escort.Advance(_pathLengths[clampedPath] * clampedProg, _pathLengths[clampedPath]);
            }

            _enemies.Add(escort);
            _livingEnemies.Add(escort);
            _enemyById[escort.Id] = escort;
            return escort;
        }

        private int ScorchGuardsNear(PrototypeEnemyState boss, NormalizedPoint origin, float radius, int rawDamage)
        {
            var hitCount = 0;
            var radiusSq = ((double)radius * radius) + DistanceEpsilon;
            for (var gIdx = 0; gIdx < _guards.Count; gIdx++)
            {
                var guard = _guards[gIdx];
                if (!guard.IsAlive)
                {
                    continue;
                }

                var dSq = MetricDistanceSquared((double)origin.X - guard.Position.X, (double)origin.Y - guard.Position.Y);
                if (dSq > radiusSq)
                {
                    continue;
                }

                var applied = Math.Min(guard.Health, Math.Max(1, rawDamage - guard.EffectiveArmor));
                var guardPos = guard.Position;
                guard.TakeDamage(rawDamage);
                hitCount++;
                AddCombatEvent(
                    PrototypeCombatEventKind.SoldierHit,
                    boss.Id,
                    guard.Id,
                    origin,
                    guardPos,
                    applied);
                if (!guard.IsAlive)
                {
                    AddCombatEvent(
                        PrototypeCombatEventKind.SoldierDied,
                        boss.Id,
                        guard.Id,
                        origin,
                        guardPos,
                        applied);
                    if (guard.IsSummonedMilitia)
                    {
                        _guards.RemoveAt(gIdx);
                        gIdx--;
                    }
                }
            }

            return hitCount;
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
                definition.Armor,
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
            GetGuardStatsForTower(
                tower,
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
                var created = new PrototypeGuardState(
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
                    respawnDurationTicks,
                    spawnPosition: Level.BuildSites[tower.SiteIndex]);
                if (tower.IsSpecialized)
                {
                    created.ApplyLevel(tower.Level, maxHealth, armor, attackDamage, attackCooldownTicks, respawnDurationTicks, tower.Specialization);
                }

                _guards.Add(created);
            }
        }

        private void RefreshGuardsForTower(PrototypeTowerState tower)
        {
            GetGuardStatsForTower(
                tower,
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
                        respawnDurationTicks,
                        tower.Specialization);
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

        private void GetGuardStatsForTower(
            PrototypeTowerState tower,
            out int maxHealth,
            out int armor,
            out int attackDamage,
            out int attackCooldownTicks,
            out int respawnDurationTicks)
        {
            if (tower.IsSpecialized)
            {
                var spec = Balance.GetTowerSpecialization(TowerArchetype.SheBing, tower.Specialization);
                attackDamage = spec.Damage;
                attackCooldownTicks = spec.CooldownTicks;
                maxHealth = spec.GuardMaxHealth;
                armor = spec.GuardArmor;
                respawnDurationTicks = spec.GuardRespawnDurationTicks;
                return;
            }

            var towerStats = Balance.GetTowerStats(TowerArchetype.SheBing, tower.Level);
            var guardStats = Balance.GetGuardStats(tower.Level);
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
                guard.BeginMovementTick();
                if (guard.IsSummonedMilitia)
                {
                    if (guard.TickTemporaryLifetime())
                    {
                        _guards.RemoveAt(guardIndex);
                        guardIndex--;
                        continue;
                    }
                }
                else if (!guard.IsAlive)
                {
                    guard.TickRespawn();
                    continue;
                }

                guard.TickCooldowns();
                var target = FindEnemyById(guard.AssignedEnemyId);
                if (!CanGuardEngage(guard, target))
                {
                    guard.ReleaseTarget();
                    target = FindGuardTarget(guard);
                }

                if (target == null)
                {
                    MoveGuardToward(guard, guard.RallyPosition);
                    continue;
                }

                var enemyPoint = GetPathPosition(target.PathIndex, target.PathProgress);
                var reach = (target.IsBoss ? 0.045d : target.Kind == EnemyArchetype.JiaXiao ? 0.036d : 0.031d) * BattlefieldAspectYScale;
                var contactPoint = GuardContactPoint(guard, target, enemyPoint, reach);
                MoveGuardToward(guard, contactPoint);
                var contactDistance = MetricDistanceSquared(guard.Position.X - enemyPoint.X, guard.Position.Y - enemyPoint.Y);
                guard.TrackTarget(target.Id, contactDistance <= reach * reach + DistanceEpsilon);
                if (!guard.IsEngaged)
                {
                    continue;
                }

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

                if (!target.IsStunned && guard.EnemyAttackCooldownRemainingTicks == 0)
                {
                    ApplyEnemyCounterattack(target, guard);
                    if (guard.IsAlive)
                    {
                        guard.StartEnemyAttackCooldown(EnemyMeleeCooldownTicks);
                    }
                    else if (guard.IsSummonedMilitia)
                    {
                        _guards.RemoveAt(guardIndex);
                        guardIndex--;
                        continue;
                    }
                }
            }
        }

        private static void MoveGuardToward(PrototypeGuardState guard, NormalizedPoint destination)
        {
            var dx = (double)destination.X - guard.Position.X;
            var dy = (double)destination.Y - guard.Position.Y;
            var distance = Math.Sqrt(MetricDistanceSquared(dx, dy));
            if (distance <= GuardMarchPerTick)
            {
                guard.Position = destination;
                return;
            }

            var step = GuardMarchPerTick / distance;
            guard.Position = new NormalizedPoint((float)(guard.Position.X + dx * step), (float)(guard.Position.Y + dy * step));
        }

        private NormalizedPoint GuardContactPoint(PrototypeGuardState guard, PrototypeEnemyState enemy, NormalizedPoint center, double reach)
        {
            var ahead = GetPathPosition(enemy.PathIndex, Math.Min(1f, enemy.PathProgress + 0.01f));
            var dx = (double)ahead.X - center.X;
            var dy = ((double)ahead.Y - center.Y) * BattlefieldAspectYScale;
            var length = Math.Sqrt(dx * dx + dy * dy);
            if (length <= DistanceEpsilon) return center;

            // Keep the three spears in front of the enemy along the road tangent.
            var degrees = guard.IsSummonedMilitia ? (guard.SlotIndex - 0.5d) * 38d : (guard.SlotIndex - 1) * 42d;
            var radians = degrees * Math.PI / 180d;
            var cos = Math.Cos(radians);
            var sin = Math.Sin(radians);
            return new NormalizedPoint(
                (float)Math.Max(0d, Math.Min(1d, center.X + (dx * cos - dy * sin) * reach / length)),
                (float)Math.Max(0d, Math.Min(1d, center.Y + (dx * sin + dy * cos) * reach / (length * BattlefieldAspectYScale))));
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
                if (other.Id != guardId && other.IsAlive && other.AssignedEnemyId == enemyId)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyGuardDamage(PrototypeEnemyState enemy, PrototypeGuardState guard)
        {
            var enemyDefinition = Balance.GetEnemyDefinition(enemy.Kind);
            var towerStats = guard.Specialization != TowerSpecializationBranch.None
                ? Balance.GetTowerSpecialization(TowerArchetype.SheBing, guard.Specialization).CombatStats
                : Balance.GetTowerStats(TowerArchetype.SheBing, Math.Min(MaxTowerLevel, guard.Level));
            var piercing = Math.Max(0f, Math.Min(1f, towerStats.ArmorPiercing));
            var remainingArmor = enemy.EffectiveArmor * (1f - piercing);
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
            var damage = Math.Min(guard.Health, Math.Max(1, rawDamage - guard.EffectiveArmor));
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
                if (tower.IsSpecialized)
                {
                    if (tower.SkillCooldownRemainingTicks > 0)
                    {
                        tower.SkillCooldownRemainingTicks--;
                    }

                    if (tower.SkillCooldownRemainingTicks == 0)
                    {
                        var spec = Balance.GetTowerSpecialization(tower.Kind, tower.Specialization);
                        if (TryExecuteTowerSpecializationSkill(tower, spec))
                        {
                            tower.SkillCooldownDurationTicks = Math.Max(1, spec.SkillCooldownTicks);
                            tower.SkillCooldownRemainingTicks = tower.SkillCooldownDurationTicks;
                        }
                    }
                }

                if (tower.Kind == TowerArchetype.SheBing)
                {
                    // Barracks basic melee damage is dealt by its guards at their contact point.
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

                var towerStats = GetEffectiveTowerStats(tower);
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

        private bool TryExecuteTowerSpecializationSkill(
            PrototypeTowerState tower,
            TowerSpecializationDefinition spec)
        {
            var sitePos = Level.BuildSites[tower.SiteIndex];
            switch (spec.SkillKind)
            {
                case TowerSpecializationSkillKind.NetSnare:
                {
                    var lead = FindClosestToExitTarget(tower, spec.Range);
                    if (lead == null) return false;
                    var center = GetPathPosition(lead.PathIndex, lead.PathProgress);
                    AddCombatEvent(
                        PrototypeCombatEventKind.TowerSkillTriggered,
                        EntityId.None,
                        lead.Id,
                        sitePos,
                        center,
                        spec.SkillPower,
                        tower.SiteIndex,
                        tower.Kind,
                        spec.Range,
                        spec.SkillRadius,
                        spec.SkillKind);
                    CollectEnemiesWithinRadius(center, spec.SkillRadius, includeFlying: true, _skillCandidates);
                    for (var i = 0; i < _skillCandidates.Count; i++)
                    {
                        var victim = _skillCandidates[i];
                        victim.ApplySlow(spec.SkillControlValue, spec.SkillDurationTicks);
                        ApplyDirectSkillDamage(victim, spec.SkillPower, sitePos, tower);
                    }
                    _skillCandidates.Clear();
                    return true;
                }

                case TowerSpecializationSkillKind.SunPiercerBolt:
                {
                    var toughest = FindHighestHealthTarget(sitePos, spec.SkillRadius, includeFlying: true);
                    if (toughest == null) return false;
                    var targetPos = GetPathPosition(toughest.PathIndex, toughest.PathProgress);
                    var hpRatio = toughest.MaxHealth > 0 ? (float)toughest.Health / toughest.MaxHealth : 1f;
                    var rawTrueDmg = spec.SkillPower + (hpRatio <= spec.SkillControlValue ? spec.SkillSecondaryPower : 0);
                    toughest.ApplyArmorSunder(spec.SkillDurationTicks);
                    AddCombatEvent(
                        PrototypeCombatEventKind.TowerSkillTriggered,
                        EntityId.None,
                        toughest.Id,
                        sitePos,
                        targetPos,
                        rawTrueDmg,
                        tower.SiteIndex,
                        tower.Kind,
                        spec.Range,
                        0f,
                        spec.SkillKind);
                    ApplyDirectSkillDamage(toughest, rawTrueDmg, sitePos, tower);
                    return true;
                }

                case TowerSpecializationSkillKind.BlazingMire:
                {
                    var lead = FindClosestToExitTarget(tower, spec.Range);
                    if (lead == null) return false;
                    var center = GetPathPosition(lead.PathIndex, lead.PathProgress);
                    AddCombatEvent(
                        PrototypeCombatEventKind.TowerSkillTriggered,
                        EntityId.None,
                        lead.Id,
                        sitePos,
                        center,
                        spec.SkillPower,
                        tower.SiteIndex,
                        tower.Kind,
                        spec.Range,
                        spec.SkillRadius,
                        spec.SkillKind);
                    CollectEnemiesWithinRadius(center, spec.SkillRadius, includeFlying: false, _skillCandidates);
                    for (var i = 0; i < _skillCandidates.Count; i++)
                    {
                        var victim = _skillCandidates[i];
                        victim.ApplyBurn(spec.SkillSecondaryPower, spec.SkillDurationTicks, tower.SiteIndex);
                        victim.ApplySlow(spec.SkillControlValue, spec.SkillDurationTicks);
                        ApplyDirectSkillDamage(victim, spec.SkillPower, sitePos, tower);
                    }
                    _skillCandidates.Clear();
                    return true;
                }

                case TowerSpecializationSkillKind.ThunderQuake:
                {
                    var lead = FindClosestToExitTarget(tower, spec.Range);
                    if (lead == null) return false;
                    var center = GetPathPosition(lead.PathIndex, lead.PathProgress);
                    AddCombatEvent(
                        PrototypeCombatEventKind.TowerSkillTriggered,
                        EntityId.None,
                        lead.Id,
                        sitePos,
                        center,
                        spec.SkillPower,
                        tower.SiteIndex,
                        tower.Kind,
                        spec.Range,
                        spec.SkillRadius,
                        spec.SkillKind);
                    CollectEnemiesWithinRadius(center, spec.SkillRadius, includeFlying: false, _skillCandidates);
                    for (var i = 0; i < _skillCandidates.Count; i++)
                    {
                        var victim = _skillCandidates[i];
                        victim.ApplyStun(spec.SkillDurationTicks);
                        ApplyDirectSkillDamage(victim, spec.SkillPower, sitePos, tower);
                    }
                    _skillCandidates.Clear();
                    return true;
                }

                case TowerSpecializationSkillKind.ArcaneChain:
                {
                    var current = FindClosestToExitTarget(tower, spec.Range);
                    if (current == null) return false;
                    var firstPos = GetPathPosition(current.PathIndex, current.PathProgress);
                    var maxTargets = Math.Max(1, spec.SkillSecondaryPower);
                    AddCombatEvent(
                        PrototypeCombatEventKind.TowerSkillTriggered,
                        EntityId.None,
                        current.Id,
                        sitePos,
                        firstPos,
                        spec.SkillPower,
                        tower.SiteIndex,
                        tower.Kind,
                        spec.Range,
                        spec.SkillRadius,
                        spec.SkillKind);

                    _skillCandidates.Clear();
                    var hopOrigin = firstPos;
                    for (var hop = 0; hop < maxTargets && current != null; hop++)
                    {
                        _skillCandidates.Add(current);
                        hopOrigin = GetPathPosition(current.PathIndex, current.PathProgress);
                        current.ApplyArmorSunder(spec.SkillDurationTicks);
                        ApplyDirectSkillDamage(current, spec.SkillPower, sitePos, tower);
                        current = FindNearestUnchainedEnemy(hopOrigin, spec.SkillRadius, _skillCandidates);
                    }
                    _skillCandidates.Clear();
                    return true;
                }

                case TowerSpecializationSkillKind.ChronoVortex:
                {
                    var lead = FindClosestToExitTarget(tower, spec.Range);
                    if (lead == null || lead.TravelledDistance <= 0.015d) return false;
                    var center = GetPathPosition(lead.PathIndex, lead.PathProgress);
                    AddCombatEvent(
                        PrototypeCombatEventKind.TowerSkillTriggered,
                        EntityId.None,
                        lead.Id,
                        sitePos,
                        center,
                        spec.SkillPower,
                        tower.SiteIndex,
                        tower.Kind,
                        spec.Range,
                        spec.SkillRadius,
                        spec.SkillKind);
                    CollectEnemiesWithinRadius(center, spec.SkillRadius, includeFlying: true, _skillCandidates);
                    for (var i = 0; i < _skillCandidates.Count; i++)
                    {
                        var victim = _skillCandidates[i];
                        victim.Rewind(spec.SkillControlValue, _pathLengths[victim.PathIndex]);
                        victim.ApplySlow(0.50f, spec.SkillDurationTicks);
                        ApplyDirectSkillDamage(victim, spec.SkillPower, sitePos, tower);
                    }
                    _skillCandidates.Clear();
                    return true;
                }

                case TowerSpecializationSkillKind.AegiswardDrum:
                {
                    var triggerReady = false;
                    var rallyCenter = sitePos;
                    for (var gIdx = 0; gIdx < _guards.Count; gIdx++)
                    {
                        var g = _guards[gIdx];
                        if (g.SiteIndex == tower.SiteIndex && g.IsAlive)
                        {
                            rallyCenter = g.Position;
                            if (g.IsEngaged || g.Health < g.MaxHealth)
                            {
                                triggerReady = true;
                                break;
                            }
                        }
                    }
                    if (!triggerReady) return false;

                    var bonusArm = Math.Max(1, (int)Math.Round(spec.SkillControlValue));
                    AddCombatEvent(
                        PrototypeCombatEventKind.TowerSkillTriggered,
                        EntityId.None,
                        EntityId.None,
                        sitePos,
                        rallyCenter,
                        spec.SkillPower,
                        tower.SiteIndex,
                        tower.Kind,
                        spec.Range,
                        spec.SkillRadius,
                        spec.SkillKind);

                    _skillCandidates.Clear();
                    for (var gIdx = 0; gIdx < _guards.Count; gIdx++)
                    {
                        var g = _guards[gIdx];
                        if (g.SiteIndex != tower.SiteIndex || !g.IsAlive) continue;
                        g.Heal(spec.SkillPower);
                        g.ApplyBonusArmor(bonusArm, spec.SkillDurationTicks);
                        for (var eIdx = 0; eIdx < _livingEnemies.Count; eIdx++)
                        {
                            var cand = _livingEnemies[eIdx];
                            if (!cand.IsAlive || cand.Kind == EnemyArchetype.MoYa || _skillCandidates.Contains(cand))
                                continue;
                            if (DistanceSquared(g.Position, cand.PathIndex, cand.PathProgress)
                                <= ((double)spec.SkillRadius * spec.SkillRadius) + DistanceEpsilon)
                            {
                                _skillCandidates.Add(cand);
                            }
                        }
                    }

                    for (var i = 0; i < _skillCandidates.Count; i++)
                    {
                        ApplyDirectSkillDamage(_skillCandidates[i], spec.SkillSecondaryPower, rallyCenter, tower);
                    }
                    _skillCandidates.Clear();
                    return true;
                }

                case TowerSpecializationSkillKind.FalconJavelinVolley:
                {
                    NormalizedPoint? anchor = null;
                    var livingSquadCount = 0;
                    for (var gIdx = 0; gIdx < _guards.Count; gIdx++)
                    {
                        var g = _guards[gIdx];
                        if (g.SiteIndex == tower.SiteIndex && g.IsAlive)
                        {
                            livingSquadCount++;
                            if (!anchor.HasValue) anchor = g.RallyPosition;
                        }
                    }
                    if (livingSquadCount == 0 || !anchor.HasValue) return false;

                    CollectEnemiesWithinRadius(anchor.Value, spec.SkillRadius, includeFlying: true, _skillCandidates);
                    if (_skillCandidates.Count == 0) return false;

                    // Sort candidates by exit priority so javelins focus the most dangerous advancing enemies (including MoYa!)
                    _skillCandidates.Sort((a, b) => HasExitPriority(a, b) ? -1 : 1);
                    var firstTarget = _skillCandidates[0];
                    var firstPos = GetPathPosition(firstTarget.PathIndex, firstTarget.PathProgress);
                    AddCombatEvent(
                        PrototypeCombatEventKind.TowerSkillTriggered,
                        EntityId.None,
                        firstTarget.Id,
                        anchor.Value,
                        firstPos,
                        spec.SkillPower,
                        tower.SiteIndex,
                        tower.Kind,
                        spec.SkillRadius,
                        0f,
                        spec.SkillKind);

                    var throws = Math.Min(livingSquadCount, Math.Max(1, spec.SkillSecondaryPower));
                    for (var shot = 0; shot < throws; shot++)
                    {
                        PrototypeEnemyState chosen = null;
                        for (var cIdx = 0; cIdx < _skillCandidates.Count; cIdx++)
                        {
                            var cand = _skillCandidates[(shot + cIdx) % _skillCandidates.Count];
                            if (cand.IsAlive)
                            {
                                chosen = cand;
                                break;
                            }
                        }
                        if (chosen == null) break;
                        chosen.MarkArmorPierced(spec.SkillDurationTicks);
                        ApplyDirectSkillDamage(chosen, spec.SkillPower, anchor.Value, tower);
                    }
                    _skillCandidates.Clear();
                    return true;
                }

                default:
                    return false;
            }
        }

        private void CollectEnemiesWithinRadius(
            NormalizedPoint center,
            float radius,
            bool includeFlying,
            List<PrototypeEnemyState> results)
        {
            results.Clear();
            var radiusSq = (double)radius * radius;
            for (var index = 0; index < _livingEnemies.Count; index++)
            {
                var cand = _livingEnemies[index];
                if (!cand.IsAlive || (!includeFlying && cand.Kind == EnemyArchetype.MoYa))
                {
                    continue;
                }

                if (DistanceSquared(center, cand.PathIndex, cand.PathProgress) <= radiusSq + DistanceEpsilon)
                {
                    results.Add(cand);
                }
            }
        }

        private PrototypeEnemyState FindHighestHealthTarget(
            NormalizedPoint origin,
            float radius,
            bool includeFlying)
        {
            var radiusSq = (double)radius * radius;
            PrototypeEnemyState best = null;
            for (var index = 0; index < _livingEnemies.Count; index++)
            {
                var cand = _livingEnemies[index];
                if (!cand.IsAlive || (!includeFlying && cand.Kind == EnemyArchetype.MoYa))
                {
                    continue;
                }

                if (DistanceSquared(origin, cand.PathIndex, cand.PathProgress) > radiusSq + DistanceEpsilon)
                {
                    continue;
                }

                if (best == null || cand.Health > best.Health ||
                    (cand.Health == best.Health && HasExitPriority(cand, best)))
                {
                    best = cand;
                }
            }

            return best;
        }

        private PrototypeEnemyState FindNearestUnchainedEnemy(
            NormalizedPoint origin,
            float jumpRadius,
            List<PrototypeEnemyState> alreadyHit)
        {
            var maxDistSq = ((double)jumpRadius * jumpRadius) + DistanceEpsilon;
            PrototypeEnemyState best = null;
            var bestDistSq = maxDistSq;
            for (var index = 0; index < _livingEnemies.Count; index++)
            {
                var cand = _livingEnemies[index];
                if (!cand.IsAlive || alreadyHit.Contains(cand))
                {
                    continue;
                }

                var dSq = DistanceSquared(origin, cand.PathIndex, cand.PathProgress);
                if (dSq <= bestDistSq)
                {
                    if (best == null || dSq < bestDistSq - DistanceEpsilon || HasExitPriority(cand, best))
                    {
                        best = cand;
                        bestDistSq = dSq;
                    }
                }
            }

            return best;
        }

        private void ApplyDirectSkillDamage(
            PrototypeEnemyState enemy,
            int rawTrueDamage,
            NormalizedPoint sourcePos,
            PrototypeTowerState tower)
        {
            if (enemy == null || !enemy.IsAlive || rawTrueDamage <= 0)
            {
                return;
            }

            var enemyDef = Balance.GetEnemyDefinition(enemy.Kind);
            var applied = Math.Min(enemy.Health, Math.Max(1, rawTrueDamage));
            var targetPos = GetPathPosition(enemy.PathIndex, enemy.PathProgress);
            var killed = enemy.TakeDamage(applied);
            AddCombatEvent(
                PrototypeCombatEventKind.EnemyHit,
                EntityId.None,
                enemy.Id,
                sourcePos,
                targetPos,
                applied,
                tower.SiteIndex,
                tower.Kind);
            if (killed)
            {
                _livingEnemies.Remove(enemy);
                Gold += enemyDef.Bounty;
                AddCombatEvent(
                    PrototypeCombatEventKind.EnemyDied,
                    EntityId.None,
                    enemy.Id,
                    sourcePos,
                    targetPos,
                    applied,
                    tower.SiteIndex,
                    tower.Kind);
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
            if (enemyDefinition.Armor > 0 && towerStats.ArmorPiercing >= 0.5f)
            {
                enemy.MarkArmorPierced(90);
            }

            if (tower.IsSpecialized && towerStats.SlowMultiplier < 0.99f)
            {
                enemy.ApplySlow(towerStats.SlowMultiplier, 45);
            }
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
            var piercing = Math.Max(0f, Math.Min(1f, tower.ArmorPiercing));
            var remainingArmor = enemy.EffectiveArmor * (1f - piercing);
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
            float splashRadius = 0f,
            TowerSpecializationSkillKind towerSkillKind = TowerSpecializationSkillKind.None)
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
                splashRadius,
                towerSkillKind));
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

                if (enemy.IsStunned || IsEnemyBlocked(enemy.Id))
                {
                    enemyIndex++;
                    continue;
                }

                var definition = Balance.GetEnemyDefinition(enemy.Kind);
                var speedScale = enemy.IsSlowed ? enemy.ActiveSlowMultiplier : 1f;
                var bossScale = enemy.IsBossEnraged ? 1.18f : 1f;
                enemy.Advance(definition.SpeedPerTick * speedScale * bossScale, _pathLengths[enemy.PathIndex]);
                if (enemy.PathProgress < 1f)
                {
                    enemyIndex++;
                    continue;
                }

                enemy.Leak();
                _livingEnemies.RemoveAt(enemyIndex);
                Lives = Math.Max(0, Lives - definition.LeakDamage);
                BossEscaped = enemy.IsBoss;
                if (BossEscaped || Lives == 0)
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
