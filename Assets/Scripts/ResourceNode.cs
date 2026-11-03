using UnityEngine;

// Добуваємий ресурс: дерево, камінь, залізна руда тощо.
// Кожне натискання E = один "удар". Предмет іде в інвентар гравця.
// Коли удари закінчуються, об'єкт зникає.
public class ResourceNode : MonoBehaviour, IInteractable
{
    [Header("Ресурс")]
    public ItemData item;            // який предмет видає (Wood, Stone...)
    public int amountPerHit = 2;
    public int hitsToDeplete = 5;

    [Header("Текст підказки")]
    public string promptText = "Рубати";

    private int hitsLeft;

    void Awake()
    {
        hitsLeft = hitsToDeplete;
    }

    public string GetPrompt()
    {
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

        int leftover = interactor.Inventory.Add(item, amountPerHit);

        // Нічого не влізло: удар не рахуємо
        if (leftover >= amountPerHit)
        {
            Debug.Log("Інвентар повний!");
            return;
        }

        hitsLeft--;

        if (hitsLeft <= 0)
            Destroy(gameObject);
    }
}
