#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Finds and optionally removes orphaned MonoBehaviour references in scenes and prefabs.</summary>
public static class MissingScriptDiagnostics
{
    [MenuItem("Guardians of Nile/Diagnostics/Scan Open Scenes")]
    public static void ScanOpenScenes()
    {
        var report = new StringBuilder();
        int total = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            foreach (GameObject root in scene.GetRootGameObjects())
                ScanHierarchy(root, scene.name, report, ref total);
        }
        ShowReport("Open Scene Scan", total, report);
    }

    [MenuItem("Guardians of Nile/Diagnostics/Scan Prefabs Under Assets")]
    public static void ScanPrefabs()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        var report = new StringBuilder();
        int total = 0;
        try
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                EditorUtility.DisplayProgressBar("Scanning prefabs", path, guids.Length == 0 ? 1f : (float)i / guids.Length);
                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(path);
                    ScanHierarchy(root, path, report, ref total);
                }
                catch (System.Exception exception)
                {
                    report.AppendLine("Could not inspect " + path + ": " + exception.Message);
                }
                finally
                {
                    if (root != null) PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }
        finally { EditorUtility.ClearProgressBar(); }
        ShowReport("Prefab Scan", total, report);
    }

    [MenuItem("Guardians of Nile/Diagnostics/Remove Missing Scripts From Open Scenes")]
    public static void RemoveFromOpenScenes()
    {
        if (!EditorUtility.DisplayDialog("Remove missing scripts from scenes?",
                "This removes only orphaned MonoBehaviour components from currently open scenes, then saves those scenes. Prefab asset files are not changed.",
                "Remove and Save", "Cancel")) return;

        int removed = 0;
        int changedScenes = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            bool sceneChanged = false;
            foreach (GameObject root in scene.GetRootGameObjects())
                RemoveFromHierarchy(root, ref removed, ref sceneChanged);
            if (sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                changedScenes++;
            }
        }
        Debug.Log("Missing-script cleanup finished. Removed " + removed + " component(s) from " + changedScenes + " open scene(s). Prefab assets were not modified.");
        EditorUtility.DisplayDialog("Scene cleanup finished", "Removed " + removed + " missing script component(s) from " + changedScenes + " scene(s). Run the prefab scan if the warning returns when prefabs are instantiated.", "OK");
    }

    [MenuItem("Guardians of Nile/Diagnostics/Remove Missing Scripts From Prefabs Under Assets")]
    public static void RemoveFromPrefabs()
    {
        if (!EditorUtility.DisplayDialog("Clean prefab assets?",
                "This will permanently remove orphaned MonoBehaviour components from prefab assets under Assets and save the changed prefabs. It does not modify packages outside Assets. Commit or back up your project first.",
                "Clean Prefabs", "Cancel")) return;

        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        int removed = 0;
        int changedPrefabs = 0;
        try
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                EditorUtility.DisplayProgressBar("Cleaning prefabs", path, guids.Length == 0 ? 1f : (float)i / guids.Length);
                GameObject root = null;
                bool changed = false;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(path);
                    RemoveFromHierarchy(root, ref removed, ref changed);
                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        changedPrefabs++;
                    }
                }
                catch (System.Exception exception)
                {
                    Debug.LogError("Could not clean prefab " + path + ": " + exception.Message);
                }
                finally
                {
                    if (root != null) PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }
        finally { EditorUtility.ClearProgressBar(); }
        AssetDatabase.SaveAssets();
        Debug.Log("Prefab cleanup finished. Removed " + removed + " missing script component(s) from " + changedPrefabs + " prefab asset(s).");
        EditorUtility.DisplayDialog("Prefab cleanup finished", "Removed " + removed + " missing script component(s) from " + changedPrefabs + " prefab(s). Reopen the scene and enter Play mode to verify.", "OK");
    }

    private static void ScanHierarchy(GameObject root, string source, StringBuilder report, ref int total)
    {
        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        foreach (Transform item in transforms)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject);
            if (count <= 0) continue;
            total += count;
            report.AppendLine(source + " :: " + GetHierarchyPath(item) + " — " + count + " missing component(s)");
        }
    }

    private static void RemoveFromHierarchy(GameObject root, ref int removed, ref bool changed)
    {
        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        foreach (Transform item in transforms)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject);
            if (count <= 0) continue;
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(item.gameObject);
            removed += count;
            changed = true;
        }
    }

    private static string GetHierarchyPath(Transform item)
    {
        var names = new Stack<string>();
        while (item != null)
        {
            names.Push(item.name);
            item = item.parent;
        }
        return string.Join("/", names.ToArray());
    }

    private static void ShowReport(string title, int total, StringBuilder report)
    {
        if (total == 0)
        {
            Debug.Log(title + ": no missing MonoBehaviour components found.");
            EditorUtility.DisplayDialog(title, "No missing scripts found in the scanned content.", "OK");
            return;
        }
        Debug.LogError(title + ": found " + total + " missing MonoBehaviour component(s).\n" + report);
        EditorUtility.DisplayDialog(title, "Found " + total + " missing component(s). Full object paths are in the Console. Use the appropriate Remove Missing Scripts command after checking the report.", "OK");
    }
}
#endif
