using UnityEngine;

// Добуваємий ресурс: дерево, камінь, залізна руда, кущ з ягодами тощо.
// Кожне натискання E = один "удар". Предмет іде в інвентар гравця.
// Якщо вказано Required Tool, потрібно тримати відповідний інструмент у руці.
public class ResourceNode : MonoBehaviour, IInteractable
{
    [Header("Ресурс")]
    public ItemData item;            // який предмет видає (Wood, Stone...)
    public int amountPerHit = 2;
    public int hitsToDeplete = 5;

    [Header("Вимоги")]
    public ToolType requiredTool = ToolType.None;

    [Header("Текст підказки")]
    public string promptText = "Рубати";

    private int hitsLeft;

    void Awake()
    {
        hitsLeft = hitsToDeplete;
    }

    public string GetPrompt(Interactor interactor)
    {
        if (!ToolMatches(GetHeldItem(interactor)))
            return $"Потрібен інструмент: {ToolName(requiredTool)}";

        return $"{promptText} ({hitsLeft})";
    }

    public void Interact(Interactor interactor)
    {
        if (hitsLeft <= 0 || item == null) return;

        if (interactor.Inventory == null)
        {
            Debug.LogWarning("На Player немає компонента Inventory!");
            return;
        }

        ItemData held = GetHeldItem(interactor);
        if (!ToolMatches(held)) return;   // підказка вже каже, що потрібно

        // Кращий інструмент дає більше ресурсів за удар
        int power = requiredTool == ToolType.None ? 1 : Mathf.Max(1, held.toolPower);
        int amount = amountPerHit * power;

        int leftover = interactor.Inventory.Add(item, amount);

        // Нічого не влізло: удар не рахуємо
        if (leftover >= amount)
        {
            Debug.Log("Інвентар повний!");
            return;
        }

        if (requiredTool != ToolType.None && interactor.Hotbar != null)
            interactor.Hotbar.Swing();

        hitsLeft--;
        PlayHarvestSound(hitsLeft <= 0);

        if (hitsLeft <= 0)
            Destroy(gameObject);
    }

    // Звук залежить від потрібного інструмента: сокира = дерево, кайло = камінь, без інструмента = підбір
    void PlayHarvestSound(bool lastHit)
    {
        switch (requiredTool)
        {
            case ToolType.Axe:
                AudioManager.Play(lastHit ? Sfx.TreeFell : Sfx.TreeHit, transform.position);
                break;
            case ToolType.Pickaxe:
                AudioManager.Play(Sfx.StoneHit, transform.position);
                break;
            default:
                AudioManager.Play(Sfx.Pickup);
                break;
        }
    }

    static ItemData GetHeldItem(Interactor interactor)
    {
        return interactor.Hotbar != null ? interactor.Hotbar.SelectedItem : null;
    }

    bool ToolMatches(ItemData held)
    {
        return requiredTool == ToolType.None || (held != null && held.toolType == requiredTool);
    }

    static string ToolName(ToolType type)
    {
        switch (type)
        {
            case ToolType.Axe: return "сокира";
            case ToolType.Pickaxe: return "кайло";
            default: return "-";
        }
    }
}
