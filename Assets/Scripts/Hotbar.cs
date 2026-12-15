using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Вішається на Player. Хотбар = перші hotbarSize слотів інвентарю.
// Клавіші 1-5 або коліщатко миші обирають слот.
// Предмет з'являється в правій руці моделі персонажа (кріпиться до кістки кисті).
// Якщо кисть не знайдено, предмет показується перед камерою (запасний варіант).
[RequireComponent(typeof(Inventory))]
public class Hotbar : MonoBehaviour
{
    [Header("Модель персонажа")]
    public Transform handBone;             // права кисть; якщо порожньо, шукається автоматично
    public Animator characterAnimator;     // якщо порожньо, береться Animator моделі
    public string swingTrigger = "Swing";  // тригер помаху в Animator (необов'язковий)

    [Header("Запасний варіант: предмет перед камерою")]
    public Vector3 handPosition = new Vector3(0.35f, -0.3f, 0.6f);
    public Vector3 handRotation = new Vector3(10f, 0f, 0f);

    [Header("Помах")]
    public float swingAngle = 70f;
    public float swingDuration = 0.25f;

    public int SelectedIndex { get; private set; }
    public event Action OnSelectionChanged;

    // Предмет, який зараз обраний у хотбарі (або null)
    public ItemData SelectedItem
    {
        get
        {
            if (inventory == null || SelectedIndex >= inventory.slots.Count) return null;
            return inventory.slots[SelectedIndex].item;
        }
    }

    private Inventory inventory;
    private Transform handPoint;       // тільки для запасного варіанту (перед камерою)
    private bool useBone;
    private GameObject heldObject;
    private ItemData heldItem;
    private Quaternion restRotation;
    private Coroutine swingRoutine;

    void Awake()
    {
        inventory = GetComponent<Inventory>();

        if (characterAnimator == null)
            characterAnimator = GetComponentInChildren<Animator>();

        handBone = FindHandBone();
        useBone = handBone != null;

        if (!useBone)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("Hotbar: не знайдено кисть і камеру з тегом MainCamera!");
                enabled = false;
                return;
            }

            Debug.LogWarning("Hotbar: праву кисть не знайдено, предмет буде перед камерою. " +
                             "Перетягни кістку кисті в поле Hand Bone.");

