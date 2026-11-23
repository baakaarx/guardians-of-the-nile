using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Instantiates the authored Delta terrain, stone scatter, and animated river assets.</summary>
public static class NileWorldSurface
{
    private const string ModelRoot = "NileWorld/Models/";
    private const string TextureRoot = "NileWorld/Textures/";

    public static void Build(float worldScale)
    {
        GameObject terrainPrefab = Resources.Load<GameObject>(ModelRoot + "SaharaDelta");
        GameObject riverPrefab = Resources.Load<GameObject>(ModelRoot + "BlueNileChannel");
        GameObject rocksPrefab = Resources.Load<GameObject>(ModelRoot + "NileBoulderScatter");
        if (terrainPrefab == null || riverPrefab == null || rocksPrefab == null)
        {
            Debug.LogError("Nile world meshes were not imported from Assets/Resources/NileWorld/Models.");
            return;
        }

        var root = new GameObject("Nile Delta | Sandstone, Gravel & Flowing Water");
        GameObject terrain = InstantiateModel(terrainPrefab, root.transform, worldScale, "Carved sandstone delta");
        GameObject rocks = InstantiateModel(rocksPrefab, root.transform, worldScale, "Natural sandstone outcrops");
        GameObject river = InstantiateModel(riverPrefab, root.transform, worldScale, "The Blue Nile | animated channel");

        Material groundMaterial = CreateGroundMaterial();
        Material rockMaterial = CreateRockMaterial();
        Material waterMaterial = CreateWaterMaterial();
        AssignMaterial(terrain, groundMaterial, true);
        AssignMaterial(rocks, rockMaterial, true);
        AssignMaterial(river, waterMaterial, false);

        // The terrain mesh is generated as a real surface, so it can support future placement and picking.
        MeshFilter terrainMesh = terrain.GetComponentInChildren<MeshFilter>();
        if (terrainMesh != null && terrainMesh.GetComponent<MeshCollider>() == null)
        {
            MeshCollider collider = terrainMesh.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = terrainMesh.sharedMesh;
        }
    }

    private static GameObject InstantiateModel(GameObject prefab, Transform parent, float scale, string objectName)
    {
        GameObject instance = Object.Instantiate(prefab);
        instance.name = objectName;
        instance.transform.SetParent(parent, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one * scale;
        return instance;
    }

    private static Material CreateGroundMaterial()
    {
        Shader shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "Sahara | wind-worked sand and stone" };
        Texture2D albedo = Resources.Load<Texture2D>(TextureRoot + "SaharaGround_Albedo");
        Texture2D normal = Resources.Load<Texture2D>(TextureRoot + "SaharaGround_Normal");
        if (albedo != null)
        {
            albedo.wrapMode = TextureWrapMode.Clamp;
            albedo.filterMode = FilterMode.Trilinear;
            material.SetTexture("_MainTex", albedo);
        }
        if (normal != null)
        {
            normal.wrapMode = TextureWrapMode.Clamp;
            normal.filterMode = FilterMode.Trilinear;
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 0.42f);
            material.EnableKeyword("_NORMALMAP");
        }
        material.SetColor("_Color", Color.white);
        material.SetFloat("_Glossiness", 0.17f);
        material.SetFloat("_Metallic", 0.02f);
        return material;
    }

    private static Material CreateRockMaterial()
    {
        Material material = CreateGroundMaterial();
        material.name = "Sahara | weathered sandstone outcrops";
        Texture2D albedo = Resources.Load<Texture2D>(TextureRoot + "NileBoulder_Albedo");
        if (albedo != null) material.SetTexture("_MainTex", albedo);
        material.SetTexture("_BumpMap", null);
        material.DisableKeyword("_NORMALMAP");
        material.SetFloat("_BumpScale", 0f);
        material.SetFloat("_Glossiness", 0.12f);
        material.SetFloat("_Metallic", 0f);
        return material;
    }

    private static Material CreateWaterMaterial()
    {
        Shader shader = Shader.Find("Nile/Flowing Blue Nile");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader) { name = "Blue Nile | layered animated flow" };
        material.SetColor("_DeepColor", new Color(0.012f, 0.12f, 0.17f, 0.94f));
        material.SetColor("_ShallowColor", new Color(0.035f, 0.36f, 0.39f, 0.86f));
        material.SetColor("_SunGlint", new Color(0.75f, 0.89f, 0.81f, 1f));
        material.SetColor("_FoamColor", new Color(0.67f, 0.83f, 0.75f, 0.76f));
        material.SetFloat("_FlowSpeed", 1.12f);
        material.SetFloat("_WaveScale", 8.5f);
        material.SetFloat("_WaveStrength", 0.035f);
        material.SetFloat("_FresnelPower", 3.2f);
        material.SetFloat("_Glossiness", 0.9f);
        material.renderQueue = (int)RenderQueue.Transparent;
        return material;
    }

    private static void AssignMaterial(GameObject root, Material material, bool castShadows)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            renderer.sharedMaterial = material;
            renderer.receiveShadows = castShadows;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
    }
}
