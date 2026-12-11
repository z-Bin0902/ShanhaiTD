using System;
using System.Collections.Generic;
using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Content.Authoring
{
    /// <summary>
    /// Designer-facing ScriptableObject for tower (Lv.1-3 + Lv.4 A/B specializations & tower skills),
    /// barracks-guard, enemy and economy tuning. Baked into <c>Resources/Content/Balance/balance.default.asset</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "ShanhaiTD/Balance", fileName = "Balance")]
    public sealed class BalanceAsset : ScriptableObject
    {
        [Serializable]
        public struct TowerTierData
        {
            public int level;
            public int damage;
            public float range;
            public int cooldownTicks;
            public float splashRadius;
            public float armorPiercing;
            public float slowMultiplier;
            public int upgradeCost;
        }

        [Serializable]
        public struct TowerSpecializationData
        {
            public TowerSpecializationBranch branch;
            public string displayName;
            public string roleTag;
            public int specializationCost;
            public int damage;
            public float range;
            public int cooldownTicks;
            public float splashRadius;
            public float armorPiercing;
            public float slowMultiplier;
            public int guardMaxHealth;
            public int guardArmor;
            public int guardRespawnDurationTicks;
            public TowerSpecializationSkillKind skillKind;
            public string skillName;
            public string skillSummary;
            public int skillCooldownTicks;
            public int skillPower;
            public int skillSecondaryPower;
            public float skillRadius;
            public int skillDurationTicks;
            public float skillControlValue;
        }

        [Serializable]
        public struct TowerRoleData
        {
            public TowerArchetype kind;
            public string displayName;
            public int cost;
            public TowerTierData[] tiers;
            public TowerSpecializationData branchA;
            public TowerSpecializationData branchB;
        }

        [Serializable]
        public struct GuardTierData
        {
            public int level;
            public int maxHealth;
            public int armor;
            public int respawnDurationTicks;
        }

        [Serializable]
        public struct EnemyRoleData
        {
            public EnemyArchetype kind;
            public string displayName;
            public int maxHealth;
            public float speedPerTick;
            public int armor;
            public int bounty;
            public int leakDamage;
            public int meleeDamage;
        }

        [Header("Identity")]
        [SerializeField] private string balanceId = "balance.default";
        [SerializeField] private string displayName = "南山默认数值表";

        [Header("Economy")]
        [SerializeField] private float sellRefundRatio = 0.70f;
        [SerializeField] private int earlyWaveMinBonus = 4;
        [SerializeField] private int earlyWaveMaxBonus = 18;
        [SerializeField] private int earlyWavePerEnemyBonus = 2;

        [Header("Towers (4 roles x 3 linear tiers + A/B Lv.4 specializations)")]
        [SerializeField] private TowerRoleData[] towers = Array.Empty<TowerRoleData>();

        [Header("Barracks Guards (3 linear tiers)")]
        [SerializeField] private GuardTierData[] guardTiers = Array.Empty<GuardTierData>();

        [Header("Enemies")]
        [SerializeField] private EnemyRoleData[] enemies = Array.Empty<EnemyRoleData>();

        public string BalanceId => balanceId;

        public BalanceTable ToDefinition()
        {
            var towerEntries = new List<TowerBalanceEntry>(towers?.Length ?? 0);
            if (towers != null)
            {
                for (var index = 0; index < towers.Length; index++)
                {
                    var role = towers[index];
                    if (role.tiers == null || role.tiers.Length == 0)
                    {
                        throw new InvalidOperationException($"Tower '{role.kind}' has no tiers configured.");
                    }

                    var stats = new TowerLevelStats[role.tiers.Length];
                    for (var tierIndex = 0; tierIndex < role.tiers.Length; tierIndex++)
                    {
                        var tier = role.tiers[tierIndex];
                        stats[tierIndex] = new TowerLevelStats(
                            tier.level,
                            tier.damage,
                            tier.range,
                            tier.cooldownTicks,
                            tier.splashRadius,
                            tier.armorPiercing,
                            tier.slowMultiplier,
                            tier.upgradeCost);
                    }

                    var levelOne = stats[0];
                    var definition = new TowerDefinition(
                        role.kind,
                        role.displayName,
                        role.cost,
                        levelOne.Range,
                        levelOne.Damage,
                        levelOne.CooldownTicks,
                        levelOne.SplashRadius,
                        levelOne.ArmorPiercing,
                        levelOne.SlowMultiplier);

                    var specA = ToSpecializationDefinition(role.kind, TowerSpecializationBranch.BranchA, role.branchA);
                    var specB = ToSpecializationDefinition(role.kind, TowerSpecializationBranch.BranchB, role.branchB);
                    towerEntries.Add(new TowerBalanceEntry(definition, stats, specA, specB));
                }
            }

            var guards = new GuardLevelStats[guardTiers?.Length ?? 0];
            for (var index = 0; index < guards.Length; index++)
            {
                var guard = guardTiers[index];
                guards[index] = new GuardLevelStats(
                    guard.level,
                    guard.maxHealth,
                    guard.armor,
                    guard.respawnDurationTicks);
            }

            var enemyDefs = new EnemyDefinition[enemies?.Length ?? 0];
            for (var index = 0; index < enemyDefs.Length; index++)
            {
                var enemy = enemies[index];
                enemyDefs[index] = new EnemyDefinition(
                    enemy.kind,
                    enemy.displayName,
                    enemy.maxHealth,
                    enemy.speedPerTick,
                    enemy.armor,
                    enemy.bounty,
                    enemy.leakDamage,
                    enemy.meleeDamage > 0 ? enemy.meleeDamage : (int?)null);
            }

            return new BalanceTable(
                new ContentId(balanceId),
                displayName,
                towerEntries,
                guards,
                enemyDefs,
                sellRefundRatio,
                earlyWaveMinBonus,
                earlyWaveMaxBonus,
                earlyWavePerEnemyBonus);
        }

        public void CopyFrom(BalanceTable table)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            balanceId = table.Id.Value;
            displayName = table.DisplayName;
            sellRefundRatio = table.SellRefundRatio;
            earlyWaveMinBonus = table.EarlyWaveMinBonus;
            earlyWaveMaxBonus = table.EarlyWaveMaxBonus;
            earlyWavePerEnemyBonus = table.EarlyWavePerEnemyBonus;

            towers = new TowerRoleData[table.Towers.Count];
            for (var index = 0; index < towers.Length; index++)
            {
                var entry = table.Towers[index];
                var tierArray = new TowerTierData[entry.Tiers.Count];
                for (var tierIndex = 0; tierIndex < tierArray.Length; tierIndex++)
                {
                    var tier = entry.Tiers[tierIndex];
                    tierArray[tierIndex] = new TowerTierData
                    {
                        level = tier.Level,
                        damage = tier.Damage,
                        range = tier.Range,
                        cooldownTicks = tier.CooldownTicks,
                        splashRadius = tier.SplashRadius,
                        armorPiercing = tier.ArmorPiercing,
                        slowMultiplier = tier.SlowMultiplier,
                        upgradeCost = tier.UpgradeCost
                    };
                }

                towers[index] = new TowerRoleData
                {
                    kind = entry.Definition.Kind,
                    displayName = entry.Definition.DisplayName,
                    cost = entry.Definition.Cost,
                    tiers = tierArray,
                    branchA = FromSpecializationDefinition(entry.BranchA),
                    branchB = FromSpecializationDefinition(entry.BranchB)
                };
            }

            guardTiers = new GuardTierData[table.GuardTiers.Count];
            for (var index = 0; index < guardTiers.Length; index++)
            {
                var guard = table.GuardTiers[index];
                guardTiers[index] = new GuardTierData
                {
                    level = guard.Level,
                    maxHealth = guard.MaxHealth,
                    armor = guard.Armor,
                    respawnDurationTicks = guard.RespawnDurationTicks
                };
            }

            enemies = new EnemyRoleData[table.Enemies.Count];
            for (var index = 0; index < enemies.Length; index++)
            {
                var enemy = table.Enemies[index];
                enemies[index] = new EnemyRoleData
                {
                    kind = enemy.Kind,
                    displayName = enemy.DisplayName,
                    maxHealth = enemy.MaxHealth,
                    speedPerTick = enemy.SpeedPerTick,
                    armor = enemy.Armor,
                    bounty = enemy.Bounty,
                    leakDamage = enemy.LeakDamage,
                    meleeDamage = enemy.MeleeDamage
                };
            }
        }

        private static TowerSpecializationDefinition ToSpecializationDefinition(
            TowerArchetype kind,
            TowerSpecializationBranch expectedBranch,
            TowerSpecializationData data)
        {
            if (data.specializationCost <= 0 || string.IsNullOrWhiteSpace(data.displayName))
            {
                return PrototypeContent.CreateDefaultSpecialization(kind, expectedBranch);
            }

            return new TowerSpecializationDefinition(
                kind,
                expectedBranch,
                data.displayName,
                data.roleTag,
                data.specializationCost,
                data.damage,
                data.range,
                data.cooldownTicks,
                data.splashRadius,
                data.armorPiercing,
                data.slowMultiplier,
                data.guardMaxHealth,
                data.guardArmor,
                data.guardRespawnDurationTicks,
                data.skillKind,
                data.skillName,
                data.skillSummary,
                data.skillCooldownTicks,
                data.skillPower,
                data.skillSecondaryPower,
                data.skillRadius,
                data.skillDurationTicks,
                data.skillControlValue);
        }

        private static TowerSpecializationData FromSpecializationDefinition(TowerSpecializationDefinition spec)
        {
            return new TowerSpecializationData
            {
                branch = spec.Branch,
                displayName = spec.DisplayName,
                roleTag = spec.RoleTag,
                specializationCost = spec.SpecializationCost,
                damage = spec.Damage,
                range = spec.Range,
                cooldownTicks = spec.CooldownTicks,
                splashRadius = spec.SplashRadius,
                armorPiercing = spec.ArmorPiercing,
                slowMultiplier = spec.SlowMultiplier,
                guardMaxHealth = spec.GuardMaxHealth,
                guardArmor = spec.GuardArmor,
                guardRespawnDurationTicks = spec.GuardRespawnDurationTicks,
                skillKind = spec.SkillKind,
                skillName = spec.SkillName,
                skillSummary = spec.SkillSummary,
                skillCooldownTicks = spec.SkillCooldownTicks,
                skillPower = spec.SkillPower,
                skillSecondaryPower = spec.SkillSecondaryPower,
                skillRadius = spec.SkillRadius,
                skillDurationTicks = spec.SkillDurationTicks,
                skillControlValue = spec.SkillControlValue
            };
        }
    }
}
