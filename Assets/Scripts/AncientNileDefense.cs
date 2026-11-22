using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Playable, asset-free first prototype for an Egyptian-inspired base-defense game.
/// Create an empty scene, add an empty GameObject, and attach this component.
/// </summary>
public sealed class AncientNileDefense : MonoBehaviour
{
    private readonly List<AncientEnemy> enemies = new List<AncientEnemy>();
    private readonly Color sandstone = new Color(0.76f, 0.58f, 0.34f);
    private readonly Color darkStone = new Color(0.31f, 0.25f, 0.18f);
    private int wave;
    private int gold = 120;
    private int stone = 80;
    private int templeLevel = 1;
    private int archerLevel = 1;
    private int templeHealth = 100;
    private int templeMaxHealth = 100;
    private float archerDamage = 18f;
    private float archerCooldown;
    private bool waveActive;
    private bool gameOver;
    private Transform temple;
    private Transform archerTower;
    private GUIStyle titleStyle;
    private GUIStyle textStyle;
    private GUIStyle buttonStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsurePrototypeIsPresent()
    {
        if (FindObjectOfType<AncientNileDefense>() != null) return;
        new GameObject("Ancient Nile Defense").AddComponent<AncientNileDefense>();
    }

    private void Start()
    {
        BuildScene();
        ConfigureCamera();
    }

    private void Update()
    {
        if (gameOver) return;
        archerCooldown -= Time.deltaTime;
        if (archerCooldown <= 0f)
        {
            AncientEnemy target = FindNearestEnemy();
            if (target != null)
            {
                target.TakeDamage(archerDamage);
                archerCooldown = Mathf.Max(0.28f, 1.15f - (archerLevel - 1) * 0.08f);
                Debug.DrawLine(archerTower.position + Vector3.up, target.transform.position, new Color(1f, 0.78f, 0.25f), 0.18f);
            }
        }

        enemies.RemoveAll(enemy => enemy == null);
        if (waveActive && enemies.Count == 0)
        {
            waveActive = false;
            gold += 35 + wave * 5;
            stone += 20 + wave * 3;
        }
    }

    private void BuildScene()
    {
        RenderSettings.ambientLight = new Color(0.72f, 0.69f, 0.60f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.79f, 0.70f, 0.52f);
        RenderSettings.fogDensity = 0.0045f;

        GameObject sun = new GameObject("Late afternoon sun");
        Light sunlight = sun.AddComponent<Light>();
        sunlight.type = LightType.Directional;
        sunlight.color = new Color(1f, 0.82f, 0.61f);
        sunlight.intensity = 1.35f;
        sunlight.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

        CreateBlock("Sandy battlefield", PrimitiveType.Plane, new Vector3(0f, -0.25f, 5f), new Vector3(5.5f, 1f, 6.8f), new Color(0.58f, 0.43f, 0.27f));
        CreateBlock("Nile channel", PrimitiveType.Cube, new Vector3(-15f, -0.05f, 5f), new Vector3(5f, 0.12f, 42f), new Color(0.08f, 0.35f, 0.43f));
        CreateBlock("Nile bank", PrimitiveType.Cube, new Vector3(-11.7f, 0.05f, 5f), new Vector3(1.8f, 0.35f, 42f), new Color(0.39f, 0.47f, 0.29f));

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
        camera.orthographicSize = 12.5f;
        camera.transform.position = new Vector3(0f, 27f, -19f);
        camera.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
        camera.backgroundColor = new Color(0.8f, 0.64f, 0.42f);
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
        wave++;
        waveActive = true;
        int count = 3 + wave * 2;
        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(-5.2f, 5.2f);
            GameObject creature = new GameObject("Mummified raider");
            creature.transform.position = new Vector3(x, 0f, 12f + i * 1.4f);
            CreateEnemyFigure(creature.transform, i % 2 == 0);
            AncientEnemy enemy = creature.AddComponent<AncientEnemy>();
            enemy.Initialize(this, temple, 42f + wave * 13f, 1.5f + wave * 0.08f, 7 + wave);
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
        templeHealth = Mathf.Max(0, templeHealth - damage);
        if (templeHealth == 0) gameOver = true;
        if (enemy != null) enemies.Remove(enemy);
    }

    public void EnemyDefeated(AncientEnemy enemy, int reward)
    {
        gold += reward;
        stone += Mathf.Max(1, reward / 2);
        enemies.Remove(enemy);
    }

    private void UpgradeArchers()
    {
        int goldCost = 55 + archerLevel * 25;
        int stoneCost = 25 + archerLevel * 15;
        if (gold < goldCost || stone < stoneCost) return;
        gold -= goldCost; stone -= stoneCost; archerLevel++;
        archerDamage += 9f;
        archerTower.localScale += new Vector3(0.12f, 0.12f, 0.12f);
    }

    private void UpgradeTemple()
    {
        int goldCost = 45 + templeLevel * 20;
        int stoneCost = 35 + templeLevel * 20;
        if (gold < goldCost || stone < stoneCost) return;
        gold -= goldCost; stone -= stoneCost; templeLevel++;
        templeMaxHealth += 25;
        templeHealth = Mathf.Min(templeMaxHealth, templeHealth + 25);
        temple.localScale += new Vector3(0.12f, 0.18f, 0.12f);
    }

    private void OnGUI()
    {
        EnsureStyles();
        GUI.Box(new Rect(16, 16, 390, 136), GUIContent.none);
        GUI.Label(new Rect(30, 23, 360, 32), "حُرّاس النيل | Guardians of the Nile", titleStyle);
        GUI.Label(new Rect(30, 60, 360, 26), "ذهب: " + gold + "    حجر: " + stone + "    الموجة: " + wave, textStyle);
        GUI.Label(new Rect(30, 88, 360, 26), "صحة المعبد: " + templeHealth + " / " + templeMaxHealth, textStyle);
        GUI.Label(new Rect(30, 116, 360, 26), "الرماة مستوى " + archerLevel + "    المعبد مستوى " + templeLevel, textStyle);

        float y = Screen.height - 68f;
        if (GUI.Button(new Rect(16, y, 190, 48), waveActive ? "الموجة جارية..." : "ابدأ موجة الأعداء", buttonStyle) && !waveActive) StartWave();
        if (GUI.Button(new Rect(216, y, 190, 48), "طوّر الرماة", buttonStyle)) UpgradeArchers();
        if (GUI.Button(new Rect(416, y, 190, 48), "طوّر المعبد", buttonStyle)) UpgradeTemple();

        if (gameOver)
            GUI.Box(new Rect(Screen.width / 2f - 160f, Screen.height / 2f - 50f, 320f, 100f), "سقط المعبد! أعد المحاولة بعد تطوير دفاعاتك.");
        else if (wave > 0 && !waveActive)
            GUI.Label(new Rect(Screen.width - 270, 24, 250, 36), "انتصرت في الموجة! وصلت إمدادات جديدة.", textStyle);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        titleStyle.normal.textColor = new Color(0.29f, 0.2f, 0.1f);
        textStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleLeft };
        textStyle.normal.textColor = new Color(0.18f, 0.16f, 0.12f);
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
    }
}

public sealed class AncientEnemy : MonoBehaviour
{
    private AncientNileDefense game;
    private Transform target;
    private float health;
    private float speed;
    private int reward;
    private float attackTimer;
    private bool attacking;

    public void Initialize(AncientNileDefense owner, Transform destination, float hitPoints, float moveSpeed, int goldReward)
    {
        game = owner;
        target = destination;
        health = hitPoints;
        speed = moveSpeed;
        reward = goldReward;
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
            game.EnemyReachedTemple(this, 8);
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