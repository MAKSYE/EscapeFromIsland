using System;
using UnityEngine;

// Вішається на Player. Здоров'я та голод.
// Голод повільно падає, а коли дійде до нуля, гравець починає втрачати здоров'я.
public class PlayerStats : MonoBehaviour, IDamageable
{
    [Header("Здоров'я")]
    public float maxHealth = 100f;

    [Header("Голод")]
    public float maxHunger = 100f;
    public float hungerDecayPerSecond = 0.2f;        // 0.2 = повний голод спадає за ~8 хвилин
    public float starvationDamagePerSecond = 1f;     // шкода, коли голод на нулі

    public float Health { get; private set; }
    public float Hunger { get; private set; }
    public bool IsDead { get; private set; }

    // HUD та інші системи підписуються на ці події
    public event Action OnChanged;
    public event Action OnDeath;

    void Awake()
    {
        Health = maxHealth;
        Hunger = maxHunger;
    }

    void Update()
    {
        if (IsDead) return;

        Hunger = Mathf.Max(0f, Hunger - hungerDecayPerSecond * Time.deltaTime);

        if (Hunger <= 0f)
            Health = Mathf.Max(0f, Health - starvationDamagePerSecond * Time.deltaTime);

        OnChanged?.Invoke();

        if (Health <= 0f) Die();
    }

    public void TakeDamage(float amount)
    {
        // Під час евакуації вертольотом гравець невразливий
        if (IsDead || amount <= 0f || HelicopterRescue.IsEvacuating) return;

        Health = Mathf.Max(0f, Health - amount);
        OnChanged?.Invoke();

        if (Health <= 0f) Die();
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;

        Health = Mathf.Min(maxHealth, Health + amount);
        OnChanged?.Invoke();
    }

    public void Eat(float amount)
    {
        if (IsDead || amount <= 0f) return;

        Hunger = Mathf.Min(maxHunger, Hunger + amount);
        OnChanged?.Invoke();
    }

    // Відродження: повертає гравця до життя з частиною здоров'я й голоду
    public void Revive(float healthFraction, float hungerFraction)
    {
        IsDead = false;
        Health = maxHealth * Mathf.Clamp01(healthFraction);
        Hunger = maxHunger * Mathf.Clamp01(hungerFraction);

        var controller = GetComponent<FirstPersonController>();
        if (controller != null) controller.enabled = true;

        // Курсор ховаємо лише коли гра йде і жодне меню не відкрите
        bool menuOpen = InventoryUI.IsOpen
            || (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing);
        if (!menuOpen)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        OnChanged?.Invoke();
    }

    // Завантаження збереження: виставляє значення без побічних ефектів
    public void RestoreState(float health, float hunger)
    {
        IsDead = false;
        Health = Mathf.Clamp(health, 1f, maxHealth);
        Hunger = Mathf.Clamp(hunger, 0f, maxHunger);
        OnChanged?.Invoke();
    }

    void Die()
    {
        if (IsDead) return;
        IsDead = true;

        Debug.Log("Гравець помер");
        OnDeath?.Invoke();

        // Тимчасово: вимикаємо керування і звільняємо курсор.
        // Пізніше це перейде до GameManager (екран поразки).
        var controller = GetComponent<FirstPersonController>();
        if (controller != null) controller.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Тестові команди: у режимі Play натисни ⋮ біля назви компонента
    [ContextMenu("Тест: -20 HP")]
    void TestDamage() => TakeDamage(20f);

    [ContextMenu("Тест: -30 голоду")]
    void TestHunger()
    {
        Hunger = Mathf.Max(0f, Hunger - 30f);
        OnChanged?.Invoke();
    }
}
