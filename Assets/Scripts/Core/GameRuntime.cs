using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nile
{
    /// <summary>
    /// Local single-player meta-game coordinator. Attach to a scene object to enable autosave,
    /// offline production and queue timers; it does not alter the existing prototype behaviour.
    /// </summary>
    public sealed class GameRuntime : MonoBehaviour
    {
        public static GameRuntime Instance { get; private set; }
        public ResourceWallet Wallet { get; private set; }
        public GameSaveData State { get; private set; }
        public event Action StateChanged;
        public event Action<string> Notice;

        [SerializeField] private float autosaveInterval = 20f;
        [SerializeField] private bool loadOnStart = true;
        private float autosaveClock;
        private bool isReady;
        private readonly ResourceWallet runtimeWallet = new ResourceWallet();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Wallet = runtimeWallet;
            Wallet.Changed += OnWalletChanged;
        }

        private void Start()
        {
            if (loadOnStart) LoadGame();
        }

        private void Update()
        {
            if (!isReady) return;
            TickQueues(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Wallet.ApplyOfflineProduction(Time.deltaTime);
            autosaveClock += Time.unscaledDeltaTime;
            if (autosaveClock >= autosaveInterval)
            {
                autosaveClock = 0;
                SaveGame();
            }
        }

        private void OnApplicationPause(bool paused) { if (paused && isReady) SaveGame(); }
        private void OnApplicationQuit() { if (isReady) SaveGame(); }

        public void LoadGame()
        {
            State = SaveSystem.Load();
            Wallet.Restore(new List<ResourceAmount>(State.resources));
            L.SetLanguage((Language)Mathf.Clamp(State.language, 0, 1));
            EnsureStateRows();
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            double elapsed = State.lastSavedUnix > 0 ? Math.Max(0, Math.Min(now - State.lastSavedUnix, 7 * 24 * 3600)) : 0;
            TickQueues(now);
            RefreshProduction();
            Wallet.ApplyOfflineProduction(elapsed);
            isReady = true;
            SaveGame();
            Changed();
        }

        public void SaveGame()
        {
            if (State == null) return;
            State.resources = Wallet.Snapshot().ToArray();
            State.language = (int)L.Current;
            State.cityPower = CalculateCityPower();
            SaveSystem.Save(State);
        }

        public void SetLanguage(Language language)
        {
            L.SetLanguage(language);
            if (State != null) State.language = (int)language;
            Changed();
        }

        public int BuildingLevel(BuildingType type)
        {
            if (State == null) return 0;
            BuildingSave row = FindBuilding(type);
            return row == null ? 0 : row.level;
        }

        public long HeroLevelCap { get { return Math.Max(5, BuildingLevel(BuildingType.OfferingHall) * 5L); } }
        public long CityPower { get { return CalculateCityPower(); } }

        public bool TryStartUpgrade(BuildingType type)
        {
            if (State == null) return Fail("msg.hallRequired");
            if (State.constructionQueue != null) return Fail("msg.queueFull");
            BuildingDef def = GameDefinitions.Building(type);
            BuildingSave building = FindBuilding(type);
            if (def == null || building == null) return Fail("msg.needBuilding");
            int nextLevel = building.level + 1;
            BuildingLevelDef levelDef = def.GetLevel(nextLevel);
            if (levelDef == null) return Fail("msg.maxLevel");
            if (type != BuildingType.OfferingHall && nextLevel > BuildingLevel(BuildingType.OfferingHall)) return Fail("msg.hallRequired");
            if (!CheckRequirements(levelDef.prerequisites)) return Fail("msg.needBuilding");
            if (!Wallet.TrySpend(levelDef.cost)) return Fail("res.notEnough");
            building.targetLevel = nextLevel;
            building.completeAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Math.Max(0, (long)Math.Ceiling(levelDef.buildSeconds));
            State.constructionQueue = new QueueSave { itemId = type.ToString(), completeAtUnix = building.completeAtUnix };
            if (levelDef.buildSeconds < 1) CompleteBuilding(building);
            Notify("msg.enqueued");
            Changed();
            SaveGame();
            return true;
        }

        public float ConstructionProgress
        {
            get
            {
                if (State == null || State.constructionQueue == null) return 0;
                BuildingSave building = FindBuildingByTarget(State.constructionQueue.itemId);
                if (building == null) return 0;
                BuildingLevelDef level = GameDefinitions.Building(building.type).GetLevel(building.targetLevel);
                if (level == null || level.buildSeconds <= 0) return 1;
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                long remaining = Math.Max(0, building.completeAtUnix - now);
                return Mathf.Clamp01(1f - remaining / level.buildSeconds);
            }
        }

        public long ConstructionSecondsRemaining
        {
            get { return State == null || State.constructionQueue == null ? 0 : Math.Max(0, State.constructionQueue.completeAtUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds()); }
        }

        public bool TryResearch(string id)
        {
            if (State == null || State.researchQueue != null) return Fail("msg.researchBusy");
            ResearchDef def = GameDefinitions.ResearchById(id);
            ResearchSave saved = FindResearch(id);
            if (def == null || saved == null || saved.level >= def.levels.Count) return Fail("msg.maxLevel");
            ResearchLevelDef next = def.levels[saved.level];
            if (BuildingLevel(BuildingType.HouseOfInscriptions) <= 0) return Fail("msg.needLibrary");
            if (!CheckRequirements(next.prerequisites) || !CheckResearchPrerequisites(def)) return Fail("msg.prereqMissing");
            if (!Wallet.TrySpend(next.cost)) return Fail("res.notEnough");
            State.researchQueue = new QueueSave { itemId = id, completeAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Math.Max(1, (long)Math.Ceiling(next.researchSeconds)) };
            Notify("msg.researchStarted"); Changed(); SaveGame(); return true;
        }

        public bool TryTrain(TroopType type, int tier, long count)
        {
            if (State == null || count <= 0) return false;
            TroopDef def = GameDefinitions.Troop(type);
            if (def == null || BuildingLevel(def.trainingBuilding) <= 0) return Fail("msg.needBuilding");
            TroopSave troop = FindTroop(type);
            TroopLevelDef level = def.GetTier(tier);
            if (level == null || tier > BuildingLevel(def.trainingBuilding)) return Fail("msg.needBuilding");
            if (troop == null) return Fail("msg.needBuilding");
            if (troop.trainingCount > 0) return Fail("msg.busy");
            long capacity = CurrentTroopCapacity();
            long usedCapacity = TotalTroops();
            if (usedCapacity >= capacity || count > (capacity - usedCapacity) / Math.Max(1, def.capacity)) return Fail("msg.populationFull");
            var costs = MultiplyCosts(level.cost, count);
            if (!Wallet.TrySpend(costs)) return Fail("res.notEnough");
            troop.tier = Math.Max(troop.tier, tier);
            troop.trainingCount = count;
            troop.completeAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Math.Max(1, (long)Math.Ceiling(level.trainingSeconds * count));
            Notify("msg.troopQueued"); Changed(); SaveGame(); return true;
        }

        public bool HealWounded(TroopType type, long count)
        {
            TroopSave troop = FindTroop(type);
            if (troop == null || troop.wounded <= 0 || count <= 0 || BuildingLevel(BuildingType.HouseOfHealing) <= 0) return false;
            long healed = Math.Min(count, troop.wounded);
            long grainCost = healed > long.MaxValue / 20L ? long.MaxValue : healed * 20L;
            if (!Wallet.TrySpend(new List<ResourceAmount> { new ResourceAmount(ResourceType.Grain, grainCost) })) return Fail("res.notEnough");
            troop.wounded -= healed;
            troop.count += healed;
            Notify("msg.healed"); Changed(); SaveGame(); return true;
        }

        public long TroopCount(TroopType type) { TroopSave row = FindTroop(type); return row == null ? 0 : row.count; }
        public long WoundedCount(TroopType type) { TroopSave row = FindTroop(type); return row == null ? 0 : row.wounded; }

        /// <summary>Moves living troops into the wounded pool after a combat result and persists the change.</summary>
        public long ApplyCombatWounds(TroopType type, long requested)
        {
            TroopSave troop = FindTroop(type);
            if (State == null || troop == null || requested <= 0 || troop.count <= 0) return 0;
            long wounded = Math.Min(troop.count, requested);
            troop.count -= wounded;
            troop.wounded = wounded > long.MaxValue - Math.Max(0, troop.wounded) ? long.MaxValue : Math.Max(0, troop.wounded) + wounded;
            Changed();
            SaveGame();
            return wounded;
        }
        public int ResearchLevel(string id) { ResearchSave row = FindResearch(id); return row == null ? 0 : row.level; }

        public bool RecruitHero(string id)
        {
            HeroDef def = GameDefinitions.Hero(id);
            HeroSave hero = FindHero(id);
            if (def == null || hero == null || hero.recruited) return false;
            if (hero.shards < (def.rarity == HeroRarity.S ? 100 : def.rarity == HeroRarity.A ? 60 : 30)) return Fail("res.notEnough");
            hero.shards -= def.rarity == HeroRarity.S ? 100 : def.rarity == HeroRarity.A ? 60 : 30;
            hero.recruited = true;
            Changed(); SaveGame(); return true;
        }

        public bool TrySummonHero(string id)
        {
            HeroDef def = GameDefinitions.Hero(id);
            HeroSave hero = FindHero(id);
            if (def == null || hero == null || hero.recruited) return false;
            long lapisCost = def.rarity == HeroRarity.S ? 300 : def.rarity == HeroRarity.A ? 150 : 50;
            if (!Wallet.TrySpend(new List<ResourceAmount> { new ResourceAmount(ResourceType.Lapis, lapisCost) })) return Fail("res.notEnough");
            hero.recruited = true;
            Changed(); SaveGame(); return true;
        }

        public bool TryLevelHero(string id)
        {
            HeroSave hero = FindHero(id);
            if (hero == null || !hero.recruited) return false;
            if (hero.level >= HeroLevelCap) return Fail("hero.capReached");
            int next = hero.level + 1;
            var cost = new List<ResourceAmount> { new ResourceAmount(ResourceType.Grain, 250L * next), new ResourceAmount(ResourceType.PalmWood, 120L * next) };
            if (next >= 20) cost.Add(new ResourceAmount(ResourceType.Bronze, 35L * next));
            if (!Wallet.TrySpend(cost)) return Fail("res.notEnough");
            hero.level = next;
            Changed(); SaveGame(); return true;
        }

        public bool TryUpgradeHeroStar(string id)
        {
            HeroSave hero = FindHero(id);
            if (hero == null || !hero.recruited || hero.stars >= 5) return false;
            int shardsNeeded = hero.stars * 30;
            if (hero.shards < shardsNeeded) return Fail("res.notEnough");
            hero.shards -= shardsNeeded;
            hero.stars++;
            Changed(); SaveGame(); return true;
        }

        public void AddHeroShards(string id, int amount)
        {
            HeroSave hero = FindHero(id);
            if (hero == null || amount <= 0) return;
            hero.shards = Math.Min(999999, hero.shards + amount);
            Changed();
        }

        public bool SetHeroAssignment(string id, bool wall, bool army)
        {
            HeroSave hero = FindHero(id);
            if (hero == null || !hero.recruited) return false;
            hero.assignedToWall = wall;
            hero.assignedToArmy = army;
            Changed(); SaveGame(); return true;
        }

        public bool ClaimQuest(int index)
        {
            if (index < 0 || index >= GameDefinitions.Quests.Count || State == null || index >= State.claimedQuests.Length || State.claimedQuests[index]) return false;
            QuestDef quest = GameDefinitions.Quests[index];
            bool complete;
            switch (quest.objectiveType)
            {
                case QuestObjectiveType.TroopCount: complete = TroopCount(quest.targetTroop) >= quest.targetCount; break;
                case QuestObjectiveType.ResearchLevel: complete = ResearchLevel(quest.targetResearchId) >= quest.targetResearchLevel; break;
                default: complete = BuildingLevel(quest.targetBuilding) >= quest.targetLevel; break;
            }
            if (!complete) return Fail("quest.hint");
            foreach (ResourceAmount reward in quest.reward) Wallet.Add(reward.type, reward.amount);
            State.claimedQuests[index] = true;
            Changed(); SaveGame(); return true;
        }

        public bool Collect(ResourceType type, long amount) { return Wallet.Add(type, amount) > 0; }
        public void ResetCity()
        {
            SaveSystem.Delete();
            State = SaveSystem.CreateNew();
            L.SetLanguage(Language.Arabic);
            Wallet.SetDefaults();
            EnsureStateRows();
            RefreshProduction();
            isReady = true;
            SaveGame(); Changed();
        }

        private void EnsureStateRows()
        {
            if (State.buildings == null) State.buildings = new BuildingSave[0];
            var buildings = new List<BuildingSave>(State.buildings);
            foreach (BuildingDef def in GameDefinitions.Buildings)
            {
                bool found = false;
                foreach (BuildingSave row in buildings) if (row != null && row.type == def.type) { found = true; break; }
                if (!found) buildings.Add(new BuildingSave { type = def.type, level = def.isHeadquarters ? 1 : 0 });
            }
            State.buildings = buildings.ToArray();
            if (State.troops == null) State.troops = new TroopSave[0];
            var troops = new List<TroopSave>(State.troops);
            foreach (TroopDef def in GameDefinitions.Troops)
            {
                bool found = false; foreach (TroopSave row in troops) if (row != null && row.type == def.type) { found = true; break; }
                if (!found) troops.Add(new TroopSave { type = def.type, tier = 1 });
            }
            State.troops = troops.ToArray();
            if (State.heroes == null) State.heroes = new HeroSave[0];
            var heroes = new List<HeroSave>(State.heroes);
            foreach (HeroDef def in GameDefinitions.Heroes)
            {
                bool found = false; foreach (HeroSave row in heroes) if (row != null && row.id == def.id) { found = true; break; }
                if (!found) heroes.Add(new HeroSave { id = def.id, shards = 0 });
            }
            State.heroes = heroes.ToArray();
            if (State.research == null) State.research = new ResearchSave[0];
            var research = new List<ResearchSave>(State.research);
            foreach (ResearchDef def in GameDefinitions.Research)
            {
                bool found = false; foreach (ResearchSave row in research) if (row != null && row.id == def.id) { found = true; break; }
                if (!found) research.Add(new ResearchSave { id = def.id, level = 0 });
            }
            State.research = research.ToArray();
            if (State.claimedQuests == null || State.claimedQuests.Length != GameDefinitions.Quests.Count)
                Array.Resize(ref State.claimedQuests, GameDefinitions.Quests.Count);
        }

        private void TickQueues(long now)
        {
            if (State == null) return;
            bool changed = false;
            for (int i = 0; i < State.buildings.Length; i++)
            {
                BuildingSave building = State.buildings[i];
                if (building == null) continue;
                if (building.targetLevel > 0 && building.completeAtUnix <= now)
                { CompleteBuilding(building); changed = true; }
            }
            if (State.researchQueue != null && State.researchQueue.completeAtUnix <= now)
            {
                ResearchSave saved = FindResearch(State.researchQueue.itemId);
                if (saved != null) saved.level = Math.Min(GameDefinitions.MaxResearchLevel, saved.level + 1);
                State.researchQueue = null; changed = true;
            }
            for (int i = 0; i < State.troops.Length; i++)
            {
                TroopSave troop = State.troops[i];
                if (troop == null) continue;
                if (troop.trainingCount > 0 && troop.completeAtUnix <= now)
                { troop.count += troop.trainingCount; troop.trainingCount = 0; troop.completeAtUnix = 0; changed = true; }
            }
            if (changed) { RefreshProduction(); Changed(); SaveGame(); }
        }

        private void CompleteBuilding(BuildingSave building)
        {
            building.level = building.targetLevel;
            building.targetLevel = 0;
            building.completeAtUnix = 0;
            State.constructionQueue = null;
            RefreshProduction();
            Changed();
        }

        private void RefreshProduction()
        {
            if (State == null || Wallet == null) return;
            Wallet.SetProduction(ResourceType.Grain, BuildingLevel(BuildingType.GrainSilos) * 180.0 * (1.0 + ResearchBonus("grain_yield")));
            Wallet.SetProduction(ResourceType.PalmWood, BuildingLevel(BuildingType.PalmGroves) * 140.0 * (1.0 + ResearchBonus("palmcraft")));
            Wallet.SetProduction(ResourceType.Bronze, BuildingLevel(BuildingType.BronzeMine) * 35.0 * (1.0 + ResearchBonus("bronze_furnace")));
            long capacity = 500000 + BuildingLevel(BuildingType.OfferingHall) * 250000L;
            Wallet.SetCapacity(ResourceType.Grain, capacity);
            Wallet.SetCapacity(ResourceType.PalmWood, capacity);
            Wallet.SetCapacity(ResourceType.Bronze, capacity / 2);
            Wallet.SetCapacity(ResourceType.Lapis, capacity / 10);
        }

        private bool CheckRequirements(List<BuildingRequirement> requirements)
        {
            if (requirements == null) return true;
            foreach (BuildingRequirement req in requirements)
                if (req != null && BuildingLevel(req.building) < req.level) return false;
            return true;
        }

        private bool CheckResearchPrerequisites(ResearchDef def)
        {
            foreach (string id in def.prerequisiteResearchIds) if (ResearchLevel(id) <= 0) return false;
            return true;
        }

        private float ResearchBonus(string id)
        {
            ResearchDef def = GameDefinitions.ResearchById(id);
            int level = ResearchLevel(id);
            return def == null || def.levels.Count == 0 ? 0f : level * def.levels[0].bonusPerLevel;
        }

        private long CurrentTroopCapacity()
        {
            BuildingLevelDef hq = GameDefinitions.Building(BuildingType.OfferingHall).GetLevel(Math.Max(1, BuildingLevel(BuildingType.OfferingHall)));
            return (hq == null ? 0 : hq.troopCapacity) + BuildingLevel(BuildingType.AnubisBarracks) * 3000L;
        }
        private long TotalTroops()
        {
            long total = 0;
            foreach (TroopSave troop in State.troops)
            {
                if (troop == null) continue;
                TroopDef def = GameDefinitions.Troop(troop.type);
                if (def != null) total += (troop.count + troop.trainingCount) * def.capacity;
            }
            return total;
        }
        private long CalculateCityPower()
        {
            if (State == null) return 0;
            long power = 0;
            foreach (BuildingSave building in State.buildings)
            {
                if (building == null) continue;
                BuildingDef def = GameDefinitions.Building(building.type);
                BuildingLevelDef level = def == null ? null : def.GetLevel(building.level);
                if (level != null) power += level.power;
            }
            foreach (TroopSave troop in State.troops) if (troop != null) power += troop.count * Math.Max(1, troop.tier) * 10;
            foreach (HeroSave hero in State.heroes)
            {
                if (hero == null) continue;
                HeroDef def = GameDefinitions.Hero(hero.id);
                if (hero.recruited && def != null) power += def.basePower * hero.level * hero.stars;
            }
            return power;
        }

        private BuildingSave FindBuilding(BuildingType type)
        { if (State == null || State.buildings == null) return null; foreach (BuildingSave row in State.buildings) if (row != null && row.type == type) return row; return null; }
        private BuildingSave FindBuildingByTarget(string id)
        { BuildingType type; return Enum.TryParse(id, out type) ? FindBuilding(type) : null; }
        private TroopSave FindTroop(TroopType type)
        { if (State == null) return null; foreach (TroopSave row in State.troops) if (row != null && row.type == type) return row; return null; }
        private HeroSave FindHero(string id)
        { if (State == null) return null; foreach (HeroSave row in State.heroes) if (row != null && row.id == id) return row; return null; }
        private ResearchSave FindResearch(string id)
        { if (State == null) return null; foreach (ResearchSave row in State.research) if (row != null && row.id == id) return row; return null; }

        private static List<ResourceAmount> MultiplyCosts(List<ResourceAmount> costs, long count)
        {
            var result = new List<ResourceAmount>();
            foreach (ResourceAmount row in costs)
            {
                double amount = (double)row.amount * count;
                result.Add(new ResourceAmount(row.type, amount >= long.MaxValue ? long.MaxValue : (long)amount));
            }
            return result;
        }

        private bool Fail(string key) { Notify(key); return false; }
        private void Notify(string key) { if (Notice != null) Notice(L.Get(key)); }
        private void Changed() { if (StateChanged != null) StateChanged(); }
        private void OnWalletChanged() { if (StateChanged != null) StateChanged(); }
    }
}
