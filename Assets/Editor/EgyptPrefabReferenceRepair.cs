using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EgyptPrefabReferenceRepair
{
    private const string MainSceneName = "Main";
    private static bool warnedIncompletePack;

    static EgyptPrefabReferenceRepair()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.delayCall += RepairOpenMainScene;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
            EditorApplication.delayCall += RepairOpenMainScene;
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.name == MainSceneName)
            EditorApplication.delayCall += RepairOpenMainScene;
    }

    [MenuItem("Guardians of Nile/Repair Egyptian Asset References")]
    private static void RepairOpenMainScene()
    {
        // The references are editor-only convenience fields. Never interrupt Play mode:
        // AncientNileDefense has a procedural fallback when the optional pack is absent.
        if (EditorApplication.isPlaying) return;

        AncientNileDefense game = Object.FindFirstObjectByType<AncientNileDefense>();
        if (game == null || game.gameObject.scene.name != MainSceneName) return;

        string[] fields = { "palacePrefab", "fortressGatePrefab", "stairsPrefab", "obeliskPrefab", "palmPrefab", "brazierPrefab", "grassPrefab", "flowerPrefab", "rockPrefab" };
        string[] paths =
        {
            "Assets/CGM_EgyptPack/Prefabs/Buildings/LVL_3/Present_House_LVL_3/CGM_ENV_BLD_LVL3_palace1.prefab",
            "Assets/CGM_EgyptPack/Prefabs/Buildings/LVL_3/Present_House_LVL_3/CGM_ENV_BLD_LVL3_fortress4_M.prefab",
            "Assets/CGM_EgyptPack/Prefabs/Buildings/LVL_3/CGM_ENV_BLD_LVL3_stairs2.prefab",
            "Assets/CGM_EgyptPack/Prefabs/Buildings/LVL_3/Present_House_LVL_3/CGM_ENV_BLD_LVL3_sharp_pillar1.prefab",
            "Assets/CGM_EgyptPack/Prefabs/Vegetation/CGM_ENV_VEG_palm4.prefab",
            "Assets/CGM_EgyptPack/Prefabs/Props/CGM_ENV_PRP_fire_bowl1.prefab",
            "Assets/CGM_EgyptPack/Prefabs/Vegetation/CGM_ENV_VEG_grass5.prefab",
            "Assets/CGM_EgyptPack/Prefabs/Vegetation/CGM_ENV_VEG_flower1.prefab",
            "Assets/CGM_EgyptPack/Prefabs/Ground/CGM_ENV_GRD_rock4.prefab"
        };

        // This art pack is optional and is not distributed with the project. If absent,
        // leave the scene untouched; the game builds its own procedural environment.
        if (!AssetDatabase.IsValidFolder("Assets/CGM_EgyptPack")) return;

        SerializedObject serializedGame = new SerializedObject(game);
        var prefabs = new GameObject[paths.Length];
        var properties = new SerializedProperty[fields.Length];
        for (int i = 0; i < fields.Length; i++)
        {
            prefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            properties[i] = serializedGame.FindProperty(fields[i]);
            if (properties[i] == null)
            {
                Debug.LogError("Egypt prefab field is missing from AncientNileDefense: " + fields[i], game);
                return;
            }
            if (prefabs[i] == null)
            {
                if (!warnedIncompletePack)
                {
                    Debug.LogWarning("The optional CGM_EgyptPack is incomplete; keeping procedural scene fallback. Missing: " + paths[i], game);
                    warnedIncompletePack = true;
                }
                return;
            }
        }

        bool changed = false;
        for (int i = 0; i < fields.Length; i++)
        {
            if (properties[i].objectReferenceValue != prefabs[i])
            {
                properties[i].objectReferenceValue = prefabs[i];
                changed = true;
            }
        }
        if (!changed) return;

        serializedGame.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        EditorSceneManager.SaveScene(game.gameObject.scene);
        Debug.Log("Repaired and saved Egyptian asset references in Main scene.", game);
    }
}

