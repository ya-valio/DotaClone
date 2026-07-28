using UnityEngine;

public class CreepCombat : MonoBehaviour
{
    [SerializeField] private float aggroRange = 5f;
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private Animator animator;

    private Health health;
    private CreepMovement movement;

    private Health currentTarget;
    private Transform enemyThrone;

    private float attackTimer;

    private void Awake()
    {
        health = GetComponent<Health>();
        movement = GetComponent<CreepMovement>();
    }

    public void SetEnemyThrone(Transform throne)
    {
        enemyThrone = throne;
    }

    private void Update()
    {
        attackTimer -= Time.deltaTime;

        if (currentTarget == null)
        {
            FindTarget();
        }

        if (currentTarget != null)
        {
            HandleUnitTarget();
            return;
        }

        HandleThroneTarget();
    }

    private void FindTarget()
    {
        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            aggroRange
        );

        Health closestTarget = null;
        float closestDistance = Mathf.Infinity;

        foreach (Collider hit in hits)
        {
            Health targetHealth =
                hit.GetComponentInParent<Health>();

            if (targetHealth == null)
                continue;

            if (targetHealth == health)
                continue;

            if (targetHealth.Team == health.Team)
                continue;

            float distance = Vector3.Distance(
                transform.position,
                targetHealth.transform.position
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestTarget = targetHealth;
            }
        }

        currentTarget = closestTarget;
    }

    private void HandleUnitTarget()
    {
        if (currentTarget == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            currentTarget.transform.position
        );

        if (distance > aggroRange)
        {
            currentTarget = null;
            return;
        }

        if (distance > attackRange)
        {
            movement.SetCombatTarget(
                currentTarget.transform
            );

            return;
        }

        movement.StopMoving();

        RotateToTarget(
            currentTarget.transform
        );

        Attack(currentTarget);
    }

    private void HandleThroneTarget()
    {
        if (enemyThrone == null)
            return;

        Health throneHealth =
            enemyThrone.GetComponent<Health>();

        if (throneHealth == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            enemyThrone.position
        );

        if (distance > attackRange)
        {
            movement.SetTarget(enemyThrone);
            return;
        }

        movement.StopMoving();

        RotateToTarget(enemyThrone);

        Attack(throneHealth);
    }

    private void Attack(Health target)
    {
        if (target == null)
            return;

        if (attackTimer > 0f)
            return;

        attackTimer = attackCooldown;

        animator.SetTrigger("Attack");

        target.TakeDamage(attackDamage);
    }

    private void RotateToTarget(Transform target)
    {
        Vector3 direction =
            target.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
            return;

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(direction),
            10f * Time.deltaTime
        );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            aggroRange
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );
    }
}