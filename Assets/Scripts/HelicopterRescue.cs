using System.Collections;
using UnityEngine;

// Вертоліт-евакуація. Вішається на порожній об'єкт Helicopter (він має бути активним).
// Після пострілу з ракетниці: прилітає, зависає над гравцем, опускає мотузку-драбину.
// Гравець натискає E біля мотузки, залазить по ній, і вертоліт відлітає: перемога.
//
// Якщо поля моделі порожні, код сам збирає просту модель з примітивів.
// Щоб використати свою модель: зроби її дочірньою до цього об'єкта й призначи поля нижче.
public class HelicopterRescue : MonoBehaviour, IInteractable
{
    public enum Phase { Idle, Arriving, Descending, LoweringLadder, Waiting, Boarding, Departing }

    // Іде евакуація: пауза, збереження та шкода гравцю вимкнені
    public static bool IsEvacuating { get; private set; }

    [Header("Політ")]
    public float arriveDelay = 6f;        // пауза між пострілом і появою вертольота
    public float spawnDistance = 300f;    // звідки він прилітає
    public float cruiseHeight = 70f;      // висота польоту над землею
    public float hoverHeight = 11f;       // висота зависання над землею
    public float flySpeed = 35f;
    public float descendSpeed = 7f;

    [Header("Мотузка")]
    public float ladderDropTime = 3f;
    public float climbSpeed = 2.5f;

    [Header("Модель (порожньо = проста заготовка з примітивів)")]
    public GameObject visuals;            // уся модель (дочірній об'єкт)
    public Transform mainRotor;           // обертається навколо вертикалі
    public Transform tailRotor;           // обертається навколо осі X
    public Transform ladderPivot;         // звідси вниз опускається мотузка
    public Transform cabinPoint;          // куди заходить гравець
    public float rotorSpeed = 900f;

    [Header("Звук (необов'язково)")]
    public AudioSource engineSound;

    public Phase CurrentPhase { get; private set; } = Phase.Idle;

