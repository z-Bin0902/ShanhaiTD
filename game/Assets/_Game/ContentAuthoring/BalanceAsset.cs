using System;
using System.Collections.Generic;
using ShanhaiTD.Content;
using UnityEngine;

namespace ShanhaiTD.Content.Authoring
{
    /// <summary>
    /// Designer-facing ScriptableObject for tower, barracks-guard, enemy and economy tuning.
    /// Baked into <c>Resources/Content/Balance/balance.default.asset</c> so combat numbers
    /// live in authored data rather than hardcoded switch statements.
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
        public struct TowerRoleData
        {
            public TowerArchetype kind;
            public string displayName;
            public int cost;
            public TowerTierData[] tiers;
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

        [Header("Towers (4 roles x 3 tiers)")]
        [SerializeField] private TowerRoleData[] towers = Array.Empty<TowerRoleData>();

        [Header("Barracks Guards (3 tiers)")]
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
                    towerEntries.Add(new TowerBalanceEntry(definition, stats));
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
                    tiers = tierArray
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
    }
}
