using UnityEngine;

public enum ItemType
{
    Resource,
    Tool,
    Weapon,
    Consumable,
    Building
}

public enum ToolType
{
    None,
    Axe,
    Pickaxe,
    FlareGun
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

    [Header("Використання (для типу Consumable)")]
    public float healAmount;       // скільки HP відновлює
    public float hungerRestore;    // скільки голоду відновлює

    [Header("Інструмент / предмет у руці (для типу Tool)")]
    public ToolType toolType = ToolType.None;
    public int toolPower = 1;          // множник видобутку (кращий інструмент = більше ресурсів)
    public GameObject heldPrefab;      // модель, що з'являється в руці

    [Header("Хват у руці персонажа (відносно кисті)")]
    // Не вводь вручну: підбери в Play і збережи через Hotbar → ⋮ → "Зберегти хват у предмет"
    public Vector3 gripPosition;
    public Vector3 gripRotation;
    public Vector3 gripScale = Vector3.one;

    [Header("Бій (ЛКМ). Шкода 0 = предметом не вдарити")]
    public float damage = 0f;
    public float attackRange = 2.5f;
    public float attackCooldown = 0.6f;    // для дальньої зброї: пауза між пострілами

    [Header("Дальня зброя (пістолет). Damage має бути більше 0")]
    public bool isRanged = false;
    public ItemData ammoItem;              // який предмет іде як патрони
    public int magazineSize = 12;
    public float reloadTime = 1.6f;
    public float spread = 0.6f;            // розкид у градусах
    public float recoilKick = 8f;          // кут віддачі в руці
}
