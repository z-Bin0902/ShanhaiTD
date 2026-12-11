using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using ShanhaiTD.Content;

namespace ShanhaiTD.Meta
{
    public enum ScrollTalentId
    {
        SupplyCache = 0,
        JiNuRapid = 1,
        SuiHuoEmber = 2,
        SiLingSunder = 3,
        SheBingBastion = 4,
        DivineSealMastery = 5
    }

    public sealed class ScrollTalentDefinition
    {
        public const int MaxRank = 2;

        public ScrollTalentDefinition(
            ScrollTalentId id,
            string persistenceKey,
            string sealGlyph,
            string displayName,
            string roleSubtitle,
            string rankOneSummary,
            string rankTwoSummary)
        {
            Id = id;
            PersistenceKey = persistenceKey ?? throw new ArgumentNullException(nameof(persistenceKey));
            SealGlyph = sealGlyph ?? throw new ArgumentNullException(nameof(sealGlyph));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            RoleSubtitle = roleSubtitle ?? string.Empty;
            RankOneSummary = rankOneSummary ?? string.Empty;
            RankTwoSummary = rankTwoSummary ?? string.Empty;
        }

        public ScrollTalentId Id { get; }

        public string PersistenceKey { get; }

        public string SealGlyph { get; }

        public string DisplayName { get; }

        public string RoleSubtitle { get; }

        public string RankOneSummary { get; }

        public string RankTwoSummary { get; }

        public static int GetNextRankCost(int currentRank)
        {
            if (currentRank == 0) return 1;
            if (currentRank == 1) return 2;
            return 0;
        }

        public static int GetCumulativeStarCost(int rank)
        {
            if (rank <= 0) return 0;
            if (rank == 1) return 1;
            return 3;
        }
    }

    /// <summary>
    /// Out-of-battle Scroll-Seal Talent Pavilion catalogue and pure balance/level transformer.
    /// Zero allocations and 100% identity pass-through when no talents are allocated.
    /// </summary>
    public static class ScrollTalentCatalog
    {
        private static readonly ReadOnlyCollection<ScrollTalentDefinition> Definitions =
            new List<ScrollTalentDefinition>
            {
                new ScrollTalentDefinition(
                    ScrollTalentId.SupplyCache,
                    "supply-cache",
                    "粮",
                    "驿传粮秣",
                    "开局灵材 · 催阵厚赏",
                    "壹阶（1★）：开局灵材 +35，催阵赏金上限 +6",
                    "贰阶（2★）：开局灵材 +75，催阵赏金上限 +14"),
                new ScrollTalentDefinition(
                    ScrollTalentId.JiNuRapid,
                    "jinu-rapid",
                    "弩",
                    "连珠劲弩",
                    "机弩速射 · 防空压制",
                    "壹阶（1★）：机弩各阶伤害 +2，装填加快 11%",
                    "贰阶（2★）：机弩各阶伤害 +5，装填加快 22%，射程 +6%"),
                new ScrollTalentDefinition(
                    ScrollTalentId.SuiHuoEmber,
                    "suihuo-ember",
                    "燧",
                    "烈燧燎原",
                    "爆燃增伤 · 溅射扩圈",
                    "壹阶（1★）：燧火各阶伤害 +5，溅射范围 +15%",
                    "贰阶（2★）：燧火各阶伤害 +11，溅射范围 +30%"),
                new ScrollTalentDefinition(
                    ScrollTalentId.SiLingSunder,
                    "siling-sunder",
                    "灵",
                    "破妄灵枢",
                    "贯甲灵弹 · 远距点杀",
                    "壹阶（1★）：司灵各阶伤害 +5，射程 +6%",
                    "贰阶（2★）：司灵各阶伤害 +11，射程 +12%"),
                new ScrollTalentDefinition(
                    ScrollTalentId.SheBingBastion,
                    "shebing-bastion",
                    "甲",
                    "镇岳社甲",
                    "社兵坚甲 · 疾速整备",
                    "壹阶（1★）：社兵气血 +22、护甲 +1，复活加快 15%",
                    "贰阶（2★）：社兵气血 +48、护甲 +2、攻击 +3，复活加快 30%"),
                new ScrollTalentDefinition(
                    ScrollTalentId.DivineSealMastery,
                    "divine-seal",
                    "印",
                    "朱批神速",
                    "天火增威 · 双印回气",
                    "壹阶（1★）：天火/义勇冷却 -16%，天火伤害 +18，义勇驻守 +20%",
                    "贰阶（2★）：天火/义勇冷却 -30%，天火伤害 +38，义勇驻守 +40% 且气血 +30")
            }.AsReadOnly();

        public static IReadOnlyList<ScrollTalentDefinition> All => Definitions;

        public static ScrollTalentDefinition GetDefinition(ScrollTalentId id)
        {
            var index = (int)id;
            if (index < 0 || index >= Definitions.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(id));
            }

            return Definitions[index];
        }

