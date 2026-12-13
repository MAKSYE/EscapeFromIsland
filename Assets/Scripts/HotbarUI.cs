using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вішається на Canvas. Сам малює хотбар унизу екрана по центру.
public class HotbarUI : MonoBehaviour
{
    [Header("Посилання")]
    public Hotbar hotbar;

    [Header("Вигляд")]
    public float slotSize = 70f;
    public float spacing = 8f;
    public float bottomMargin = 30f;

    private class SlotView
    {
        public Image background;
        public Image icon;
        public TMP_Text nameText;
        public TMP_Text amountText;
    }

    private readonly List<SlotView> views = new List<SlotView>();
    private Inventory inventory;

    private static readonly Color normalColor = new Color(0f, 0f, 0f, 0.5f);
    private static readonly Color selectedColor = new Color(0.95f, 0.75f, 0.2f, 0.7f);

    void Start()
    {
        inventory = hotbar.GetComponent<Inventory>();

        BuildSlots();

        inventory.OnChanged += Refresh;
        hotbar.OnSelectionChanged += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (inventory != null) inventory.OnChanged -= Refresh;
        if (hotbar != null) hotbar.OnSelectionChanged -= Refresh;
    }

    void BuildSlots()
    {
        int count = inventory.hotbarSize;
        float totalWidth = count * slotSize + (count - 1) * spacing;

        var container = new GameObject("Hotbar", typeof(RectTransform));
        container.transform.SetParent(transform, false);
        var containerRect = container.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.5f, 0f);
        containerRect.anchorMax = new Vector2(0.5f, 0f);
        containerRect.pivot = new Vector2(0.5f, 0f);
        containerRect.sizeDelta = new Vector2(totalWidth, slotSize);
        containerRect.anchoredPosition = new Vector2(0f, bottomMargin);

        for (int i = 0; i < count; i++)
        {
            var go = new GameObject($"HotbarSlot_{i}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(container.transform, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.sizeDelta = new Vector2(slotSize, slotSize);
            rect.anchoredPosition = new Vector2(i * (slotSize + spacing), 0f);

            var background = go.GetComponent<Image>();
            background.raycastTarget = false;

            var view = new SlotView
            {
                background = background,
                icon = CreateIcon(go.transform),
                nameText = CreateText(go.transform, "Name", 14f, TextAlignmentOptions.Center),
                amountText = CreateText(go.transform, "Amount", 18f, TextAlignmentOptions.BottomRight)
            };
            views.Add(view);

            // Номер клавіші в кутку
            CreateText(go.transform, "Key", 14f, TextAlignmentOptions.TopLeft).text = (i + 1).ToString();
        }
    }

    void Refresh()
    {
        for (int i = 0; i < views.Count && i < inventory.slots.Count; i++)
        {
            var slot = inventory.slots[i];
            var view = views[i];

            view.background.color = i == hotbar.SelectedIndex ? selectedColor : normalColor;

            if (slot.IsEmpty)
            {
                view.icon.enabled = false;
                view.nameText.text = string.Empty;
                view.amountText.text = string.Empty;
                continue;
            }

            bool hasIcon = slot.item.icon != null;
            view.icon.enabled = hasIcon;
            view.icon.sprite = slot.item.icon;

            view.nameText.text = hasIcon ? string.Empty : slot.item.displayName;
            view.amountText.text = slot.amount > 1 ? slot.amount.ToString() : string.Empty;
        }
    }

    static Image CreateIcon(Transform parent)
    {
        var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), 8f);

        var img = go.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.enabled = false;
        return img;
    }

    static TMP_Text CreateText(Transform parent, string name, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), 4f);

        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.enableAutoSizing = true;
        text.fontSizeMin = 8f;
        text.fontSizeMax = size;
        text.alignment = align;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }

    static void Stretch(RectTransform rt, float margin)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margin, margin);
        rt.offsetMax = new Vector2(-margin, -margin);
    }
}
