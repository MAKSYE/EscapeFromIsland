using UnityEngine;

// Генератор руїн метеорологічної станції «Горизонт»: напівзруйнована будівля, метеоприлади,
// склад зі скринею, записки, вибухові бочки, ящики, вороги.
// Використання: порожній об'єкт на рівному місці, додай цей скрипт, заповни поля,
// ПКМ по назві компонента → "Побудувати". Обертай об'єкт, щоб повернути всю станцію.
public class StationRuinsBuilder : MonoBehaviour
{
    [System.Serializable]
    public class NoteSpec
    {
        public string id;
        public string title;
        [TextArea(4, 10)] public string body;
    }

    [System.Serializable]
    public class LootEntry
    {
        public ItemData item;
        public int amount = 1;
    }

    private const string RootName = "StationRuins_Generated";

    [Header("Місце")]
    public Terrain terrain;                  // порожньо = активний Terrain
    public bool flattenTerrain = true;
    public float flattenRadius = 14f;
    public float flattenBlend = 8f;
    public int seed = 21;

    [Header("Розмір будівлі")]
    public float width = 14f;
    public float depth = 10f;
    public float wallHeight = 3.2f;
    public float wallThickness = 0.4f;
    public float doorWidth = 2.4f;

    [Header("Склад (скриня Chest_Station)")]
    public LootEntry[] chestLoot;            // що лежить у скрині на старті

    [Header("Записки (кладуться на столи)")]
    public NoteSpec[] notes = new NoteSpec[]
    {
        new NoteSpec
        {
            id = "note_station_log",
            title = "Журнал станції «Горизонт»",
            body = "День 1. Привезли новий кристал із гори. Він реагує на людей: світить яскравіше, коли хтось поруч.\n\n" +
                   "День 9. Піддослідні тварини стали агресивними. Директор наказує продовжувати.\n\n" +
                   "День 17. Двоє колег не повернулися з нічної зміни. Потім повернулися, але вже не вони.\n\n" +
                   "День 21. Зв'язок обірвано штормом. Іду до берега, до метеоролога Остапа. Хто це знайде: не заходь сюди вночі."
        },
        new NoteSpec
        {
            id = "note_station_memo",
            title = "Службова записка директора",
            body = "Усім співробітникам.\n\n" +
                   "Кристал не виносити з гори й не торкатися без захисту. Склад станції під замком, ключ у мене.\n\n" +
                   "Схему аварійної ракетниці передано метеорологу Остапу. Якщо рейс затримується, подавайте сигнал за схемою: " +
                   "залізо, сірка, кристал. Це наказ."
        }
    };

    [Header("Вибухові бочки й ящики")]
    public int barrels = 4;
    public int crates = 3;

    [Header("Вороги (необов'язково)")]
    public GameObject enemyPrefab;
    public int enemyCount = 3;
    public float enemyRadius = 6f;

    [Header("Табличка")]
    public string signText = "МЕТЕОСТАНЦІЯ\n«ГОРИЗОНТ»";

    // Кольори (небагато відтінків, щоб не створювати десятки матеріалів)
    private readonly Color[] wallShades =
    {
        new Color(0.74f, 0.74f, 0.70f),
        new Color(0.62f, 0.62f, 0.58f),
        new Color(0.50f, 0.50f, 0.47f),
        new Color(0.42f, 0.42f, 0.40f)
    };
    private readonly Color concreteDark = new Color(0.38f, 0.38f, 0.36f);
    private readonly Color floorColor = new Color(0.45f, 0.47f, 0.46f);
    private readonly Color woodColor = new Color(0.30f, 0.22f, 0.14f);
    private readonly Color metalColor = new Color(0.30f, 0.32f, 0.34f);
    private readonly Color rustColor = new Color(0.40f, 0.22f, 0.12f);
    private readonly Color whiteColor = new Color(0.85f, 0.85f, 0.82f);