            handPoint = new GameObject("HandPoint").transform;
            handPoint.SetParent(cam.transform, false);
            handPoint.localPosition = handPosition;
            handPoint.localRotation = Quaternion.Euler(handRotation);
        }
    }

    void Start()
    {
        inventory.OnChanged += UpdateHeld;
        UpdateHeld();
    }

    void OnDestroy()
    {
        if (inventory != null) inventory.OnChanged -= UpdateHeld;
    }

    void Update()
    {
        if (Keyboard.current == null || Mouse.current == null) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;

        int size = Mathf.Min(inventory.hotbarSize, 9);

        // Цифри 1-5
        for (int i = 0; i < size; i++)
        {
            Key key = (Key)((int)Key.Digit1 + i);
            if (Keyboard.current[key].wasPressedThisFrame)
                Select(i);
        }

        // Коліщатко миші
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (scroll > 0f) Select((SelectedIndex - 1 + size) % size);
        else if (scroll < 0f) Select((SelectedIndex + 1) % size);
    }

    void Select(int index)
    {
        if (index == SelectedIndex) return;

        SelectedIndex = index;
        UpdateHeld();
        OnSelectionChanged?.Invoke();
    }

    // Шукаємо кістку правої кисті
    Transform FindHandBone()
    {
        if (handBone != null) return handBone;

        // Для Humanoid-риґу Unity знає кістки сам
        if (characterAnimator != null && characterAnimator.isHuman)
        {
            Transform bone = characterAnimator.GetBoneTransform(HumanBodyBones.RightHand);
            if (bone != null) return bone;
        }

        // Запасний варіант: шукаємо за назвою
        foreach (Transform t in GetComponentsInChildren<Transform>())
        {
            string n = t.name.ToLowerInvariant();
            if (!n.Contains("hand")) continue;

            if (n.Contains("right") || n.EndsWith("_r") || n.EndsWith(".r")
                || n.StartsWith("r_") || n.StartsWith("r."))
                return t;
        }

        return null;
    }

    // Показує в руці модель обраного предмета
    void UpdateHeld()
    {
        if (!useBone && handPoint == null) return;

        ItemData item = SelectedItem;
        if (item == heldItem) return;
        heldItem = item;

        if (swingRoutine != null)
        {
            StopCoroutine(swingRoutine);
            swingRoutine = null;
        }

        if (heldObject != null) Destroy(heldObject);
        heldObject = null;

        if (!useBone)
            handPoint.localRotation = Quaternion.Euler(handRotation);

        if (item == null || item.heldPrefab == null) return;

        Transform parent = useBone ? handBone : handPoint;
        heldObject = Instantiate(item.heldPrefab, parent);

        Transform t = heldObject.transform;
        if (useBone)
        {
            t.localPosition = item.gripPosition;
            t.localRotation = Quaternion.Euler(item.gripRotation);
            t.localScale = item.gripScale;
            restRotation = t.localRotation;
        }
        else
        {
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            restRotation = Quaternion.Euler(handRotation);
        }

        // Колайдери в руці не повинні заважати променю взаємодії
        foreach (var col in heldObject.GetComponentsInChildren<Collider>())
            col.enabled = false;
    }

    // Анімація помаху (викликається, коли гравець б'є інструментом)
    public void Swing()
    {
        if (heldObject == null) return;

        if (characterAnimator != null && HasTrigger(swingTrigger))
            characterAnimator.SetTrigger(swingTrigger);

        if (swingRoutine != null) StopCoroutine(swingRoutine);
        swingRoutine = StartCoroutine(SwingRoutine());
    }

    // Віддача зброї: малий кут, швидко (від'ємний кут піднімає ствол)
    public void Kick(float angle, float duration)
    {
        if (heldObject == null) return;

        if (swingRoutine != null) StopCoroutine(swingRoutine);
        swingRoutine = StartCoroutine(SwingRoutine(angle, duration));
    }

    IEnumerator SwingRoutine()
    {
        return SwingRoutine(swingAngle, swingDuration);
    }

    IEnumerator SwingRoutine(float angle, float duration)
    {
        Transform target = useBone ? heldObject.transform : handPoint;
        Quaternion swingRot = restRotation * Quaternion.Euler(angle, 0f, 0f);
        float half = duration / 2f;

        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            if (target == null) yield break;
            target.localRotation = Quaternion.Slerp(restRotation, swingRot, t / half);
            yield return null;
        }

        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            if (target == null) yield break;
            target.localRotation = Quaternion.Slerp(swingRot, restRotation, t / half);
            yield return null;
        }

        if (target != null) target.localRotation = restRotation;
        swingRoutine = null;
    }

    bool HasTrigger(string parameterName)
    {
        if (string.IsNullOrEmpty(parameterName)) return false;

        foreach (var p in characterAnimator.parameters)
            if (p.name == parameterName && p.type == AnimatorControllerParameterType.Trigger)
                return true;

        return false;
    }

#if UNITY_EDITOR
    // У Play підбери положення інструмента в руці, потім виклич це з меню компонента (⋮).
    [ContextMenu("Зберегти хват у предмет (під час Play)")]
    void SaveGripToItem()
    {
        if (!useBone || heldObject == null || heldItem == null)
        {
            Debug.LogWarning("Hotbar: спершу обери інструмент у руці (Play, клавіші 1-5).");
            return;
        }

        Transform t = heldObject.transform;
        heldItem.gripPosition = t.localPosition;
        heldItem.gripRotation = t.localEulerAngles;
        heldItem.gripScale = t.localScale;

        UnityEditor.EditorUtility.SetDirty(heldItem);
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log($"Хват збережено для предмета: {heldItem.displayName}");
    }
#endif
}
