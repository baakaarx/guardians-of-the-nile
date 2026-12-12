using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Playable Egyptian base-defense prototype with an isometric settlement view.
/// Uses the optional Egypt asset pack when its prefab references are assigned.
/// </summary>
public sealed class AncientNileDefense : MonoBehaviour
{
    private readonly List<AncientEnemy> enemies = new List<AncientEnemy>();
    private readonly Color sandstone = new Color(0.76f, 0.58f, 0.34f);
    private readonly Color darkStone = new Color(0.31f, 0.25f, 0.18f);
    private int wave;
    private int templeHealth = 100;
    private int templeMaxHealth = 100;
    private float archerCooldown;
    private bool waveActive;
    private bool gameOver;
    private int templeBreachesThisWave;
    private int lastHallLevel = 1;
    private bool metaStateInitialized;
    private Nile.GameSaveData observedSaveState;
    private Transform temple;
    private Transform archerTower;
    private Nile.GameRuntime gameRuntime;
    private Nile.CombatSnapshot combatSnapshot;
    private bool usingAssetEnvironment;
    [SerializeField] private GameObject palacePrefab;
    [SerializeField] private GameObject fortressGatePrefab;
    [SerializeField] private GameObject stairsPrefab;
    [SerializeField] private GameObject obeliskPrefab;
    [SerializeField] private GameObject palmPrefab;
    [SerializeField] private GameObject brazierPrefab;
    [SerializeField] private GameObject grassPrefab;
    [SerializeField] private GameObject flowerPrefab;
    [SerializeField] private GameObject rockPrefab;
    private GUIStyle titleStyle;
    private GUIStyle textStyle;
    private GUIStyle buttonStyle;
    private GUIStyle panelStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsurePrototypeIsPresent()
    {
        if (FindFirstObjectByType<AncientNileDefense>() != null) return;
        new GameObject("Ancient Nile Defense").AddComponent<AncientNileDefense>();
    }

    private void Start()
    {
        gameRuntime = Nile.GameRuntime.Instance;
        if (gameRuntime != null && gameRuntime.State != null)
        {
            observedSaveState = gameRuntime.State;
            wave = Mathf.Max(0, gameRuntime.State.raidNumber);
            lastHallLevel = Mathf.Max(1, gameRuntime.BuildingLevel(Nile.BuildingType.OfferingHall));
            templeMaxHealth = Nile.CombatBalance.TempleBaseHealth + (lastHallLevel - 1) * Nile.CombatBalance.TempleHealthPerHallLevel;
            templeHealth = templeMaxHealth;
            metaStateInitialized = true;
        }
        BuildScene();
        ConfigureCamera();
        // Let the player inspect and manage the city before launching the first raid.
    }

    private void Update()
    {
        if (gameRuntime == null) gameRuntime = Nile.GameRuntime.Instance;
        if (gameRuntime != null && gameRuntime.State != null)
        {
            if (gameRuntime.State != observedSaveState)
            {
                observedSaveState = gameRuntime.State;
                metaStateInitialized = false;
            }
            if (!metaStateInitialized)
            {
                wave = Mathf.Max(wave, gameRuntime.State.raidNumber);
                lastHallLevel = Mathf.Max(1, gameRuntime.BuildingLevel(Nile.BuildingType.OfferingHall));
                templeMaxHealth = Nile.CombatBalance.TempleBaseHealth + (lastHallLevel - 1) * Nile.CombatBalance.TempleHealthPerHallLevel;
                templeHealth = templeMaxHealth;
                metaStateInitialized = true;
            }
            int hallLevel = Mathf.Max(1, gameRuntime.BuildingLevel(Nile.BuildingType.OfferingHall));
            if (hallLevel > lastHallLevel)
            {
                int healthIncrease = (hallLevel - lastHallLevel) * Nile.CombatBalance.TempleHealthPerHallLevel;
                templeMaxHealth = Nile.CombatBalance.TempleBaseHealth + (hallLevel - 1) * Nile.CombatBalance.TempleHealthPerHallLevel;
                templeHealth = Mathf.Min(templeMaxHealth, templeHealth + healthIncrease);
            }
            else if (hallLevel < lastHallLevel)
            {
                templeMaxHealth = Nile.CombatBalance.TempleBaseHealth + (hallLevel - 1) * Nile.CombatBalance.TempleHealthPerHallLevel;
                templeHealth = Mathf.Min(templeHealth, templeMaxHealth);
            }
            lastHallLevel = hallLevel;
        }
        if (!gameOver)
        {
            archerCooldown -= Time.deltaTime;
            if (archerCooldown <= 0f)
            {
                AncientEnemy target = FindNearestEnemy();
                if (target != null)
                {
                    if (combatSnapshot == null) combatSnapshot = Nile.CombatBridge.BuildSnapshot(gameRuntime == null ? null : gameRuntime.State);
                    int towerLevel = combatSnapshot == null ? 0 : combatSnapshot.watchtowerLevel;
                    float towerDamage = Nile.CombatBalance.TowerBaseDamage * Mathf.Pow(1f + Nile.CombatBalance.TowerDamageGrowthPerLevel, Mathf.Max(0, towerLevel - 1));
                    float armyVolley = combatSnapshot == null ? 0f : Mathf.Min(Nile.CombatBalance.MaximumArmyVolleyDamage, (float)(combatSnapshot.armyAttack / Nile.CombatBalance.ArmyAttackPerVolleyDamage));
                    float heroMultiplier = combatSnapshot == null ? 1f : (float)combatSnapshot.towerDamageMultiplier;
                    target.TakeDamage(towerDamage * heroMultiplier + armyVolley);
                    archerCooldown = Mathf.Max(Nile.CombatBalance.TowerMinimumCooldown, Nile.CombatBalance.TowerBaseCooldown - Mathf.Max(0, towerLevel - 1) * Nile.CombatBalance.TowerCooldownReductionPerLevel);
                    Debug.DrawLine(archerTower.position + Vector3.up, target.transform.position, new Color(1f, 0.78f, 0.25f), 0.18f);
                }
            }
        }

        enemies.RemoveAll(enemy => enemy == null);
        if (waveActive && enemies.Count == 0)
        {
            waveActive = false;
            ResolveWaveOutcome();
        }
    }

