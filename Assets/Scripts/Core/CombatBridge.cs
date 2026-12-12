using System;
using System.Collections.Generic;

namespace Nile
{
    /// <summary>Immutable-for-the-battle summary of the city's saved troops, heroes, research and wall.</summary>
    public sealed class CombatTroopStack
    {
        public TroopType type;
        public int tier;
        public long count;
        public double attackPerUnit;
        public double defencePerUnit;
        public double healthPerUnit;
        public double Attack { get { return attackPerUnit * count; } }
        public double Defence { get { return defencePerUnit * count; } }
        public double Health { get { return healthPerUnit * count; } }
    }

    public sealed class CombatSnapshot
    {
        public readonly List<CombatTroopStack> troops = new List<CombatTroopStack>();
        public double armyAttack;
        public double armyDefence;
        public double armyHealth;
        public double armyAttackBonus;
        public double armyDefenceBonus;
        public double wallDamageReduction;
        public double towerDamageMultiplier = 1.0;
        public int cityWallLevel;
        public int watchtowerLevel;

        public long TotalTroops
        {
            get
            {
                long total = 0;
                for (int i = 0; i < troops.Count; i++)
                    total = SaturatingAdd(total, troops[i].count);
                return total;
            }
        }

        private static long SaturatingAdd(long a, long b)
        {
            return b > 0 && a > long.MaxValue - b ? long.MaxValue : a + b;
        }
    }

    /// <summary>
    /// Phase 1 bridge from saved city progression to the defense prototype. Balance coefficients here
    /// are deliberately provisional until the owner reviews them in Unity; no combat data is persisted
    /// in this snapshot, so changing these calculations does not alter the save schema.
    /// </summary>
    public static class CombatBridge
    {
        public static CombatSnapshot BuildSnapshot(GameSaveData state)
        {
            var result = new CombatSnapshot();
            if (state == null) return result;

            double armyAttackFromHeroes = 0.0;
            double armyDefenceFromHeroes = 0.0;
            double armyCommandFromHeroes = 0.0;
            double wallAttackFromHeroes = 0.0;
            double wallDefenceFromHeroes = 0.0;
            AccumulateHeroBonuses(state.heroes, ref armyAttackFromHeroes, ref armyDefenceFromHeroes,
                ref armyCommandFromHeroes, ref wallAttackFromHeroes, ref wallDefenceFromHeroes);
            result.armyAttackBonus = Clamp(armyAttackFromHeroes + armyCommandFromHeroes, 0.0, CombatBalance.MaximumHeroBonus);
            result.armyDefenceBonus = Clamp(armyDefenceFromHeroes + armyCommandFromHeroes, 0.0, CombatBalance.MaximumHeroBonus);

            result.cityWallLevel = BuildingLevel(state, BuildingType.CityWall);
            result.watchtowerLevel = BuildingLevel(state, BuildingType.Watchtower);
            double wallResearch = ResearchBonus(state, "wall_masonry");
            result.wallDamageReduction = Clamp(0.05 + result.cityWallLevel * 0.025 + wallResearch + wallDefenceFromHeroes,
                0.0, CombatBalance.MaximumWallDamageReduction);
            result.towerDamageMultiplier = 1.0 + Clamp(wallAttackFromHeroes, 0.0, CombatBalance.MaximumHeroBonus);

            if (state.troops == null) return result;
            for (int i = 0; i < state.troops.Length; i++)
            {
                TroopSave saved = state.troops[i];
                if (saved == null || saved.count <= 0) continue;
                TroopDef definition = GameDefinitions.Troop(saved.type);
                if (definition == null || definition.tiers == null || definition.tiers.Count == 0) continue;
                int tierNumber = Math.Max(1, Math.Min(saved.tier, definition.tiers.Count));
                TroopLevelDef tier = definition.GetTier(tierNumber);
                if (tier == null) continue;

                string researchId = ResearchForTroop(saved.type);
                double research = ResearchBonus(state, researchId);
                double attackMultiplier = 1.0 + Clamp(research + result.armyAttackBonus, 0.0, 1.5);
                double defenceMultiplier = 1.0 + result.armyDefenceBonus;
                var stack = new CombatTroopStack
                {
                    type = saved.type,
                    tier = tierNumber,
                    count = saved.count,
                    attackPerUnit = tier.attack * attackMultiplier,
                    defencePerUnit = tier.defence * defenceMultiplier,
                    healthPerUnit = tier.health
                };
                result.troops.Add(stack);
                result.armyAttack += stack.Attack;
                result.armyDefence += stack.Defence;
                result.armyHealth += stack.Health;
            }
            return result;
        }

        private static void AccumulateHeroBonuses(HeroSave[] savedHeroes,
            ref double armyAttack, ref double armyDefence, ref double armyCommand,
            ref double wallAttack, ref double wallDefence)
        {
            if (savedHeroes == null) return;
            for (int i = 0; i < savedHeroes.Length; i++)
            {
                HeroSave saved = savedHeroes[i];
                if (saved == null || !saved.recruited) continue;
                HeroDef definition = GameDefinitions.Hero(saved.id);
                if (definition == null || definition.skills == null) continue;
                for (int skillIndex = 0; skillIndex < definition.skills.Count; skillIndex++)
                {
                    HeroSkillDef skill = definition.skills[skillIndex];
                    if (skill == null || saved.level < skill.unlockLevel || skill.value <= 0f) continue;
                    if (saved.assignedToArmy)
                    {
                        if (skillIndex == 0) armyAttack += skill.value;
                        else if (skillIndex == 1) armyDefence += skill.value;
                        else if (skillIndex == 2) armyCommand += skill.value;
                    }
                    if (saved.assignedToWall)
                    {
                        if (skillIndex == 0) wallAttack += skill.value;
                        else if (skillIndex == 1) wallDefence += skill.value;
                    }
                }
            }
        }

        private static int BuildingLevel(GameSaveData state, BuildingType type)
        {
            if (state.buildings == null) return 0;
            for (int i = 0; i < state.buildings.Length; i++)
                if (state.buildings[i] != null && state.buildings[i].type == type)
                    return Math.Max(0, state.buildings[i].level);
            return 0;
        }

        private static double ResearchBonus(GameSaveData state, string id)
        {
            if (string.IsNullOrEmpty(id) || state.research == null) return 0.0;
            int level = 0;
            for (int i = 0; i < state.research.Length; i++)
                if (state.research[i] != null && state.research[i].id == id)
                {
                    level = Math.Max(0, state.research[i].level);
                    break;
                }
            ResearchDef definition = GameDefinitions.ResearchById(id);
            if (definition == null || definition.levels == null || definition.levels.Count == 0) return 0.0;
            ResearchLevelDef first = definition.levels[0];
            return Clamp(level * Math.Max(0.0, first.bonusPerLevel), 0.0, 0.75);
        }

        private static string ResearchForTroop(TroopType type)
        {
            switch (type)
            {
                case TroopType.TempleSpears: return "spear_drill";
                case TroopType.NileArchers: return "bowcraft";
                case TroopType.WarChariots: return "chariot_wheels";
                default: return null;
            }
        }

        private static double Clamp(double value, double min, double max)
        {
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
