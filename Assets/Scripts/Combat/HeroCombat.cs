using UnityEngine;

public class HeroCombat : MonoBehaviour
{
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackDamage = 25f;
    [SerializeField] private Animator animator;
    [SerializeField] private GameManager gameManager;
    
    private IInputReader inputReader;
    private Health health;

    private void Awake()
    {
        inputReader = GetComponent<IInputReader>();
        health = GetComponent<Health>();
    }

    private void Update()
    {
        if (gameManager.GameEnded)
            return;

        if (inputReader.AttackPressed)
        {
            TryAttack();
        }
    }

    private void TryAttack()
    {
        
        Ray ray = Camera.main.ScreenPointToRay(inputReader.MousePosition);

        if (!Physics.Raycast(ray, out RaycastHit hit))
            return;

        Health targetHealth =
            hit.collider.GetComponentInParent<Health>();

        if (targetHealth == null)
            return;
        
        if (targetHealth.Team == health.Team)
        {
            Debug.Log("Это союзник, атаковать нельзя.");
            return;
        }

        float distance = Vector3.Distance(
            transform.position,
            targetHealth.transform.position
        );

        if (distance > attackRange)
        {
            Debug.Log("Цель слишком далеко.");
            return;
        }

        RotateToTarget(targetHealth.transform);
        
        animator.SetTrigger("Attack");

        targetHealth.TakeDamage(attackDamage);
    }
    
    private void RotateToTarget(Transform target)
    {
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
            return;

        transform.rotation = Quaternion.LookRotation(direction);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );
    }
}