    private float ladderLength;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsEvacuating = false;
    }

    void Awake()
    {
        IsEvacuating = false;

        if (visuals == null) BuildPlaceholderModel();
        EnsureAnchors();

        // Довжина мотузки: щоб її низ був приблизно за пів метра над землею
        ladderLength = Mathf.Max(2f, hoverHeight + (ladderPivot.position.y - transform.position.y) - 0.5f);
        BuildLadderIfNeeded();

        SetLadderScale(0.01f);
        visuals.SetActive(false);
    }

    void Update()
    {
        if (visuals == null || !visuals.activeSelf) return;

        if (mainRotor != null)
            mainRotor.Rotate(Vector3.up, rotorSpeed * Time.deltaTime, Space.Self);
        if (tailRotor != null)
            tailRotor.Rotate(Vector3.right, rotorSpeed * 1.5f * Time.deltaTime, Space.Self);
    }

    // ---------- Виклик ----------

    public void Call(Vector3 playerPosition)
    {
        if (CurrentPhase != Phase.Idle) return;
        StartCoroutine(RescueRoutine(playerPosition));
    }

    IEnumerator RescueRoutine(Vector3 playerPosition)
    {
        CurrentPhase = Phase.Arriving;

        // Висота землі під гравцем
        float groundY = playerPosition.y - 1f;
        if (Physics.Raycast(playerPosition, Vector3.down, out RaycastHit hit, 100f, ~0, QueryTriggerInteraction.Ignore))
            groundY = hit.point.y;

        Vector3 cruisePoint = new Vector3(playerPosition.x, groundY + cruiseHeight, playerPosition.z);
        Vector3 hoverPoint = new Vector3(playerPosition.x, groundY + hoverHeight, playerPosition.z);

        yield return new WaitForSeconds(arriveDelay);

        // Старт: далеко від гравця, на висоті польоту, випадковий напрямок
        Vector2 circle = Random.insideUnitCircle;
        if (circle.sqrMagnitude < 0.01f) circle = Vector2.right;
        circle.Normalize();

        transform.position = cruisePoint + new Vector3(circle.x, 0f, circle.y) * spawnDistance;
        transform.rotation = Quaternion.LookRotation(new Vector3(-circle.x, 0f, -circle.y));

        visuals.SetActive(true);
        SetLadderScale(0.01f);
        if (engineSound != null) engineSound.Play();
        Say("Чути гул вертольота...");

        // Політ до гравця, потім спуск
        yield return StartCoroutine(MoveTo(cruisePoint, flySpeed, true));

        CurrentPhase = Phase.Descending;
        yield return StartCoroutine(MoveTo(hoverPoint, descendSpeed, false));

        // Опускаємо мотузку
        CurrentPhase = Phase.LoweringLadder;
        for (float t = 0f; t < ladderDropTime; t += Time.deltaTime)
        {
            SetLadderScale(Mathf.Max(0.01f, t / ladderDropTime));
            yield return null;
        }
        SetLadderScale(1f);

        CurrentPhase = Phase.Waiting;
        Say("Вертоліт прибув! Залізьте по мотузці");
    }

    IEnumerator MoveTo(Vector3 target, float speed, bool faceTarget)
    {
        while ((transform.position - target).sqrMagnitude > 0.01f)
        {
            Vector3 direction = target - transform.position;
            Vector3 flat = new Vector3(direction.x, 0f, direction.z);

            if (faceTarget && flat.sqrMagnitude > 1f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(flat), 2f * Time.deltaTime);
            }

            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            yield return null;
        }

        transform.position = target;
    }

    void SetLadderScale(float y)
    {
        ladderPivot.localScale = new Vector3(1f, y, 1f);
    }

    // ---------- Взаємодія (мотузка) ----------

    public string GetPrompt(Interactor interactor)
    {
        return CurrentPhase == Phase.Waiting
            ? "Залізти по мотузці"
            : "Мотузка ще опускається...";
    }

    public void Interact(Interactor interactor)
    {
        if (CurrentPhase != Phase.Waiting) return;

        CurrentPhase = Phase.Boarding;
        IsEvacuating = true;
        StartCoroutine(BoardingRoutine(interactor));
    }

    IEnumerator BoardingRoutine(Interactor interactor)
    {
        Transform player = interactor.transform;

        if (interactor.promptText != null)
            interactor.promptText.text = string.Empty;

        // Відбираємо керування: далі гравця веде код
        Disable<FirstPersonController>(player);
        Disable<Interactor>(player);
        Disable<PlayerCombat>(player);
        Disable<FlareLauncher>(player);
        Disable<Hotbar>(player);

        var controller = player.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;

        // Де внизу мотузка
        Vector3 ladderBottom = ladderPivot.position + Vector3.down * ladderLength;

        // 1. Підходимо до низу мотузки
        Vector3 bottomPos = new Vector3(ladderBottom.x, player.position.y, ladderBottom.z);
        yield return StartCoroutine(MovePlayer(player, bottomPos, 3f));

        // 2. Ліземо вгору
        Vector3 topPos = new Vector3(ladderBottom.x, cabinPoint.position.y, ladderBottom.z);
        yield return StartCoroutine(MovePlayer(player, topPos, climbSpeed));

        // 3. Заходимо в кабіну
        yield return StartCoroutine(MovePlayer(player, cabinPoint.position, 2f));

        // Гравець їде разом із вертольотом
        player.SetParent(transform, true);
        CurrentPhase = Phase.Departing;

        Vector3 away = transform.forward;
        away.y = 0f;
        away.Normalize();

        // Злітаємо вгору, потім геть
        for (float t = 0f; t < 3f; t += Time.deltaTime)
        {
            transform.position += Vector3.up * 8f * Time.deltaTime;
            yield return null;
        }

        for (float t = 0f; t < 5f; t += Time.deltaTime)
        {
            transform.position += (away * flySpeed + Vector3.up * 4f) * Time.deltaTime;
            yield return null;
        }

        // Кінець гри
        if (GameManager.Instance != null)
            GameManager.Instance.Win();
    }

    IEnumerator MovePlayer(Transform player, Vector3 target, float speed)
    {
        while ((player.position - target).sqrMagnitude > 0.0001f)
        {
            player.position = Vector3.MoveTowards(player.position, target, speed * Time.deltaTime);
            yield return null;
        }
    }

    static void Disable<T>(Transform target) where T : Behaviour
    {
        var component = target.GetComponent<T>();
        if (component != null) component.enabled = false;
    }

    static void Say(string text)
    {
        if (GameManager.Instance != null)
            GameManager.Instance.Message(text);
    }

    // ---------- Заготовка моделі з примітивів ----------

    void EnsureAnchors()
    {
        if (!visuals.transform.IsChildOf(transform))
            Debug.LogWarning("HelicopterRescue: Visuals має бути дочірнім об'єктом вертольота!");

        if (ladderPivot == null)
        {
            ladderPivot = new GameObject("LadderPivot").transform;
            ladderPivot.SetParent(visuals.transform, false);
            ladderPivot.localPosition = new Vector3(0f, -1f, 0.8f);
        }

        if (cabinPoint == null)
        {
            cabinPoint = new GameObject("CabinPoint").transform;
            cabinPoint.SetParent(visuals.transform, false);
            cabinPoint.localPosition = new Vector3(0f, -0.3f, 0.2f);
        }
    }

    void BuildPlaceholderModel()
    {
        visuals = new GameObject("Visuals");
        visuals.transform.SetParent(transform, false);
        Transform root = visuals.transform;

        Color body = new Color(0.25f, 0.32f, 0.25f);
        Color dark = new Color(0.12f, 0.12f, 0.12f);
        Color glass = new Color(0.3f, 0.5f, 0.6f);

        AddPart(root, "Body", PrimitiveType.Cube, Vector3.zero, new Vector3(2.2f, 2f, 4.5f), body);
        AddPart(root, "Cockpit", PrimitiveType.Cube, new Vector3(0f, 0.2f, 2.1f), new Vector3(1.9f, 1.4f, 1.2f), glass);
        AddPart(root, "TailBoom", PrimitiveType.Cube, new Vector3(0f, 0.4f, -4.5f), new Vector3(0.5f, 0.6f, 5f), body);
        AddPart(root, "TailFin", PrimitiveType.Cube, new Vector3(0f, 1.1f, -6.8f), new Vector3(0.12f, 1.6f, 0.9f), body);

        // Полози й стійки
        foreach (float side in new[] { -1f, 1f })
        {
            AddPart(root, "Skid", PrimitiveType.Cube, new Vector3(side, -1.4f, 0f), new Vector3(0.12f, 0.12f, 4.2f), dark);
            AddPart(root, "Strut", PrimitiveType.Cube, new Vector3(side, -1.1f, 1.2f), new Vector3(0.1f, 0.6f, 0.1f), dark);
            AddPart(root, "Strut", PrimitiveType.Cube, new Vector3(side, -1.1f, -1.2f), new Vector3(0.1f, 0.6f, 0.1f), dark);
        }

        AddPart(root, "Mast", PrimitiveType.Cylinder, new Vector3(0f, 1.15f, 0f), new Vector3(0.2f, 0.15f, 0.2f), dark);

        // Головний гвинт
        mainRotor = new GameObject("MainRotor").transform;
        mainRotor.SetParent(root, false);
        mainRotor.localPosition = new Vector3(0f, 1.3f, 0f);
        AddPart(mainRotor, "BladeA", PrimitiveType.Cube, Vector3.zero, new Vector3(9f, 0.06f, 0.4f), dark);
        AddPart(mainRotor, "BladeB", PrimitiveType.Cube, Vector3.zero, new Vector3(0.4f, 0.06f, 9f), dark);

        // Хвостовий гвинт
        tailRotor = new GameObject("TailRotor").transform;
        tailRotor.SetParent(root, false);
        tailRotor.localPosition = new Vector3(0.35f, 1.1f, -6.8f);
        AddPart(tailRotor, "Blade", PrimitiveType.Cube, Vector3.zero, new Vector3(0.05f, 1.6f, 0.15f), dark);
    }

    // Якщо мотузки в моделі немає, збираємо її: два канати й поперечки
    void BuildLadderIfNeeded()
    {
        if (ladderPivot.childCount > 0) return;

        Color rope = new Color(0.75f, 0.65f, 0.45f);

        AddPart(ladderPivot, "RopeL", PrimitiveType.Cube,
            new Vector3(-0.35f, -ladderLength / 2f, 0f), new Vector3(0.05f, ladderLength, 0.05f), rope);
        AddPart(ladderPivot, "RopeR", PrimitiveType.Cube,
            new Vector3(0.35f, -ladderLength / 2f, 0f), new Vector3(0.05f, ladderLength, 0.05f), rope);

        for (float y = 0.4f; y < ladderLength; y += 0.5f)
            AddPart(ladderPivot, "Rung", PrimitiveType.Cube,
                new Vector3(0f, -y, 0f), new Vector3(0.7f, 0.05f, 0.05f), rope);

        // Один широкий колайдер, щоб легко було влучити променем взаємодії
        var colliderObject = new GameObject("LadderCollider");
        colliderObject.transform.SetParent(ladderPivot, false);
        var box = colliderObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, -ladderLength / 2f, 0f);
        box.size = new Vector3(0.9f, ladderLength, 0.5f);
    }

    static Transform AddPart(Transform parent, string partName, PrimitiveType type,
        Vector3 localPosition, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = partName;
        Destroy(go.GetComponent<Collider>());

        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;

        return go.transform;
    }
}
