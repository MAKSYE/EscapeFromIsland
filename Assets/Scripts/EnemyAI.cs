using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    public enum AIState { Patrol, Chase, Attack }

    [Header("Посилання")]
    public Transform player;
    public Animator animator;

    [Header("Патрулювання")]
    public float patrolRadius = 12f;
    public float patrolSpeed = 2.5f;
    public float patrolWaitTime = 2.5f;

    [Header("Виявлення та погоня")]
    public float detectionRadius = 14f;
    public float loseTargetRadius = 20f;
    public float chaseSpeed = 5f;

    [Header("Атака")]
    public float attackRange = 2.2f;
    public float attackCooldown = 1.5f;
    public float postAttackPause = 0.8f;
    public float attackDamage = 15f;

    private NavMeshAgent agent;
    private AIState currentState = AIState.Patrol;
    private Vector3 spawnPoint;
    private float waitTimer;
    private float attackTimer;
    private float postAttackTimer;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        spawnPoint = transform.position;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit startHit, 10f, NavMesh.AllAreas))
        {
            agent.Warp(startHit.position);
            spawnPoint = startHit.position;
        }

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (player == null)
        {
            PlayerStats stats = FindFirstObjectByType<PlayerStats>();
            if (stats != null) player = stats.transform;
        }

        SetNewPatrolPoint();
    }

    void Update()
    {
        if (player == null) return;

        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;

        if (postAttackTimer > 0f)
            postAttackTimer -= Time.deltaTime;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        switch (currentState)
        {
            case AIState.Patrol:
                HandlePatrol(distanceToPlayer);
                break;

            case AIState.Chase:
                HandleChase(distanceToPlayer);
                break;

            case AIState.Attack:
                HandleAttack(distanceToPlayer);
                break;
        }

        if (animator != null)
            animator.SetFloat("Speed", agent.velocity.magnitude);
    }

    void HandlePatrol(float distanceToPlayer)
    {
        agent.speed = patrolSpeed;

        if (distanceToPlayer <= detectionRadius)
        {
            currentState = AIState.Chase;
            AudioManager.Play(Sfx.ZombieScream, transform.position);
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance)
        {
            waitTimer += Time.deltaTime;
            if (waitTimer >= patrolWaitTime)
            {
                waitTimer = 0f;
                SetNewPatrolPoint();
            }
        }
    }

    void HandleChase(float distanceToPlayer)
    {
        agent.speed = chaseSpeed;
        agent.SetDestination(player.position);

        if (distanceToPlayer <= attackRange)
        {
            currentState = AIState.Attack;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
            HandleAttack(distanceToPlayer);
        }
        else if (distanceToPlayer > loseTargetRadius)
        {
            currentState = AIState.Patrol;
            SetNewPatrolPoint();
        }
    }

    void HandleAttack(float distanceToPlayer)
    {
        Vector3 lookDir = player.position - transform.position;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), 12f * Time.deltaTime);

        if (postAttackTimer > 0f)
            return;

        if (distanceToPlayer > attackRange + 0.4f)
        {
            currentState = AIState.Chase;
            return;
        }

        if (attackTimer <= 0f)
        {
            attackTimer = attackCooldown;
            postAttackTimer = postAttackPause;
            if (animator != null)
                animator.SetTrigger("Attack");

            player.SendMessage("TakeDamage", attackDamage, SendMessageOptions.DontRequireReceiver);
            AudioManager.Play(Sfx.ZombieHit, transform.position);
        }
    }

    void SetNewPatrolPoint()
    {
        Vector3 randomDirection = Random.insideUnitSphere * patrolRadius + spawnPoint;
        if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }

    void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying ? spawnPoint : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, patrolRadius);

        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}