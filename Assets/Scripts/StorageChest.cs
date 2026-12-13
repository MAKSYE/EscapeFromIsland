using UnityEngine;

// Скриня. Потрібен компонент Inventory на цьому ж об'єкті
// (Slot Count = 20, Hotbar Size = 0). На E відкриває вікно скрині.
[RequireComponent(typeof(Inventory))]
public class StorageChest : MonoBehaviour, IInteractable
{
    public string chestName = "Скриня";

    public Inventory Inventory { get; private set; }

    void Awake()
    {
        Inventory = GetComponent<Inventory>();
    }

    public string GetPrompt(Interactor interactor)
    {
        return "Відкрити: " + chestName;
    }

    public void Interact(Interactor interactor)
    {
        AudioManager.Play(Sfx.ChestOpen, transform.position);

        if (ChestUI.Instance != null)
            ChestUI.Instance.Open(this);
        else
            Debug.LogWarning("На Canvas немає компонента Chest UI!");
    }
}
