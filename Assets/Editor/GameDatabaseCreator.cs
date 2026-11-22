#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Nile;

public static class GameDatabaseCreator
{
    [MenuItem("Guardians of Nile/Create Default Game Database")]
    public static void CreateDefaultDatabase()
    {
        string path = "Assets/GameDatabase.asset";
        GameDatabase existing = AssetDatabase.LoadAssetAtPath<GameDatabase>(path);
        if (existing != null)
        {
            Selection.activeObject = existing;
            EditorGUIUtility.PingObject(existing);
            return;
        }

        GameDatabase database = ScriptableObject.CreateInstance<GameDatabase>();
        database.LoadBuiltInDefaults();
        AssetDatabase.CreateAsset(database, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = database;
        EditorGUIUtility.PingObject(database);
    }
}
#endif