    private void ResolveWaveOutcome()
    {
        if (gameRuntime != null && combatSnapshot != null && templeBreachesThisWave > 0)
        {
            double defenceBuffer = combatSnapshot.armyDefence / (combatSnapshot.armyDefence + Nile.CombatBalance.ArmyDefenceAttritionBuffer);
            double woundedFraction = System.Math.Min(Nile.CombatBalance.MaximumWoundedFractionPerWave, templeBreachesThisWave * Nile.CombatBalance.WoundsPerBreach * (1.0 - defenceBuffer));
            for (int i = 0; i < combatSnapshot.troops.Count; i++)
            {
                Nile.CombatTroopStack stack = combatSnapshot.troops[i];
                long wounded = (long)(stack.count * woundedFraction);
                if (wounded > 0) gameRuntime.ApplyCombatWounds(stack.type, wounded);
            }
        }
        if (!gameOver && gameRuntime != null)
        {
            gameRuntime.Collect(Nile.ResourceType.Grain, Nile.CombatBalance.WaveBaseGrainReward + wave * Nile.CombatBalance.WaveGrainPerWave);
            gameRuntime.Collect(Nile.ResourceType.PalmWood, Nile.CombatBalance.WaveBasePalmWoodReward + wave * Nile.CombatBalance.WavePalmWoodPerWave);
            if (wave % Nile.CombatBalance.BronzeRewardInterval == 0) gameRuntime.Collect(Nile.ResourceType.Bronze, Nile.CombatBalance.BronzeBaseWaveReward + wave / Nile.CombatBalance.BronzeRewardInterval);
        }
        templeBreachesThisWave = 0;
    }

    private void BuildScene()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientLight = new Color(0.68f, 0.65f, 0.58f);
        RenderSettings.ambientSkyColor = new Color(0.56f, 0.69f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.68f, 0.59f, 0.46f);
        RenderSettings.ambientGroundColor = new Color(0.31f, 0.26f, 0.2f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.56f, 0.65f, 0.68f);
        RenderSettings.fogDensity = 0.0018f;

        GameObject sun = new GameObject("Late afternoon sun");
        Light sunlight = sun.AddComponent<Light>();
        sunlight.type = LightType.Directional;
        sunlight.color = new Color(1f, 0.88f, 0.72f);
        sunlight.intensity = 1.3f;
        sunlight.shadowStrength = 0.58f;
        sunlight.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

        GameObject fill = new GameObject("Nile sky fill");
        Light fillLight = fill.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.color = new Color(0.68f, 0.79f, 1f);
        fillLight.intensity = 0.28f;
        fillLight.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(28f, 148f, 0f);

        usingAssetEnvironment = BuildEgyptAssetEnvironment();
        // Preserve the river and authored city; omit only the generated rock scatter during the sand pass.
        NileWorldSurface.Build(usingAssetEnvironment ? 1f : 0.72f, true, false);
        if (usingAssetEnvironment) return;

