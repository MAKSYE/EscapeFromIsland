using System;
using UnityEngine;
using UnityEngine.AI;

// Вішається на ворога (поруч з EnemyAI). Здоров'я та смерть.
// Для влучань на ворогові має бути звичайний (не Trigger) Collider.
public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Здоров'я")]
    public float maxHealth = 50f;

    [Header("Смерть")]
    public string dieTrigger = "Die";   // тригер у Animator (якщо його немає, ворог просто зникне)
    public float removeDelay = 6f;      // через скільки секунд прибрати тіло

    public float Health { get; private set; }
    public bool IsDead { get; private set; }

    public event Action OnDied;

    private Animator animator;

    void Awake()
    {
        Health = maxHealth;
        animator = GetComponentInChildren<Animator>();
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f) return;

        Health = Mathf.Max(0f, Health - amount);
        if (Health <= 0f) Die();
    }

    void Die()
    {
        IsDead = true;

        // Вимикаємо ШІ та рух
        var ai = GetComponent<EnemyAI>();
        if (ai != null) ai.enabled = false;

        var agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
        }

        // Тіло більше не блокує гравця та удари
        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        if (animator != null && HasTrigger(dieTrigger))
            animator.SetTrigger(dieTrigger);

        AudioManager.Play(Sfx.ZombieDeath, transform.position);

        OnDied?.Invoke();
        Destroy(gameObject, removeDelay);
    }

    bool HasTrigger(string parameterName)
    {
        if (string.IsNullOrEmpty(parameterName)) return false;

        foreach (var p in animator.parameters)
            if (p.name == parameterName && p.type == AnimatorControllerParameterType.Trigger)
                return true;

        return false;
    }
}