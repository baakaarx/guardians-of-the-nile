using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nile
{
    /// <summary>
    /// Playable city-management layer for the current prototype. Uses Unity IMGUI to avoid
    /// extra packages and can be replaced by a polished Canvas/TMP UI later.
    /// Toggle with B; the existing defense HUD remains available underneath.
    /// </summary>
    public sealed class CityManagementUI : MonoBehaviour
    {
        private enum Tab { City, Army, Research, Heroes, Quests }

        private GameRuntime game;
        private Tab activeTab = Tab.City;
        // Keep the city view clean on launch; open management on demand with CITY or B.
        private bool panelOpen;
        private Vector2 scroll;
        private GUIStyle panelStyle;
        private GUIStyle cardStyle;
        private GUIStyle headingStyle;
        private GUIStyle bodyStyle;
        private GUIStyle smallStyle;
        private GUIStyle buttonStyle;
        private GUIStyle disabledButtonStyle;
        private string toast = string.Empty;
        private float toastUntil;
        private bool stylesReady;

        private bool subscribed;

        private void OnEnable() { BindRuntime(); }
        private void Start() { BindRuntime(); }

        private void OnDisable()
        {
            if (game != null && subscribed) game.Notice -= OnNotice;
            subscribed = false;
        }

        private void BindRuntime()
        {
            GameRuntime current = GameRuntime.Instance;
            if (current == game && subscribed) return;
            if (game != null && subscribed) game.Notice -= OnNotice;
            game = current;
            if (game != null) { game.Notice += OnNotice; subscribed = true; }
        }

        private void Update()
        {
            if (game == null) BindRuntime();
            if (Input.GetKeyDown(KeyCode.B)) panelOpen = !panelOpen;
        }

        private void OnGUI()
        {
            if (game == null || game.State == null) return;
            EnsureStyles();
            Matrix4x4 previousMatrix = GUI.matrix;
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1600f, Screen.height / 900f), 0.72f, 1.6f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            DrawTopBar(width);
            if (panelOpen) DrawPanel(width, height);
            if (!string.IsNullOrEmpty(toast) && Time.unscaledTime < toastUntil)
                GUI.Box(new Rect(width * .36f, 105f, width * .32f, 42f), toast, panelStyle);

            GUI.matrix = previousMatrix;
        }

        private void DrawTopBar(float screenWidth)
        {
            if (!panelOpen)
            {
                if (GUI.Button(new Rect(screenWidth - 124f, 16f, 108f, 42f), L.Get("ui.city") + " [B]", buttonStyle))
                    panelOpen = true;
                return;
            }

            float barWidth = Mathf.Min(870f, screenWidth - 32f);
            float x = screenWidth - barWidth - 16f;
            GUI.Box(new Rect(x, 14f, barWidth, 58f), GUIContent.none, panelStyle);
            float cell = (barWidth - 125f) / 4f;
            ResourceType[] types = { ResourceType.Grain, ResourceType.PalmWood, ResourceType.Bronze, ResourceType.Lapis };
            string[] keys = { "res.food", "res.wood", "res.steel", "res.zent" };
            for (int i = 0; i < types.Length; i++)
            {
                float cx = x + 12f + i * cell;
                string content = L.Get(keys[i]) + "  " + L.N(game.Wallet.Get(types[i]));
                GUI.Label(new Rect(cx, 22f, cell - 8f, 40f), content, bodyStyle);
            }
            if (GUI.Button(new Rect(x + barWidth - 105f, 21f, 48f, 42f), L.Get("ui.language"), buttonStyle))
                game.SetLanguage(L.Current == Language.Arabic ? Language.English : Language.Arabic);
            if (GUI.Button(new Rect(x + barWidth - 54f, 21f, 44f, 42f), "×", buttonStyle))
                panelOpen = false;
        }

        private void DrawPanel(float screenWidth, float screenHeight)
        {
            float panelWidth = Mathf.Min(460f, screenWidth - 24f);
            float panelHeight = Mathf.Max(300f, screenHeight - 285f);
            float x = 12f;
            float y = 166f;
            GUI.Box(new Rect(x, y, panelWidth, panelHeight), GUIContent.none, panelStyle);
            GUI.Label(new Rect(x + 18f, y + 12f, panelWidth - 36f, 35f), L.Get("game.title"), headingStyle);
            GUI.Label(new Rect(x + 18f, y + 46f, panelWidth - 36f, 28f),
                L.Get("bld.hall") + "  LV " + game.BuildingLevel(BuildingType.OfferingHall) +
                "     " + L.Get("hud.power") + "  " + L.N(game.CityPower), smallStyle);
            DrawQueueStatus(x + 16f, y + 76f, panelWidth - 32f);
            DrawTabs(x + 12f, y + 110f, panelWidth - 24f);

            float contentY = y + 150f;
            float contentHeight = panelHeight - 160f;
            float viewWidth = panelWidth - 18f;
            float contentWidth = viewWidth - 20f;
            float contentHeightEstimate = GetContentHeight();
            scroll = GUI.BeginScrollView(new Rect(x + 8f, contentY, viewWidth, contentHeight), scroll,
                new Rect(0f, 0f, contentWidth, contentHeightEstimate));
            switch (activeTab)
            {
                case Tab.City: DrawBuildings(contentWidth); break;
                case Tab.Army: DrawArmy(contentWidth); break;
                case Tab.Research: DrawResearch(contentWidth); break;
                case Tab.Heroes: DrawHeroes(contentWidth); break;
                case Tab.Quests: DrawQuests(contentWidth); break;
            }
            GUI.EndScrollView();
        }

        private void DrawQueueStatus(float x, float y, float width)
        {
            GUI.Box(new Rect(x, y, width, 31f), GUIContent.none, cardStyle);
            if (game.State.constructionQueue != null)
            {
                string key = "ui.queue";
                string remaining = L.Duration(game.ConstructionSecondsRemaining);
                GUI.Label(new Rect(x + 8f, y + 3f, width - 16f, 25f), L.Get(key) + ": " + remaining, smallStyle);
            }
            else GUI.Label(new Rect(x + 8f, y + 3f, width - 16f, 25f), L.Get("ui.queue") + ": " + L.Get("ui.idle"), smallStyle);
        }

        private void DrawTabs(float x, float y, float width)
        {
            string[] labels = { "TAB.city", "TAB.army", "TAB.research", "TAB.heroes", "TAB.quests" };
            Tab[] tabs = { Tab.City, Tab.Army, Tab.Research, Tab.Heroes, Tab.Quests };
            float gap = 4f;
            float tabWidth = (width - gap * 4f) / 5f;
            for (int i = 0; i < tabs.Length; i++)
            {
                GUIStyle style = activeTab == tabs[i] ? headingStyle : smallStyle;
                if (GUI.Button(new Rect(x + i * (tabWidth + gap), y, tabWidth, 34f), L.Get(labels[i]), style))
                {
                    activeTab = tabs[i];
                    scroll = Vector2.zero;
                }
            }
        }

        private float GetContentHeight()
        {
            switch (activeTab)
            {
                case Tab.City: return GameDefinitions.Buildings.Count * 104f + 12f;
                case Tab.Army: return GameDefinitions.Troops.Count * 148f + 12f;
                case Tab.Research: return GameDefinitions.Research.Count * 112f + 12f;
                case Tab.Heroes: return GameDefinitions.Heroes.Count * 122f + 12f;
                default: return GameDefinitions.Quests.Count * 118f + 12f;
            }
        }

        private void DrawBuildings(float width)
        {
            for (int i = 0; i < GameDefinitions.Buildings.Count; i++)
            {
                BuildingDef def = GameDefinitions.Buildings[i];
                BuildingSave save = FindBuilding(def.type);
                int current = save == null ? 0 : save.level;
                int next = current + 1;
                BuildingLevelDef nextDef = def.GetLevel(next);
                float y = 8f + i * 104f;
                GUI.Box(new Rect(0f, y, width, 96f), GUIContent.none, cardStyle);
                GUI.Label(new Rect(10f, y + 5f, width - 138f, 25f), L.Get(def.nameKey) + "  LV " + current, headingStyle);
                GUI.Label(new Rect(10f, y + 31f, width - 138f, 22f), GetBuildingDescription(def), smallStyle);
                string cost = nextDef == null ? L.Get("ui.max") : L.Get("ui.cost") + ": " + CostsText(nextDef.cost);
                GUI.Label(new Rect(10f, y + 56f, width - 138f, 19f), cost, smallStyle);
                if (nextDef != null)
                    GUI.Label(new Rect(10f, y + 75f, width - 138f, 17f), L.Get("ui.time") + ": " + L.Duration(nextDef.buildSeconds), smallStyle);

                bool available = CanStartUpgrade(def, save, nextDef);
                GUI.enabled = available;
                string action = current == 0 ? L.Get("ui.build") : L.Get("ui.upgrade");
                if (GUI.Button(new Rect(width - 122f, y + 24f, 112f, 48f), action, available ? buttonStyle : disabledButtonStyle))
                    game.TryStartUpgrade(def.type);
                GUI.enabled = true;
            }
        }

        private void DrawArmy(float width)
        {
            for (int i = 0; i < GameDefinitions.Troops.Count; i++)
            {
                TroopDef def = GameDefinitions.Troops[i];
                float y = 8f + i * 148f;
                GUI.Box(new Rect(0f, y, width, 138f), GUIContent.none, cardStyle);
                int campLevel = game.BuildingLevel(def.trainingBuilding);
                int tier = Mathf.Clamp(campLevel, 1, def.tiers.Count);
                TroopLevelDef troopLevel = def.GetTier(tier);
                GUI.Label(new Rect(10f, y + 5f, width - 20f, 25f), L.Get(def.nameKey) + "  T" + tier, headingStyle);
                GUI.Label(new Rect(10f, y + 31f, width - 20f, 20f), L.Get("troop.count") + ": " + L.N(game.TroopCount(def.type)) +
                    "     " + L.Get("troop.wounded") + ": " + L.N(game.WoundedCount(def.type)), smallStyle);
                GUI.Label(new Rect(10f, y + 52f, width - 20f, 20f), L.Get("troop.attack") + " " + L.N(troopLevel.attack) +
                    "   " + L.Get("troop.defense") + " " + L.N(troopLevel.defence) +
                    "   " + L.Get("troop.health") + " " + L.N(troopLevel.health), smallStyle);
                GUI.Label(new Rect(10f, y + 74f, width - 20f, 20f), L.Get("ui.time") + ": " + L.Duration(troopLevel.trainingSeconds * 5f) +
                    "   " + L.Get("ui.cost") + ": " + CostsText(MultiplyCosts(troopLevel.cost, 5)), smallStyle);
                bool canTrain = campLevel > 0 && game.State != null;
                long wounded = game.WoundedCount(def.type);
                bool canHeal = wounded > 0 && game.BuildingLevel(BuildingType.HouseOfHealing) > 0;
                float buttonGap = 4f;
                float buttonWidth = (width - 20f - buttonGap * 2f) / 3f;
                GUI.enabled = canTrain;
                if (GUI.Button(new Rect(10f, y + 101f, buttonWidth, 29f), L.Get("ui.train") + " ×5", canTrain ? buttonStyle : disabledButtonStyle))
                    game.TryTrain(def.type, tier, 5);
                if (GUI.Button(new Rect(10f + buttonWidth + buttonGap, y + 101f, buttonWidth, 29f), L.Get("ui.train") + " ×25", canTrain ? buttonStyle : disabledButtonStyle))
                    game.TryTrain(def.type, tier, 25);
                GUI.enabled = canHeal;
                if (GUI.Button(new Rect(10f + (buttonWidth + buttonGap) * 2f, y + 101f, buttonWidth, 29f), L.Get("ui.heal"), canHeal ? buttonStyle : disabledButtonStyle))
                    game.HealWounded(def.type, wounded);
                GUI.enabled = true;
            }
        }

        private void DrawResearch(float width)
        {
            for (int i = 0; i < GameDefinitions.Research.Count; i++)
            {
                ResearchDef def = GameDefinitions.Research[i];
                int current = game.ResearchLevel(def.id);
                ResearchLevelDef next = current < def.levels.Count ? def.levels[current] : null;
                float y = 8f + i * 112f;
                GUI.Box(new Rect(0f, y, width, 104f), GUIContent.none, cardStyle);
                GUI.Label(new Rect(10f, y + 6f, width - 138f, 25f), L.Get(def.nameKey) + "  LV " + current, headingStyle);
                GUI.Label(new Rect(10f, y + 32f, width - 138f, 20f), L.Get(def.descriptionKey), smallStyle);
                GUI.Label(new Rect(10f, y + 54f, width - 138f, 19f), next == null ? L.Get("ui.max") : L.Get("ui.cost") + ": " + CostsText(next.cost), smallStyle);
                GUI.Label(new Rect(10f, y + 75f, width - 138f, 18f), next == null ? L.Get("research.done") : L.Get("research.bonus") + ": +" + (next.bonusPerLevel * 100f).ToString("0.#") + "%", smallStyle);
                bool canResearch = next != null && CanResearch(def, next);
                GUI.enabled = canResearch;
                if (GUI.Button(new Rect(width - 122f, y + 28f, 112f, 46f), next == null ? L.Get("ui.done") : L.Get("ui.research"), canResearch ? buttonStyle : disabledButtonStyle))
                    game.TryResearch(def.id);
                GUI.enabled = true;
            }
        }

        private void DrawHeroes(float width)
        {
            for (int i = 0; i < GameDefinitions.Heroes.Count; i++)
            {
                HeroDef def = GameDefinitions.Heroes[i];
                HeroSave save = FindHero(def.id);
                if (save == null) continue;
                float y = 8f + i * 122f;
                GUI.Box(new Rect(0f, y, width, 112f), GUIContent.none, cardStyle);
                string rarity = L.Get("hero.rarity." + def.rarity);
                GUI.Label(new Rect(10f, y + 5f, width - 142f, 25f), L.Get(def.nameKey) + "  •  " + rarity, headingStyle);
                string status = save.recruited ? L.Get("hero.level") + " " + save.level + "   ★ " + save.stars + "   " + L.Get(def.factionKey) : L.Get("ui.locked");
                GUI.Label(new Rect(10f, y + 33f, width - 142f, 22f), status, smallStyle);
                GUI.Label(new Rect(10f, y + 57f, width - 142f, 20f), L.Get("hero.power") + ": " + L.N(def.basePower * (save.recruited ? save.level * save.stars : 1)), smallStyle);
                if (!save.recruited)
                {
                    long cost = def.rarity == HeroRarity.S ? 300 : def.rarity == HeroRarity.A ? 150 : 50;
                    bool canSummon = game.Wallet.Get(ResourceType.Lapis) >= cost;
                    GUI.enabled = canSummon;
                    if (GUI.Button(new Rect(width - 132f, y + 23f, 122f, 48f), L.Get("hero.unlock") + " " + L.N(cost), canSummon ? buttonStyle : disabledButtonStyle))
                        game.TrySummonHero(def.id);
                    GUI.enabled = true;
                }
                else
                {
                    bool canLevel = save.level < game.HeroLevelCap && game.Wallet.Get(ResourceType.Grain) >= 250L * (save.level + 1);
                    GUI.enabled = canLevel;
                    if (GUI.Button(new Rect(width - 132f, y + 23f, 122f, 48f), L.Get("ui.upgrade"), canLevel ? buttonStyle : disabledButtonStyle))
                        game.TryLevelHero(def.id);
                    GUI.enabled = true;
                }
                if (save.recruited)
                {
                    float assignmentWidth = (width - 160f) * 0.5f;
                    string armyAssignment = L.Get(save.assignedToArmy ? "hero.assignment.army.on" : "hero.assignment.army");
                    string wallAssignment = L.Get(save.assignedToWall ? "hero.assignment.wall.on" : "hero.assignment.wall");
                    if (GUI.Button(new Rect(10f, y + 82f, assignmentWidth, 22f), armyAssignment, buttonStyle))
                        game.SetHeroAssignment(def.id, save.assignedToWall, !save.assignedToArmy);
                    if (GUI.Button(new Rect(16f + assignmentWidth, y + 82f, assignmentWidth, 22f), wallAssignment, buttonStyle))
                        game.SetHeroAssignment(def.id, !save.assignedToWall, save.assignedToArmy);
                }
            }
        }

        private void DrawQuests(float width)
        {
            for (int i = 0; i < GameDefinitions.Quests.Count; i++)
            {
                QuestDef quest = GameDefinitions.Quests[i];
                bool claimed = i < game.State.claimedQuests.Length && game.State.claimedQuests[i];
                bool complete = QuestComplete(quest);
                float y = 8f + i * 118f;
                GUI.Box(new Rect(0f, y, width, 110f), GUIContent.none, cardStyle);
                GUI.Label(new Rect(10f, y + 6f, width - 138f, 25f), L.Get(quest.titleKey), headingStyle);
                GUI.Label(new Rect(10f, y + 33f, width - 138f, 36f), L.Get(quest.descriptionKey), smallStyle);
                GUI.Label(new Rect(10f, y + 72f, width - 138f, 20f), L.Get("quest.reward") + ": " + CostsText(quest.reward), smallStyle);
                GUI.enabled = complete && !claimed;
                string button = claimed ? L.Get("quest.complete") : (complete ? L.Get("quest.claim") : L.Get("quest.locked"));
                if (GUI.Button(new Rect(width - 132f, y + 30f, 122f, 48f), button, complete && !claimed ? buttonStyle : disabledButtonStyle))
                    game.ClaimQuest(i);
                GUI.enabled = true;
            }
        }

        private bool CanStartUpgrade(BuildingDef def, BuildingSave save, BuildingLevelDef next)
        {
            if (save == null || next == null || game.State.constructionQueue != null) return false;
            if (!game.Wallet.CanAfford(next.cost)) return false;
            if (!def.isHeadquarters && next.level > game.BuildingLevel(BuildingType.OfferingHall)) return false;
            if (next.prerequisites != null)
                for (int i = 0; i < next.prerequisites.Count; i++)
                    if (game.BuildingLevel(next.prerequisites[i].building) < next.prerequisites[i].level) return false;
            return true;
        }

        private bool CanResearch(ResearchDef def, ResearchLevelDef next)
        {
            if (next == null || game.State.researchQueue != null || game.BuildingLevel(BuildingType.HouseOfInscriptions) <= 0 || !game.Wallet.CanAfford(next.cost)) return false;
            for (int i = 0; i < next.prerequisites.Count; i++)
                if (game.BuildingLevel(next.prerequisites[i].building) < next.prerequisites[i].level) return false;
            for (int i = 0; i < def.prerequisiteResearchIds.Count; i++)
                if (game.ResearchLevel(def.prerequisiteResearchIds[i]) <= 0) return false;
            return true;
        }

        private bool QuestComplete(QuestDef quest)
        {
            switch (quest.objectiveType)
            {
                case QuestObjectiveType.TroopCount: return game.TroopCount(quest.targetTroop) >= quest.targetCount;
                case QuestObjectiveType.ResearchLevel: return game.ResearchLevel(quest.targetResearchId) >= quest.targetResearchLevel;
                default: return game.BuildingLevel(quest.targetBuilding) >= quest.targetLevel;
            }
        }

        private BuildingSave FindBuilding(BuildingType type)
        {
            if (game.State.buildings == null) return null;
            for (int i = 0; i < game.State.buildings.Length; i++)
                if (game.State.buildings[i] != null && game.State.buildings[i].type == type) return game.State.buildings[i];
            return null;
        }

        private HeroSave FindHero(string id)
        {
            if (game.State.heroes == null) return null;
            for (int i = 0; i < game.State.heroes.Length; i++)
                if (game.State.heroes[i] != null && game.State.heroes[i].id == id) return game.State.heroes[i];
            return null;
        }

        private string GetBuildingDescription(BuildingDef def)
        {
            return L.Get(def.descriptionKey);
        }

        private static List<ResourceAmount> MultiplyCosts(List<ResourceAmount> costs, long multiplier)
        {
            var result = new List<ResourceAmount>();
            for (int i = 0; i < costs.Count; i++)
            {
                double amount = (double)costs[i].amount * multiplier;
                result.Add(new ResourceAmount(costs[i].type, amount >= long.MaxValue ? long.MaxValue : (long)amount));
            }
            return result;
        }

        private static string CostsText(IList<ResourceAmount> costs)
        {
            if (costs == null || costs.Count == 0) return L.Get("ui.free");
            var parts = new List<string>();
            for (int i = 0; i < costs.Count; i++)
            {
                ResourceAmount amount = costs[i];
                if (amount == null || amount.amount <= 0) continue;
                string key;
                switch (amount.type)
                {
                    case ResourceType.Grain: key = "res.food.short"; break;
                    case ResourceType.PalmWood: key = "res.wood.short"; break;
                    case ResourceType.Bronze: key = "res.steel.short"; break;
                    default: key = "res.zent.short"; break;
                }
                parts.Add(L.Get(key) + " " + L.N(amount.amount));
            }
            return string.Join("  •  ", parts.ToArray());
        }

        private void OnNotice(string message)
        {
            toast = message;
            toastUntil = Time.unscaledTime + 2.5f;
        }

        private void EnsureStyles()
        {
            if (stylesReady) return;
            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = Texture(new Color(.035f, .055f, .065f, .94f));
            panelStyle.normal.textColor = new Color(.96f, .91f, .78f);
            cardStyle = new GUIStyle(GUI.skin.box);
            cardStyle.normal.background = Texture(new Color(.13f, .15f, .14f, .96f));
            headingStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
            headingStyle.normal.textColor = new Color(.96f, .78f, .42f);
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
            bodyStyle.normal.textColor = new Color(.94f, .92f, .84f);
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
            smallStyle.normal.textColor = new Color(.85f, .86f, .8f);
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            buttonStyle.normal.textColor = new Color(.98f, .88f, .62f);
            disabledButtonStyle = new GUIStyle(buttonStyle);
            disabledButtonStyle.normal.textColor = new Color(.54f, .53f, .48f);
            stylesReady = true;
        }

        private static Texture2D Texture(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