    [ContextMenu("Побудувати")]
    public void Build()
    {
        terrain = ProcBuild.FindTerrain(terrain);
        if (terrain == null)
        {
            Debug.LogError("StationRuinsBuilder: на сцені немає Terrain.");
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
        ProcBuild.RegisterUndo(root, "Побудувати руїни станції");

        BuildBuilding(root.transform, rng);
        BuildInterior(root.transform);
        BuildOutside(root.transform, rng);
        SpawnEnemies(root.transform, rng);

        try
        {
            BuildSign(root.transform);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("StationRuinsBuilder: табличку не створено (" + e.Message + "). Решта локації готова.");
        }

        ProcBuild.SaveAssets();
        Debug.Log("StationRuinsBuilder: руїни станції побудовано. Не забудь перезапекти NavMesh.");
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

    // ---------- Будівля ----------

    void BuildBuilding(Transform root, System.Random rng)
    {
        // Фундамент і підлога
        ProcBuild.Part(root, "Slab", PrimitiveType.Cube, Vector3.zero,
            new Vector3(width + 1f, 0.3f, depth + 1f), concreteDark);
        ProcBuild.Part(root, "Floor", PrimitiveType.Cube, new Vector3(0f, 0.16f, 0f),
            new Vector3(width, 0.04f, depth), floorColor, default, false);

        // Стіни (з різним ступенем руйнування)
        BuildWall(root, "WallN", new Vector3(0f, 0f, depth / 2f), width, true, 0.30f, 0f, 0f, rng);
        BuildWall(root, "WallS", new Vector3(0f, 0f, -depth / 2f), width, true, 0.35f, doorWidth, 1.5f, rng);
        BuildWall(root, "WallW", new Vector3(-width / 2f, 0f, 0f), depth, false, 0.25f, 0f, 0f, rng);
        BuildWall(root, "WallE", new Vector3(width / 2f, 0f, 0f), depth, false, 0.70f, 0f, 0f, rng);
        BuildWall(root, "Partition", new Vector3(-width * 0.2f, 0f, 0.8f), width * 0.55f, true, 0.40f, 1.8f, 0.2f * width, rng);

        // Залишки даху: плита на західних стінах і плита, що впала на східну
        ProcBuild.Part(root, "RoofWest", PrimitiveType.Cube, new Vector3(-width * 0.25f, wallHeight + 0.3f, -1f),
            new Vector3(4.5f, 0.25f, 3.5f), metalColor, new Vector3(4f, 10f, -5f));
        ProcBuild.Part(root, "RoofFallen", PrimitiveType.Cube, new Vector3(width / 2f - 1.5f, 1.4f, 2f),
            new Vector3(4.5f, 0.25f, 3.2f), metalColor, new Vector3(0f, 0f, -35f));
    }

    void BuildWall(Transform parent, string wallName, Vector3 center, float length, bool alongX,
        float brokenChance, float doorSize, float doorOffset, System.Random rng)
    {
        float end = length / 2f;
        float pos = -length / 2f;

        float doorFrom = doorSize > 0f ? doorOffset - doorSize / 2f : float.MaxValue;
        float doorTo = doorSize > 0f ? doorOffset + doorSize / 2f : float.MaxValue;

        while (pos < end - 0.05f)
        {
            // Проріз для дверей
            if (pos >= doorFrom && pos < doorTo)
            {
                pos = doorTo;
                continue;
            }

            float segment = Mathf.Min(ProcBuild.Range(rng, 1.6f, 3.2f), end - pos);
            if (pos < doorFrom && pos + segment > doorFrom) segment = doorFrom - pos;

            if (segment < 0.3f)
            {
                pos += Mathf.Max(segment, 0.05f);
                continue;
            }

            float mid = pos + segment / 2f;

            bool broken = rng.NextDouble() < brokenChance;
            float h = broken
                ? ProcBuild.Range(rng, 0.5f, wallHeight * 0.55f)
                : wallHeight * ProcBuild.Range(rng, 0.85f, 1f);

            Color color = wallShades[rng.Next(wallShades.Length)];

            Vector3 position = alongX
                ? new Vector3(center.x + mid, 0.15f + h / 2f, center.z)
                : new Vector3(center.x, 0.15f + h / 2f, center.z + mid);
            Vector3 scale = alongX
                ? new Vector3(segment, h, wallThickness)
                : new Vector3(wallThickness, h, segment);

            ProcBuild.Part(parent, wallName, PrimitiveType.Cube, position, scale, color);

            // Уламки біля зруйнованої ділянки
            if (broken)
            {
                for (int i = 0; i < 2; i++)
                {
                    float side = rng.NextDouble() < 0.5 ? -1f : 1f;
                    float offset = side * ProcBuild.Range(rng, 0.5f, 1.2f);
                    Vector3 rubble = alongX
                        ? new Vector3(position.x + ProcBuild.Range(rng, -0.6f, 0.6f), 0.35f, center.z + offset)
                        : new Vector3(center.x + offset, 0.35f, position.z + ProcBuild.Range(rng, -0.6f, 0.6f));

                    float size = ProcBuild.Range(rng, 0.25f, 0.7f);
                    ProcBuild.Part(parent, "Rubble", PrimitiveType.Cube, rubble,
                        new Vector3(size, size * 0.7f, size), concreteDark,
                        new Vector3(ProcBuild.Range(rng, 0f, 40f), ProcBuild.Range(rng, 0f, 360f), ProcBuild.Range(rng, 0f, 40f)),
                        false);
                }
            }

            pos += segment;
        }
    }

    // ---------- Інтер'єр ----------

    void BuildInterior(Transform root)
    {
        // Столи із записками
        Vector3[] tables =
        {
            new Vector3(-width * 0.28f, 0.15f, -depth * 0.18f),
            new Vector3(-width * 0.28f, 0.15f, depth * 0.28f)
        };

        for (int i = 0; i < tables.Length; i++)
        {
            BuildTable(root, tables[i], i * 90f);

            if (notes != null && i < notes.Length && !string.IsNullOrEmpty(notes[i].id))
            {
                ProcBuild.MakeNote(root, notes[i].id, notes[i].title, notes[i].body,
                    tables[i] + Vector3.up * 0.98f, new Vector3(0f, 20f + i * 35f, 0f));
            }
        }

        // Стелаж біля західної стіни
        ProcBuild.Part(root, "Shelf", PrimitiveType.Cube, new Vector3(-width / 2f + 0.65f, 1.1f, depth * 0.2f),
            new Vector3(0.45f, 1.9f, 2.2f), woodColor);

        // Скриня зі складом (назва об'єкта має бути унікальною для збереження)
        Vector3 chestPosition = new Vector3(-width / 2f + 1.2f, 0.5f, -depth / 2f + 1.3f);
        var chestObject = ProcBuild.Part(root, "Chest_Station", PrimitiveType.Cube, chestPosition,
            new Vector3(1.2f, 0.7f, 0.7f), woodColor, new Vector3(0f, 10f, 0f), true, false);
        ProcBuild.Part(chestObject.transform, "Lid", PrimitiveType.Cube, new Vector3(0f, 0.52f, 0f),
            new Vector3(1.04f, 0.12f, 1.06f), new Color(0.22f, 0.16f, 0.1f), default, false, false);

        var chest = chestObject.AddComponent<StorageChest>();   // Inventory додається автоматично
        chest.chestName = "Склад станції";

        var inventory = chestObject.GetComponent<Inventory>();
        inventory.slotCount = 20;
        inventory.hotbarSize = 0;
        inventory.startingItems = ExpandLoot();
    }

    void BuildTable(Transform root, Vector3 position, float yaw)
    {
        Transform table = ProcBuild.Empty(root, "Table", position, new Vector3(0f, yaw, 0f));
        ProcBuild.Part(table, "Top", PrimitiveType.Cube, new Vector3(0f, 0.9f, 0f), new Vector3(1.8f, 0.08f, 0.85f), woodColor);
        ProcBuild.Part(table, "LegL", PrimitiveType.Cube, new Vector3(-0.8f, 0.45f, 0f), new Vector3(0.08f, 0.88f, 0.75f), woodColor);
        ProcBuild.Part(table, "LegR", PrimitiveType.Cube, new Vector3(0.8f, 0.45f, 0f), new Vector3(0.08f, 0.88f, 0.75f), woodColor);
    }

    ItemData[] ExpandLoot()
    {
        var list = new System.Collections.Generic.List<ItemData>();

        if (chestLoot != null)
        {
            foreach (var entry in chestLoot)
            {
                if (entry.item == null) continue;
                for (int i = 0; i < entry.amount; i++) list.Add(entry.item);
            }
        }

        return list.ToArray();
    }

    // ---------- Територія ----------

    void BuildOutside(Transform root, System.Random rng)
    {
        float x = width / 2f;
        float z = depth / 2f;

        // Метеощогла (стоїть) і друга (впала)
        BuildMast(root, "Mast", new Vector3(x + 3.5f, 0.15f, -z + 1f), new Vector3(0f, 0f, 4f), 8f);
        BuildMast(root, "MastFallen", new Vector3(-x - 1f, 0.45f, z + 3f), new Vector3(0f, 25f, 88f), 7f);

        // Метеобудка
        Transform box = ProcBuild.Empty(root, "WeatherBox", new Vector3(x + 2.2f, 0f, z - 2f));
        foreach (float sx in new[] { -0.3f, 0.3f })
        {
            foreach (float sz in new[] { -0.22f, 0.22f })
                ProcBuild.Part(box, "Leg", PrimitiveType.Cube, new Vector3(sx, 0.45f, sz), new Vector3(0.08f, 0.9f, 0.08f), metalColor);
        }
        ProcBuild.Part(box, "Box", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0f), new Vector3(0.8f, 0.55f, 0.6f), whiteColor);
        for (int i = 0; i < 3; i++)
            ProcBuild.Part(box, "Slat", PrimitiveType.Cube, new Vector3(0f, 1.0f + i * 0.12f, -0.31f), new Vector3(0.82f, 0.03f, 0.02f), metalColor, default, false);

        // Сонячна панель
        Transform solar = ProcBuild.Empty(root, "SolarPanel", new Vector3(x + 4.5f, 0f, 0.5f));
        ProcBuild.Part(solar, "Leg", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(0.1f, 0.9f, 0.1f), metalColor);
        ProcBuild.Part(solar, "Panel", PrimitiveType.Cube, new Vector3(0f, 0.95f, 0f), new Vector3(2.2f, 0.06f, 1.2f),
            new Color(0.1f, 0.15f, 0.3f), new Vector3(-30f, 15f, 0f));

        // Супутникова антена
        Transform dish = ProcBuild.Empty(root, "Dish", new Vector3(-x - 3f, 0f, -z + 2f));
        ProcBuild.Part(dish, "Pole", PrimitiveType.Cylinder, new Vector3(0f, 0.8f, 0f), new Vector3(0.15f, 0.8f, 0.15f), metalColor);
        ProcBuild.Part(dish, "Plate", PrimitiveType.Cylinder, new Vector3(0f, 1.8f, 0f), new Vector3(2.4f, 0.08f, 2.4f), whiteColor, new Vector3(-55f, 30f, 0f));

        // Водяний бак
        ProcBuild.Part(root, "WaterTank", PrimitiveType.Cylinder, new Vector3(-x - 3f, 1.45f, z - 1f),
            new Vector3(2.4f, 1.3f, 2.4f), rustColor);

        // Уламки перед обваленою східною стіною
        for (int i = 0; i < 14; i++)
        {
            float size = ProcBuild.Range(rng, 0.3f, 0.9f);
            Vector3 position = new Vector3(x + ProcBuild.Range(rng, 0.8f, 3f), 0.3f, ProcBuild.Range(rng, -3.5f, 3.5f));
            ProcBuild.Part(root, "Rubble", PrimitiveType.Cube, position, new Vector3(size, size * 0.7f, size),
                wallShades[rng.Next(wallShades.Length)],
                new Vector3(ProcBuild.Range(rng, 0f, 40f), ProcBuild.Range(rng, 0f, 360f), ProcBuild.Range(rng, 0f, 40f)), false);
        }

        // Вибухові бочки
        for (int i = 0; i < barrels; i++)
        {
            Vector3 position = new Vector3(x + 2f + (i % 2) * 0.9f, 0.7f, -z + 3f + (i / 2) * 1.0f);
            var barrel = ProcBuild.Part(root, "Barrel", PrimitiveType.Cylinder, position,
                new Vector3(0.8f, 0.55f, 0.8f), new Color(0.6f, 0.1f, 0.08f), default, true, false);

            var body = barrel.AddComponent<Rigidbody>();
            body.mass = 20f;

            var destructible = barrel.AddComponent<Destructible>();
            destructible.explosive = true;
            destructible.maxHealth = 20f;
        }

        // Ящики перед входом
        for (int i = 0; i < crates; i++)
        {
            Vector3 position = new Vector3(1.5f + i * 1.0f, 0.5f, -z - 1.6f + (i % 2) * 0.5f);
            var crate = ProcBuild.Part(root, "Crate", PrimitiveType.Cube, position,
                new Vector3(0.9f, 0.9f, 0.9f), woodColor, new Vector3(0f, ProcBuild.Range(rng, 0f, 60f), 0f), true, false);

            var body = crate.AddComponent<Rigidbody>();
            body.mass = 5f;

            var destructible = crate.AddComponent<Destructible>();
            destructible.maxHealth = 30f;
        }
    }

    void BuildMast(Transform root, string mastName, Vector3 position, Vector3 euler, float height)
    {
        Transform mast = ProcBuild.Empty(root, mastName, position, euler);

        ProcBuild.Part(mast, "Pole", PrimitiveType.Cylinder, new Vector3(0f, height / 2f, 0f),
            new Vector3(0.22f, height / 2f, 0.22f), metalColor);
        ProcBuild.Part(mast, "Arm", PrimitiveType.Cube, new Vector3(0f, height - 0.4f, 0f),
            new Vector3(2.2f, 0.07f, 0.07f), metalColor, default, false);
        ProcBuild.Part(mast, "CupL", PrimitiveType.Sphere, new Vector3(-1.1f, height - 0.4f, 0f),
            Vector3.one * 0.28f, new Color(0.7f, 0.1f, 0.08f), default, false);
        ProcBuild.Part(mast, "CupR", PrimitiveType.Sphere, new Vector3(1.1f, height - 0.4f, 0f),
            Vector3.one * 0.28f, whiteColor, default, false);
        ProcBuild.Part(mast, "Vane", PrimitiveType.Cube, new Vector3(0f, height + 0.1f, -0.5f),
            new Vector3(0.04f, 0.25f, 0.9f), rustColor, default, false);
    }

    // ---------- Табличка ----------

    void BuildSign(Transform root)
    {
        Vector3 position = new Vector3(-width * 0.05f, 0f, -depth / 2f - 3.5f);

        Transform sign = ProcBuild.Empty(root, "Sign", position, new Vector3(0f, 0f, 0f));
        ProcBuild.Part(sign, "PostL", PrimitiveType.Cube, new Vector3(-1.4f, 0.8f, 0f), new Vector3(0.12f, 1.6f, 0.12f), woodColor);
        ProcBuild.Part(sign, "PostR", PrimitiveType.Cube, new Vector3(1.4f, 0.8f, 0f), new Vector3(0.12f, 1.6f, 0.12f), woodColor);
        ProcBuild.Part(sign, "Board", PrimitiveType.Cube, new Vector3(0f, 1.3f, 0f), new Vector3(3.2f, 0.9f, 0.1f), new Color(0.15f, 0.2f, 0.22f), default, false);

        var textObject = new GameObject("SignText");
        textObject.transform.SetParent(sign, false);
        textObject.transform.localPosition = new Vector3(0f, 1.3f, -0.07f);

        var text = textObject.AddComponent<TMPro.TextMeshPro>();
        text.text = signText;
        text.fontSize = 3f;
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.color = Color.white;
        text.rectTransform.sizeDelta = new Vector2(3f, 0.8f);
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
        Gizmos.color = new Color(0.4f, 0.8f, 1f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.up * 1.5f, new Vector3(width + 8f, 3f, depth + 8f));
    }
}
