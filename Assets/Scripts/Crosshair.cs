using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Вішається на Canvas. Малює приціл у центрі екрана (крапка й чотири рисками з темною обводкою).
// Колір залежить від того, на що дивиться гравець:
//   білий = нічого особливого, жовтий = можна взаємодіяти (E), червоний = ворог.
// Ховається в меню, під час інвентарю, смерті та евакуації.
public class Crosshair : MonoBehaviour
{
    [Header("Кольори")]
    public Color normalColor = new Color(1f, 1f, 1f, 0.9f);
    public Color interactColor = new Color(1f, 0.85f, 0.2f, 1f);
    public Color enemyColor = new Color(1f, 0.25f, 0.2f, 1f);

    [Header("Дальність")]
    public float enemyRange = 30f;     // з якої відстані приціл червоніє на ворогові

    [Header("Вигляд (у пікселях)")]
    public float gap = 9f;             // відстань рисок від центру
    public float lineLength = 7f;
    public float thickness = 2f;
    public float dotSize = 3f;

    private GameObject root;
    private readonly List<Image> marks = new List<Image>();
    private readonly RaycastHit[] buffer = new RaycastHit[16];

    private PlayerStats stats;
    private Transform player;
    private Interactor interactor;
    private Transform cam;
    private Color currentColor;

    void Start()
    {
        stats = FindFirstObjectByType<PlayerStats>();
        if (stats == null)
        {
            Debug.LogWarning("Crosshair: на сцені немає гравця (PlayerStats).");
            enabled = false;
            return;
        }

        player = stats.transform;
        interactor = stats.GetComponent<Interactor>();

        BuildCrosshair();
    }

    void Update()
    {
        bool show = ShouldShow();
        if (root.activeSelf != show) root.SetActive(show);
        if (!show) return;

        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam == null) return;

        SetColor(GetTargetColor());
    }

    bool ShouldShow()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return false;
        if (Cursor.lockState != CursorLockMode.Locked) return false;   // меню чи інвентар
        if (HelicopterRescue.IsEvacuating) return false;
        if (stats.IsDead) return false;
        return true;
    }

    Color GetTargetColor()
    {
        float interactRange = interactor != null ? interactor.interactRange : 3f;
        float range = Mathf.Max(interactRange, enemyRange);

        if (!TryRaycast(range, out RaycastHit hit)) return normalColor;

        var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
        if (enemy != null && !enemy.IsDead) return enemyColor;

        if (hit.distance <= interactRange && hit.collider.GetComponentInParent<IInteractable>() != null)
            return interactColor;

        return normalColor;
    }

    // Найближче влучання, що не належить самому гравцеві
    bool TryRaycast(float range, out RaycastHit result)
    {
        int count = Physics.RaycastNonAlloc(cam.position, cam.forward, buffer, range, ~0,
            QueryTriggerInteraction.Ignore);

        float best = float.MaxValue;
        int bestIndex = -1;

        for (int i = 0; i < count; i++)
        {
            if (buffer[i].collider.transform.IsChildOf(player)) continue;

            if (buffer[i].distance < best)
            {
                best = buffer[i].distance;
                bestIndex = i;
            }
        }

        if (bestIndex < 0)
        {
            result = default;
            return false;
        }

        result = buffer[bestIndex];
        return true;
    }

    void SetColor(Color color)
    {
        if (color == currentColor) return;
        currentColor = color;

        foreach (var mark in marks)
            mark.color = color;
    }

    // ---------- Побудова ----------

    void BuildCrosshair()
    {
        root = new GameObject("Crosshair", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        root.transform.SetAsFirstSibling();   // меню й HUD малюються поверх прицілу

        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;

        CreateMark(Vector2.zero, new Vector2(dotSize, dotSize));                  // крапка
        CreateMark(new Vector2(0f, gap), new Vector2(thickness, lineLength));     // верх
        CreateMark(new Vector2(0f, -gap), new Vector2(thickness, lineLength));    // низ
        CreateMark(new Vector2(-gap, 0f), new Vector2(lineLength, thickness));    // ліворуч
        CreateMark(new Vector2(gap, 0f), new Vector2(lineLength, thickness));     // праворуч

        currentColor = normalColor;
    }

    void CreateMark(Vector2 position, Vector2 size)
    {
        // Темна обводка, щоб приціл було видно на світлому тлі
        CreateRect("Outline", position, size + Vector2.one * 2f, new Color(0f, 0f, 0f, 0.6f));
        marks.Add(CreateRect("Mark", position, size, normalColor));
    }

    Image CreateRect(string rectName, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(rectName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(root.transform, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
