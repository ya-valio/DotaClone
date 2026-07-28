using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class HeroMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float acceleration = 20f;
    [SerializeField] private float stoppingSpeed = 25f;
    [SerializeField] private Animator animator;
    [SerializeField] private GameManager gameManager;
    
    private Rigidbody rb;
    private IInputReader inputReader;

    private Vector3 targetPosition;
    private bool hasTarget;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        inputReader = GetComponent<IInputReader>();
    }

    private void Update()
    {
        if (gameManager.GameEnded)
            return;

        if (inputReader.MovePressed)
        {
            SetMoveTarget();
        }
    }

    private void FixedUpdate()
    {
        if (gameManager.GameEnded)
        {
            Stop();
            return;
        }

        Move();

        float horizontalSpeed = new Vector3(
            rb.linearVelocity.x,
            0f,
            rb.linearVelocity.z
        ).magnitude;

        animator.SetFloat("Speed", horizontalSpeed);
    }

    private void SetMoveTarget()
    {
        Ray ray = Camera.main.ScreenPointToRay(inputReader.MousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            targetPosition = hit.point;
            hasTarget = true;
        }
    }

    private void Move()
    {
        if (!hasTarget)
        {
            Stop();
            return;
        }

        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        float distance = direction.magnitude;

        if (distance < 0.1f)
        {
            hasTarget = false;
            Stop();
            return;
        }

        direction.Normalize();
        
        Quaternion targetRotation = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            10f * Time.fixedDeltaTime
        );

        Vector3 targetVelocity = direction * moveSpeed;

        Vector3 currentVelocity = rb.linearVelocity;

        Vector3 newVelocity = Vector3.MoveTowards(
            new Vector3(currentVelocity.x, 0f, currentVelocity.z),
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