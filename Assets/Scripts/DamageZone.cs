using UnityEngine;

// Небезпечна зона (отруйне болото, вогонь, радіація).
// На об'єкті має бути Collider з увімкненою галочкою Is Trigger.
public class DamageZone : MonoBehaviour
{
    public float damagePerSecond = 10f;

    // Автоматично вмикає Is Trigger, коли скрипт щойно додано
    void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerStay(Collider other)
    {
        var target = other.GetComponentInParent<IDamageable>();
        if (target != null)
            target.TakeDamage(damagePerSecond * Time.deltaTime);
    }
}
