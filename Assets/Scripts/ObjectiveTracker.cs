using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Вішається на Canvas. Панель цілей угорі праворуч: показує поточний крок сюжету.
// Цілі виконуються по черзі та самі перемикаються, коли гравець щось здобуде чи зробить.
// Кнопка J ховає й показує панель.
public class ObjectiveTracker : MonoBehaviour
{
    public static ObjectiveTracker Instance { get; private set; }

    [Header("Предмети сюжету (перетягни з Assets/Resources/Items)")]
    public ItemData axe;
    public ItemData pickaxe;
    public ItemData ironOre;
    public ItemData sulfurOre;
    public ItemData redCrystal;
    public ItemData flareGun;

    [Header("Скільки потрібно для ракетниці")]
    public int ironNeeded = 5;
    public int sulfurNeeded = 3;
    public int crystalNeeded = 1;

    // Для збереження гри
    public int CurrentIndex => index;

    private class Objective
    {
        public string text;
        public Func<bool> done;
        public Func<int> current;   // необов'язково: поточна кількість (для "3/5")
        public int target;
    }

    private readonly List<Objective> objectives = new List<Objective>();
    private int index;

    // Скільки предметів гравець мав максимум. Так прогрес не втрачається, якщо речі лежать у скрині.
    private readonly Dictionary<ItemData, int> seen = new Dictionary<ItemData, int>();
    private readonly List<ItemData> tracked = new List<ItemData>();

    private Inventory inventory;
    private HelicopterRescue helicopter;
    private int totalNotes;

    private GameObject root;
    private TMP_Text text;
    private bool visible = true;

    private int lastIndex = -1;
    private int lastProgress = -1;
    private int lastNotes = -1;

    void Awake()
    {
        Instance = this;
        BuildObjectives();
    }

    void Start()
    {
        var stats = FindFirstObjectByType<PlayerStats>();
        if (stats != null) inventory = stats.GetComponent<Inventory>();

        helicopter = FindFirstObjectByType<HelicopterRescue>();
        totalNotes = FindObjectsByType<Note>(FindObjectsSortMode.None).Length;

        // Які предмети відстежуємо
        AddTracked(axe, "axe");
        AddTracked(pickaxe, "pickaxe");
        AddTracked(ironOre, "ironOre");
        AddTracked(sulfurOre, "sulfurOre");
        AddTracked(redCrystal, "redCrystal");
        AddTracked(flareGun, "flareGun");

        if (inventory != null)
        {
            inventory.OnChanged += UpdateSeen;
            UpdateSeen();
        }

        BuildPanel();
    }

    void OnDestroy()
    {
        if (inventory != null) inventory.OnChanged -= UpdateSeen;
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        AdvanceObjectives();

        bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;

        if (playing && Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame)
            visible = !visible;

        bool show = visible && playing
                    && index < objectives.Count
                    && !HelicopterRescue.IsEvacuating
                    && !NoteUI.IsOpen;

        if (root.activeSelf != show) root.SetActive(show);
        if (!show) return;

        RefreshText();
    }

    // Після смерті предмети зникають, тож лічильники "скільки здобуто" рахуються заново
    public void ResetCounters()
    {
        seen.Clear();
        if (inventory != null) UpdateSeen();
        lastIndex = -1;
    }

    // Завантаження збереження
    public void SetProgress(int newIndex)
    {
        index = Mathf.Clamp(newIndex, 0, objectives.Count);
        lastIndex = -1;
    }

    // ---------- Сюжетні цілі ----------