        // Layered sandstone sanctuary, with a clearly readable entrance and columned porch.
        CreateBlock("Temple foundation lower course", PrimitiveType.Cube, new Vector3(0f, 0.35f, -0.8f), new Vector3(8.2f, 0.7f, 7f), darkStone);
        CreateBlock("Temple foundation upper course", PrimitiveType.Cube, new Vector3(0f, 0.82f, -0.8f), new Vector3(7.7f, 0.35f, 6.5f), new Color(0.67f, 0.49f, 0.29f));
        temple = CreateBlock("Pharaoh sanctuary", PrimitiveType.Cube, new Vector3(0f, 2.35f, -2.0f), new Vector3(5.8f, 2.8f, 3.8f), sandstone).transform;
        CreateBlock("Temple cornice", PrimitiveType.Cube, new Vector3(0f, 3.82f, -2f), new Vector3(6.25f, 0.38f, 4.15f), new Color(0.85f, 0.67f, 0.38f));
        CreateBlock("Temple roof", PrimitiveType.Cube, new Vector3(0f, 4.18f, -2f), new Vector3(5.7f, 0.35f, 3.7f), new Color(0.59f, 0.39f, 0.23f));
        CreateBlock("Sanctuary door shadow", PrimitiveType.Cube, new Vector3(0f, 1.83f, 0.0f), new Vector3(1.35f, 2.05f, 0.12f), new Color(0.13f, 0.13f, 0.12f));
        CreateBlock("Door gold lintel", PrimitiveType.Cube, new Vector3(0f, 2.93f, 0.08f), new Vector3(1.72f, 0.18f, 0.2f), new Color(0.76f, 0.55f, 0.24f));
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 2.15f;
            CreateBlock("Porch column", PrimitiveType.Cylinder, new Vector3(x, 1.76f, 0.25f), new Vector3(0.62f, 1.8f, 0.62f), new Color(0.86f, 0.72f, 0.46f));
            CreateBlock("Papyrus capital", PrimitiveType.Cylinder, new Vector3(x, 2.73f, 0.25f), new Vector3(0.95f, 0.24f, 0.95f), new Color(0.29f, 0.46f, 0.34f));
            CreateBlock("Column foot", PrimitiveType.Cylinder, new Vector3(x, 0.84f, 0.25f), new Vector3(0.82f, 0.22f, 0.82f), new Color(0.72f, 0.51f, 0.28f));
        }
        for (int i = 0; i < 5; i++)
            CreateBlock("Processional stair", PrimitiveType.Cube, new Vector3(0f, 0.12f + i * 0.11f, 2.05f + i * 0.38f), new Vector3(5.6f - i * 0.25f, 0.22f, 0.62f), new Color(0.78f, 0.61f, 0.37f));

        // Fortified perimeter and gate towers.
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 6.2f;
            CreateBlock("Outer fortress wall", PrimitiveType.Cube, new Vector3(x, 1.35f, 0.5f), new Vector3(0.85f, 2.5f, 12.5f), new Color(0.55f, 0.4f, 0.26f));
            for (int z = -5; z <= 6; z += 2)
                CreateBlock("Wall merlon", PrimitiveType.Cube, new Vector3(x, 2.75f, z), new Vector3(1.05f, 0.55f, 0.78f), new Color(0.72f, 0.54f, 0.33f));
            CreateBlock("Gate tower", PrimitiveType.Cube, new Vector3(side * 3.5f, 1.85f, 5.4f), new Vector3(1.55f, 3.4f, 1.75f), new Color(0.69f, 0.5f, 0.3f));
            CreateBlock("Tower battlement", PrimitiveType.Cube, new Vector3(side * 3.5f, 3.72f, 5.4f), new Vector3(1.9f, 0.4f, 2.1f), new Color(0.82f, 0.63f, 0.36f));
            CreateBlock("Obelisk", PrimitiveType.Cube, new Vector3(side * 2.72f, 2.4f, -1.2f), new Vector3(0.42f, 4.3f, 0.42f), new Color(0.84f, 0.69f, 0.4f));
            CreateBlock("Obelisk cap", PrimitiveType.Sphere, new Vector3(side * 2.72f, 4.62f, -1.2f), new Vector3(0.42f, 0.56f, 0.42f), new Color(0.91f, 0.72f, 0.36f));
        }
        CreateBlock("Gate lintel", PrimitiveType.Cube, new Vector3(0f, 2.9f, 5.4f), new Vector3(5.7f, 0.45f, 1.5f), new Color(0.83f, 0.63f, 0.35f));

        // Archer platform and a small settlement silhouette give the base scale.
        archerTower = CreateBlock("Archer tower", PrimitiveType.Cylinder, new Vector3(5.05f, 2f, -2.5f), new Vector3(1.05f, 2.15f, 1.05f), new Color(0.48f, 0.32f, 0.2f)).transform;
        CreateBlock("Archer parapet", PrimitiveType.Cylinder, new Vector3(5.05f, 4.2f, -2.5f), new Vector3(1.3f, 0.32f, 1.3f), new Color(0.82f, 0.65f, 0.4f));
        for (int i = 0; i < 3; i++)
        {
            CreateBlock("Settlement storehouse", PrimitiveType.Cube, new Vector3(-4.4f - i * 0.65f, 0.85f, -3.3f + i * 2.5f), new Vector3(1.3f, 1.5f, 1.8f), new Color(0.66f, 0.47f, 0.29f));
            CreateBlock("Storehouse roof", PrimitiveType.Cube, new Vector3(-4.4f - i * 0.65f, 1.67f, -3.3f + i * 2.5f), new Vector3(1.48f, 0.18f, 1.95f), new Color(0.31f, 0.39f, 0.3f));
        }
        CreatePyramid("Distant pyramid", new Vector3(10f, 0f, 11f), 7f, new Color(0.57f, 0.43f, 0.29f));
        CreatePyramid("Distant pyramid small", new Vector3(13f, 0f, 14f), 4f, new Color(0.66f, 0.5f, 0.32f));
        for (int i = 0; i < 5; i++)
        {
            CreateBlock("Torch stand", PrimitiveType.Cylinder, new Vector3(i % 2 == 0 ? -3.3f : 3.3f, 1.2f, -3f + i * 2f), new Vector3(0.22f, 1.2f, 0.22f), darkStone);
            CreateBlock("Torch flame", PrimitiveType.Sphere, new Vector3(i % 2 == 0 ? -3.3f : 3.3f, 2.0f, -3f + i * 2f), new Vector3(0.28f, 0.45f, 0.28f), new Color(1f, 0.48f, 0.12f));
        }

        // Framing landmarks: palms, carved gate bands, and Egyptian standards.
        for (int i = 0; i < 6; i++)
        {
            float z = -8f + i * 4.2f;
            CreatePalm(new Vector3(-9.4f, 0f, z), 1.0f + (i % 3) * 0.12f);
            if (i % 2 == 0) CreatePalm(new Vector3(9.2f, 0f, z + 1.4f), 0.9f);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            CreateBlock("Gate lapis inlay", PrimitiveType.Cube, new Vector3(side * 3.5f, 2.0f, 6.31f), new Vector3(0.28f, 2.35f, 0.08f), new Color(0.07f, 0.35f, 0.48f));
            CreateBanner(new Vector3(side * 4.7f, 4.1f, 5.1f), side);
        }
        for (int i = 0; i < 20; i++)
        {
            float x = -10.5f + (i * 7.13f % 21f);
            float z = -10f + (i * 5.37f % 33f);
            if (Mathf.Abs(x) < 7.7f && z < 8f) continue;
            CreateBlock("Desert sandstone boulder", PrimitiveType.Sphere,
                new Vector3(x, 0.18f, z), new Vector3(0.35f + (i % 3) * 0.13f, 0.28f, 0.3f + (i % 2) * 0.12f),
                i % 2 == 0 ? new Color(0.47f, 0.39f, 0.29f) : new Color(0.68f, 0.55f, 0.39f));
        }
    }

    private bool BuildEgyptAssetEnvironment()
    {
        if (palacePrefab == null || fortressGatePrefab == null || stairsPrefab == null ||
            obeliskPrefab == null || palmPrefab == null || brazierPrefab == null ||
            grassPrefab == null || flowerPrefab == null || rockPrefab == null) return false;

        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.54f, 0.59f, 0.59f);
        RenderSettings.fogDensity = 0.0011f;
        RenderSettings.ambientLight = new Color(0.69f, 0.72f, 0.69f);

        // Detailed sandstone terrain and Nile water are imported as standalone 3D assets
        // by NileWorldSurface; building geometry below sits directly on that landscape.

        Color road = new Color(0.35f, 0.32f, 0.26f);
        for (int side = -1; side <= 1; side += 2)
        {
            CreateBlock("Main avenue", PrimitiveType.Cube, new Vector3(side * 6.2f, 0.055f, 0f),
                new Vector3(2.5f, 0.11f, 46f), road);
            CreateBlock("Cross avenue", PrimitiveType.Cube, new Vector3(0f, 0.055f, side * 6.2f),
                new Vector3(46f, 0.11f, 2.5f), road);
            CreateBlock("Avenue curb", PrimitiveType.Cube, new Vector3(side * 7.65f, 0.065f, 0f),
                new Vector3(0.22f, 0.16f, 46f), new Color(0.70f, 0.58f, 0.39f));
            CreateBlock("Avenue curb", PrimitiveType.Cube, new Vector3(0f, 0.065f, side * 7.65f),
                new Vector3(46f, 0.16f, 0.22f), new Color(0.70f, 0.58f, 0.39f));
        }

        GameObject palace = PlaceFitted(palacePrefab, "Nile Command Palace", new Vector3(0f, 0f, 0f),
            new Vector3(8.5f, 7f, 8.5f), 135f);
        if (palace == null) return false;
        temple = palace.transform;
        PlaceFitted(stairsPrefab, "Palace approach", new Vector3(0f, 0f, 4.5f), new Vector3(7f, 1.5f, 3f), 135f);

        // The surrounding districts make the view read as a living base, not a lone monument.
        Vector3[] districtBuildings =
        {
            new Vector3(-12f, 0f, -12f), new Vector3(-12f, 0f, 0f), new Vector3(-12f, 0f, 12f),
            new Vector3(12f, 0f, -12f), new Vector3(12f, 0f, 0f), new Vector3(12f, 0f, 12f),
            new Vector3(0f, 0f, -13f), new Vector3(0f, 0f, 13f)
        };
        for (int i = 0; i < districtBuildings.Length; i++)
        {
            float yaw = (i % 2 == 0) ? 135f : 45f;
            GameObject districtPrefab = i % 3 == 1 ? fortressGatePrefab : palacePrefab;
            PlaceFitted(districtPrefab, i < 4 ? "Nile Granary" : "Nile Workshop",
                districtBuildings[i], new Vector3(5.6f, 4.9f, 5.6f), yaw);
        }

        // Gatehouse modules mark the settlement edge and the archer's firing position.
        GameObject archer = PlaceFitted(fortressGatePrefab, "Royal Guard Tower",
            new Vector3(4.2f, 0f, -3.2f), new Vector3(4.5f, 5.2f, 4.5f), 135f);
        archerTower = archer != null ? archer.transform : palace.transform;
        for (int side = -1; side <= 1; side += 2)
        {
            PlaceFitted(fortressGatePrefab, "Settlement Gatehouse", new Vector3(side * 20f, 0f, 0f),
                new Vector3(5f, 5.5f, 5f), side < 0 ? 90f : -90f);
            PlaceFitted(fortressGatePrefab, "Settlement Gatehouse", new Vector3(0f, 0f, side * 20f),
                new Vector3(5f, 5.5f, 5f), side < 0 ? 180f : 0f);
            PlaceFitted(obeliskPrefab, "District Obelisk", new Vector3(side * 18f, 0f, side * 18f),
                new Vector3(2.4f, 7f, 2.4f));
            PlaceFitted(palmPrefab, "Date Palm", new Vector3(side * 24f, 0f, -21f), new Vector3(5f, 8f, 5f));
            PlaceFitted(palmPrefab, "Date Palm", new Vector3(side * 24f, 0f, 21f), new Vector3(5f, 8f, 5f));
            PlaceFitted(brazierPrefab, "Royal Brazier", new Vector3(side * 4.8f, 0f, 3.3f),
                new Vector3(1.3f, 2f, 1.3f));
        }

        // Small oasis details and greenery break up the open buildable plots.
        for (int i = 0; i < 26; i++)
        {
            float x = -27f + (i * 11.7f % 54f);
            float z = -28f + (i * 17.3f % 56f);
            if (Mathf.Abs(x) < 17f && Mathf.Abs(z) < 17f) continue;
            GameObject plant = PlaceFitted(i % 3 == 0 ? flowerPrefab : grassPrefab,
                "Oasis greenery", new Vector3(x, 0f, z), new Vector3(1.4f, 1.8f, 1.4f), i * 37f);
            if (plant != null) plant.transform.localScale *= 0.85f + (i % 4) * 0.08f;
        }
        for (int i = 0; i < 18; i++)
        {
            float x = -26f + (i * 13.1f % 52f);
            float z = -27f + (i * 19.7f % 54f);
            if (Mathf.Abs(x) < 18f && Mathf.Abs(z) < 18f) continue;
            PlaceFitted(rockPrefab, "Delta sandstone", new Vector3(x, 0f, z),
                new Vector3(1.2f, 0.8f, 1.2f), i * 23f);
        }
        return true;
    }

    private GameObject PlaceFitted(GameObject prefab, string objectName, Vector3 basePosition, Vector3 targetSize, float yaw = 0f)
    {
        if (prefab == null) return null;
        GameObject instance = Instantiate(prefab);
        instance.name = objectName;
        instance.transform.position = Vector3.zero;
        instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Bounds bounds;
        if (!TryGetBounds(instance, out bounds))
        {
            Destroy(instance);
            return null;
        }

        float scaleX = bounds.size.x > 0.001f ? targetSize.x / bounds.size.x : 1f;
        float scaleY = bounds.size.y > 0.001f ? targetSize.y / bounds.size.y : 1f;
        float scaleZ = bounds.size.z > 0.001f ? targetSize.z / bounds.size.z : 1f;
        float scale = Mathf.Min(scaleX, Mathf.Min(scaleY, scaleZ));
        instance.transform.localScale = Vector3.one * scale;
        if (!TryGetBounds(instance, out bounds)) return instance;
        instance.transform.position += basePosition - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return instance;
    }

    private bool TryGetBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            bounds = new Bounds(root.transform.position, Vector3.zero);
            return false;
        }
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return true;
    }

    private void CreatePalm(Vector3 position, float scale)
    {
        CreateBlock("Date palm trunk", PrimitiveType.Cylinder, position + Vector3.up * (1.8f * scale),
            new Vector3(0.38f * scale, 1.8f * scale, 0.38f * scale), new Color(0.34f, 0.25f, 0.16f));
        Vector3 crown = position + Vector3.up * (3.35f * scale);
        for (int i = 0; i < 7; i++)
        {
            float angle = i * (360f / 7f);
            GameObject frond = CreateBlock("Palm frond", PrimitiveType.Capsule, crown,
                new Vector3(0.22f * scale, 1.2f * scale, 0.42f * scale), new Color(0.22f, 0.38f, 0.24f));
            frond.transform.rotation = Quaternion.Euler(0f, angle, -48f);
        }
        CreateBlock("Palm crown", PrimitiveType.Sphere, crown, Vector3.one * (0.45f * scale), new Color(0.45f, 0.36f, 0.18f));
    }

    private void CreateBanner(Vector3 position, int side)
    {
        CreateBlock("Banner pole", PrimitiveType.Cylinder, position, new Vector3(0.07f, 1.65f, 0.07f), darkStone);
        GameObject cloth = CreateBlock("Nile blue banner", PrimitiveType.Cube,
            position + new Vector3(side * 0.52f, -0.34f, 0f), new Vector3(0.95f, 0.9f, 0.06f), new Color(0.05f, 0.34f, 0.48f));
        cloth.transform.rotation = Quaternion.Euler(0f, 0f, side * -5f);
        CreateBlock("Banner gold emblem", PrimitiveType.Sphere,
            position + new Vector3(side * 0.52f, -0.32f, -0.055f), new Vector3(0.28f, 0.3f, 0.08f), new Color(0.92f, 0.68f, 0.25f));
    }

    private void CreatePyramid(string objectName, Vector3 position, float height, Color color)
    {
        GameObject pyramid = new GameObject(objectName);
        pyramid.transform.position = position;
        Mesh mesh = new Mesh();
        mesh.vertices = new[] { new Vector3(-height, 0, -height), new Vector3(height, 0, -height), new Vector3(height, 0, height), new Vector3(-height, 0, height), new Vector3(0, height, 0) };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 4, 1, 2, 4, 2, 3, 4, 3, 0, 4 };
        mesh.RecalculateNormals();
        MeshFilter filter = pyramid.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = pyramid.AddComponent<MeshRenderer>();
        renderer.material = new Material(Shader.Find("Standard"));
        renderer.material.color = color;
    }

    private void ConfigureCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
        }
        camera.orthographic = true;
        // Frame the actual settlement, not the unused edges of the terrain plane.
        // The asset-backed city covers a wider area than the compact procedural fallback.
        camera.orthographicSize = usingAssetEnvironment ? 24f : 22f;
        camera.transform.position = usingAssetEnvironment
            ? new Vector3(30f, 42f, -30f)
            : new Vector3(26f, 36f, -26f);
        camera.transform.LookAt(usingAssetEnvironment ? new Vector3(0f, 0.5f, 0f) : new Vector3(0f, 0.5f, 2f));
        camera.backgroundColor = new Color(0.48f, 0.56f, 0.58f);
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 180f;
    }

    private GameObject CreateBlock(string objectName, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = objectName;
        item.transform.position = position;
        item.transform.localScale = scale;
        Renderer renderer = item.GetComponent<Renderer>();
        renderer.material = new Material(Shader.Find("Standard"));
        renderer.material.color = color;
        if (renderer.material.HasProperty("_Glossiness")) renderer.material.SetFloat("_Glossiness", 0.12f);
        return item;
    }

    private AncientEnemy FindNearestEnemy()
    {
        AncientEnemy nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (AncientEnemy enemy in enemies)
        {
            if (enemy == null) continue;
            float distance = (enemy.transform.position - archerTower.position).sqrMagnitude;
            if (distance < nearestDistance) { nearest = enemy; nearestDistance = distance; }
        }
        return nearest;
    }

    private void StartWave()
    {
        if (waveActive || gameOver) return;
        if (gameRuntime == null) gameRuntime = Nile.GameRuntime.Instance;
        wave++;
        if (gameRuntime != null && gameRuntime.State != null)
        {
            gameRuntime.State.raidNumber = wave;
            gameRuntime.SaveGame();
            combatSnapshot = Nile.CombatBridge.BuildSnapshot(gameRuntime.State);
        }
        else combatSnapshot = Nile.CombatBridge.BuildSnapshot(null);
        templeBreachesThisWave = 0;
        waveActive = true;
        int count = Nile.CombatBalance.BaseEnemyCount + wave * Nile.CombatBalance.EnemiesPerWave;
        bool bossWave = wave % Nile.CombatBalance.BossWaveInterval == 0;
        for (int i = 0; i < count; i++)
        {
            bool boss = bossWave && i == count - 1;
            float x = Random.Range(-5.2f, 5.2f);
            GameObject creature = new GameObject(boss ? "Cursed Pharaoh" : "Mummified raider");
            creature.transform.position = new Vector3(x, 0f, 12f + i * 1.4f);
            CreateEnemyFigure(creature.transform, i % 2 == 0);
            if (boss)
            {
                CreatePart(creature.transform, "Cursed Pharaoh gold mask", PrimitiveType.Cube,
                    new Vector3(0f, 2.02f, 0.34f), new Vector3(0.78f, 0.48f, 0.20f), new Color(0.88f, 0.62f, 0.19f));
                CreatePart(creature.transform, "Cursed Pharaoh lapis crown", PrimitiveType.Cube,
                    new Vector3(0f, 2.42f, 0.03f), new Vector3(1.05f, 0.22f, 0.72f), new Color(0.08f, 0.26f, 0.48f));
            }
            if (boss) creature.transform.localScale = Vector3.one * Nile.CombatBalance.BossVisualScale;
            AncientEnemy enemy = creature.AddComponent<AncientEnemy>();
            enemy.Initialize(this, temple, (Nile.CombatBalance.BaseEnemyHealth + wave * Nile.CombatBalance.EnemyHealthPerWave) * (boss ? Nile.CombatBalance.BossHealthMultiplier : 1f), (Nile.CombatBalance.BaseEnemySpeed + wave * Nile.CombatBalance.EnemySpeedPerWave) * (boss ? Nile.CombatBalance.BossSpeedMultiplier : 1f), (Nile.CombatBalance.BaseEnemyResourceReward + wave) * (boss ? Nile.CombatBalance.BossResourceRewardMultiplier : 1), boss ? Nile.CombatBalance.BossBreachDamage : Nile.CombatBalance.BaseBreachDamage);
            enemies.Add(enemy);
        }
    }

    private void CreateEnemyFigure(Transform root, bool greenRot)
    {
        Color linen = greenRot ? new Color(0.61f, 0.62f, 0.43f) : new Color(0.73f, 0.63f, 0.46f);
        CreatePart(root, "Wrapped torso", PrimitiveType.Capsule, new Vector3(0f, 1.05f, 0f), new Vector3(0.78f, 0.92f, 0.56f), linen);
        CreatePart(root, "Skull", PrimitiveType.Sphere, new Vector3(0f, 2.05f, 0f), new Vector3(0.66f, 0.62f, 0.58f), new Color(0.55f, 0.48f, 0.37f));
        CreatePart(root, "Torn nemes hood", PrimitiveType.Cube, new Vector3(0f, 2.23f, -0.04f), new Vector3(0.92f, 0.36f, 0.68f), new Color(0.16f, 0.38f, 0.4f));
        CreatePart(root, "Eye left", PrimitiveType.Sphere, new Vector3(-0.17f, 2.05f, 0.27f), new Vector3(0.11f, 0.09f, 0.06f), new Color(1f, 0.47f, 0.08f));
        CreatePart(root, "Eye right", PrimitiveType.Sphere, new Vector3(0.17f, 2.05f, 0.27f), new Vector3(0.11f, 0.09f, 0.06f), new Color(1f, 0.47f, 0.08f));
        for (int band = 0; band < 4; band++)
        {
            GameObject wrap = CreatePart(root, "Linen wrap", PrimitiveType.Cube, new Vector3(0f, 0.58f + band * 0.31f, 0.31f), new Vector3(0.82f, 0.09f, 0.1f), new Color(0.84f, 0.75f, 0.57f));
            wrap.transform.localRotation = Quaternion.Euler(0f, 0f, band % 2 == 0 ? 12f : -12f);
        }
        CreatePart(root, "Left arm", PrimitiveType.Capsule, new Vector3(-0.57f, 1.13f, 0f), new Vector3(0.24f, 0.68f, 0.25f), linen).transform.localRotation = Quaternion.Euler(0f, 0f, -24f);
        CreatePart(root, "Right arm", PrimitiveType.Capsule, new Vector3(0.57f, 1.13f, 0f), new Vector3(0.24f, 0.68f, 0.25f), linen).transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
        CreatePart(root, "Leg left", PrimitiveType.Capsule, new Vector3(-0.23f, 0.35f, 0f), new Vector3(0.23f, 0.54f, 0.23f), new Color(0.38f, 0.32f, 0.24f));
        CreatePart(root, "Leg right", PrimitiveType.Capsule, new Vector3(0.23f, 0.35f, 0f), new Vector3(0.23f, 0.54f, 0.23f), new Color(0.38f, 0.32f, 0.24f));
    }

    private GameObject CreatePart(Transform parent, string objectName, PrimitiveType type, Vector3 localPosition, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = objectName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        Renderer renderer = part.GetComponent<Renderer>();
        renderer.material = new Material(Shader.Find("Standard"));
        renderer.material.color = color;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        return part;
    }

    public void EnemyReachedTemple(AncientEnemy enemy, int damage)
    {
        if (gameOver) return;
        templeBreachesThisWave++;
        double reduction = combatSnapshot == null ? 0.0 : combatSnapshot.wallDamageReduction;
        int actualDamage = Mathf.Max(1, Mathf.CeilToInt(damage * (1f - (float)reduction)));
        templeHealth = Mathf.Max(0, templeHealth - actualDamage);
        if (templeHealth == 0) gameOver = true;
        if (enemy != null) enemies.Remove(enemy);
    }

    public void EnemyDefeated(AncientEnemy enemy, int reward)
    {
        if (gameRuntime == null) gameRuntime = Nile.GameRuntime.Instance;
        if (gameRuntime != null)
        {
            gameRuntime.Collect(Nile.ResourceType.Grain, reward);
            gameRuntime.Collect(Nile.ResourceType.PalmWood, Mathf.Max(1, reward / 2));
        }
        enemies.Remove(enemy);
    }

    private void UpgradeArchers()
    {
        if (gameRuntime == null) gameRuntime = Nile.GameRuntime.Instance;
        if (gameRuntime != null) gameRuntime.TryStartUpgrade(Nile.BuildingType.ArchersCamp);
    }

    private void UpgradeTemple()
    {
        if (gameRuntime == null) gameRuntime = Nile.GameRuntime.Instance;
        if (gameRuntime != null) gameRuntime.TryStartUpgrade(Nile.BuildingType.OfferingHall);
    }

    private void OnGUI()
    {
        EnsureStyles();
        GUI.Box(new Rect(16, 16, 370, 142), GUIContent.none, panelStyle);
        GUI.Label(new Rect(30, 22, 340, 34), Nile.L.Get("game.title"), titleStyle);
        string resources = gameRuntime == null || gameRuntime.Wallet == null
            ? Nile.L.Get("hud.ready")
            : Nile.L.Get("res.food.short") + " " + Nile.L.N(gameRuntime.Wallet.Get(Nile.ResourceType.Grain)) + "   " +
              Nile.L.Get("res.wood.short") + " " + Nile.L.N(gameRuntime.Wallet.Get(Nile.ResourceType.PalmWood));
        GUI.Label(new Rect(30, 60, 340, 25), resources, textStyle);
        GUI.Label(new Rect(30, 88, 340, 25), Nile.L.Get("hud.wave") + "  " + Mathf.Max(1, wave) + "   •   " + Nile.L.Get(waveActive ? "hud.raidActive" : "hud.ready"), textStyle);
        int archerCampLevel = gameRuntime == null ? 0 : gameRuntime.BuildingLevel(Nile.BuildingType.ArchersCamp);
        GUI.Label(new Rect(30, 116, 340, 25), Nile.L.Get("hud.palace") + "  " + templeHealth + " / " + templeMaxHealth +
            "     " + Nile.L.Get("hud.guard") + "  LV " + archerCampLevel, textStyle);

        float y = Screen.height - 64f;
        float margin = 18f;
        float gap = 10f;
        float width = Mathf.Max(130f, (Screen.width - margin * 2f - gap * 2f) / 3f);
        if (GUI.Button(new Rect(margin, y, width, 46), Nile.L.Get(waveActive ? "hud.raidActive" : "hud.startRaid"), buttonStyle) && !waveActive) StartWave();
        if (GUI.Button(new Rect(margin + width + gap, y, width, 46), Nile.L.Get("hud.upgradeArchers"), buttonStyle)) UpgradeArchers();
        if (GUI.Button(new Rect(margin + (width + gap) * 2f, y, width, 46), Nile.L.Get("hud.upgradePalace"), buttonStyle)) UpgradeTemple();

        if (gameOver)
        {
            GUI.Box(new Rect(Screen.width / 2f - 180f, Screen.height / 2f - 50f, 360f, 100f), GUIContent.none, panelStyle);
            GUI.Label(new Rect(Screen.width / 2f - 165f, Screen.height / 2f - 39f, 330f, 32f), Nile.L.Get("hud.gameOver"), titleStyle);
            GUI.Label(new Rect(Screen.width / 2f - 165f, Screen.height / 2f - 5f, 330f, 40f), Nile.L.Get("hud.gameOverHint"), textStyle);
        }
        else if (wave > 0 && !waveActive)
            GUI.Label(new Rect(Screen.width - 300, 24, 280, 36), Nile.L.Get("hud.waveCleared") + "  •  " + Nile.L.Get("hud.suppliesArrived"), textStyle);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        panelStyle = new GUIStyle(GUI.skin.box);
        panelStyle.normal.background = MakeTexture(new Color(0.055f, 0.075f, 0.085f, 0.88f));
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        titleStyle.normal.textColor = new Color(0.96f, 0.79f, 0.43f);
        textStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        textStyle.normal.textColor = new Color(0.91f, 0.92f, 0.88f);
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        buttonStyle.normal.textColor = new Color(0.98f, 0.88f, 0.65f);
        buttonStyle.hover.textColor = Color.white;
    }

    private Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }
}

