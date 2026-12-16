using UnityEngine;

// Генератор місця аварії вертольота: уламки, пістолет, патрони, записка, вороги.
// Використання: порожній об'єкт на пляжі, додай цей скрипт, заповни поля,
// ПКМ по назві компонента → "Побудувати". Обертай об'єкт, щоб повернути всю локацію.
public class CrashSiteBuilder : MonoBehaviour
{
    private const string RootName = "CrashSite_Generated";

    [Header("Місце")]
    public Terrain terrain;                  // порожньо = активний Terrain
    public bool flattenTerrain = true;       // вирівняти землю під локацією
    public float flattenRadius = 9f;
    public float flattenBlend = 6f;
    public int seed = 7;

    [Header("Знахідки")]
    public ItemData pistolItem;
    public GameObject pistolPrefab;          // префаб Pistol; порожньо = проста заглушка
    public ItemData ammoItem;
    public int ammoBoxes = 3;
    public int ammoPerBox = 12;
    public ItemData medkitItem;              // необов'язково: аварійна аптечка

    [Header("Записка (бортовий журнал)")]
    public string noteId = "note_crash";
    public string noteTitle = "Бортовий журнал";
    [TextArea(5, 12)]
    public string noteBody =
        "Борт 4-17, рейс до станції «Горизонт».\n\n" +
        "Штормовий пояс навколо острова щільніший, ніж обіцяли синоптики. Керування відмовляє, двигун чхає. " +
        "Сідаємо в бухті, як вийде.\n\n" +
        "Якщо хтось вижив: у хвості лишилася аварійна скринька, а в кабіні мій пістолет. Тримайся берега, " +
        "на станції зараз небезпечно.";

    [Header("Вороги (необов'язково)")]
    public GameObject enemyPrefab;
    public int enemyCount = 2;
    public float enemyRadius = 12f;

    [ContextMenu("Побудувати")]
    public void Build()
    {
        terrain = ProcBuild.FindTerrain(terrain);
        if (terrain == null)
        {
            Debug.LogError("CrashSiteBuilder: на сцені немає Terrain.");
            return;
        }

        Clear();

        Vector3 center = transform.position;
        if (flattenTerrain)
            ProcBuild.FlattenTerrain(terrain, center, flattenRadius, flattenBlend);

        transform.position = new Vector3(center.x, ProcBuild.GroundHeight(terrain, center), center.z);

        var rng = new System.Random(seed);
        var root = new GameObject(RootName);
        root.transform.SetParent(transform, false);
        ProcBuild.RegisterUndo(root, "Побудувати місце аварії");

        BuildWreck(root.transform, rng);
        BuildPickups(root.transform);
        SpawnEnemies(root.transform, rng);

        ProcBuild.SaveAssets();
        Debug.Log("CrashSiteBuilder: місце аварії побудовано. Не забудь перезапекти NavMesh.");
    }

