using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Вішається на Canvas (він має бути активним завжди).
// Сама панель інвентарю показується/ховається на Tab або I.
// Слоти створюються кодом, префаби не потрібні.
public class InventoryUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    // Спрацьовує, коли вікно інвентарю відкривається чи закривається (його слухає крафт)
    public static event System.Action<bool> OnToggled;

    [Header("Посилання")]
    public Inventory inventory;
    public GameObject panel;   // панель із Grid Layout Group

    private class SlotView
    {
        public Image icon;
        public TMP_Text nameText;
        public TMP_Text amountText;
    }

    private readonly List<SlotView> views = new List<SlotView>();

    void Start()
    {
        BuildSlots();
        inventory.OnChanged += Refresh;
        Refresh();
        SetOpen(false);
    }

    void OnDestroy()
    {
        if (inventory != null) inventory.OnChanged -= Refresh;
        IsOpen = false;
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // Інвентар відкривається лише під час гри, не в меню чи паузі
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;
        if (NoteUI.IsOpen) return;   // поки відкрита записка, інвентар не відкривається

        if (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.iKey.wasPressedThisFrame)
            SetOpen(!IsOpen);
    }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        panel.SetActive(open);

        // Поки курсор вільний, рух і камера гравця вимкнені
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;

        if (open) Refresh();

        OnToggled?.Invoke(open);
    }

    // Клік по слоту: якщо відкрита скриня, предмет іде в неї, інакше використовується
    void OnSlotClicked(int index)
    {
        if (ChestUI.IsOpen && ChestUI.Instance != null)
            ChestUI.Instance.PutIntoChest(index);
        else
            inventory.UseSlot(index);
    }

    void BuildSlots()
    {
        for (int i = 0; i < inventory.slots.Count; i++)
        {
            int index = i;

            var go = new GameObject("Slot", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(panel.transform, false);
            go.GetComponent<Image>().color = new Color(1f, 1f, 1f, i < inventory.hotbarSize ? 0.3f : 0.15f);

            // Клік по слоту = використати предмет
            var button = go.AddComponent<Button>();
            button.onClick.AddListener(() => OnSlotClicked(index));

            var view = new SlotView
            {
                icon = CreateIcon(go.transform),
                nameText = CreateText(go.transform, "Name", 14f, TextAlignmentOptions.Center),
                amountText = CreateText(go.transform, "Amount", 18f, TextAlignmentOptions.BottomRight)
            };
            views.Add(view);
        }
    }

    void Refresh()
    {
        for (int i = 0; i < views.Count && i < inventory.slots.Count; i++)
        {
            var slot = inventory.slots[i];
            var view = views[i];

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

            // Поки немає іконок, показуємо назву предмета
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
