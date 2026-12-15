using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Інструмент для редактора: розкидає префаби (дерева, каміння, гілки...) по Terrain.
// Не ставить об'єкти у воді, на крутих схилах і в заборонених зонах (хатина, болото тощо).
// Використання: додай на порожній об'єкт, заповни, ПКМ по назві компонента → "Розставити".
// Об'єкти створюються у сцені як звичайні й зберігаються разом з нею.
public class IslandScatter : MonoBehaviour
{
    [System.Serializable]
    public class Group
    {
        public string name = "Дерева";
        public GameObject prefab;
        public int count = 40;

        [Header("Де можна ставити")]
        public float minHeightAboveWater = 1f;
        public float maxHeightAboveWater = 40f;
        public float maxSlope = 25f;          // градуси

        [Header("Вигляд")]
        public float minScale = 0.9f;
        public float maxScale = 1.3f;
        public float spacing = 4f;            // мінімальна відстань до будь-якого іншого об'єкта
        public bool alignToTerrain = false;   // нахиляти за схилом (для каміння)
        public float yOffset = 0f;            // від'ємне значення "втоплює" об'єкт у землю
    }

    [System.Serializable]
    public class ExclusionZone
    {
        public Transform center;
        public float radius = 20f;
    }

    [Header("Налаштування")]
    public Terrain terrain;                   // якщо порожньо, береться активний Terrain
    public float waterLevel = 5f;             // висота води (Y площини Water)
    public float edgeMargin = 10f;            // відступ від краю карти
    public int seed = 12345;                  // змінюй, щоб отримати інший варіант

    [Header("Заборонені зони (хатина, болото, місце аварії...)")]
    public ExclusionZone[] exclusionZones;

    [Header("Що розставляти")]
    public Group[] groups;

    [ContextMenu("Розставити")]
    public void Scatter()
    {
        if (terrain == null) terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("IslandScatter: на сцені немає Terrain.");
            return;
        }

        Clear();

        var random = new System.Random(seed);
        TerrainData data = terrain.terrainData;
        Vector3 origin = terrain.transform.position;
        Vector3 size = data.size;

        var placed = new List<Vector3>();
        int total = 0;

        foreach (var group in groups)
        {
            if (group.prefab == null)
            {
                Debug.LogWarning("IslandScatter: у групі '" + group.name + "' не призначено префаб.");
                continue;
            }

            var container = new GameObject("Scatter_" + group.name);
            container.transform.SetParent(transform, false);
#if UNITY_EDITOR
            if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(container, "Scatter");
#endif

            int created = 0;
            int attempts = group.count * 40;

            for (int attempt = 0; attempt < attempts && created < group.count; attempt++)
            {
                float x = Range(random, edgeMargin, size.x - edgeMargin);
                float z = Range(random, edgeMargin, size.z - edgeMargin);

                Vector3 world = new Vector3(origin.x + x, 0f, origin.z + z);
                world.y = origin.y + terrain.SampleHeight(world);

                // Висота над водою
                float height = world.y - waterLevel;
                if (height < group.minHeightAboveWater || height > group.maxHeightAboveWater) continue;

                // Крутизна схилу
                Vector3 normal = data.GetInterpolatedNormal(x / size.x, z / size.z);
                if (Vector3.Angle(normal, Vector3.up) > group.maxSlope) continue;

                if (InExclusionZone(world)) continue;
                if (TooClose(world, placed, group.spacing)) continue;

                GameObject instance = Spawn(group.prefab, container.transform);

                float yaw = Range(random, 0f, 360f);
                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                if (group.alignToTerrain)
                    rotation = Quaternion.FromToRotation(Vector3.up, normal) * rotation;

                instance.transform.position = world + Vector3.up * group.yOffset;
                instance.transform.rotation = rotation;
                instance.transform.localScale = Vector3.one * Range(random, group.minScale, group.maxScale);

                placed.Add(world);
                created++;
            }

            total += created;
            if (created < group.count)
                Debug.LogWarning("IslandScatter: '" + group.name + "': розставлено " + created + " з " + group.count +
                                 " (бракує місця за правилами висоти, схилу чи відстані).");
        }

        Debug.Log("IslandScatter: розставлено об'єктів: " + total);
    }

    [ContextMenu("Очистити")]
    public void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (!child.name.StartsWith("Scatter_")) continue;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Undo.DestroyObjectImmediate(child);
                continue;
            }
#endif
            Destroy(child);
        }
    }

    bool InExclusionZone(Vector3 position)
    {
        if (exclusionZones == null) return false;

        foreach (var zone in exclusionZones)
        {
            if (zone.center == null) continue;

            Vector3 offset = position - zone.center.position;
            offset.y = 0f;
            if (offset.sqrMagnitude < zone.radius * zone.radius) return true;
        }
        return false;
    }

    static bool TooClose(Vector3 position, List<Vector3> placed, float spacing)
    {
        float minSqr = Mathf.Max(spacing, 0.1f) * Mathf.Max(spacing, 0.1f);

        foreach (var other in placed)
        {
            float dx = other.x - position.x;
            float dz = other.z - position.z;
            if (dx * dx + dz * dz < minSqr) return true;
        }
        return false;
    }

    static GameObject Spawn(GameObject prefab, Transform parent)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(instance, "Scatter");
            return instance;
        }
#endif
        return Instantiate(prefab, parent);
    }

    static float Range(System.Random random, float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }
}
