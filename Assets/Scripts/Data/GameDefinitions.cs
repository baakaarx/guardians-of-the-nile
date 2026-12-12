using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nile
{
    public enum ResourceType { Grain, PalmWood, Bronze, Lapis }
    public enum BuildingType
    {
        OfferingHall, CityWall, Watchtower, HouseOfHealing, HouseOfInscriptions,
        NomarchCourt, ChariotryCamp, ArchersCamp, CavalryStables, AnubisBarracks,
        WarCouncil, GrainSilos, PalmGroves, BronzeMine
    }
    public enum TroopType { TempleSpears, NileArchers, WarChariots }
    public enum HeroRarity { B, A, S }
    public enum HeroRole { Damage, Tank, Support, Gather, Research, Construction }
    public enum ResearchBranch { Economy, Military, Defence, Speed }

    [Serializable]
    public sealed class ResourceAmount
    {
        public ResourceType type;
        public long amount;
        public ResourceAmount() { }
        public ResourceAmount(ResourceType type, long amount) { this.type = type; this.amount = amount; }
    }

    [Serializable]
    public sealed class BuildingRequirement
    {
        public BuildingType building;
        public int level;
        public BuildingRequirement() { }
        public BuildingRequirement(BuildingType building, int level) { this.building = building; this.level = level; }
    }

    [Serializable]
    public sealed class BuildingLevelDef
    {
        public int level;
        public List<ResourceAmount> cost = new List<ResourceAmount>();
        public float buildSeconds;
        public long power;
        public List<BuildingRequirement> prerequisites = new List<BuildingRequirement>();
        public int heroLevelCap;
        public long troopCapacity;
    }

    [Serializable]
    public sealed class BuildingDef
    {
        public BuildingType type;
        public string nameKey;
        public string descriptionKey;
        public string icon;
        public bool isHeadquarters;
        public List<BuildingLevelDef> levels = new List<BuildingLevelDef>();

        public BuildingLevelDef GetLevel(int level)
        {
            int index = level - 1;
            return index >= 0 && index < levels.Count ? levels[index] : null;
        }
    }

    [Serializable]
    public sealed class TroopLevelDef
    {
        public int tier;
        public long attack;
        public long defence;
        public long health;
        public float trainingSeconds;
        public List<ResourceAmount> cost = new List<ResourceAmount>();
    }

    [Serializable]
    public sealed class TroopDef
    {
        public TroopType type;
        public string nameKey;
        public string roleKey;
        public BuildingType trainingBuilding;
        public int capacity = 1;
        public List<TroopLevelDef> tiers = new List<TroopLevelDef>();
        public TroopLevelDef GetTier(int tier) => tier > 0 && tier <= tiers.Count ? tiers[tier - 1] : null;
    }

    [Serializable]
    public sealed class HeroSkillDef
    {
        public int unlockLevel;
        public string nameKey;
        public string descriptionKey;
        public float value;
    }

    [Serializable]
    public sealed class HeroDef
    {
        public string id;
        public string nameKey;
        public HeroRarity rarity;
        public HeroRole role;
        public string factionKey;
        public string portraitResource;
        public long basePower;
        public List<HeroSkillDef> skills = new List<HeroSkillDef>();
    }

    [Serializable]
    public sealed class ResearchLevelDef
    {
        public int level;
        public List<ResourceAmount> cost = new List<ResourceAmount>();
        public float researchSeconds;
        public List<BuildingRequirement> prerequisites = new List<BuildingRequirement>();
        public float bonusPerLevel;
        public string bonusKey;
    }

    [Serializable]
    public sealed class ResearchDef
    {
        public string id;
        public string nameKey;
        public ResearchBranch branch;
        public string descriptionKey;
        public List<string> prerequisiteResearchIds = new List<string>();
        public List<ResearchLevelDef> levels = new List<ResearchLevelDef>();
    }

    public enum QuestObjectiveType { BuildingLevel, TroopCount, ResearchLevel }

    [Serializable]
    public sealed class QuestDef
    {
        public string id;
        public string titleKey;
        public string descriptionKey;
        public QuestObjectiveType objectiveType = QuestObjectiveType.BuildingLevel;
        public BuildingType targetBuilding;
        public int targetLevel;
        public TroopType targetTroop;
        public long targetCount;
        public string targetResearchId;
        public int targetResearchLevel;
        public List<ResourceAmount> reward = new List<ResourceAmount>();
    }

    /// <summary>Initial combat loop coefficients; all are provisional until reviewed in Unity play tests.</summary>
    public static class CombatBalance
    {
        public const int TempleBaseHealth = 100;
        public const int TempleHealthPerHallLevel = 25;
        public const double MaximumHeroBonus = 0.75;
        public const double MaximumWallDamageReduction = 0.80;
        public const float TowerBaseDamage = 18f;
        public const float TowerDamageGrowthPerLevel = 0.12f;
        public const float TowerBaseCooldown = 1.15f;
        public const float TowerCooldownReductionPerLevel = 0.08f;
        public const float TowerMinimumCooldown = 0.28f;
        public const double ArmyAttackPerVolleyDamage = 10000.0;
        public const float MaximumArmyVolleyDamage = 45f;
        public const double WoundsPerBreach = 0.01;
        public const double MaximumWoundedFractionPerWave = 0.25;
        public const double ArmyDefenceAttritionBuffer = 20000.0;
        public const int BaseEnemyCount = 3;
        public const int EnemiesPerWave = 2;
        public const int BossWaveInterval = 5;
        public const float BaseEnemyHealth = 42f;
        public const float EnemyHealthPerWave = 13f;
        public const float BaseEnemySpeed = 1.5f;
        public const float EnemySpeedPerWave = 0.08f;
        public const int BaseEnemyResourceReward = 7;
        public const float BossHealthMultiplier = 5f;
        public const float BossSpeedMultiplier = 0.78f;
        public const int BossResourceRewardMultiplier = 5;
        public const float BossVisualScale = 1.65f;
        public const int BaseBreachDamage = 8;
        public const int BossBreachDamage = 24;
        public const long WaveBaseGrainReward = 35;
        public const long WaveGrainPerWave = 5;
        public const long WaveBasePalmWoodReward = 20;
        public const long WavePalmWoodPerWave = 3;
        public const int BronzeRewardInterval = 3;
        public const long BronzeBaseWaveReward = 2;
    }

    /// <summary>Read-only runtime catalog. Values explicitly documented as estimates are balancing placeholders.</summary>
    public static class GameDefinitions
    {
        public const int MaxBuildingLevel = 35;
        public const int MaxResearchLevel = 10;
        public static readonly List<BuildingDef> Buildings = CreateBuildings();
        public static readonly List<TroopDef> Troops = CreateTroops();
        public static readonly List<HeroDef> Heroes = CreateHeroes();
        public static readonly List<ResearchDef> Research = CreateResearch();
        public static readonly List<QuestDef> Quests = CreateQuests();

        public static BuildingDef Building(BuildingType type)
        {
            for (int i = 0; i < Buildings.Count; i++) if (Buildings[i].type == type) return Buildings[i];
            return null;
        }
        public static TroopDef Troop(TroopType type)
        {
            for (int i = 0; i < Troops.Count; i++) if (Troops[i].type == type) return Troops[i];
            return null;
        }
        public static HeroDef Hero(string id)
        {
            for (int i = 0; i < Heroes.Count; i++) if (Heroes[i].id == id) return Heroes[i];
            return null;
        }
        public static ResearchDef ResearchById(string id)
        {
            for (int i = 0; i < Research.Count; i++) if (Research[i].id == id) return Research[i];
            return null;
        }

        private static List<BuildingDef> CreateBuildings()
        {
            var defs = new List<BuildingDef>();
            AddBuilding(defs, BuildingType.OfferingHall, "bld.hall", "bld.hall.desc", true, 1.00f, 1.00f, 1.00f);
            AddBuilding(defs, BuildingType.CityWall, "bld.wall", "bld.wall.desc", false, .72f, .78f, .70f);
            AddBuilding(defs, BuildingType.Watchtower, "bld.scout", "bld.scout.desc", false, .61f, .72f, .62f);
            AddBuilding(defs, BuildingType.HouseOfHealing, "bld.healing", "bld.healing.desc", false, .78f, .90f, .80f);
            AddBuilding(defs, BuildingType.HouseOfInscriptions, "bld.library", "bld.library.desc", false, .92f, 1.02f, .91f);
            AddBuilding(defs, BuildingType.NomarchCourt, "bld.altar", "bld.altar.desc", false, .75f, .84f, .76f);
            AddBuilding(defs, BuildingType.ChariotryCamp, "bld.barracks", "bld.barracks.desc", false, .76f, .86f, .88f);
            AddBuilding(defs, BuildingType.ArchersCamp, "bld.archery", "bld.archery.desc", false, .74f, .84f, .86f);
            AddBuilding(defs, BuildingType.CavalryStables, "bld.stables", "bld.stables.desc", false, .83f, .91f, .95f);
            AddBuilding(defs, BuildingType.AnubisBarracks, "bld.training", "bld.training.desc", false, .78f, .87f, .81f);
            AddBuilding(defs, BuildingType.WarCouncil, "bld.warcouncil", "bld.warcouncil.desc", false, .89f, .97f, .91f);
            AddBuilding(defs, BuildingType.GrainSilos, "bld.granary", "bld.granary.desc", false, .63f, .74f, .65f);
            AddBuilding(defs, BuildingType.PalmGroves, "bld.woodcamp", "bld.woodcamp.desc", false, .63f, .74f, .65f);
            AddBuilding(defs, BuildingType.BronzeMine, "bld.mine", "bld.mine.desc", false, .68f, .79f, .70f);
            return defs;
        }

        private static void AddBuilding(List<BuildingDef> target, BuildingType type, string name, string description,
            bool hq, float costScale, float timeScale, float powerScale)
        {
            var def = new BuildingDef { type = type, nameKey = name, descriptionKey = description, isHeadquarters = hq };
            for (int level = 1; level <= MaxBuildingLevel; level++)
            {
                float n = level - 1;
                var row = new BuildingLevelDef { level = level };
                // These per-building curves are placeholder game-balance values, not a claim of exact live-game parity.
                double curve = Math.Pow(1.42, n) * costScale;
                row.cost.Add(new ResourceAmount(ResourceType.Grain, SafeLong(10400 * curve)));
                if (level >= 5) row.cost.Add(new ResourceAmount(ResourceType.PalmWood, SafeLong(10400 * Math.Pow(1.42, n - 4) * costScale)));
                if (level >= 30) row.cost.Add(new ResourceAmount(ResourceType.Bronze, SafeLong(8500 * Math.Pow(1.28, level - 30) * costScale)));
                if (level >= 5) row.cost.Add(new ResourceAmount(ResourceType.Lapis, SafeLong(27400 * Math.Pow(1.34, level - 5) * costScale)));
                row.buildSeconds = (float)Math.Min(276.45 * 86400, (3 + Math.Pow(1.62, n) * 60) * timeScale);
                row.power = SafeLong(10400 * Math.Pow(1.43, n) * powerScale);
                row.heroLevelCap = hq ? level * 5 : 0;
                row.troopCapacity = hq ? 1500L + level * 1800L : 0;
                SetBuildingPrerequisites(row, type, level);
                def.levels.Add(row);
            }
            if (hq) ApplyHeadquartersReferenceRows(def);
            target.Add(def);
        }

        private static long SafeLong(double value)
        {
            if (double.IsNaN(value) || value <= 0) return 0;
            return value >= long.MaxValue ? long.MaxValue : (long)Math.Round(value);
        }

        private static void SetBuildingPrerequisites(BuildingLevelDef row, BuildingType type, int level)
        {
            if (level <= 1) return;
            if (type != BuildingType.OfferingHall)
                row.prerequisites.Add(new BuildingRequirement(BuildingType.OfferingHall, level));
            if (type == BuildingType.HouseOfInscriptions && level >= 8)
                row.prerequisites.Add(new BuildingRequirement(BuildingType.OfferingHall, level - 2));
            if (type == BuildingType.OfferingHall)
            {
                if (level == 4) AddHallRequirement(row, BuildingType.CityWall, 2);
                else if (level == 5)
                {
                    AddHallRequirement(row, BuildingType.Watchtower, 3);
                    AddHallRequirement(row, BuildingType.ChariotryCamp, 3);
                }
                else if (level == 6) AddHallRequirement(row, BuildingType.WarCouncil, 4);
                else if (level == 7)
                {
                    AddHallRequirement(row, BuildingType.NomarchCourt, 5);
                    AddHallRequirement(row, BuildingType.AnubisBarracks, 5);
                }
                else if (level >= 8)
                {
                    AddHallRequirement(row, BuildingType.HouseOfInscriptions, Math.Max(1, level - 3));
                    BuildingType cycle;
                    if (level == 8) cycle = BuildingType.ChariotryCamp;
                    else if (level == 9) cycle = BuildingType.HouseOfHealing;
                    else if (level == 10) cycle = BuildingType.ArchersCamp;
                    else if (level == 11) cycle = BuildingType.CavalryStables;
                    else
                    {
                        switch ((level - 12) % 5)
                        {
                            case 0: cycle = BuildingType.CityWall; break;
                            case 1: cycle = BuildingType.NomarchCourt; break;
                            case 2: cycle = BuildingType.ChariotryCamp; break;
                            case 3: cycle = BuildingType.ArchersCamp; break;
                            default: cycle = BuildingType.CavalryStables; break;
                        }
                    }
                    AddHallRequirement(row, cycle, Math.Max(1, level - 3));
                }
            }
        }

        private static void AddHallRequirement(BuildingLevelDef row, BuildingType type, int requiredLevel)
        {
            row.prerequisites.Add(new BuildingRequirement(type, Math.Max(1, requiredLevel)));
        }

        /// <summary>Known reference values from the supplied HQ calculator. Unlisted levels retain the balancing curve above.</summary>
        private static void ApplyHeadquartersReferenceRows(BuildingDef hq)
        {
            SetHqRow(hq, 1, 10400, 0, 0, 0, 3, 144);
            SetHqRow(hq, 2, 15550, 0, 0, 0, 5, 1470);
            SetHqRow(hq, 3, 23300, 0, 0, 0, 117, 3090);
            SetHqRow(hq, 4, 46700, 0, 0, 0, 800, 5070);
            SetHqRow(hq, 5, 140000, 140000, 0, 27400, 1183, 7880);
            SetHqRow(hq, 10, 2150000, 2150000, 0, 421000, 13980, 74200);
            SetHqRow(hq, 20, 96500000, 96500000, 0, 18900000, 698400, 842000);
            SetHqRow(hq, 30, 1450000000, 1450000000, 2660000, 284000000, 11851200, 5130000);
            SetHqRow(hq, 35, 2930000000, 2930000000, 9080000, 573000000, 23886000, 9640000);
        }

        private static void SetHqRow(BuildingDef hq, int level, long grain, long wood, long bronze, long lapis,
            float seconds, long power)
        {
            var row = hq.GetLevel(level);
            if (row == null) return;
            row.cost.Clear();
            if (grain > 0) row.cost.Add(new ResourceAmount(ResourceType.Grain, grain));
            if (wood > 0) row.cost.Add(new ResourceAmount(ResourceType.PalmWood, wood));
            if (bronze > 0) row.cost.Add(new ResourceAmount(ResourceType.Bronze, bronze));
            if (lapis > 0) row.cost.Add(new ResourceAmount(ResourceType.Lapis, lapis));
            row.buildSeconds = seconds;
            row.power = power;
        }

        private static List<TroopDef> CreateTroops()
        {
            var list = new List<TroopDef>();
            AddTroop(list, TroopType.TempleSpears, "troop.spear", "troop.role.infantry", BuildingType.ChariotryCamp, 115, 175, 850);
            AddTroop(list, TroopType.NileArchers, "troop.archer", "troop.role.ranged", BuildingType.ArchersCamp, 175, 105, 690);
            AddTroop(list, TroopType.WarChariots, "troop.chariot", "troop.role.cavalry", BuildingType.CavalryStables, 220, 130, 760);
            return list;
        }

        private static void AddTroop(List<TroopDef> target, TroopType type, string name, string role,
            BuildingType building, long attack, long defence, long health)
        {
            var def = new TroopDef { type = type, nameKey = name, roleKey = role, trainingBuilding = building, capacity = type == TroopType.WarChariots ? 3 : 1 };
            for (int tier = 1; tier <= 12; tier++)
            {
                var row = new TroopLevelDef { tier = tier, attack = attack * tier * tier, defence = defence * tier * tier,
                    health = health * tier * tier, trainingSeconds = 20 * tier * (1 + tier * .12f) };
                row.cost.Add(new ResourceAmount(ResourceType.Grain, 30L * tier * tier));
                row.cost.Add(new ResourceAmount(ResourceType.PalmWood, 12L * tier * tier));
                def.tiers.Add(row);
            }
            target.Add(def);
        }

        private static List<HeroDef> CreateHeroes()
        {
            var names = new[] { "hero.meryt", "hero.khepri", "hero.neferu", "hero.pashet", "hero.montu", "hero.tia", "hero.baket", "hero.sobek", "hero.hori", "hero.nakht", "hero.mut", "hero.amenem", "hero.seshat" };
            var roles = new[] { HeroRole.Damage, HeroRole.Tank, HeroRole.Support, HeroRole.Damage, HeroRole.Tank, HeroRole.Gather, HeroRole.Research, HeroRole.Damage, HeroRole.Support, HeroRole.Construction, HeroRole.Tank, HeroRole.Damage, HeroRole.Research };
            var list = new List<HeroDef>();
            for (int i = 0; i < names.Length; i++)
            {
                var hero = new HeroDef { id = "hero_" + (i + 1).ToString("00"), nameKey = names[i],
                    rarity = i < 4 ? HeroRarity.S : (i < 9 ? HeroRarity.A : HeroRarity.B), role = roles[i],
                    factionKey = i % 3 == 0 ? "faction.horus" : i % 3 == 1 ? "faction.ra" : "faction.anubis", basePower = 1200 + i * 125 };
                hero.skills.Add(new HeroSkillDef { unlockLevel = 1, nameKey = "hero.skill.attack.name", descriptionKey = "hero.skill.attack", value = 0.05f + i * .002f });
                hero.skills.Add(new HeroSkillDef { unlockLevel = 20, nameKey = "hero.skill.defence.name", descriptionKey = "hero.skill.defence", value = 0.08f + i * .002f });
                hero.skills.Add(new HeroSkillDef { unlockLevel = 30, nameKey = "hero.skill.command.name", descriptionKey = "hero.skill.command", value = 0.1f + i * .002f });
                list.Add(hero);
            }
            return list;
        }

        private static List<ResearchDef> CreateResearch()
        {
            var list = new List<ResearchDef>();
            AddResearch(list, "grain_yield", "tech.grain", ResearchBranch.Economy, "tech.grain.desc", 0.04f, "bld.granary");
            AddResearch(list, "palmcraft", "tech.palm", ResearchBranch.Economy, "tech.palm.desc", 0.04f, "bld.woodcamp");
            AddResearch(list, "bronze_furnace", "tech.bronze", ResearchBranch.Economy, "tech.bronze.desc", 0.04f, "bld.mine");
            AddResearch(list, "spear_drill", "tech.spear", ResearchBranch.Military, "tech.spear.desc", 0.035f, "bld.barracks");
            AddResearch(list, "bowcraft", "tech.archer", ResearchBranch.Military, "tech.archer.desc", 0.035f, "bld.archery");
            AddResearch(list, "chariot_wheels", "tech.chariot", ResearchBranch.Military, "tech.chariot.desc", 0.035f, "bld.stables");
            AddResearch(list, "wall_masonry", "tech.wall", ResearchBranch.Defence, "tech.wall.desc", 0.05f, "bld.wall");
            AddResearch(list, "healing_arts", "tech.healing", ResearchBranch.Defence, "tech.healing.desc", 0.04f, "bld.healing");
            AddResearch(list, "swift_messengers", "tech.speed", ResearchBranch.Speed, "tech.speed.desc", 0.025f, "bld.scout");
            AddResearch(list, "temple_builders", "tech.build", ResearchBranch.Speed, "tech.build.desc", 0.025f, "bld.hall");
            for (int i = 1; i < list.Count; i++) list[i].prerequisiteResearchIds.Add(list[i - 1].id);
            return list;
        }

        private static void AddResearch(List<ResearchDef> target, string id, string name, ResearchBranch branch, string desc, float bonus, string buildingKey)
        {
            BuildingType required = BuildingType.HouseOfInscriptions;
            var def = new ResearchDef { id = id, nameKey = name, branch = branch, descriptionKey = desc };
            for (int level = 1; level <= MaxResearchLevel; level++)
            {
                var row = new ResearchLevelDef { level = level, researchSeconds = 45 * level * level, bonusPerLevel = bonus, bonusKey = buildingKey };
                row.cost.Add(new ResourceAmount(ResourceType.Grain, 120L * level * level));
                row.cost.Add(new ResourceAmount(ResourceType.PalmWood, 75L * level * level));
                row.prerequisites.Add(new BuildingRequirement(required, Math.Max(1, level / 2)));
                def.levels.Add(row);
            }
            target.Add(def);
        }

        private static List<QuestDef> CreateQuests()
        {
            var list = new List<QuestDef>();
            AddQuest(list, "first_hall", "quest.first", BuildingType.OfferingHall, 2, 500, 500);
            AddQuest(list, "wall_one", "quest.wall", BuildingType.CityWall, 1, 800, 300);
            AddQuest(list, "build_library", "quest.library", BuildingType.HouseOfInscriptions, 1, 900, 900);
            AddQuest(list, "train_spears", "quest.train", BuildingType.ChariotryCamp, 2, 1100, 750);
            list[list.Count - 1].objectiveType = QuestObjectiveType.TroopCount;
            list[list.Count - 1].targetTroop = TroopType.TempleSpears;
            list[list.Count - 1].targetCount = 2;
            AddQuest(list, "first_research", "quest.research", BuildingType.HouseOfInscriptions, 2, 1400, 1200);
            list[list.Count - 1].objectiveType = QuestObjectiveType.ResearchLevel;
            list[list.Count - 1].targetResearchId = "grain_yield";
            list[list.Count - 1].targetResearchLevel = 1;
            return list;
        }
        private static void AddQuest(List<QuestDef> target, string id, string key, BuildingType building, int level, long grain, long wood)
        {
            var quest = new QuestDef { id = id, titleKey = key, descriptionKey = key + ".desc", targetBuilding = building, targetLevel = level };
            quest.reward.Add(new ResourceAmount(ResourceType.Grain, grain));
            quest.reward.Add(new ResourceAmount(ResourceType.PalmWood, wood));
            quest.reward.Add(new ResourceAmount(ResourceType.Lapis, 20));
            target.Add(quest);
        }
    }

    /// <summary>Optional ScriptableObject wrapper for custom database assets in the Unity Inspector.</summary>
    [CreateAssetMenu(menuName = "Guardians of the Nile/Game Database", fileName = "GameDatabase")]
    public sealed class GameDatabase : ScriptableObject
    {
        public List<BuildingDef> buildings = new List<BuildingDef>();
        public List<TroopDef> troops = new List<TroopDef>();
        public List<HeroDef> heroes = new List<HeroDef>();
        public List<ResearchDef> research = new List<ResearchDef>();
        public List<QuestDef> quests = new List<QuestDef>();

        public void LoadBuiltInDefaults()
        {
            buildings = GameDefinitions.Buildings;
            troops = GameDefinitions.Troops;
            heroes = GameDefinitions.Heroes;
            research = GameDefinitions.Research;
            quests = GameDefinitions.Quests;
        }
    }
}
