using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CreepMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float acceleration = 20f;
    [SerializeField] private float stoppingSpeed = 25f;
    [SerializeField] private Animator animator;

    private Rigidbody rb;

    private Transform target;
    private Transform combatTarget;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        combatTarget = null;
    }

    public void SetCombatTarget(Transform newTarget)
    {
        combatTarget = newTarget;
    }

    public void StopMoving()
    {
        Vector3 velocity = rb.linearVelocity;

        rb.linearVelocity = new Vector3(
            0f,
            velocity.y,
            0f
        );
    }

    private void FixedUpdate()
    {
        Move();

        float horizontalSpeed = new Vector3(
            rb.linearVelocity.x,
            0f,
            rb.linearVelocity.z
        ).magnitude;

        animator.SetFloat("Speed", horizontalSpeed);
    }

    private void Move()
    {
        Transform currentTarget =
            combatTarget != null
                ? combatTarget
                : target;

        if (currentTarget == null)
        {
            Stop();
            return;
        }

        Vector3 direction =
            currentTarget.position - transform.position;

        direction.y = 0f;

        if (direction.magnitude < 0.1f)
        {
            Stop();
            return;
        }

        direction.Normalize();

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            10f * Time.fixedDeltaTime
        );

        Vector3 targetVelocity =
            direction * moveSpeed;

        Vector3 currentVelocity =
            rb.linearVelocity;

        Vector3 newVelocity = Vector3.MoveTowards(
            new Vector3(
                currentVelocity.x,
                0f,
                currentVelocity.z
            ),
            targetVelocity,
            acceleration * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector3(
            newVelocity.x,
            rb.linearVelocity.y,
            newVelocity.z
        );
    }

    private void Stop()
    {
        Vector3 velocity = rb.linearVelocity;

        Vector3 horizontalVelocity = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        horizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            Vector3.zero,
            stoppingSpeed * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector3(
            horizontalVelocity.x,
            velocity.y,
            horizontalVelocity.z
        );
    }
}