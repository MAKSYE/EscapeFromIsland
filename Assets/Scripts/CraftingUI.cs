using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вішається на Canvas. Список рецептів поруч з інвентарем.
// Панель з'являється разом з вікном інвентарю (Tab).
// Рядки рецептів створюються кодом, префаби не потрібні.
public class CraftingUI : MonoBehaviour
{
    [Header("Посилання")]
    public Inventory inventory;
    public GameObject panel;                 // панель із Vertical Layout Group
    public CraftingRecipe[] recipes;

    [Header("Вигляд")]
    public float rowHeight = 70f;

    private class RowView
    {
        public CraftingRecipe recipe;
        public Image background;
        public TMP_Text text;
    }

    private readonly List<RowView> rows = new List<RowView>();

    private static readonly Color canCraftColor = new Color(0.2f, 0.5f, 0.2f, 0.85f);
    private static readonly Color cannotCraftColor = new Color(0.15f, 0.15f, 0.15f, 0.85f);

    void Start()
    {
        BuildRows();

        inventory.OnChanged += Refresh;
        InventoryUI.OnToggled += OnInventoryToggled;

        panel.SetActive(InventoryUI.IsOpen);
        Refresh();
    }

    void OnDestroy()
    {
        if (inventory != null) inventory.OnChanged -= Refresh;
        InventoryUI.OnToggled -= OnInventoryToggled;
    }

    void OnInventoryToggled(bool open)
    {
        panel.SetActive(open);
        if (open) Refresh();
    }

    void BuildRows()
    {
        foreach (var recipe in recipes)
        {
            if (recipe == null || recipe.result == null) continue;

            var go = new GameObject("Recipe_" + recipe.name,
                typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(panel.transform, false);
            go.GetComponent<LayoutElement>().preferredHeight = rowHeight;

            var captured = recipe;
            go.GetComponent<Button>().onClick.AddListener(() => captured.TryCraft(inventory));

            // Текст рядка
            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);

            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.fontSize = 18f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 10f;
            text.fontSizeMax = 18f;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.color = Color.white;
            text.richText = true;
            text.raycastTarget = false;

            rows.Add(new RowView
            {
                recipe = recipe,
                background = go.GetComponent<Image>(),
                text = text
            });
        }
    }

    void Refresh()
    {
        foreach (var row in rows)
        {
            row.background.color = row.recipe.CanCraft(inventory) ? canCraftColor : cannotCraftColor;
            row.text.text = BuildText(row.recipe);
        }
    }

    string BuildText(CraftingRecipe recipe)
    {
        var sb = new StringBuilder();

        string title = recipe.result.displayName;
        if (recipe.resultAmount > 1) title += " x" + recipe.resultAmount;
        sb.Append("<b>").Append(title).Append("</b>\n");

        foreach (var ing in recipe.ingredients)
        {
            if (ing.item == null) continue;

            int have = inventory.GetCount(ing.item);
            string color = have >= ing.amount ? "#9BE59B" : "#FF8A8A";   // зелений / червоний
            sb.Append("<color=").Append(color).Append(">")
              .Append(ing.item.displayName).Append(" ").Append(have).Append("/").Append(ing.amount)
              .Append("</color>   ");
        }

        return sb.ToString();
    }
}
