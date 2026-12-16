using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Допоміжні функції для генераторів локацій (місце аварії, руїни станції).
public static class ProcBuild
{
    // Створює примітив як дочірній об'єкт
    public static GameObject Part(Transform parent, string name, PrimitiveType type,
        Vector3 localPosition, Vector3 localScale, Color color,
        Vector3 localEuler = default, bool collider = true, bool isStatic = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = GetMaterial(color);

        if (!collider) DestroyComponent(go.GetComponent<Collider>());
        go.isStatic = isStatic;
        return go;
    }

    // Порожній об'єкт для групування деталей (щоб не масштабувати дітей разом із батьком)
    public static Transform Empty(Transform parent, string name, Vector3 localPosition, Vector3 localEuler = default)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        return go.transform;
    }

    // Робить об'єкт підбираним предметом (E, один удар, без інструмента)
    public static ResourceNode MakePickup(GameObject go, ItemData item, int amount, string prompt)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>())
            t.gameObject.isStatic = false;

        if (go.GetComponentInChildren<Collider>() == null)
            go.AddComponent<BoxCollider>();

        var node = go.AddComponent<ResourceNode>();
        node.item = item;
        node.amountPerHit = amount;
        node.hitsToDeplete = 1;
        node.requiredTool = ToolType.None;
        node.promptText = prompt;
        return node;
    }

    // Аркуш паперу із запискою
    public static Note MakeNote(Transform parent, string id, string title, string body,
        Vector3 localPosition, Vector3 localEuler)
    {
        var paper = Part(parent, "Note_" + id, PrimitiveType.Cube, localPosition,
            new Vector3(0.35f, 0.03f, 0.45f), new Color(0.9f, 0.85f, 0.7f), localEuler, true, false);

        var note = paper.AddComponent<Note>();
        note.noteId = id;
        note.title = title;
        note.body = body;
        return note;
    }

    // Створює екземпляр префаба (у редакторі зі зв'язком із префабом)
    public static GameObject Spawn(GameObject prefab, Transform parent)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
#endif
        return Object.Instantiate(prefab, parent);
    }

    // ---------- Terrain ----------

    public static Terrain FindTerrain(Terrain terrain)
    {
        return terrain != null ? terrain : Terrain.activeTerrain;
    }

    public static float GroundHeight(Terrain terrain, Vector3 position)
    {
        return terrain.SampleHeight(position) + terrain.transform.position.y;
    }

    // Вирівнює ділянку землі під локацією (плавний перехід по краях)
    public static void FlattenTerrain(Terrain terrain, Vector3 center, float radius, float blend)
    {
        TerrainData data = terrain.terrainData;
        Vector3 origin = terrain.transform.position;
        int resolution = data.heightmapResolution;

        blend = Mathf.Max(blend, 0.01f);
        float target = terrain.SampleHeight(center) / data.size.y;
        float outer = radius + blend;

        int centerX = Mathf.RoundToInt((center.x - origin.x) / data.size.x * (resolution - 1));
        int centerZ = Mathf.RoundToInt((center.z - origin.z) / data.size.z * (resolution - 1));
        int rangeX = Mathf.CeilToInt(outer / data.size.x * (resolution - 1));
        int rangeZ = Mathf.CeilToInt(outer / data.size.z * (resolution - 1));

        int x0 = Mathf.Clamp(centerX - rangeX, 0, resolution - 1);
        int z0 = Mathf.Clamp(centerZ - rangeZ, 0, resolution - 1);
        int x1 = Mathf.Clamp(centerX + rangeX, 0, resolution - 1);
        int z1 = Mathf.Clamp(centerZ + rangeZ, 0, resolution - 1);

        int width = x1 - x0 + 1;
        int height = z1 - z0 + 1;
        if (width <= 0 || height <= 0) return;

#if UNITY_EDITOR
        Undo.RegisterCompleteObjectUndo(data, "Вирівняти ділянку");
#endif

        float[,] heights = data.GetHeights(x0, z0, width, height);

        for (int j = 0; j < height; j++)
        {
            for (int i = 0; i < width; i++)
            {
                float worldX = origin.x + (x0 + i) / (float)(resolution - 1) * data.size.x;
                float worldZ = origin.z + (z0 + j) / (float)(resolution - 1) * data.size.z;
                float dx = worldX - center.x;
                float dz = worldZ - center.z;
                float distance = Mathf.Sqrt(dx * dx + dz * dz);

                if (distance <= radius)
                {
                    heights[j, i] = target;
                }
                else if (distance < outer)
                {
                    float t = Mathf.SmoothStep(0f, 1f, (distance - radius) / blend);
                    heights[j, i] = Mathf.Lerp(target, heights[j, i], t);
                }
            }
        }

        data.SetHeights(x0, z0, heights);
    }

    // ---------- Матеріали ----------

    // У редакторі матеріали зберігаються як файли в Assets/Materials/Generated
    // (інакше вони б загубилися разом із зібраною сценою).
    public static Material GetMaterial(Color color)
    {
        string key = ColorUtility.ToHtmlStringRGB(color);

#if UNITY_EDITOR
        const string folder = "Assets/Materials/Generated";
        string path = folder + "/Gen_" + key + ".mat";

        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder(folder))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            AssetDatabase.CreateFolder("Assets/Materials", "Generated");
        }

        var material = CreateMaterial(color);
        AssetDatabase.CreateAsset(material, path);
        return material;
#else
        return CreateMaterial(color);
#endif
    }

    static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        var material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.15f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.15f);
        return material;
    }

    public static void SaveAssets()
    {
#if UNITY_EDITOR
        AssetDatabase.SaveAssets();
#endif
    }

    // ---------- Створення й видалення ----------

    public static void RegisterUndo(GameObject go, string label)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(go, label);
#endif
    }

    public static void DestroyGenerated(GameObject go)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            Undo.DestroyObjectImmediate(go);
            return;
        }
#endif
        Object.Destroy(go);
    }

    static void DestroyComponent(Object component)
    {
        if (component == null) return;
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            Object.DestroyImmediate(component);
            return;
        }
#endif
        Object.Destroy(component);
    }

    public static float Range(System.Random random, float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }
}
