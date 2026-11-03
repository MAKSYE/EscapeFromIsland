using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InventorySlot
{
    public ItemData item;
    public int amount;

    public bool IsEmpty => item == null;

    public void Clear()
    {
        item = null;
        amount = 0;
    }
}

// Вішається на Player. Зберігає предмети у слотах зі стеками.
public class Inventory : MonoBehaviour
{
    public int slotCount = 20;
    public List<InventorySlot> slots = new List<InventorySlot>();

    // UI та інші системи підписуються на цю подію
    public event Action OnChanged;

    void Awake()
    {
        while (slots.Count < slotCount)
            slots.Add(new InventorySlot());
    }

    // Додає предмети. Повертає, скільки НЕ влізло (0 = усе додано).
    public int Add(ItemData item, int amount)
    {
        if (item == null || amount <= 0) return amount;

        int remaining = amount;

        // 1. Спочатку докладаємо до наявних стеків
        foreach (var slot in slots)
        {
            if (remaining <= 0) break;
            if (slot.item != item || slot.amount >= item.maxStack) continue;

            int add = Mathf.Min(item.maxStack - slot.amount, remaining);
            slot.amount += add;
            remaining -= add;
        }

        // 2. Потім заповнюємо порожні слоти
        foreach (var slot in slots)
        {
            if (remaining <= 0) break;
            if (!slot.IsEmpty) continue;

            int add = Mathf.Min(item.maxStack, remaining);
            slot.item = item;
            slot.amount = add;
            remaining -= add;
        }

        if (remaining != amount) OnChanged?.Invoke();
        return remaining;
    }

    // Забирає предмети. Або забирає всю кількість, або нічого (повертає false).
    public bool Remove(ItemData item, int amount)
    {
        if (item == null || amount <= 0 || GetCount(item) < amount) return false;

        int remaining = amount;
        for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
        {
            var slot = slots[i];
            if (slot.item != item) continue;

            int take = Mathf.Min(slot.amount, remaining);
            slot.amount -= take;
            remaining -= take;
            if (slot.amount <= 0) slot.Clear();
        }

        OnChanged?.Invoke();
        return true;
    }

    public int GetCount(ItemData item)
    {
        int total = 0;
        foreach (var slot in slots)
            if (slot.item == item) total += slot.amount;
        return total;
    }

    public bool Has(ItemData item, int amount)
    {
        return GetCount(item) >= amount;
    }
}
