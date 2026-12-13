using UnityEngine;
using UnityEngine.InputSystem;

// Вішається на Player. Якщо в руці ракетниця (ItemData з Tool Type = FlareGun),
// ліва кнопка миші випускає червоний патрон угору й викликає вертоліт.
// Ракетниця одноразова: після пострілу зникає з інвентарю.
[RequireComponent(typeof(Hotbar), typeof(Inventory))]
public class FlareLauncher : MonoBehaviour
{
    [Header("Посилання")]
    public Transform cameraTransform;     // якщо порожньо, береться Main Camera
    public GameObject flarePrefab;        // необов'язково: власний префаб патрона

    [Header("Умови пострілу")]
    public float skyCheckHeight = 40f;    // скільки метрів над головою має бути вільне небо

    private Hotbar hotbar;
    private Inventory inventory;
    private PlayerStats stats;
    private HelicopterRescue helicopter;

    void Awake()
    {
        hotbar = GetComponent<Hotbar>();
        inventory = GetComponent<Inventory>();
        stats = GetComponent<PlayerStats>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Start()
    {
        helicopter = FindFirstObjectByType<HelicopterRescue>();
        if (helicopter == null)
            Debug.LogWarning("FlareLauncher: на сцені немає об'єкта з HelicopterRescue!");
    }

    void Update()
    {
        if (Mouse.current == null) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;
        if (stats != null && stats.IsDead) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        ItemData item = hotbar.SelectedItem;
        if (item == null || item.toolType != ToolType.FlareGun) return;

        Fire(item);
    }

    void Fire(ItemData item)
    {
        if (helicopter == null || cameraTransform == null) return;

        // Вертоліт уже викликано
        if (helicopter.CurrentPhase != HelicopterRescue.Phase.Idle) return;

        // Небо над головою має бути вільне (не стріляти з хатинки)
        Vector3 origin = cameraTransform.position;
        if (Physics.Raycast(origin, Vector3.up, skyCheckHeight, ~0, QueryTriggerInteraction.Ignore))
        {
            Say("Над головою перешкода. Вийдіть на відкрите місце");
            return;
        }

        // Напрямок: переважно вгору, трохи вперед
        Vector3 flat = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 direction = Vector3.up * 3f + flat;

        Flare.Launch(origin + cameraTransform.forward * 0.8f, direction, flarePrefab);
        hotbar.Swing();
        AudioManager.Play(Sfx.FlareShot);

        inventory.Remove(item, 1);          // ракетниця одноразова
        helicopter.Call(transform.position);

        Say("Сигнал подано! Чекайте на вертоліт");
    }

    static void Say(string text)
    {
        if (GameManager.Instance != null)
            GameManager.Instance.Message(text);
    }
}
