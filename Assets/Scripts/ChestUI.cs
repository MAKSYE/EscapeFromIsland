using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вішається на Canvas. Вікно скрині відкривається разом з інвентарем гравця.
// Клік по предмету в скрині = забрати собі. Клік по предмету в інвентарі (поки скриня відкрита) = покласти в скриню.
public class ChestUI : MonoBehaviour
{
    public static ChestUI Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    [Header("Посилання")]
    public GameObject panel;   // копія InventoryPanel (з Grid Layout Group)

    private class SlotView
    {
        public Image icon;
        public TMP_Text nameText;
        public TMP_Text amountText;
    }

    private readonly List<SlotView> views = new List<SlotView>();

    private InventoryUI inventoryUI;
    private Inventory playerInventory;
    private Inventory chestInventory;

    void Awake()
    {
        Instance = this;
        IsOpen = false;
    }

    void Start()
    {
        inventoryUI = FindFirstObjectByType<InventoryUI>();
        if (inventoryUI == null)
        {
            Debug.LogError("ChestUI: на сцені немає Inventory UI!");
            enabled = false;
            return;
        }

        playerInventory = inventoryUI.inventory;
        InventoryUI.OnToggled += OnInventoryToggled;

        panel.SetActive(false);
    }

    void OnDestroy()
    {
        InventoryUI.OnToggled -= OnInventoryToggled;
        if (chestInventory != null) chestInventory.OnChanged -= Refresh;
        if (Instance == this) Instance = null;
        IsOpen = false;
    }

    public void Open(StorageChest chest)
    {
        if (chest == null || chest.Inventory == null || inventoryUI == null) return;

        if (chestInventory != null) chestInventory.OnChanged -= Refresh;

        chestInventory = chest.Inventory;
        chestInventory.OnChanged += Refresh;

        BuildSlots();
        IsOpen = true;
        panel.SetActive(true);
        Refresh();

        // Скриня відкривається разом з вікном інвентарю (там з'являється курсор)
        if (!InventoryUI.IsOpen) inventoryUI.SetOpen(true);
    }

    void Close()
    {
        if (chestInventory != null) chestInventory.OnChanged -= Refresh;
        chestInventory = null;

        IsOpen = false;
        panel.SetActive(false);
    }

    // Коли інвентар закривається (Tab), скриня теж закривається
    void OnInventoryToggled(bool open)
    {
        if (!open) Close();
    }

    // Викликається з InventoryUI: гравець клікнув по своєму слоту, поки скриня відкрита
    public void PutIntoChest(int playerSlotIndex)
    {
        if (chestInventory == null) return;
        playerInventory.MoveSlotTo(playerSlotIndex, chestInventory);
    }

    void TakeFromChest(int chestSlotIndex)
    {
        if (chestInventory == null) return;
        chestInventory.MoveSlotTo(chestSlotIndex, playerInventory);
    }

    void BuildSlots()
    {
        foreach (Transform child in panel.transform)
            Destroy(child.gameObject);
        views.Clear();

        for (int i = 0; i < chestInventory.slots.Count; i++)
        {
            int index = i;

            var go = new GameObject("ChestSlot", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(panel.transform, false);
            go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);

            var button = go.AddComponent<Button>();
            button.onClick.AddListener(() => TakeFromChest(index));

            views.Add(new SlotView
            {
                icon = CreateIcon(go.transform),
                nameText = CreateText(go.transform, "Name", 14f, TextAlignmentOptions.Center),
                amountText = CreateText(go.transform, "Amount", 18f, TextAlignmentOptions.BottomRight)
            });
        }
    }

    void Refresh()
    {
        if (chestInventory == null) return;

        for (int i = 0; i < views.Count && i < chestInventory.slots.Count; i++)
        {
            var slot = chestInventory.slots[i];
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
