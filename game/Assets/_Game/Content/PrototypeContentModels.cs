using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace ShanhaiTD.Content
{
    public enum TowerArchetype
    {
        JiNu,
        SuiHuo,
        SiLing,
        SheBing
    }

    public enum EnemyArchetype
    {
        MoKui,
        JiYuan,
        JiaXiao,
        ShanZao,
        MoYa,
        JiuWei
    }

    /// <summary>Kingdom-Rush-style three-tier battle ruleset per campaign stage.</summary>
    public enum BattleChallengeMode
    {
        Standard = 0,
        IronTrial = 1,
        LoneSeal = 2
    }

    /// <summary>Fourth-tier Kingdom-Rush-style A/B specialization branch chosen once a tower reaches Level 3.</summary>
    public enum TowerSpecializationBranch
    {
        None = 0,
        BranchA = 1,
        BranchB = 2
    }

    /// <summary>Independent cooldown tower skills unlocked by each Level-4 A/B specialization.</summary>
    public enum TowerSpecializationSkillKind
    {
        None = 0,
        NetSnare = 1,
        SunPiercerBolt = 2,
        BlazingMire = 3,
        ThunderQuake = 4,
        ArcaneChain = 5,
        ChronoVortex = 6,
        AegiswardDrum = 7,
        FalconJavelinVolley = 8
    }

    /// <summary>Interactive painted map landmarks that players can tap during battle.</summary>
    public enum BattlefieldLandmarkKind
    {
        BellPavilion = 0,
        SignalBeacon = 1,
        MiguSacredTree = 2,
        ZhaoyaoRuneStele = 3
    }

    /// <summary>
    /// One tier of a tower's linear three-level upgrade path. <see cref="UpgradeCost"/> is
    /// the cost to reach the next tier and is zero on the final tier. Kept separate from
    /// <see cref="TowerDefinition"/> (level-one baseline used by UI and role tests) so the
    /// level curve can evolve without duplicating the base values.
    /// </summary>
    public readonly struct TowerLevelStats
    {
        public TowerLevelStats(
            int level,
            int damage,
            float range,
            int cooldownTicks,
            float splashRadius,
            float armorPiercing,
            float slowMultiplier,
            int upgradeCost)
        {
            if (level < 1 || level > 4)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            if (damage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            if (!IsFinite(range) || range <= 0f || range > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(range));
            }

            if (cooldownTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cooldownTicks));
            }

            if (!IsFinite(splashRadius) || splashRadius < 0f || splashRadius > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(splashRadius));
            }

            if (!IsFinite(armorPiercing) || armorPiercing < 0f || armorPiercing > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(armorPiercing));
            }

            if (!IsFinite(slowMultiplier) || slowMultiplier <= 0f || slowMultiplier > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(slowMultiplier));
            }

            if (upgradeCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(upgradeCost));
            }

            Level = level;
            Damage = damage;
            Range = range;
            CooldownTicks = cooldownTicks;
            SplashRadius = splashRadius;
            ArmorPiercing = armorPiercing;
            SlowMultiplier = slowMultiplier;
            UpgradeCost = upgradeCost;
        }

        public int Level { get; }

        public int Damage { get; }

        public float Range { get; }

        public int CooldownTicks { get; }

        public float SplashRadius { get; }

        public float ArmorPiercing { get; }

        public float SlowMultiplier { get; }

        /// <summary>Cost to upgrade to the next tier; zero on the final tier.</summary>
        public int UpgradeCost { get; }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    /// <summary>Durability and respawn values for one barracks guard tier (L1..L3).</summary>
    public readonly struct GuardLevelStats
    {
        public GuardLevelStats(
            int level,
            int maxHealth,
            int armor,
            int respawnDurationTicks)
        {
            if (level < 1 || level > 4)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            if (maxHealth <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHealth));
            }

            if (armor < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(armor));
            }

            if (respawnDurationTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(respawnDurationTicks));
            }

            Level = level;
            MaxHealth = maxHealth;
            Armor = armor;
            RespawnDurationTicks = respawnDurationTicks;
        }

        public int Level { get; }

        public int MaxHealth { get; }

        public int Armor { get; }

        public int RespawnDurationTicks { get; }
    }

    /// <summary>
    /// Authored combat profile, visual identity, and independent-cooldown tower skill
    /// for one Level-4 specialization branch (Branch A or Branch B) of a tower role.
    /// </summary>
    public sealed class TowerSpecializationDefinition
    {
        public TowerSpecializationDefinition(
            TowerArchetype towerKind,
            TowerSpecializationBranch branch,
            string displayName,
            string roleTag,
            int specializationCost,
            int damage,
            float range,
            int cooldownTicks,
            float splashRadius,
            float armorPiercing,
            float slowMultiplier,
            int guardMaxHealth,
            int guardArmor,
            int guardRespawnDurationTicks,
            TowerSpecializationSkillKind skillKind,
            string skillName,
            string skillSummary,
            int skillCooldownTicks,
            int skillPower,
            int skillSecondaryPower,
            float skillRadius,
            int skillDurationTicks,
            float skillControlValue)
        {
            if (!Enum.IsDefined(typeof(TowerArchetype), towerKind))
                throw new ArgumentOutOfRangeException(nameof(towerKind));
            if (branch != TowerSpecializationBranch.BranchA && branch != TowerSpecializationBranch.BranchB)
                throw new ArgumentOutOfRangeException(nameof(branch));
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("Specialization display name is required.", nameof(displayName));
            if (string.IsNullOrWhiteSpace(roleTag))
                throw new ArgumentException("Specialization role tag is required.", nameof(roleTag));
            if (specializationCost <= 0)
                throw new ArgumentOutOfRangeException(nameof(specializationCost));
            if (damage <= 0)
                throw new ArgumentOutOfRangeException(nameof(damage));
            if (float.IsNaN(range) || float.IsInfinity(range) || range <= 0f || range > 1f)
                throw new ArgumentOutOfRangeException(nameof(range));
            if (cooldownTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(cooldownTicks));
            if (float.IsNaN(splashRadius) || float.IsInfinity(splashRadius) || splashRadius < 0f || splashRadius > 1f)
                throw new ArgumentOutOfRangeException(nameof(splashRadius));
            if (float.IsNaN(armorPiercing) || float.IsInfinity(armorPiercing) || armorPiercing < 0f || armorPiercing > 1f)
                throw new ArgumentOutOfRangeException(nameof(armorPiercing));
            if (float.IsNaN(slowMultiplier) || float.IsInfinity(slowMultiplier) || slowMultiplier <= 0f || slowMultiplier > 1f)
                throw new ArgumentOutOfRangeException(nameof(slowMultiplier));
            if (guardMaxHealth <= 0)
                throw new ArgumentOutOfRangeException(nameof(guardMaxHealth));
            if (guardArmor < 0)
                throw new ArgumentOutOfRangeException(nameof(guardArmor));
            if (guardRespawnDurationTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(guardRespawnDurationTicks));
            if (!Enum.IsDefined(typeof(TowerSpecializationSkillKind), skillKind) || skillKind == TowerSpecializationSkillKind.None)
                throw new ArgumentOutOfRangeException(nameof(skillKind));
            if (string.IsNullOrWhiteSpace(skillName))
                throw new ArgumentException("Specialization skill name is required.", nameof(skillName));
            if (string.IsNullOrWhiteSpace(skillSummary))
                throw new ArgumentException("Specialization skill summary is required.", nameof(skillSummary));
            if (skillCooldownTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(skillCooldownTicks));
            if (skillPower < 0)
                throw new ArgumentOutOfRangeException(nameof(skillPower));
            if (skillSecondaryPower < 0)
                throw new ArgumentOutOfRangeException(nameof(skillSecondaryPower));
            if (float.IsNaN(skillRadius) || float.IsInfinity(skillRadius) || skillRadius < 0f || skillRadius > 1f)
                throw new ArgumentOutOfRangeException(nameof(skillRadius));
            if (skillDurationTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(skillDurationTicks));
            if (float.IsNaN(skillControlValue) || float.IsInfinity(skillControlValue) || skillControlValue < 0f)
                throw new ArgumentOutOfRangeException(nameof(skillControlValue));

            TowerKind = towerKind;
            Branch = branch;
            DisplayName = displayName;
            RoleTag = roleTag;
            SpecializationCost = specializationCost;
            Damage = damage;
            Range = range;
            CooldownTicks = cooldownTicks;
            SplashRadius = splashRadius;
            ArmorPiercing = armorPiercing;
            SlowMultiplier = slowMultiplier;
            GuardMaxHealth = guardMaxHealth;
            GuardArmor = guardArmor;
            GuardRespawnDurationTicks = guardRespawnDurationTicks;
            SkillKind = skillKind;
            SkillName = skillName;
            SkillSummary = skillSummary;
            SkillCooldownTicks = skillCooldownTicks;
            SkillPower = skillPower;
            SkillSecondaryPower = skillSecondaryPower;
            SkillRadius = skillRadius;
            SkillDurationTicks = skillDurationTicks;
            SkillControlValue = skillControlValue;
            CombatStats = new TowerLevelStats(4, damage, range, cooldownTicks, splashRadius, armorPiercing, slowMultiplier, 0);
            GuardStats = new GuardLevelStats(4, guardMaxHealth, guardArmor, guardRespawnDurationTicks);
        }

        public TowerArchetype TowerKind { get; }
        public TowerSpecializationBranch Branch { get; }
        public string DisplayName { get; }
        public string RoleTag { get; }
        public int SpecializationCost { get; }
        public int Damage { get; }
        public float Range { get; }
        public int CooldownTicks { get; }
        public float SplashRadius { get; }
        public float ArmorPiercing { get; }
        public float SlowMultiplier { get; }
        public int GuardMaxHealth { get; }
        public int GuardArmor { get; }
        public int GuardRespawnDurationTicks { get; }
        public TowerSpecializationSkillKind SkillKind { get; }
        public string SkillName { get; }
        public string SkillSummary { get; }
        public int SkillCooldownTicks { get; }
        public int SkillPower { get; }
        public int SkillSecondaryPower { get; }
        public float SkillRadius { get; }
        public int SkillDurationTicks { get; }
        public float SkillControlValue { get; }
        public TowerLevelStats CombatStats { get; }
        public GuardLevelStats GuardStats { get; }
    }

    /// <summary>A point in level space, where both axes use the inclusive zero-to-one range.</summary>
    public readonly struct NormalizedPoint : IEquatable<NormalizedPoint>
    {
        public NormalizedPoint(float x, float y)
        {
            if (!IsFiniteAndNormalized(x))
            {
                throw new ArgumentOutOfRangeException(nameof(x), "A normalized coordinate must be finite and between zero and one.");
            }

            if (!IsFiniteAndNormalized(y))
            {
                throw new ArgumentOutOfRangeException(nameof(y), "A normalized coordinate must be finite and between zero and one.");
            }

            X = x;
            Y = y;
        }

        public float X { get; }

        public float Y { get; }

        public bool Equals(NormalizedPoint other) => X.Equals(other.X) && Y.Equals(other.Y);

        public override bool Equals(object obj) => obj is NormalizedPoint other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (X.GetHashCode() * 397) ^ Y.GetHashCode();
            }
        }

        public static bool operator ==(NormalizedPoint left, NormalizedPoint right) => left.Equals(right);

        public static bool operator !=(NormalizedPoint left, NormalizedPoint right) => !left.Equals(right);

        private static bool IsFiniteAndNormalized(float value) => !float.IsNaN(value)
            && !float.IsInfinity(value)
            && value >= 0f
            && value <= 1f;
    }

    /// <summary>
    /// A discrete coordinate in the authored level grid. The grid is a data-space aid rather
    /// than a visible overlay: rendering still uses normalized coordinates so the illustrated
    /// map remains clean, while paths, pads and future blockers can share exact cell anchors.
    /// </summary>
    public readonly struct GridPoint : IEquatable<GridPoint>
    {
        public GridPoint(int x, int y)
        {
            if (x < 0 || y < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(GridPoint),
                    "A grid coordinate cannot be negative.");
            }

            X = x;
            Y = y;
        }

        public int X { get; }

        public int Y { get; }

        public bool Equals(GridPoint other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is GridPoint other && Equals(other);

        public override int GetHashCode() => (X * 397) ^ Y;

        public static bool operator ==(GridPoint left, GridPoint right) => left.Equals(right);

        public static bool operator !=(GridPoint left, GridPoint right) => !left.Equals(right);
    }

    /// <summary>Logical grid used by an authored map. Coordinates are snapped only when requested.</summary>
    public sealed class LevelGrid
    {
        public const int DefaultColumns = 64;
        public const int DefaultRows = 36;

        public static readonly LevelGrid Continuous = new LevelGrid(DefaultColumns, DefaultRows, false);
        public static readonly LevelGrid Battlefield = new LevelGrid(DefaultColumns, DefaultRows, true);

        public LevelGrid(int columns, int rows, bool snapCoordinates = true)
        {
            if (columns < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(columns));
            }

            if (rows < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(rows));
            }

            Columns = columns;
            Rows = rows;
            SnapCoordinates = snapCoordinates;
        }

        public int Columns { get; }

        public int Rows { get; }

        public bool SnapCoordinates { get; }

        public GridPoint ToGrid(NormalizedPoint point)
        {
            return new GridPoint(
                Clamp((int)Math.Round(point.X * (Columns - 1), MidpointRounding.AwayFromZero), 0, Columns - 1),
                Clamp((int)Math.Round(point.Y * (Rows - 1), MidpointRounding.AwayFromZero), 0, Rows - 1));
        }

        public NormalizedPoint ToNormalized(GridPoint point)
        {
            if (point.X >= Columns || point.Y >= Rows)
            {
                throw new ArgumentOutOfRangeException(nameof(point), "The grid point is outside this level grid.");
            }

            return new NormalizedPoint(
                (float)point.X / (Columns - 1),
                (float)point.Y / (Rows - 1));
        }

        public NormalizedPoint Snap(NormalizedPoint point) => ToNormalized(ToGrid(point));

        public bool IsOnGrid(NormalizedPoint point)
        {
            var snapped = Snap(point);
            return Math.Abs(snapped.X - point.X) < 0.000001f
                && Math.Abs(snapped.Y - point.Y) < 0.000001f;
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }

    /// <summary>Immutable combat and economy values for one tower role.</summary>
    public sealed class TowerDefinition
    {
        public TowerDefinition(
            TowerArchetype kind,
            string displayName,
            int cost,
            float range,
            int damage,
            int cooldownTicks,
            float splashRadius,
            float armorPiercing,
            float slowMultiplier)
        {
            ValidateEnum(kind, nameof(kind));
            DisplayName = RequireText(displayName, nameof(displayName));

            if (cost <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cost));
            }

            if (!IsFinite(range) || range <= 0f || range > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(range));
            }

            if (damage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            if (cooldownTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cooldownTicks));
            }

            if (!IsFinite(splashRadius) || splashRadius < 0f || splashRadius > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(splashRadius));
            }

            if (!IsFinite(armorPiercing) || armorPiercing < 0f || armorPiercing > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(armorPiercing));
            }

            if (!IsFinite(slowMultiplier) || slowMultiplier <= 0f || slowMultiplier > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(slowMultiplier));
            }

            Kind = kind;
            Cost = cost;
            Range = range;
            Damage = damage;
            CooldownTicks = cooldownTicks;
            SplashRadius = splashRadius;
            ArmorPiercing = armorPiercing;
            SlowMultiplier = slowMultiplier;
        }

        public TowerArchetype Kind { get; }

        public string DisplayName { get; }

        public int Cost { get; }

        public float Range { get; }

        public int Damage { get; }

        public int CooldownTicks { get; }

        public float SplashRadius { get; }

        /// <summary>The zero-to-one share of enemy armor ignored by each hit.</summary>
        public float ArmorPiercing { get; }

        /// <summary>The movement-speed multiplier used by this tower's slowing effect; one means no slow.</summary>
        public float SlowMultiplier { get; }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static string RequireText(string value, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("A display name is required.", parameterName);
            }

            return value;
        }

        private static void ValidateEnum(TowerArchetype value, string parameterName)
        {
            if (!Enum.IsDefined(typeof(TowerArchetype), value))
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }
    }

    /// <summary>Immutable movement, durability and reward values for one enemy role.</summary>
    public sealed class EnemyDefinition
    {
        public EnemyDefinition(
            EnemyArchetype kind,
            string displayName,
            int maxHealth,
            float speedPerTick,
            int armor,
            int bounty,
            int leakDamage,
            int? meleeDamage = null)
        {
            if (!Enum.IsDefined(typeof(EnemyArchetype), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A display name is required.", nameof(displayName));
            }

            if (maxHealth <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHealth));
            }

            if (float.IsNaN(speedPerTick) || float.IsInfinity(speedPerTick) || speedPerTick <= 0f || speedPerTick > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(speedPerTick));
            }

            if (armor < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(armor));
            }

            if (bounty <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bounty));
            }

            if (leakDamage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(leakDamage));
            }

            var resolvedMelee = meleeDamage ?? ComputeDefaultMeleeDamage(leakDamage, armor);
            if (resolvedMelee <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(meleeDamage));
            }

            Kind = kind;
            DisplayName = displayName;
            MaxHealth = maxHealth;
            SpeedPerTick = speedPerTick;
            Armor = armor;
            Bounty = bounty;
            LeakDamage = leakDamage;
            MeleeDamage = resolvedMelee;
        }

        public EnemyArchetype Kind { get; }

        public string DisplayName { get; }

        public int MaxHealth { get; }

        /// <summary>Distance in normalized level space travelled during one 30 Hz simulation tick.</summary>
        public float SpeedPerTick { get; }

        public int Armor { get; }

        public int Bounty { get; }

        public int LeakDamage { get; }

        /// <summary>Raw counterattack damage dealt to an engaged barracks guard before guard armor mitigation.</summary>
        public int MeleeDamage { get; }

        public static int ComputeDefaultMeleeDamage(int leakDamage, int armor) =>
            Math.Max(1, 4 + leakDamage + (armor / 8));
    }

    public readonly struct EnemySpawnDefinition
    {
        public EnemySpawnDefinition(EnemyArchetype kind, int delayTicks, int pathIndex = 0)
        {
            if (!Enum.IsDefined(typeof(EnemyArchetype), kind))
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            if (delayTicks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(delayTicks));
            }

            if (pathIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(pathIndex));
            }

            Kind = kind;
            DelayTicks = delayTicks;
            PathIndex = pathIndex;
        }

        public EnemyArchetype Kind { get; }

        /// <summary>Ticks after the preceding spawn; the first spawn normally has zero delay.</summary>
        public int DelayTicks { get; }

        /// <summary>Index into the level's path list; selects which entry/route this enemy takes.</summary>
        public int PathIndex { get; }
    }

    public sealed class WaveDefinition
    {
        private readonly ReadOnlyCollection<EnemySpawnDefinition> _spawns;

        public WaveDefinition(string displayName, IEnumerable<EnemySpawnDefinition> spawns, int fixedSupply = 0)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A wave display name is required.", nameof(displayName));
            }

            if (spawns == null)
            {
                throw new ArgumentNullException(nameof(spawns));
            }

            if (fixedSupply < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fixedSupply));
            }

            var copy = new List<EnemySpawnDefinition>(spawns);
            if (copy.Count == 0)
            {
                throw new ArgumentException("A wave must contain at least one spawn.", nameof(spawns));
            }

            DisplayName = displayName;
            FixedSupply = fixedSupply;
            _spawns = copy.AsReadOnly();
        }

        public string DisplayName { get; }

        /// <summary>Fixed gold granted when this wave is fully cleared. About 30% of economy per the balance notes.</summary>
        public int FixedSupply { get; }

        public IReadOnlyList<EnemySpawnDefinition> Spawns => _spawns;
    }

    /// <summary>
    /// One pre-authored route through the level, from its entry to the shared exit. An
    /// enemy walks this polyline from start to finish; different waves can use different
    /// routes so the same map demands a spread-out defence.
    /// </summary>
    public sealed class PrototypePath
    {
        private readonly ReadOnlyCollection<NormalizedPoint> _points;

        public PrototypePath(ContentId id, string displayName, IEnumerable<NormalizedPoint> points)
        {
            if (!id.IsValid)
            {
                throw new ArgumentException("A path requires an id.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A path requires a display name.", nameof(displayName));
            }

            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }

            var copy = new List<NormalizedPoint>(points);
            if (copy.Count < 2)
            {
                throw new ArgumentException("A path requires at least two points.", nameof(points));
            }

            for (var index = 0; index < copy.Count - 1; index++)
            {
                if (copy[index] == copy[index + 1])
                {
                    throw new ArgumentException("Consecutive path points must be distinct.", nameof(points));
                }
            }

            Id = id;
            DisplayName = displayName;
            _points = copy.AsReadOnly();
        }

        public ContentId Id { get; }

        public string DisplayName { get; }

        public IReadOnlyList<NormalizedPoint> Points => _points;
    }

    /// <summary>Immutable authored configuration for one clickable environmental landmark on a stage map.</summary>
    public sealed class BattlefieldLandmarkDefinition
    {
        public BattlefieldLandmarkDefinition(
            ContentId id,
            BattlefieldLandmarkKind kind,
            string displayName,
            string actionLabel,
            string summary,
            NormalizedPoint position,
            int goldCost,
            int cooldownTicks,
            bool isOneTimePermanent,
            float effectRadius,
            int effectPower,
            int bonusGold = 0)
        {
            if (!id.IsValid) throw new ArgumentException("Landmark id is required.", nameof(id));
            if (!Enum.IsDefined(typeof(BattlefieldLandmarkKind), kind)) throw new ArgumentOutOfRangeException(nameof(kind));
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Landmark display name is required.", nameof(displayName));
            if (string.IsNullOrWhiteSpace(actionLabel)) throw new ArgumentException("Landmark action label is required.", nameof(actionLabel));
            if (goldCost < 0) throw new ArgumentOutOfRangeException(nameof(goldCost));
            if (cooldownTicks < 0) throw new ArgumentOutOfRangeException(nameof(cooldownTicks));
            if (float.IsNaN(effectRadius) || float.IsInfinity(effectRadius) || effectRadius < 0f || effectRadius > 1.5f)
                throw new ArgumentOutOfRangeException(nameof(effectRadius));
            if (effectPower < 0) throw new ArgumentOutOfRangeException(nameof(effectPower));
            if (bonusGold < 0) throw new ArgumentOutOfRangeException(nameof(bonusGold));

            Id = id;
            Kind = kind;
            DisplayName = displayName;
            ActionLabel = actionLabel;
            Summary = summary ?? string.Empty;
            Position = position;
            GoldCost = goldCost;
            CooldownTicks = cooldownTicks;
            IsOneTimePermanent = isOneTimePermanent;
            EffectRadius = effectRadius;
            EffectPower = effectPower;
            BonusGold = bonusGold;
        }

        public ContentId Id { get; }
        public BattlefieldLandmarkKind Kind { get; }
        public string DisplayName { get; }
        public string ActionLabel { get; }
        public string Summary { get; }
        public NormalizedPoint Position { get; }
        public int GoldCost { get; }
        public int CooldownTicks { get; }
        public bool IsOneTimePermanent { get; }
        public float EffectRadius { get; }
        public int EffectPower { get; }
        public int BonusGold { get; }
    }

    public sealed class PrototypeLevelDefinition
    {
        private readonly ReadOnlyCollection<PrototypePath> _paths;
        private readonly ReadOnlyCollection<NormalizedPoint> _buildSites;
        private readonly ReadOnlyCollection<WaveDefinition> _waves;
        private readonly ReadOnlyCollection<BattlefieldLandmarkDefinition> _landmarks;

        /// <summary>
        /// Single-path convenience constructor: wraps the given polyline as the level's
        /// only route. Kept for fixtures and back-compatibility with older content.
        /// </summary>
        public PrototypeLevelDefinition(
            ContentId id,
            string displayName,
            string storyLine,
            int startingGold,
            int startingLives,
            IEnumerable<NormalizedPoint> path,
            IEnumerable<NormalizedPoint> buildSites,
            IEnumerable<WaveDefinition> waves)
            : this(id, displayName, storyLine, startingGold, startingLives,
                new[] { new PrototypePath(new ContentId(id.Value + ".path-main"), "主路", path) },
                buildSites, waves, null)
        {
        }

        public PrototypeLevelDefinition(
            ContentId id,
            string displayName,
            string storyLine,
            int startingGold,
            int startingLives,
            IEnumerable<PrototypePath> paths,
            IEnumerable<NormalizedPoint> buildSites,
            IEnumerable<WaveDefinition> waves,
            LevelGrid grid = null,
            string backgroundResource = null,
            string tacticalHint = "先择塔落印，再启妖潮",
            IEnumerable<BattlefieldLandmarkDefinition> landmarks = null,
            BattleChallengeMode challengeMode = BattleChallengeMode.Standard,
            int maxAllowedTowerLevel = 4)
        {
            if (!id.IsValid)
            {
                throw new ArgumentException("A level id is required.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("A level display name is required.", nameof(displayName));
            }

            if (string.IsNullOrWhiteSpace(storyLine))
            {
                throw new ArgumentException("A story line is required.", nameof(storyLine));
            }

            if (startingGold < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingGold));
            }

            if (startingLives <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingLives));
            }

            if (!Enum.IsDefined(typeof(BattleChallengeMode), challengeMode))
            {
                throw new ArgumentOutOfRangeException(nameof(challengeMode));
            }

            if (maxAllowedTowerLevel < 1 || maxAllowedTowerLevel > 4)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAllowedTowerLevel));
            }

            var pathCopy = CopyRequired(paths, nameof(paths));
            if (pathCopy.Count == 0)
            {
                throw new ArgumentException("A level requires at least one path.", nameof(paths));
            }

            for (var index = 0; index < pathCopy.Count; index++)
            {
                if (pathCopy[index] == null)
                {
                    throw new ArgumentException("Level paths cannot contain null entries.", nameof(paths));
                }
            }

            var buildSiteCopy = CopyRequired(buildSites, nameof(buildSites));
            if (buildSiteCopy.Count == 0)
            {
                throw new ArgumentException("A level requires at least one build site.", nameof(buildSites));
            }

            var waveCopy = CopyRequired(waves, nameof(waves));
            if (waveCopy.Count == 0)
            {
                throw new ArgumentException("A level requires at least one wave.", nameof(waves));
            }

            for (var index = 0; index < waveCopy.Count; index++)
            {
                if (waveCopy[index] == null)
                {
                    throw new ArgumentException("Level waves cannot contain null entries.", nameof(waves));
                }
            }

            Grid = grid ?? LevelGrid.Continuous;
            if (Grid.SnapCoordinates)
            {
                var snappedPaths = new List<PrototypePath>(pathCopy.Count);
                for (var index = 0; index < pathCopy.Count; index++)
                {
                    var source = pathCopy[index];
                    var snappedPoints = new List<NormalizedPoint>(source.Points.Count);
                    for (var pointIndex = 0; pointIndex < source.Points.Count; pointIndex++)
                    {
                        snappedPoints.Add(Grid.Snap(source.Points[pointIndex]));
                    }

                    snappedPaths.Add(new PrototypePath(source.Id, source.DisplayName, snappedPoints));
                }

                pathCopy = snappedPaths;
                for (var index = 0; index < buildSiteCopy.Count; index++)
                {
                    buildSiteCopy[index] = Grid.Snap(buildSiteCopy[index]);
                }
            }

            // Every spawn must reference an existing route.
            for (var waveIndex = 0; waveIndex < waveCopy.Count; waveIndex++)
            {
                var spawns = waveCopy[waveIndex].Spawns;
                for (var spawnIndex = 0; spawnIndex < spawns.Count; spawnIndex++)
                {
                    if (spawns[spawnIndex].PathIndex >= pathCopy.Count)
                    {
                        throw new ArgumentOutOfRangeException(nameof(paths),
                            $"Wave {waveIndex} references path index {spawns[spawnIndex].PathIndex} but the level has {pathCopy.Count} path(s).");
                    }
                }
            }

            Id = id;
            DisplayName = displayName;
            StoryLine = storyLine;
            BackgroundResource = backgroundResource;
            TacticalHint = tacticalHint ?? string.Empty;
            StartingGold = startingGold;
            StartingLives = startingLives;
            ChallengeMode = challengeMode;
            MaxAllowedTowerLevel = maxAllowedTowerLevel;
            _paths = pathCopy.AsReadOnly();
            _buildSites = buildSiteCopy.AsReadOnly();
            _waves = waveCopy.AsReadOnly();
            var landmarkList = landmarks != null ? new List<BattlefieldLandmarkDefinition>(landmarks) : new List<BattlefieldLandmarkDefinition>(0);
            _landmarks = landmarkList.AsReadOnly();
        }

        public ContentId Id { get; }

        public string DisplayName { get; }

        public string StoryLine { get; }

        /// <summary>Optional Resources path. No art means the roads/sites use the greybox view.</summary>
        public string BackgroundResource { get; }

        public string TacticalHint { get; }

        public int StartingGold { get; }

        public int StartingLives { get; }

        public BattleChallengeMode ChallengeMode { get; }

        public int MaxAllowedTowerLevel { get; }

        public LevelGrid Grid { get; }

        public IReadOnlyList<PrototypePath> Paths => _paths;

        /// <summary>The primary route; kept so single-path consumers and older views keep working.</summary>
        public IReadOnlyList<NormalizedPoint> Path => _paths[0].Points;

        public IReadOnlyList<NormalizedPoint> BuildSites => _buildSites;

        public IReadOnlyList<WaveDefinition> Waves => _waves;

        public IReadOnlyList<BattlefieldLandmarkDefinition> Landmarks => _landmarks;

        private static List<T> CopyRequired<T>(IEnumerable<T> source, string parameterName)
        {
            if (source == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            return new List<T>(source);
        }
    }

    /// <summary>
    /// Pure ruleset transformer for Kingdom-Rush-style stage modes:
    /// Standard (10-12 waves, 20 lives, 1-3 stars), Iron Trial (6 elite waves, 1 life, +15% enemy HP),
    /// and Lone Seal (6 tactical waves, 1 life, towers capped at Level 3 with Lv.4 specializations locked).
    /// </summary>
    public static class BattleChallengeCatalog
    {
        public static string GetModeDisplayName(BattleChallengeMode mode)
        {
            switch (mode)
            {
                case BattleChallengeMode.IronTrial:
                    return "铁血试炼";
                case BattleChallengeMode.LoneSeal:
                    return "孤印绝境";
                default:
                    return "正名正卷";
            }
        }

        public static string GetModeSealName(BattleChallengeMode mode)
        {
            switch (mode)
            {
                case BattleChallengeMode.IronTrial:
                    return "铁血朱印";
                case BattleChallengeMode.LoneSeal:
                    return "孤印金章";
                default:
                    return "正名星章";
            }
        }

        public static string GetModeRuleSummary(BattleChallengeMode mode)
        {
            switch (mode)
            {
                case BattleChallengeMode.IronTrial:
                    return "铁血试炼：仅1点气数（零漏怪）、6波精锐急袭、异兽气血+15%，胜者授「铁血朱印」";
                case BattleChallengeMode.LoneSeal:
                    return "孤印绝境：仅1点气数（零漏怪）、6波诡道突袭、百工限升叁阶（禁肆阶专精），胜者授「孤印金章」";
                default:
                    return "正名正卷：20点气数、全波次完整妖潮，按剩余气数评定1-3枚正名星章";
            }
        }

        public static void ApplyMode(
            BattleChallengeMode mode,
            PrototypeLevelDefinition baseLevel,
            BalanceTable baseBalance,
            out PrototypeLevelDefinition modeLevel,
            out BalanceTable modeBalance)
        {
            if (baseLevel == null) throw new ArgumentNullException(nameof(baseLevel));
            if (baseBalance == null) throw new ArgumentNullException(nameof(baseBalance));

            if (mode == BattleChallengeMode.Standard)
            {
                modeLevel = baseLevel;
                modeBalance = baseBalance;
                return;
            }

            var sourceWaves = baseLevel.Waves;
            var targetWaveCount = Math.Min(6, sourceWaves.Count);
            var selectedWaves = new List<WaveDefinition>(targetWaveCount);

            if (mode == BattleChallengeMode.IronTrial)
            {
                var startIdx = Math.Max(0, sourceWaves.Count - targetWaveCount);
                for (var i = 0; i < targetWaveCount; i++)
                {
                    var w = sourceWaves[startIdx + i];
                    selectedWaves.Add(new WaveDefinition(
                        $"铁血·{i + 1}（{w.DisplayName}）",
                        w.Spawns,
                        w.FixedSupply + 12));
                }

                var toughEnemies = new List<EnemyDefinition>(baseBalance.Enemies.Count);
                for (var i = 0; i < baseBalance.Enemies.Count; i++)
                {
                    var e = baseBalance.Enemies[i];
                    var boostedHp = Math.Max(1, (int)Math.Round(e.MaxHealth * 1.15f));
                    toughEnemies.Add(new EnemyDefinition(
                        e.Kind,
                        e.DisplayName,
                        boostedHp,
                        e.SpeedPerTick,
                        e.Armor,
                        e.Bounty,
                        e.LeakDamage,
                        e.MeleeDamage));
                }

                modeBalance = new BalanceTable(
                    baseBalance.Id,
                    baseBalance.DisplayName + "（铁血试炼）",
                    baseBalance.Towers,
                    baseBalance.GuardTiers,
                    toughEnemies,
                    baseBalance.SellRefundRatio,
                    baseBalance.EarlyWaveMinBonus,
                    baseBalance.EarlyWaveMaxBonus,
                    baseBalance.EarlyWavePerEnemyBonus,
                    baseBalance.SkyfireCooldownScale,
                    baseBalance.SkyfireBonusDamage,
                    baseBalance.MilitiaCooldownScale,
                    baseBalance.MilitiaDurationScale,
                    baseBalance.MilitiaBonusHealth);

                modeLevel = new PrototypeLevelDefinition(
                    baseLevel.Id,
                    baseLevel.DisplayName,
                    baseLevel.StoryLine,
                    startingGold: baseLevel.StartingGold + 150 + (Math.Max(0, sourceWaves.Count - targetWaveCount) * 55),
                    startingLives: 1,
                    paths: baseLevel.Paths,
                    buildSites: baseLevel.BuildSites,
                    waves: selectedWaves,
                    grid: baseLevel.Grid,
                    backgroundResource: baseLevel.BackgroundResource,
                    tacticalHint: "【铁血试炼】仅1点气数、异兽气血+15%！善用开局军资与地标零漏破敌。",
                    landmarks: baseLevel.Landmarks,
                    challengeMode: BattleChallengeMode.IronTrial,
                    maxAllowedTowerLevel: 4);
                return;
            }

            // LoneSeal mode: 1 life, 6 tactical waves spanning mid-to-late mix, towers capped at Level 3!
            if (sourceWaves.Count <= 6)
            {
                for (var i = 0; i < sourceWaves.Count; i++)
                {
                    var w = sourceWaves[i];
                    selectedWaves.Add(new WaveDefinition($"孤印·{i + 1}（{w.DisplayName}）", w.Spawns, w.FixedSupply + 10));
                }
            }
            else
            {
                var last = sourceWaves.Count - 1;
                var indices = new[]
                {
                    Math.Min(last, 2),
                    Math.Min(last, 4),
                    Math.Min(last, 5),
                    Math.Min(last, last - 3),
                    Math.Min(last, last - 1),
                    last
                };
                var used = new HashSet<int>();
                var ordinal = 1;
                for (var i = 0; i < indices.Length; i++)
                {
                    var idx = indices[i];
                    while (used.Contains(idx) && idx > 0) idx--;
                    while (used.Contains(idx) && idx < last) idx++;
                    if (used.Add(idx))
                    {
                        var w = sourceWaves[idx];
                        selectedWaves.Add(new WaveDefinition(
                            $"孤印·{ordinal}（{w.DisplayName}）",
                            w.Spawns,
                            w.FixedSupply + 10));
                        ordinal++;
                    }
                }
            }

            modeBalance = baseBalance;
            modeLevel = new PrototypeLevelDefinition(
                baseLevel.Id,
                baseLevel.DisplayName,
                baseLevel.StoryLine,
                startingGold: baseLevel.StartingGold + 140 + (Math.Max(0, sourceWaves.Count - targetWaveCount) * 55),
                startingLives: 1,
                paths: baseLevel.Paths,
                buildSites: baseLevel.BuildSites,
                waves: selectedWaves,
                grid: baseLevel.Grid,
                backgroundResource: baseLevel.BackgroundResource,
                tacticalHint: "【孤印绝境】仅1点气数且百工限升叁阶！依靠四塔协同与双神通零漏通关。",
                landmarks: baseLevel.Landmarks,
                challengeMode: BattleChallengeMode.LoneSeal,
                maxAllowedTowerLevel: 3);
        }
    }
}
