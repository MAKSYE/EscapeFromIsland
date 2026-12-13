using System.Collections.Generic;
using UnityEngine;

// Руйнівний об'єкт: ящик або вибухова бочка. Потрібен Rigidbody і Collider.
// Ламається від шкоди або від сильного удару (падіння, зіткнення).
// Якщо Explosive = true, при руйнуванні вибухає: відштовхує фізичні об'єкти
// й завдає шкоди всьому поруч (гравцю, іншим бочкам, зомбі).
public class Destructible : MonoBehaviour, IDamageable
{
    [Header("Здоров'я")]
    public float maxHealth = 30f;

    [Header("Удари")]
    public float impactThreshold = 7f;        // мінімальна швидкість зіткнення, що завдає шкоди
    public float impactDamageMultiplier = 3f;

    [Header("Вибух (для бочки)")]
    public bool explosive = false;
    public float explosionRadius = 6f;
    public float explosionForce = 600f;
    public float explosionDamage = 40f;

    private float health;
    private bool destroyed;

    void Awake()
    {
        health = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (destroyed || amount <= 0f) return;

        health -= amount;
        if (health <= 0f) Break();
    }

    // Реакція на зіткнення: чим сильніший удар, тим більша шкода
    void OnCollisionEnter(Collision collision)
    {
        float speed = collision.relativeVelocity.magnitude;
        if (speed < impactThreshold) return;

        TakeDamage((speed - impactThreshold + 1f) * impactDamageMultiplier);
    }

    void Break()
    {
        destroyed = true;

        if (explosive) Explode();

        Destroy(gameObject);
    }

    void Explode()
    {
        Vector3 center = transform.position;

        // Короткий спалах вибуху
        var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(flash.GetComponent<Collider>());
        flash.transform.position = center;
        flash.transform.localScale = Vector3.one * explosionRadius;
        flash.GetComponent<Renderer>().material.color = new Color(1f, 0.55f, 0.1f);
        Destroy(flash, 0.25f);

        var damaged = new HashSet<IDamageable>();

        foreach (var hit in Physics.OverlapSphere(center, explosionRadius))
        {
            if (hit.attachedRigidbody != null)
                hit.attachedRigidbody.AddExplosionForce(explosionForce, center, explosionRadius, 1f);

            var target = hit.GetComponentInParent<IDamageable>();
            if (target == null || !damaged.Add(target)) continue;

            // Чим далі від центру, тим менша шкода
            float distance = Vector3.Distance(center, hit.bounds.ClosestPoint(center));
            float falloff = Mathf.Clamp01(1f - distance / explosionRadius);
            target.TakeDamage(explosionDamage * falloff);
        }
    }
}