    [ContextMenu("Очистити")]
    public void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (child.name == RootName)
                ProcBuild.DestroyGenerated(child);
        }
    }

    // ---------- Уламки ----------

    void BuildWreck(Transform root, System.Random rng)
    {
        Color olive = new Color(0.27f, 0.32f, 0.24f);
        Color darkMetal = new Color(0.14f, 0.15f, 0.16f);
        Color burnt = new Color(0.07f, 0.07f, 0.07f);
        Color glass = new Color(0.25f, 0.4f, 0.5f);
        Color orange = new Color(0.8f, 0.4f, 0.1f);

        // Опік на землі
        ProcBuild.Part(root, "BurnMark", PrimitiveType.Cylinder, new Vector3(1f, 0.03f, -1f),
            new Vector3(11f, 0.01f, 9f), burnt, default, false);

        // Фюзеляж (трохи нахилений, наполовину врізався в землю)
        Transform fuselage = ProcBuild.Empty(root, "Fuselage", new Vector3(0f, 0.9f, 0f), new Vector3(6f, 12f, -14f));
        ProcBuild.Part(fuselage, "Body", PrimitiveType.Cube, Vector3.zero, new Vector3(2.6f, 2.3f, 6f), olive);
        ProcBuild.Part(fuselage, "Stripe", PrimitiveType.Cube, new Vector3(0f, -0.25f, 0f), new Vector3(2.64f, 0.22f, 5f), orange, default, false);
        ProcBuild.Part(fuselage, "Cockpit", PrimitiveType.Cube, new Vector3(0f, 0.3f, 3.3f), new Vector3(2.2f, 1.4f, 1.5f), glass);
        ProcBuild.Part(fuselage, "TailStub", PrimitiveType.Cube, new Vector3(0f, 0.15f, -3.4f), new Vector3(1.3f, 1.2f, 1.6f), olive);
        ProcBuild.Part(fuselage, "DoorHole", PrimitiveType.Cube, new Vector3(1.31f, 0.1f, 0.6f), new Vector3(0.05f, 1.3f, 1.4f), darkMetal, default, false);
        ProcBuild.Part(fuselage, "Scorch", PrimitiveType.Cube, new Vector3(0f, 1.16f, -0.5f), new Vector3(1.8f, 0.05f, 2.4f), burnt, default, false);

        // Відламаний хвіст
        Transform tail = ProcBuild.Empty(root, "TailBoom", new Vector3(-5.5f, 0.5f, -7.5f), new Vector3(0f, 32f, 7f));
        ProcBuild.Part(tail, "Boom", PrimitiveType.Cube, Vector3.zero, new Vector3(0.6f, 0.7f, 5.5f), olive);
        ProcBuild.Part(tail, "Fin", PrimitiveType.Cube, new Vector3(0f, 1f, -2.3f), new Vector3(0.12f, 1.8f, 1f), olive, new Vector3(-15f, 0f, 0f));
        ProcBuild.Part(tail, "Stabilizer", PrimitiveType.Cube, new Vector3(0f, 0.3f, -2.6f), new Vector3(1.6f, 0.1f, 0.6f), olive, default, false);

        // Лопаті гвинта
        ProcBuild.Part(root, "RotorBladeA", PrimitiveType.Cube, new Vector3(4.5f, 0.2f, -2f),
            new Vector3(8.5f, 0.08f, 0.5f), darkMetal, new Vector3(0f, 70f, 4f), false);
        ProcBuild.Part(root, "RotorBladeB", PrimitiveType.Cube, new Vector3(-3.5f, 1.2f, 6.5f),
            new Vector3(7f, 0.08f, 0.5f), darkMetal, new Vector3(35f, 20f, 10f), false);

        // Полоз і двигун
        ProcBuild.Part(root, "Skid", PrimitiveType.Cube, new Vector3(3.2f, 0.5f, 3f),
            new Vector3(0.12f, 0.12f, 4.2f), darkMetal, new Vector3(10f, -20f, 40f), false);
        ProcBuild.Part(root, "Engine", PrimitiveType.Cylinder, new Vector3(-3.2f, 0.6f, 4f),
            new Vector3(0.9f, 0.7f, 0.9f), darkMetal, new Vector3(80f, 0f, 20f));

        // Дрібне сміття
        Color[] palette = { olive, darkMetal, burnt, orange };
        for (int i = 0; i < 16; i++)
        {
            float angle = ProcBuild.Range(rng, 0f, Mathf.PI * 2f);
            float distance = ProcBuild.Range(rng, 3f, 10f);

            Vector3 position = new Vector3(Mathf.Cos(angle) * distance, 0.1f, Mathf.Sin(angle) * distance);
            Vector3 scale = new Vector3(ProcBuild.Range(rng, 0.2f, 0.9f), ProcBuild.Range(rng, 0.05f, 0.25f), ProcBuild.Range(rng, 0.2f, 0.8f));
            Vector3 euler = new Vector3(ProcBuild.Range(rng, -20f, 20f), ProcBuild.Range(rng, 0f, 360f), ProcBuild.Range(rng, -20f, 20f));

            ProcBuild.Part(root, "Debris", PrimitiveType.Cube, position, scale,
                palette[rng.Next(palette.Length)], euler, false);
        }
    }

    // ---------- Знахідки ----------

    void BuildPickups(Transform root)
    {
        Color crateColor = new Color(0.32f, 0.27f, 0.18f);

        // Ящики з вантажем
        ProcBuild.Part(root, "Crate", PrimitiveType.Cube, new Vector3(2.4f, 0.35f, 4f), new Vector3(0.9f, 0.7f, 0.9f), crateColor, new Vector3(0f, 20f, 0f));
        ProcBuild.Part(root, "Crate", PrimitiveType.Cube, new Vector3(3.2f, 0.35f, 2.7f), new Vector3(0.9f, 0.7f, 0.9f), crateColor, new Vector3(0f, -15f, 0f));
        ProcBuild.Part(root, "Crate", PrimitiveType.Cube, new Vector3(-3.4f, 0.35f, -0.6f), new Vector3(0.9f, 0.7f, 0.9f), crateColor, new Vector3(0f, 40f, 0f));

        // Пістолет на першому ящику
        if (pistolItem != null)
        {
            GameObject pistol;
            if (pistolPrefab != null)
            {
                pistol = ProcBuild.Spawn(pistolPrefab, root);
                pistol.transform.localPosition = new Vector3(2.4f, 0.72f, 4f);
                pistol.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
                pistol.transform.localScale = Vector3.one * 1.6f;
            }
            else
            {
                pistol = ProcBuild.Part(root, "Pistol", PrimitiveType.Cube, new Vector3(2.4f, 0.76f, 4f),
                    new Vector3(0.1f, 0.12f, 0.3f), new Color(0.1f, 0.1f, 0.1f), new Vector3(0f, 35f, 0f), true, false);
            }

            ProcBuild.MakePickup(pistol, pistolItem, 1, "Підняти пістолет");
        }
        else
        {
            Debug.LogWarning("CrashSiteBuilder: не призначено Pistol Item, пістолета не буде.");
        }

        // Патрони біля кабіни
        if (ammoItem != null)
        {
            for (int i = 0; i < ammoBoxes; i++)
            {
                Vector3 position = new Vector3(1f + i * 0.7f, 0.12f, 5.4f + (i % 2) * 0.5f);
                var box = ProcBuild.Part(root, "AmmoBox", PrimitiveType.Cube, position,
                    new Vector3(0.4f, 0.22f, 0.28f), new Color(0.2f, 0.3f, 0.15f), new Vector3(0f, 15f * i, 0f), true, false);
                ProcBuild.MakePickup(box, ammoItem, ammoPerBox, "Підняти патрони");
            }
        }
        else
        {
            Debug.LogWarning("CrashSiteBuilder: не призначено Ammo Item, патронів не буде.");
        }

        // Аварійна аптечка (необов'язково)
        if (medkitItem != null)
        {
            var kit = ProcBuild.Part(root, "FirstAidKit", PrimitiveType.Cube, new Vector3(-2f, 0.15f, 3.2f),
                new Vector3(0.5f, 0.3f, 0.4f), new Color(0.9f, 0.9f, 0.9f), new Vector3(0f, 30f, 0f), true, false);
            ProcBuild.Part(kit.transform, "CrossA", PrimitiveType.Cube, new Vector3(0f, 0.51f, 0f), new Vector3(0.4f, 0.02f, 0.12f), new Color(0.7f, 0.1f, 0.1f), default, false, false);
            ProcBuild.Part(kit.transform, "CrossB", PrimitiveType.Cube, new Vector3(0f, 0.51f, 0f), new Vector3(0.12f, 0.02f, 0.4f), new Color(0.7f, 0.1f, 0.1f), default, false, false);
            ProcBuild.MakePickup(kit, medkitItem, 1, "Відкрити аварійну аптечку");
        }

        // Записка на другому ящику
        ProcBuild.MakeNote(root, noteId, noteTitle, noteBody, new Vector3(3.2f, 0.72f, 2.7f), new Vector3(0f, 25f, 0f));
    }

    // ---------- Вороги ----------

    void SpawnEnemies(Transform root, System.Random rng)
    {
        if (enemyPrefab == null || enemyCount <= 0) return;

        var container = ProcBuild.Empty(root, "Enemies", Vector3.zero);

        for (int i = 0; i < enemyCount; i++)
        {
            float angle = ((i + 0.5f) / enemyCount) * Mathf.PI * 2f + ProcBuild.Range(rng, -0.4f, 0.4f);
            Vector3 world = transform.position + transform.rotation * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * enemyRadius;
            world.y = ProcBuild.GroundHeight(terrain, world);

            GameObject enemy = ProcBuild.Spawn(enemyPrefab, container);
            enemy.transform.position = world;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, flattenRadius);
    }
}
