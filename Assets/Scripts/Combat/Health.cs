using UnityEngine;

public enum Team
{
    Player,
    Enemy
}

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private Team team = Team.Enemy;

    private float currentHealth;

    public Team Team => team;

    public System.Action<Health> OnDeath;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (damage <= 0f)
            return;

        currentHealth -= damage;

        Debug.Log(
            $"{gameObject.name} получил {damage} урона. HP: {currentHealth}"
        );

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} УМЕР!");

        OnDeath?.Invoke(this);

        Destroy(gameObject);
    }

    public void SetTeam(Team newTeam)
    {
        team = newTeam;
    }
}