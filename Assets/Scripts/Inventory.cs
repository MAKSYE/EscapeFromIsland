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
// Перші hotbarSize слотів є хотбаром: туди потрапляють інструменти та зброя.
public class Inventory : MonoBehaviour
{
    public int slotCount = 20;
    public int hotbarSize = 5;
    public List<InventorySlot> slots = new List<InventorySlot>();

    [Header("Стартові предмети (тимчасово, поки немає крафту)")]
    public ItemData[] startingItems;

    // UI та інші системи підписуються на цю подію
    public event Action OnChanged;

    private PlayerStats stats;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();

        slotCount = Mathf.Max(slotCount, hotbarSize);
        while (slots.Count < slotCount)
            slots.Add(new InventorySlot());

        if (startingItems != null)
            foreach (var item in startingItems)
                Add(item, 1);
    }

    // Додає предмети. Повертає, скільки НЕ влізло (0 = усе додано).
    // Інструменти й зброя спершу йдуть у хотбар, решта предметів лише в основні слоти.
    public int Add(ItemData item, int amount)
    {
        if (item == null || amount <= 0) return amount;

        int remaining = amount;

        bool preferHotbar = item.type == ItemType.Tool || item.type == ItemType.Weapon;
        if (preferHotbar)
            remaining = AddToRange(item, remaining, 0, hotbarSize);

        remaining = AddToRange(item, remaining, hotbarSize, slots.Count);

        if (remaining != amount) OnChanged?.Invoke();
        return remaining;
    }

    int AddToRange(ItemData item, int amount, int from, int to)
    {
        int remaining = amount;

        // 1. Спочатку докладаємо до наявних стеків
        for (int i = from; i < to && remaining > 0; i++)
        {
            var slot = slots[i];
            if (slot.item != item || slot.amount >= item.maxStack) continue;

            int add = Mathf.Min(item.maxStack - slot.amount, remaining);
            slot.amount += add;
            remaining -= add;
        }

        // 2. Потім заповнюємо порожні слоти
        for (int i = from; i < to && remaining > 0; i++)
        {
            var slot = slots[i];
            if (!slot.IsEmpty) continue;

            int add = Mathf.Min(item.maxStack, remaining);
            slot.item = item;
            slot.amount = add;
            remaining -= add;
        }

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

    // Використати предмет зі слота (їжа, аптечка). Повертає true, якщо використано.
    public bool UseSlot(int index)
    {
        if (index < 0 || index >= slots.Count) return false;

        var slot = slots[index];
        if (slot.IsEmpty || slot.item.type != ItemType.Consumable) return false;
        if (stats == null || stats.IsDead) return false;

        var item = slot.item;

        // Не витрачаємо предмет, якщо від нього не було б користі
        bool needsHeal = item.healAmount > 0f && stats.Health < stats.maxHealth;
        bool needsFood = item.hungerRestore > 0f && stats.Hunger < stats.maxHunger;
        if (!needsHeal && !needsFood) return false;

        stats.Heal(item.healAmount);
        stats.Eat(item.hungerRestore);

        slot.amount--;
        if (slot.amount <= 0) slot.Clear();

        OnChanged?.Invoke();
        return true;
    }

    // Переносить увесь стек зі слота в інший інвентар (гравець ↔ скриня).
    // Повертає true, якщо хоч щось перенесено.
    public bool MoveSlotTo(int index, Inventory target)
    {
        if (target == null || index < 0 || index >= slots.Count) return false;

        var slot = slots[index];
        if (slot.IsEmpty) return false;

        int leftover = target.Add(slot.item, slot.amount);
        if (leftover == slot.amount) return false;   // нічого не влізло

        slot.amount = leftover;
        if (slot.amount <= 0) slot.Clear();

        OnChanged?.Invoke();
        return true;
    }

    // Для завантаження гри: очистити всі слоти
    public void ClearAll()
    {
        foreach (var slot in slots) slot.Clear();
        OnChanged?.Invoke();
    }

    // Для завантаження гри: записати предмет у конкретний слот
    public void SetSlot(int index, ItemData item, int amount)
    {
        if (index < 0 || index >= slots.Count) return;

        slots[index].item = item;
        slots[index].amount = amount;
        OnChanged?.Invoke();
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
