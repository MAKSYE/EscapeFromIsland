using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SlotData
{
    public int index;
    public string itemId;   // назва файлу предмета (ItemData) в Resources/Items
    public int amount;
}

[Serializable]
public class ChestData
{
    public string id;       // назва об'єкта скрині на сцені
    public List<SlotData> slots = new List<SlotData>();
}

[Serializable]
public class SaveData
{
    public int version = 1;

    public Vector3 playerPosition;
    public float playerYaw;
    public float health;
    public float hunger;

    public string respawnBagName;

    public int objectiveIndex;
    public List<string> readNotes = new List<string>();

    public List<SlotData> inventory = new List<SlotData>();
    public List<ChestData> chests = new List<ChestData>();
}

// Збереження й завантаження гри у файл JSON.
// Зберігається: позиція гравця, здоров'я, голод, інвентар, вміст скринь, активний спальний мішок.
// Предмети шукаються за назвою в папці Assets/Resources/Items.
public static class SaveSystem
{
    public static string SavePath => Path.Combine(Application.persistentDataPath, "savegame.json");
    public static bool HasSave => File.Exists(SavePath);

    public static bool Save()
    {
        var stats = UnityEngine.Object.FindFirstObjectByType<PlayerStats>();
        if (stats == null)
        {
            Debug.LogWarning("SaveSystem: на сцені немає гравця (PlayerStats).");
            return false;
        }

        try
        {
            var data = new SaveData
            {
                playerPosition = stats.transform.position,
                playerYaw = stats.transform.eulerAngles.y,
                health = stats.Health,
                hunger = stats.Hunger,
                respawnBagName = SleepingBag.Active != null ? SleepingBag.Active.name : null,
                objectiveIndex = ObjectiveTracker.Instance != null ? ObjectiveTracker.Instance.CurrentIndex : 0,
                readNotes = NoteUI.GetReadNotes()
            };

            CollectSlots(stats.GetComponent<Inventory>(), data.inventory);

            foreach (var chest in UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None))
            {
                var chestData = new ChestData { id = chest.name };
                CollectSlots(chest.Inventory, chestData.slots);
                data.chests.Add(chestData);
            }

            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
            Debug.Log("Гру збережено: " + SavePath);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("SaveSystem: помилка збереження: " + e.Message);
            return false;
        }
    }

    public static bool Load()
    {
        if (!HasSave) return false;

        var stats = UnityEngine.Object.FindFirstObjectByType<PlayerStats>();
        if (stats == null) return false;

        SaveData data;
        try
        {
            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
        }
        catch (Exception e)
        {
            Debug.LogError("SaveSystem: файл збереження пошкоджено: " + e.Message);
            return false;
        }

        if (data == null) return false;

        var items = LoadItemDatabase();

        // Гравець: позиція, здоров'я, голод
        var controller = stats.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        stats.transform.SetPositionAndRotation(data.playerPosition, Quaternion.Euler(0f, data.playerYaw, 0f));
        if (controller != null) controller.enabled = true;

        stats.RestoreState(data.health, data.hunger);

        // Інвентар і скрині
        ApplySlots(stats.GetComponent<Inventory>(), data.inventory, items);

        foreach (var chest in UnityEngine.Object.FindObjectsByType<StorageChest>(FindObjectsSortMode.None))
        {
            var chestData = data.chests.Find(c => c.id == chest.name);
            if (chestData != null)
                ApplySlots(chest.Inventory, chestData.slots, items);
        }

        // Сюжет: прогрес цілей і прочитані записки
        NoteUI.SetReadNotes(data.readNotes);
        if (ObjectiveTracker.Instance != null)
            ObjectiveTracker.Instance.SetProgress(data.objectiveIndex);

        // Точка відродження
        if (!string.IsNullOrEmpty(data.respawnBagName))
        {
            foreach (var bag in UnityEngine.Object.FindObjectsByType<SleepingBag>(FindObjectsSortMode.None))
            {
                if (bag.name == data.respawnBagName)
                {
                    SleepingBag.Active = bag;
                    break;
                }
            }
        }

        return true;
    }

    static void CollectSlots(Inventory inventory, List<SlotData> target)
    {
        if (inventory == null) return;

        for (int i = 0; i < inventory.slots.Count; i++)
        {
            var slot = inventory.slots[i];
            if (slot.IsEmpty) continue;

            target.Add(new SlotData { index = i, itemId = slot.item.name, amount = slot.amount });
        }
    }

    static void ApplySlots(Inventory inventory, List<SlotData> saved, Dictionary<string, ItemData> items)
    {
        if (inventory == null) return;

        inventory.ClearAll();

        foreach (var s in saved)
        {
            if (items.TryGetValue(s.itemId, out ItemData item))
                inventory.SetSlot(s.index, item, s.amount);
            else
                Debug.LogWarning("SaveSystem: не знайдено предмет '" + s.itemId +
                                 "'. Усі предмети мають лежати в Assets/Resources/Items.");
        }
    }

    // Усі предмети гри за назвою файлу
    static Dictionary<string, ItemData> LoadItemDatabase()
    {
        var dict = new Dictionary<string, ItemData>();
        foreach (var item in Resources.LoadAll<ItemData>("Items"))
            dict[item.name] = item;
        return dict;
    }
}
