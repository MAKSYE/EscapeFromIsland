using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Вішається на Canvas. Показує аркуш із текстом записки. Закривається на E, Enter або Esc.
// Поки записка відкрита, гравець не рухається; гра при цьому триває.
public class NoteUI : MonoBehaviour
{
    public static NoteUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    // Які записки вже прочитано (зберігається разом із грою)
    private static readonly HashSet<string> readNotes = new HashSet<string>();

    public static int ReadCount => readNotes.Count;
    public static bool IsRead(string id) => readNotes.Contains(id);
    public static List<string> GetReadNotes() => new List<string>(readNotes);

    public static void SetReadNotes(List<string> ids)
    {
        readNotes.Clear();
        if (ids == null) return;
        foreach (var id in ids) readNotes.Add(id);
    }

    private GameObject panel;
    private TMP_Text titleText;
    private TMP_Text bodyText;

    private readonly List<Behaviour> disabled = new List<Behaviour>();
    private PlayerStats stats;
    private int openedFrame;

    void Awake()
    {
        Instance = this;
        IsOpen = false;
        readNotes.Clear();   // нова гра: нічого не прочитано
    }

    void Start()
    {
        stats = FindFirstObjectByType<PlayerStats>();
        BuildPanel();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        IsOpen = false;
    }

    void Update()
    {
        if (!IsOpen || Keyboard.current == null) return;
        if (Time.frameCount <= openedFrame) return;   // той самий E, що відкрив записку

        if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
            Close();
    }

    public void Show(Note note, Interactor interactor)
    {
        if (IsOpen || panel == null) return;

        IsOpen = true;
        openedFrame = Time.frameCount;
        readNotes.Add(note.Id);

        titleText.text = note.title;
        bodyText.text = note.body;
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();

        if (interactor.promptText != null)
            interactor.promptText.text = string.Empty;

        // Відбираємо керування, доки записка відкрита
        Transform player = interactor.transform;
        DisableBehaviour<FirstPersonController>(player);
        DisableBehaviour<Interactor>(player);
        DisableBehaviour<PlayerCombat>(player);
        DisableBehaviour<RangedWeapon>(player);
        DisableBehaviour<FlareLauncher>(player);
        DisableBehaviour<Hotbar>(player);
        DisableBehaviour<FootstepSystem>(player);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        panel.SetActive(false);

        foreach (var behaviour in disabled)
        {
            if (behaviour == null) continue;

            // Мертвого гравця не "оживляємо": це робить відродження
            if (behaviour is FirstPersonController && stats != null && stats.IsDead) continue;

            behaviour.enabled = true;
        }
        disabled.Clear();
    }

    void DisableBehaviour<T>(Transform target) where T : Behaviour
    {
        var component = target.GetComponent<T>();
        if (component == null || !component.enabled) return;

        component.enabled = false;
        disabled.Add(component);
    }

    // ---------- Побудова панелі ----------

    void BuildPanel()
    {
        panel = new GameObject("NotePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);
        Stretch(panel.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);

        var dim = panel.GetComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.55f);
        dim.raycastTarget = false;

        // Аркуш паперу
        var paper = new GameObject("Paper", typeof(RectTransform), typeof(Image));
        paper.transform.SetParent(panel.transform, false);

        var paperRect = paper.GetComponent<RectTransform>();
        paperRect.anchorMin = new Vector2(0.5f, 0.5f);
        paperRect.anchorMax = new Vector2(0.5f, 0.5f);
        paperRect.sizeDelta = new Vector2(780f, 580f);
        paperRect.anchoredPosition = Vector2.zero;

        var paperImage = paper.GetComponent<Image>();
        paperImage.color = new Color(0.93f, 0.88f, 0.74f, 1f);
        paperImage.raycastTarget = false;

        Color ink = new Color(0.2f, 0.12f, 0.05f);

        // Заголовок
        titleText = CreateText(paper.transform, "Title", 42f, TextAlignmentOptions.Center, ink, FontStyles.Bold);
        var titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(40f, -110f);
        titleRect.offsetMax = new Vector2(-40f, -30f);

        // Основний текст
        bodyText = CreateText(paper.transform, "Body", 28f, TextAlignmentOptions.TopLeft, ink, FontStyles.Normal);
        bodyText.enableAutoSizing = true;
        bodyText.fontSizeMin = 16f;
        bodyText.fontSizeMax = 28f;
        Stretch(bodyText.rectTransform, new Vector2(40f, 70f), new Vector2(-40f, -120f));

        // Підказка внизу
        var footer = CreateText(paper.transform, "Footer", 20f, TextAlignmentOptions.Center,
            new Color(0.4f, 0.3f, 0.2f), FontStyles.Italic);
        footer.text = "[E] Закрити";
        var footerRect = footer.rectTransform;
        footerRect.anchorMin = new Vector2(0f, 0f);
        footerRect.anchorMax = new Vector2(1f, 0f);
        footerRect.offsetMin = new Vector2(40f, 20f);
        footerRect.offsetMax = new Vector2(-40f, 60f);

        panel.SetActive(false);
    }

    static TMP_Text CreateText(Transform parent, string textName, float size,
        TextAlignmentOptions alignment, Color color, FontStyles style)
    {
        var go = new GameObject(textName, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.fontStyle = style;
        text.raycastTarget = false;
        return text;
    }

    static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
