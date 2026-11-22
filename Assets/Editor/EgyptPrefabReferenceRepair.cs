using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EgyptPrefabReferenceRepair
{
    private const string MainSceneName = "Main";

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
        if (EditorApplication.isPlaying)
        {
            AncientNileDefense playingGame = Object.FindFirstObjectByType<AncientNileDefense>();
            if (playingGame != null && HasMissingReferences(playingGame))
                EditorApplication.isPlaying = false;
            return;
        }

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

        SerializedObject serializedGame = new SerializedObject(game);
        bool changed = false;
        for (int i = 0; i < fields.Length; i++)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            SerializedProperty property = serializedGame.FindProperty(fields[i]);
            if (prefab == null || property == null)
            {
                Debug.LogError("Egypt asset reference could not be loaded: " + paths[i], game);
                return;
            }
            if (property.objectReferenceValue != prefab)
            {
                property.objectReferenceValue = prefab;
                changed = true;
            }
        }

        if (!changed) return;
        serializedGame.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        EditorSceneManager.SaveScene(game.gameObject.scene);
        Debug.Log("Repaired and saved Egyptian asset references in Main scene.", game);
    }

    private static bool HasMissingReferences(AncientNileDefense game)
    {
        SerializedObject serializedGame = new SerializedObject(game);
        string[] fields = { "palacePrefab", "fortressGatePrefab", "stairsPrefab", "obeliskPrefab", "palmPrefab", "brazierPrefab", "grassPrefab", "flowerPrefab", "rockPrefab" };
        foreach (string field in fields)
        {
            SerializedProperty property = serializedGame.FindProperty(field);
            if (property == null || property.objectReferenceValue == null) return true;
        }
        return false;
    }
}

