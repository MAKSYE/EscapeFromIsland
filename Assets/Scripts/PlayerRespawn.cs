using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вішається на Player.
// 1) На старті переносить гравця до стартового спального мішка.
// 2) Після смерті затемнює екран і відроджує гравця біля активного мішка.
[RequireComponent(typeof(PlayerStats), typeof(CharacterController))]
public class PlayerRespawn : MonoBehaviour
{
    [Header("Відродження")]
    [Range(0f, 1f)] public float respawnHealthFraction = 0.5f;
    [Range(0f, 1f)] public float respawnHungerFraction = 0.5f;

    [Header("Затемнення")]
    public float deathDelay = 1.5f;     // пауза між смертю й затемненням
    public float fadeDuration = 1f;
    public string deathMessage = "Ви загинули";
    public bool loseInventoryOnDeath = true;   // після смерті всі речі зникають (скриня їх береже)

    [Header("Старт гри")]
    public Transform startPoint;               // де гравець з'являється на початку (наприклад, на пляжі)

    private PlayerStats stats;
    private CharacterController controller;
    private Image fadeImage;
    private TMP_Text deathText;

    private Vector3 startPosition;      // запасна точка, якщо мішків немає
    private Quaternion startRotation;

    // Наскільки центр капсули вище за підлогу
    float CenterOffset => controller.height * 0.5f - controller.center.y + 0.05f;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        controller = GetComponent<CharacterController>();
    }

    void Start()
    {
        startPosition = transform.position - Vector3.up * CenterOffset;
        startRotation = transform.rotation;

        BuildOverlay();
        stats.OnDeath += OnPlayerDied;

        // Точка старту (наприклад, пляж), якщо задана
        if (startPoint != null)
        {
            startPosition = startPoint.position;
            startRotation = startPoint.rotation;
            TeleportTo(startPosition, startRotation);
        }

        // Якщо якийсь спальний мішок вже активний (позначений Is Default), стартуємо біля нього
        if (SleepingBag.Active != null)
        {
            var spawn = SleepingBag.Active.SpawnTransform;
            TeleportTo(spawn.position, spawn.rotation);
        }
    }

    void OnDestroy()
    {
        if (stats != null) stats.OnDeath -= OnPlayerDied;
    }

    void OnPlayerDied()
    {
        StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(deathDelay);
        yield return Fade(0f, 1f);
        yield return new WaitForSeconds(0.8f);

        LoseInventory();

        if (SleepingBag.Active != null)
        {
            var spawn = SleepingBag.Active.SpawnTransform;
            TeleportTo(spawn.position, spawn.rotation);
        }
        else
        {
            TeleportTo(startPosition, startRotation);
        }

        stats.Revive(respawnHealthFraction, respawnHungerFraction);

        yield return Fade(1f, 0f);

        if (loseInventoryOnDeath && GameManager.Instance != null)
            GameManager.Instance.Message("Ви втратили все спорядження. Те, що в скрині, збереглося");
    }

    // Після смерті всі речі гравця зникають: те, що лежить у скрині, лишається
    void LoseInventory()
    {
        if (!loseInventoryOnDeath) return;

        var inventory = GetComponent<Inventory>();
        if (inventory == null) return;

        inventory.ClearAll();

        // Лічильники цілей рахуються заново (виконані цілі лишаються виконаними)
        if (ObjectiveTracker.Instance != null)
            ObjectiveTracker.Instance.ResetCounters();
    }

    // position = точка на підлозі
    void TeleportTo(Vector3 position, Quaternion rotation)
    {
        // CharacterController треба вимкнути, інакше він "повертає" гравця на старе місце
        controller.enabled = false;
        transform.SetPositionAndRotation(
            position + Vector3.up * CenterOffset,
            Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
        controller.enabled = true;
    }

    // Чорний екран з написом; створюється на головному Canvas
    void BuildOverlay()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("PlayerRespawn: на сцені немає Canvas, затемнення не буде.");
            return;
        }

        var go = new GameObject("DeathFade", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas.transform, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        fadeImage = go.GetComponent<Image>();
        fadeImage.color = new Color(0f, 0f, 0f, 0f);
        fadeImage.raycastTarget = false;

        var textGo = new GameObject("DeathText", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var text = textGo.AddComponent<TextMeshProUGUI>();
        text.text = deathMessage;
        text.fontSize = 56f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, 1f, 1f, 0f);
        text.raycastTarget = false;
        deathText = text;
    }

    IEnumerator Fade(float from, float to)
    {
        if (fadeImage == null) yield break;

        fadeImage.transform.SetAsLastSibling();   // поверх усього інтерфейсу

        for (float t = 0f; t < fadeDuration; t += Time.deltaTime)
        {
            SetAlpha(Mathf.Lerp(from, to, t / fadeDuration));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetAlpha(float a)
    {
        fadeImage.color = new Color(0f, 0f, 0f, a);
        deathText.color = new Color(1f, 1f, 1f, a);
    }
}
