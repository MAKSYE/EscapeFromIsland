using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вішається на Canvas. Сам створює дві смужки (здоров'я і голод) внизу ліворуч.
public class StatsHUD : MonoBehaviour
{
    [Header("Посилання")]
    public PlayerStats stats;

    [Header("Вигляд")]
    public Vector2 barSize = new Vector2(260f, 24f);
    public Vector2 margin = new Vector2(30f, 30f);
    public float spacing = 10f;

    private RectTransform healthFill;
    private RectTransform hungerFill;
    private TMP_Text healthText;
    private TMP_Text hungerText;

    void Start()
    {
        hungerFill = CreateBar("HungerBar", 0, new Color(0.9f, 0.6f, 0.15f), out hungerText);
        healthFill = CreateBar("HealthBar", 1, new Color(0.8f, 0.15f, 0.15f), out healthText);

        stats.OnChanged += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (stats != null) stats.OnChanged -= Refresh;
    }

    void Refresh()
    {
        SetFill(healthFill, stats.Health / stats.maxHealth);
        SetFill(hungerFill, stats.Hunger / stats.maxHunger);

        healthText.text = $"HP {Mathf.CeilToInt(stats.Health)}";
        hungerText.text = $"Голод {Mathf.CeilToInt(stats.Hunger)}";
    }

    static void SetFill(RectTransform fill, float t)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
    }

    RectTransform CreateBar(string name, int row, Color color, out TMP_Text label)
    {
        // Фон смужки
        var bg = new GameObject(name, typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(transform, false);
        var bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.zero;
        bgRect.pivot = Vector2.zero;
        bgRect.sizeDelta = barSize;
        bgRect.anchoredPosition = new Vector2(margin.x, margin.y + row * (barSize.y + spacing));
        var bgImage = bg.GetComponent<Image>();
        bgImage.color = new Color(0f, 0f, 0f, 0.5f);
        bgImage.raycastTarget = false;

        // Заповнення (його ширина міняється через anchorMax.x)
        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bg.transform, false);
        var fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        var fillImage = fill.GetComponent<Image>();
        fillImage.color = color;
        fillImage.raycastTarget = false;

        // Підпис
        var textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(bg.transform, false);
        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.fontSize = 16f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;

        label = text;
        return fillRect;
    }
}
