using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Вішається на Player. Кожен кадр пускає промінь із центру камери
// і шукає об'єкт з IInteractable. Натискання E викликає Interact().
public class Interactor : MonoBehaviour
{
    [Header("Посилання")]
    public Transform cameraTransform;
    public TMP_Text promptText;          // текст підказки на екрані (можна лишити порожнім)

    [Header("Налаштування")]
    public float interactRange = 3f;
    public LayerMask interactMask = ~0;  // за замовчуванням б'є по всьому
    public Key interactKey = Key.E;

    private IInteractable current;

    // Інвентар гравця (береться з того ж об'єкта Player)
    public Inventory Inventory { get; private set; }

    // Хотбар гравця (що тримаємо в руці)
    public Hotbar Hotbar { get; private set; }

    void Awake()
    {
        Inventory = GetComponent<Inventory>();
        Hotbar = GetComponent<Hotbar>();
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // Не взаємодіємо, поки курсор вільний (меню, пауза)
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            SetPrompt(null);
            return;
        }

        FindTarget();

        if (current != null && Keyboard.current[interactKey].wasPressedThisFrame)
            current.Interact(this);
    }

    void FindTarget()
    {
        current = null;

        if (Physics.Raycast(cameraTransform.position, cameraTransform.forward,
                out RaycastHit hit, interactRange, interactMask, QueryTriggerInteraction.Ignore))
        {
            // GetComponentInParent: скрипт може бути на батьківському об'єкті (наприклад, на петлі дверей)
            current = hit.collider.GetComponentInParent<IInteractable>();
        }

        SetPrompt(current);
    }

    void SetPrompt(IInteractable target)
    {
        if (promptText == null) return;

        promptText.text = target != null
            ? $"[{interactKey}] {target.GetPrompt(this)}"
            : string.Empty;
    }
}
