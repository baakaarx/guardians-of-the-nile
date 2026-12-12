#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nile
{
/// <summary>Creates a separate lit review scene without changing the playable Main scene.</summary>
public static class OfferingHallPreview
{
    private const string ModelPath = "NileWorld/Buildings/RoyalOfferingHall";
    private const string TexturePath = "NileWorld/Buildings/Textures/";

    [MenuItem("Tools/Guardians of the Nile/Create Offering Hall Preview")]
    private static void CreatePreview()
    {
        string path = EditorUtility.SaveFilePanelInProject(
            "Save a separate Offering Hall preview scene",
            "RoyalOfferingHallPreview",
            "unity",
            "The Main game scene will not be modified.",
            "Assets/Scenes");
        if (string.IsNullOrEmpty(path)) return;

        GameObject model = Resources.Load<GameObject>(ModelPath);
        if (model == null)
        {
            EditorUtility.DisplayDialog("Offering Hall asset not imported",
                "Wait for Unity to finish importing Assets/Resources/NileWorld/Buildings/RoyalOfferingHall.obj, then run this command again.", "OK");
            return;
        }

        Scene preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(preview);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.76f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.56f, 0.52f, 0.45f);
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.20f);
        RenderSettings.ambientIntensity = 0.82f;
        RenderSettings.fog = false;

        GameObject hall = Object.Instantiate(model);
        hall.name = "ROYAL OFFERING HALL | Review Model";
        hall.transform.position = Vector3.zero;
        hall.transform.rotation = Quaternion.identity;
        hall.transform.localScale = Vector3.one;
        ApplyReviewMaterials(hall);

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Neutral preview ground";
        floor.transform.position = new Vector3(0f, -0.32f, 0f);
        floor.transform.localScale = new Vector3(3.4f, 1f, 3.4f);
        var floorMat = new Material(Shader.Find("Standard")) { name = "Preview | neutral grey" };
        floorMat.color = new Color(0.35f, 0.37f, 0.39f);
        floorMat.SetFloat("_Glossiness", 0.12f);
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        GameObject sun = new GameObject("Large soft golden-hour key light");
        Light key = sun.AddComponent<Light>();
        key.type = LightType.Directional;
        key.color = new Color(1f, 0.82f, 0.60f);
        key.intensity = 1.45f;
        key.shadows = LightShadows.Soft;
        key.shadowStrength = 0.72f;
        sun.transform.rotation = Quaternion.Euler(39f, -34f, 0f);

        GameObject fill = new GameObject("Cool blue fill light");
        Light fillLight = fill.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.color = new Color(0.53f, 0.68f, 1f);
        fillLight.intensity = 0.34f;
        fillLight.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(24f, 145f, 0f);

        GameObject cameraObject = new GameObject("Offering Hall Preview Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 31f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 220f;
        camera.backgroundColor = new Color(0.58f, 0.62f, 0.65f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        cameraObject.transform.position = new Vector3(34f, 29f, -42f);
        cameraObject.transform.LookAt(new Vector3(0f, 5.6f, 0f));

        EditorSceneManager.MarkSceneDirty(preview);
        if (!EditorSceneManager.SaveScene(preview, path))
        {
            EditorUtility.DisplayDialog("Preview not saved", "Unity could not save the preview scene. The Main scene remains unchanged.", "OK");
            return;
        }
        Selection.activeGameObject = hall;
        EditorUtility.DisplayDialog("Offering Hall preview created",
            "A separate preview scene is open. Main.unity was not modified. Review the model, then close this scene without saving over Main.", "OK");
    }

    internal static void ApplyReviewMaterials(GameObject root)
    {
        var cache = new Dictionary<string, Material>();
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] source = renderer.sharedMaterials;
            var replacement = new Material[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                string materialName = source[i] != null ? source[i].name : renderer.gameObject.name;
                string key = ResolveMaterial(materialName);
                if (!cache.TryGetValue(key, out replacement[i]))
                {
                    replacement[i] = CreateMaterial(key);
                    cache.Add(key, replacement[i]);
                }
            }
            renderer.sharedMaterials = replacement;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }
    }

    private static string ResolveMaterial(string name)
    {
        string value = name.ToLowerInvariant();
        if (value.Contains("lapis")) return "Lapis";
        if (value.Contains("goldbright")) return "GoldBright";
        if (value.Contains("gold")) return "Gold";
        if (value.Contains("bronze")) return "Bronze";
        if (value.Contains("basalt")) return "Basalt";
        if (value.Contains("obsidian")) return "Obsidian";
        if (value.Contains("redlinen")) return "RedLinen";
        if (value.Contains("linen") || value.Contains("palm_front")) return "Linen";
        if (value.Contains("water") || value.Contains("lotus")) return "Water";
        if (value.Contains("shade") || value.Contains("joint")) return "SandstoneShade";
        if (value.Contains("light") || value.Contains("coping")) return "SandstoneLight";
        return "Sandstone";
    }

    private static Material CreateMaterial(string key)
    {
        var material = new Material(Shader.Find("Standard")) { name = "Offering Hall | " + key };
        Color tint = new Color(0.82f, 0.72f, 0.56f);
        float metallic = 0f;
        float smoothness = 0.24f;
        string texture = "Sandstone_Albedo";
        switch (key)
        {
            case "SandstoneLight": tint = new Color(0.91f, 0.82f, 0.66f); break;
            case "SandstoneShade": tint = new Color(0.62f, 0.49f, 0.35f); break;
            case "Lapis": tint = new Color(0.43f, 0.61f, 0.78f); metallic = 0.16f; smoothness = 0.42f; texture = "Lapis_Albedo"; break;
            case "Gold": tint = new Color(0.97f, 0.68f, 0.22f); metallic = 0.72f; smoothness = 0.68f; texture = "Metal_Albedo"; break;
            case "GoldBright": tint = new Color(1f, 0.83f, 0.39f); metallic = 0.78f; smoothness = 0.78f; texture = "Metal_Albedo"; break;
            case "Bronze": tint = new Color(0.60f, 0.35f, 0.16f); metallic = 0.52f; smoothness = 0.48f; texture = "Metal_Albedo"; break;
            case "Basalt": tint = new Color(0.30f, 0.29f, 0.27f); smoothness = 0.32f; break;
            case "Obsidian": tint = new Color(0.12f, 0.14f, 0.16f); metallic = 0.16f; smoothness = 0.55f; break;
            case "Linen": tint = new Color(0.91f, 0.85f, 0.72f); texture = "Linen_Albedo"; break;
            case "RedLinen": tint = new Color(0.56f, 0.075f, 0.055f); texture = "Linen_Albedo"; break;
            case "Water": tint = new Color(0.17f, 0.62f, 0.72f); metallic = 0.12f; smoothness = 0.78f; texture = "Water_Albedo"; break;
        }
        material.color = tint;
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);
        Texture2D albedo = Resources.Load<Texture2D>(TexturePath + texture);
        if (albedo != null) material.SetTexture("_MainTex", albedo);
        string normalName = texture.Replace("_Albedo", "_Normal");
        Texture2D normal = Resources.Load<Texture2D>(TexturePath + normalName);
        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", key == "Sandstone" || key == "SandstoneLight" ? 0.18f : 0.08f);
            material.EnableKeyword("_NORMALMAP");
        }
        return material;
    }
}
}
#endif