        public static bool TryResolveByKey(string persistenceKey, out ScrollTalentId id)
        {
            if (!string.IsNullOrWhiteSpace(persistenceKey))
            {
                for (var index = 0; index < Definitions.Count; index++)
                {
                    if (string.Equals(Definitions[index].PersistenceKey, persistenceKey, StringComparison.Ordinal))
                    {
                        id = Definitions[index].Id;
                        return true;
                    }
                }
            }

            id = default;
            return false;
        }

        public static void ApplyTalents(
            CampaignProgress progress,
            PrototypeLevelDefinition baseLevel,
            BalanceTable baseBalance,
            out PrototypeLevelDefinition effectiveLevel,
            out BalanceTable effectiveBalance)
        {
            if (baseLevel == null) throw new ArgumentNullException(nameof(baseLevel));
            if (baseBalance == null) throw new ArgumentNullException(nameof(baseBalance));

            if (progress == null || progress.GetTotalSpentTalentStars() == 0)
            {
                effectiveLevel = baseLevel;
                effectiveBalance = baseBalance;
                return;
            }

            var supplyRank = progress.GetTalentRank(ScrollTalentId.SupplyCache);
            var jiNuRank = progress.GetTalentRank(ScrollTalentId.JiNuRapid);
            var suiHuoRank = progress.GetTalentRank(ScrollTalentId.SuiHuoEmber);
            var siLingRank = progress.GetTalentRank(ScrollTalentId.SiLingSunder);
            var sheBingRank = progress.GetTalentRank(ScrollTalentId.SheBingBastion);
            var sealRank = progress.GetTalentRank(ScrollTalentId.DivineSealMastery);

            var bonusStartingGold = supplyRank == 1 ? 35 : (supplyRank >= 2 ? 75 : 0);
            var bonusEarlyMax = supplyRank == 1 ? 6 : (supplyRank >= 2 ? 14 : 0);

            if (bonusStartingGold > 0)
            {
                effectiveLevel = new PrototypeLevelDefinition(
                    baseLevel.Id,
                    baseLevel.DisplayName,
                    baseLevel.StoryLine,
                    baseLevel.StartingGold + bonusStartingGold,
                    baseLevel.StartingLives,
                    baseLevel.Paths,
                    baseLevel.BuildSites,
                    baseLevel.Waves,
                    baseLevel.Grid,
                    baseLevel.BackgroundResource,
                    baseLevel.TacticalHint,
                    baseLevel.Landmarks,
                    baseLevel.ChallengeMode,
                    baseLevel.MaxAllowedTowerLevel);
            }
            else
            {
                effectiveLevel = baseLevel;
            }

            var boostedTowers = new List<TowerBalanceEntry>(baseBalance.Towers.Count);
            for (var index = 0; index < baseBalance.Towers.Count; index++)
            {
                var entry = baseBalance.Towers[index];
                boostedTowers.Add(TransformTowerEntry(entry, jiNuRank, suiHuoRank, siLingRank, sheBingRank));
            }

            var boostedGuards = new List<GuardLevelStats>(baseBalance.GuardTiers.Count);
            for (var index = 0; index < baseBalance.GuardTiers.Count; index++)
            {
                var g = baseBalance.GuardTiers[index];
                var hpBonus = sheBingRank == 1 ? 22 : (sheBingRank >= 2 ? 48 : 0);
                var armorBonus = sheBingRank == 1 ? 1 : (sheBingRank >= 2 ? 2 : 0);
                var respawnScale = sheBingRank == 1 ? 0.85f : (sheBingRank >= 2 ? 0.70f : 1.0f);
                var nextRespawn = Math.Max(30, (int)Math.Round(g.RespawnDurationTicks * respawnScale));
                boostedGuards.Add(new GuardLevelStats(
                    g.Level,
                    g.MaxHealth + hpBonus,
                    g.Armor + armorBonus,
                    nextRespawn));
            }

            var cooldownScale = sealRank == 1 ? 0.84f : (sealRank >= 2 ? 0.70f : 1.0f);
            var skyfireBonusDmg = sealRank == 1 ? 18 : (sealRank >= 2 ? 38 : 0);
            var militiaDurScale = sealRank == 1 ? 1.20f : (sealRank >= 2 ? 1.40f : 1.0f);
            var militiaBonusHp = sealRank >= 2 ? 30 : 0;

            effectiveBalance = new BalanceTable(
                baseBalance.Id,
                baseBalance.DisplayName,
                boostedTowers,
                boostedGuards,
                baseBalance.Enemies,
                baseBalance.SellRefundRatio,
                baseBalance.EarlyWaveMinBonus,
                baseBalance.EarlyWaveMaxBonus + bonusEarlyMax,
                baseBalance.EarlyWavePerEnemyBonus,
                skyfireCooldownScale: cooldownScale,
                skyfireBonusDamage: skyfireBonusDmg,
                militiaCooldownScale: cooldownScale,
                militiaDurationScale: militiaDurScale,
                militiaBonusHealth: militiaBonusHp);
        }