    void BuildObjectives()
    {
        objectives.Clear();

        objectives.Add(new Objective
        {
            text = "Знайдіть хатинку на острові й прочитайте записку метеоролога",
            done = () => NoteUI.ReadCount >= 1
        });

        objectives.Add(new Objective
        {
            text = "Зберіть гілки й каміння та зробіть сокиру й кайло (Tab: крафт)",
            done = () => IsSkippable(axe) || IsSkippable(pickaxe) || (Seen(axe) >= 1 && Seen(pickaxe) >= 1)
        });

        objectives.Add(ItemGoal("Добудьте залізну руду на скелях узбережжя", ironOre, ironNeeded));
        objectives.Add(ItemGoal("Добудьте сірку біля болота", sulfurOre, sulfurNeeded));
        objectives.Add(ItemGoal("Знайдіть червоний кристал на горі", redCrystal, crystalNeeded));

        objectives.Add(new Objective
        {
            text = "Зробіть сигнальну ракетницю (Tab: крафт)",
            done = () => IsSkippable(flareGun) || Seen(flareGun) >= 1 || HeliPhaseAtLeast(HelicopterRescue.Phase.Arriving)
        });

        objectives.Add(new Objective
        {
            text = "Вийдіть на відкрите місце й подайте сигнал ракетницею",
            done = () => HeliPhaseAtLeast(HelicopterRescue.Phase.Arriving)
        });

        objectives.Add(new Objective
        {
            text = "Чекайте на вертоліт. Тримайтеся подалі від ворогів",
            done = () => HeliPhaseAtLeast(HelicopterRescue.Phase.Waiting)
        });

        objectives.Add(new Objective
        {
            text = "Залізьте по мотузці (E)",
            done = () => HeliPhaseAtLeast(HelicopterRescue.Phase.Boarding)
        });
    }

    Objective ItemGoal(string goalText, ItemData item, int target)
    {
        return new Objective
        {
            text = goalText,
            target = target,
            current = () => Seen(item),
            done = () => item == null || Seen(item) >= target   // немає предмета в налаштуваннях: крок пропускається
        };
    }

    bool IsSkippable(ItemData item)
    {
        return item == null;
    }

    bool HeliPhaseAtLeast(HelicopterRescue.Phase phase)
    {
        return helicopter != null && (int)helicopter.CurrentPhase >= (int)phase;
    }

    void AdvanceObjectives()
    {
        int before = index;

        while (index < objectives.Count && objectives[index].done())
            index++;

        if (index != before && GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
            GameManager.Instance.Message("Ціль виконано");
    }

    // ---------- Відстеження предметів ----------

    void AddTracked(ItemData item, string fieldName)
    {
        if (item == null)
        {
            Debug.LogWarning("ObjectiveTracker: не призначено предмет '" + fieldName + "'. Відповідний крок буде пропущено.");
            return;
        }
        tracked.Add(item);
    }

    int Seen(ItemData item)
    {
        return item != null && seen.TryGetValue(item, out int count) ? count : 0;
    }

    void UpdateSeen()
    {
        foreach (var item in tracked)
            seen[item] = Mathf.Max(Seen(item), inventory.GetCount(item));
    }

    // ---------- Панель ----------

    void RefreshText()
    {
        var objective = objectives[index];
        int progress = objective.current != null ? Mathf.Min(objective.current(), objective.target) : -1;

        if (index == lastIndex && progress == lastProgress && NoteUI.ReadCount == lastNotes) return;
        lastIndex = index;
        lastProgress = progress;
        lastNotes = NoteUI.ReadCount;

        var sb = new StringBuilder();
        sb.Append("<size=18><color=#FFD24D><b>ЦІЛЬ</b></color></size>\n");
        sb.Append(objective.text);

        if (progress >= 0 && objective.target > 1)
            sb.Append("\n<size=22><color=#CCCCCC>").Append(progress).Append("/").Append(objective.target).Append("</color></size>");

        sb.Append("\n<size=17><color=#8F8F8F>Записки ").Append(NoteUI.ReadCount).Append("/").Append(totalNotes)
          .Append("   ·   J: сховати</color></size>");

        text.text = sb.ToString();
    }

    void BuildPanel()
    {
        root = new GameObject("Objectives", typeof(RectTransform), typeof(Image),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        root.transform.SetParent(transform, false);

        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.sizeDelta = new Vector2(480f, 0f);
        rect.anchoredPosition = new Vector2(-30f, -30f);

        var background = root.GetComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.4f);
        background.raycastTarget = false;

        var layout = root.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 10, 10);
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = root.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        var textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(root.transform, false);

        text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = 24f;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = Color.white;
        text.richText = true;
        text.raycastTarget = false;

        root.SetActive(false);
    }
}
