using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Вішається на Player. Ліва кнопка миші = удар предметом, що в руці (сокира, кайло, зброя).
// Шкода, дальність і швидкість удару беруться з ItemData.
[RequireComponent(typeof(Hotbar))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Посилання")]
    public Transform cameraTransform;    // якщо порожньо, береться Main Camera

    [Header("Влучання")]
    public float hitRadius = 0.3f;       // "товщина" променя, щоб легше влучати
    [Range(0f, 1f)]
    public float hitMoment = 0.5f;       // коли під час помаху рахується влучання (0-1)

    private Hotbar hotbar;
    private PlayerStats stats;
    private float nextAttackTime;

    void Awake()
    {
        hotbar = GetComponent<Hotbar>();
        stats = GetComponent<PlayerStats>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        if (Mouse.current == null) return;
        if (Cursor.lockState != CursorLockMode.Locked) return;   // меню чи інвентар відкриті
        if (stats != null && stats.IsDead) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;
        if (Time.time < nextAttackTime) return;

        ItemData item = hotbar.SelectedItem;
        if (item == null || item.damage <= 0f || item.isRanged) return;   // предмет не вміє бити

        nextAttackTime = Time.time + item.attackCooldown;

        hotbar.Swing();
        StartCoroutine(HitAfterDelay(item));
    }

    IEnumerator HitAfterDelay(ItemData item)
    {
        yield return new WaitForSeconds(hotbar.swingDuration * hitMoment);
        DealDamage(item);
    }

    void DealDamage(ItemData item)
    {
        if (cameraTransform == null) return;

        var hits = Physics.SphereCastAll(cameraTransform.position, hitRadius, cameraTransform.forward,
            item.attackRange, ~0, QueryTriggerInteraction.Ignore);

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            // Не б'ємо себе
            if (hit.collider.transform.IsChildOf(transform)) continue;

            var target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                target.TakeDamage(item.damage);
                AudioManager.Play(Sfx.MeleeHit);
            }

            // Перше, у що влучили (ворог чи стіна), й завершує удар
            return;
        }
    }
}