        private static TowerBalanceEntry TransformTowerEntry(
            TowerBalanceEntry entry,
            int jiNuRank,
            int suiHuoRank,
            int siLingRank,
            int sheBingRank)
        {
            var kind = entry.Definition.Kind;
            var tiers = new TowerLevelStats[entry.Tiers.Count];
            for (var i = 0; i < entry.Tiers.Count; i++)
            {
                var t = entry.Tiers[i];
                var dmg = t.Damage;
                var range = t.Range;
                var cd = t.CooldownTicks;
                var splash = t.SplashRadius;

                switch (kind)
                {
                    case TowerArchetype.JiNu:
                        if (jiNuRank > 0)
                        {
                            dmg += jiNuRank == 1 ? 2 : 5;
                            cd = Math.Max(6, cd - (jiNuRank == 1 ? 2 : 4));
                            if (jiNuRank >= 2) range = Math.Min(0.95f, range * 1.06f);
                        }
                        break;
                    case TowerArchetype.SuiHuo:
                        if (suiHuoRank > 0)
                        {
                            dmg += suiHuoRank == 1 ? 5 : 11;
                            splash = Math.Min(0.95f, splash * (suiHuoRank == 1 ? 1.15f : 1.30f));
                        }
                        break;
                    case TowerArchetype.SiLing:
                        if (siLingRank > 0)
                        {
                            dmg += siLingRank == 1 ? 5 : 11;
                            range = Math.Min(0.95f, range * (siLingRank == 1 ? 1.06f : 1.12f));
                        }
                        break;
                    case TowerArchetype.SheBing:
                        if (sheBingRank >= 2)
                        {
                            dmg += 3;
                        }
                        break;
                }

                tiers[i] = new TowerLevelStats(
                    t.Level,
                    dmg,
                    range,
                    cd,
                    splash,
                    t.ArmorPiercing,
                    t.SlowMultiplier,
                    t.UpgradeCost);
            }

            var t1 = tiers[0];
            var boostedDef = new TowerDefinition(
                kind,
                entry.Definition.DisplayName,
                entry.Definition.Cost,
                t1.Range,
                t1.Damage,
                t1.CooldownTicks,
                t1.SplashRadius,
                t1.ArmorPiercing,
                t1.SlowMultiplier);
            var boostedBranchA = TransformSpecialization(entry.BranchA, kind, jiNuRank, suiHuoRank, siLingRank, sheBingRank);
            var boostedBranchB = TransformSpecialization(entry.BranchB, kind, jiNuRank, suiHuoRank, siLingRank, sheBingRank);
            return new TowerBalanceEntry(boostedDef, tiers, boostedBranchA, boostedBranchB);
        }

        private static TowerSpecializationDefinition TransformSpecialization(
            TowerSpecializationDefinition spec,
            TowerArchetype kind,
            int jiNuRank,
            int suiHuoRank,
            int siLingRank,
            int sheBingRank)
        {
            var dmg = spec.Damage;
            var range = spec.Range;
            var cd = spec.CooldownTicks;
            var splash = spec.SplashRadius;
            var gHp = spec.GuardMaxHealth;
            var gArmor = spec.GuardArmor;
            var gRespawn = spec.GuardRespawnDurationTicks;

            switch (kind)
            {
                case TowerArchetype.JiNu:
                    if (jiNuRank > 0)
                    {
                        dmg += jiNuRank == 1 ? 3 : 7;
                        cd = Math.Max(5, cd - (jiNuRank == 1 ? 1 : 2));
                        if (jiNuRank >= 2) range = Math.Min(0.95f, range * 1.06f);
                    }
                    break;
                case TowerArchetype.SuiHuo:
                    if (suiHuoRank > 0)
                    {
                        dmg += suiHuoRank == 1 ? 7 : 15;
                        splash = Math.Min(0.95f, splash * (suiHuoRank == 1 ? 1.15f : 1.30f));
                    }
                    break;
                case TowerArchetype.SiLing:
                    if (siLingRank > 0)
                    {
                        dmg += siLingRank == 1 ? 7 : 15;
                        range = Math.Min(0.95f, range * (siLingRank == 1 ? 1.06f : 1.12f));
                    }
                    break;
                case TowerArchetype.SheBing:
                    if (sheBingRank > 0)
                    {
                        gHp += sheBingRank == 1 ? 26 : 56;
                        gArmor += sheBingRank == 1 ? 1 : 2;
                        var respawnScale = sheBingRank == 1 ? 0.85f : 0.70f;
                        gRespawn = Math.Max(30, (int)Math.Round(gRespawn * respawnScale));
                        if (sheBingRank >= 2) dmg += 4;
                    }
                    break;
            }

            return new TowerSpecializationDefinition(
                spec.TowerKind,
                spec.Branch,
                spec.DisplayName,
                spec.RoleTag,
                spec.SpecializationCost,
                dmg,
                range,
                cd,
                splash,
                spec.ArmorPiercing,
                spec.SlowMultiplier,
                gHp,
                gArmor,
                gRespawn,
                spec.SkillKind,
                spec.SkillName,
                spec.SkillSummary,
                spec.SkillCooldownTicks,
                spec.SkillPower,
                spec.SkillSecondaryPower,
                spec.SkillRadius,
                spec.SkillDurationTicks,
                spec.SkillControlValue);
        }
    }
}
