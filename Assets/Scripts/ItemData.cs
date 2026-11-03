using UnityEngine;

public enum ItemType
{
    Resource,
    Tool,
    Weapon,
    Consumable,
    Building
}

// Опис предмета. Це не об'єкт на сцені, а файл-"довідник" у папці Assets.
// Створюється через: ПКМ → Create → MiniRust → Item
[CreateAssetMenu(fileName = "NewItem", menuName = "MiniRust/Item")]
public class ItemData : ScriptableObject
{
    public string displayName = "Новий предмет";
    public Sprite icon;
    public ItemType type = ItemType.Resource;
    public int maxStack = 100;

    [TextArea] public string description;
}
