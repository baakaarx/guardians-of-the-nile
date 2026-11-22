using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class ConceptRenderer
{
    private static readonly string OutputDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "../ConceptRenders"));

    [MenuItem("Guardians of Nile/Render 3D Concepts")]
    public static void RenderConcepts()
    {
        Directory.CreateDirectory(OutputDirectory);
        RenderExterior();
        RenderInterior();
        EditorApplication.Exit(0);
    }

    private static void RenderExterior()
    {
        ClearScene();
        GameObject root = new GameObject("Prototype renderer");
        System.Type gameType = System.Type.GetType("AncientNileDefense, Assembly-CSharp");
        if (gameType == null)
            throw new System.InvalidOperationException("AncientNileDefense was not found in Assembly-CSharp. Check that Assets/Scripts/AncientNileDefense.cs compiled.");
        MonoBehaviour game = root.AddComponent(gameType) as MonoBehaviour;
        if (game == null)
            throw new System.InvalidOperationException("AncientNileDefense is not a MonoBehaviour.");
        Invoke(game, "BuildScene");
        Invoke(game, "ConfigureCamera");
        Invoke(game, "StartWave");
        Camera camera = Camera.main;
        camera.aspect = 16f / 9f;
        camera.transform.position = new Vector3(0f, 27f, -19f);
        camera.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
        camera.orthographicSize = 12.5f;
        RenderToPng(camera, Path.Combine(OutputDirectory, "Concept3D_Exterior.png"));
    }

    private static void RenderInterior()
    {
        ClearScene();
        RenderSettings.ambientLight = new Color(0.58f, 0.53f, 0.43f);
        RenderSettings.fog = false;
        GameObject sun = new GameObject("Interior sunlight");
        Light sunlight = sun.AddComponent<Light>();
        sunlight.type = LightType.Directional;
        sunlight.color = new Color(1f, 0.78f, 0.51f);
        sunlight.intensity = 1.5f;
        sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

        Color sandstone = new Color(0.69f, 0.52f, 0.32f);
        Color gold = new Color(0.85f, 0.66f, 0.31f);
        Color teal = new Color(0.12f, 0.38f, 0.38f);
        Block("Temple interior floor", PrimitiveType.Cube, new Vector3(0f, -0.25f, 0f), new Vector3(14f, 0.5f, 11f), new Color(0.62f, 0.46f, 0.29f));
        Block("Rear wall", PrimitiveType.Cube, new Vector3(0f, 2.5f, 5.15f), new Vector3(14f, 5.5f, 0.7f), sandstone);
        Block("Left wall cutaway", PrimitiveType.Cube, new Vector3(-6.6f, 2.2f, 0f), new Vector3(0.7f, 4.6f, 10.5f), new Color(0.58f, 0.42f, 0.27f));
        Block("Right wall cutaway", PrimitiveType.Cube, new Vector3(6.6f, 2.2f, 0f), new Vector3(0.7f, 4.6f, 10.5f), new Color(0.58f, 0.42f, 0.27f));
        Block("Back wall gold frieze", PrimitiveType.Cube, new Vector3(0f, 4.2f, 4.72f), new Vector3(13.4f, 0.3f, 0.2f), gold);

        // Open-front hall with papyrus columns and colored lotus capitals.
        for (int x = -5; x <= 5; x += 2)
        {
            Block("Papyrus column", PrimitiveType.Cylinder, new Vector3(x, 1.85f, 1.7f), new Vector3(0.52f, 1.85f, 0.52f), new Color(0.8f, 0.67f, 0.44f));
            Block("Lotus capital", PrimitiveType.Cylinder, new Vector3(x, 3.78f, 1.7f), new Vector3(0.88f, 0.3f, 0.88f), new Color(0.23f, 0.43f, 0.35f));
            Block("Column foot", PrimitiveType.Cylinder, new Vector3(x, 0.22f, 1.7f), new Vector3(0.78f, 0.3f, 0.78f), gold);
        }
        // Central command dais and throne.
        Block("Raised dais", PrimitiveType.Cube, new Vector3(0f, 0.2f, 3.05f), new Vector3(4.7f, 0.45f, 2.5f), new Color(0.51f, 0.34f, 0.2f));
        Block("Throne seat", PrimitiveType.Cube, new Vector3(0f, 1.15f, 3.65f), new Vector3(1.7f, 0.35f, 1.1f), gold);
        Block("Throne back", PrimitiveType.Cube, new Vector3(0f, 2.15f, 4.05f), new Vector3(1.7f, 2f, 0.3f), new Color(0.16f, 0.39f, 0.39f));
        for (int side = -1; side <= 1; side += 2)
        {
            Block("Throne arm", PrimitiveType.Cube, new Vector3(side * 0.93f, 1.55f, 3.58f), new Vector3(0.25f, 1.1f, 1.2f), gold);
            Block("Gold brazier", PrimitiveType.Cylinder, new Vector3(side * 5.5f, 0.75f, 3.3f), new Vector3(0.48f, 0.75f, 0.48f), gold);
            Block("Brazier flame", PrimitiveType.Sphere, new Vector3(side * 5.5f, 1.75f, 3.3f), new Vector3(0.32f, 0.7f, 0.32f), new Color(1f, 0.42f, 0.08f));
        }
        // Stores and sleeping mats make the hall feel inhabited and useful.
        for (int i = 0; i < 4; i++)
        {
            float x = -4.8f + i * 1.1f;
            Block("Supply chest", PrimitiveType.Cube, new Vector3(x, 0.45f, -3.55f), new Vector3(0.86f, 0.8f, 0.9f), i % 2 == 0 ? teal : new Color(0.5f, 0.29f, 0.18f));
            Block("Chest gold band", PrimitiveType.Cube, new Vector3(x, 0.48f, -3.08f), new Vector3(0.9f, 0.1f, 0.08f), gold);
        }
        for (int i = 0; i < 3; i++)
        {
            Block("Reed sleeping mat", PrimitiveType.Cube, new Vector3(3.5f, 0.08f, -3.6f + i * 1.25f), new Vector3(2.1f, 0.12f, 0.72f), i % 2 == 0 ? new Color(0.55f, 0.27f, 0.18f) : teal);
            Block("Reed pillow", PrimitiveType.Cube, new Vector3(4.05f, 0.25f, -3.6f + i * 1.25f), new Vector3(0.7f, 0.2f, 0.58f), new Color(0.8f, 0.68f, 0.46f));
        }
        Block("Water basin", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, -2.0f), new Vector3(1.8f, 0.15f, 1.8f), new Color(0.1f, 0.39f, 0.47f));
        Block("Basin rim", PrimitiveType.Cylinder, new Vector3(0f, 0.16f, -2.0f), new Vector3(2.0f, 0.11f, 2.0f), gold);

        GameObject cameraObject = new GameObject("Concept Camera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.backgroundColor = new Color(0.17f, 0.2f, 0.21f);
        camera.orthographic = true;
        camera.orthographicSize = 8.3f;
        camera.transform.position = new Vector3(0f, 19f, -17f);
        camera.transform.LookAt(new Vector3(0f, 1.2f, 0.5f));
        camera.aspect = 16f / 9f;
        RenderToPng(camera, Path.Combine(OutputDirectory, "Concept3D_Interior.png"));
    }

    private static void Invoke(MonoBehaviour target, string method)
    {
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }

    private static GameObject Block(string name, PrimitiveType primitive, Vector3 position, Vector3 scale, Color color)
    {
        GameObject item = GameObject.CreatePrimitive(primitive);
        item.name = name;
        item.transform.position = position;
        item.transform.localScale = scale;
        Renderer renderer = item.GetComponent<Renderer>();
        renderer.sharedMaterial = new Material(Shader.Find("Standard")) { color = color };
        Collider collider = item.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        return item;
    }

    private static void RenderToPng(Camera camera, string path)
    {
        RenderTexture target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        Texture2D image = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(image);
        target.Release();
        Object.DestroyImmediate(target);
        Debug.Log("Rendered concept: " + path);
    }

    private static void ClearScene()
    {
        foreach (GameObject item in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            Object.DestroyImmediate(item);
    }
}