public sealed class AncientEnemy : MonoBehaviour
{
    private AncientNileDefense game;
    private Transform target;
    private float health;
    private float speed;
    private int reward;
    private int breachDamage = Nile.CombatBalance.BaseBreachDamage;
    private float attackTimer;
    private bool attacking;

    public void Initialize(AncientNileDefense owner, Transform destination, float hitPoints, float moveSpeed, int resourceReward, int templeDamage = 8)
    {
        game = owner;
        target = destination;
        health = hitPoints;
        speed = moveSpeed;
        reward = resourceReward;
        breachDamage = Mathf.Max(1, templeDamage);
    }

    private void Update()
    {
        if (target == null) return;
        if (!attacking && transform.position.z > 1.4f)
        {
            Vector3 destination = new Vector3(transform.position.x * 0.35f, transform.position.y, 1.2f);
            transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);
            transform.Rotate(0f, 80f * Time.deltaTime, 0f);
            return;
        }

        attacking = true;
        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0f)
        {
            attackTimer = 1.25f;
            game.EnemyReachedTemple(this, breachDamage);
            Destroy(gameObject);
        }
    }

    public void TakeDamage(float damage)
    {
        health -= damage;
        if (health <= 0f)
        {
            if (game != null) game.EnemyDefeated(this, reward);
            Destroy(gameObject);
        }
    }
}

