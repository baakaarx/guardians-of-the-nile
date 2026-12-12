#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nile
{
    /// <summary>Creates review-only scenes for generated art; never edits Main.unity.</summary>
    public static class CityArtReview
    {
        private static readonly string[] Buildings =
        {
            "NileWorld/Buildings/RoyalOfferingHall",
            "NileWorld/Buildings/CityWall",
            "NileWorld/Buildings/Watchtower",
            "NileWorld/Buildings/HouseOfHealing",
            "NileWorld/Buildings/HouseOfInscriptions",
            "NileWorld/Buildings/NomarchCourt",
            "NileWorld/Buildings/ChariotryCamp",
            "NileWorld/Buildings/ArchersCamp",
            "NileWorld/Buildings/CavalryStables",
            "NileWorld/Buildings/AnubisBarracks",
            "NileWorld/Buildings/WarCouncil",
            "NileWorld/Buildings/GrainSilos",
            "NileWorld/Buildings/PalmGroves",
            "NileWorld/Buildings/BronzeMine"
        };

        private static readonly string[] Characters =
        {
            "Hero_Meryt", "Hero_Khepri", "Hero_Neferu", "Hero_Pashet", "Hero_Montu",
            "Hero_Tia", "Hero_Baket", "Hero_Sobek", "Hero_Hori", "Hero_Nakht",
            "Hero_Mut", "Hero_Amenem", "Hero_Seshat",
            "Spearman_Recruit", "Spearman_Veteran", "Spearman_Elite",
            "Archer_Recruit", "Archer_Veteran", "Archer_Elite",
            "WarChariot_Recruit", "WarChariot_Veteran", "WarChariot_Elite",
            "Enemy_Mummy", "Enemy_MummyBrute", "Enemy_CursedPriest",
            "Enemy_DesertScorpion", "Enemy_CursedScarab", "Boss_CursedPharaoh", "Boss_Apophis"
        };

        private static readonly string[] Icons = { "GrainIcon", "PalmWoodIcon", "BronzeIcon", "LapisIcon" };

        [MenuItem("Tools/Guardians of the Nile/Review All City Buildings")]
        private static void ReviewBuildings()
        {
            var paths = new List<string>(Buildings);
            CreateReview("Review all 14 city buildings", "NileBuildingArtReview", paths, true);
        }

        [MenuItem("Tools/Guardians of the Nile/Review Heroes, Troops, Enemies and Resource Icons")]
        private static void ReviewCharacters()
        {
            var paths = new List<string>();
            foreach (string name in Characters) paths.Add("NileWorld/Buildings/Characters/" + name);
            foreach (string name in Icons) paths.Add("NileWorld/Buildings/Icons/" + name);
            CreateReview("Review heroes, troops, enemies and resource icons", "NileCharacterArtReview", paths, false);
        }

        private static void CreateReview(string title, string defaultName, List<string> paths, bool buildings)
        {
            string path = EditorUtility.SaveFilePanelInProject(
                title, defaultName, "unity", "A new additive review scene is created; Main.unity is untouched.", "Assets/Scenes");
            if (string.IsNullOrEmpty(path)) return;

            var models = new List<GameObject>();
            var missing = new List<string>();
            foreach (string resourcePath in paths)
            {
                GameObject model = Resources.Load<GameObject>(resourcePath);
                if (model == null) missing.Add(resourcePath);
                else models.Add(model);
            }
            if (missing.Count > 0)
            {
                EditorUtility.DisplayDialog("Art assets still importing",
                    "Unity could not load these models yet:\n\n" + string.Join("\n", missing.ToArray()) +
                    "\n\nWait for asset import to finish, then run the review command again.", "OK");
                return;
            }

            Scene preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(preview);
            ConfigureLighting(buildings);

            float spacing = buildings ? 15f : 5f;
            int columns = buildings ? 4 : 6;
            int rows = Mathf.CeilToInt(models.Count / (float)columns);
            float groundY = buildings ? -0.36f : 0f;
            for (int i = 0; i < models.Count; i++)
            {
                int column = i % columns;
                int row = i / columns;
                Vector3 position = new Vector3((column - (columns - 1) * 0.5f) * spacing,
                    0f, (row - (rows - 1) * 0.5f) * spacing);
                GameObject instance = Object.Instantiate(models[i]);
                instance.name = models[i].name + " | Art Review";
                instance.transform.position = position;
                if (buildings && i == 0) instance.transform.localScale = Vector3.one * 0.40f;
                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    for (int r = 1; r < renderers.Length; r++) bounds.Encapsulate(renderers[r].bounds);
                    instance.transform.position += Vector3.up * (groundY - bounds.min.y);
                }
                OfferingHallPreview.ApplyReviewMaterials(instance);
            }

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Neutral review ground";
            floor.transform.position = new Vector3(0f, groundY, 0f);
            float halfSpan = Mathf.Max(columns, rows) * spacing * 0.5f + spacing;
            floor.transform.localScale = new Vector3(halfSpan * 0.20f, 1f, halfSpan * 0.20f);
            var floorMaterial = new Material(Shader.Find("Standard")) { name = "Art Review | neutral grey" };
            floorMaterial.color = new Color(0.35f, 0.37f, 0.39f);
            floorMaterial.SetFloat("_Glossiness", 0.12f);
            floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

            AddLight("Warm art review key", new Color(1f, 0.84f, 0.65f), 1.55f, Quaternion.Euler(38f, -32f, 0f));
            AddLight("Cool art review fill", new Color(0.55f, 0.69f, 1f), 0.32f, Quaternion.Euler(23f, 142f, 0f));
            GameObject cameraObject = new GameObject("City art review camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = buildings ? 43f : 47f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 300f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.61f, 0.65f, 0.68f);
            cameraObject.transform.position = buildings ? new Vector3(0f, 43f, -83f) : new Vector3(0f, 31f, -50f);
            cameraObject.transform.LookAt(new Vector3(0f, buildings ? 3.5f : 2.2f, 0f));

            EditorSceneManager.MarkSceneDirty(preview);
            if (!EditorSceneManager.SaveScene(preview, path))
            {
                EditorUtility.DisplayDialog("Review scene not saved", "Unity could not save the review scene. Main.unity remains unchanged.", "OK");
                return;
            }
            EditorUtility.DisplayDialog("Art review scene created",
                "A separate review scene is open with " + models.Count + " imported assets. Main.unity was not modified.", "OK");
        }

        private static void ConfigureLighting(bool buildings)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.73f, 0.77f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.59f, 0.55f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.23f, 0.21f);
            RenderSettings.ambientIntensity = buildings ? 0.82f : 0.90f;
            RenderSettings.fog = false;
        }

        private static void AddLight(string label, Color color, float intensity, Quaternion rotation)
        {
            GameObject lightObject = new GameObject(label);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = rotation;
        }
    }
}
#endif
