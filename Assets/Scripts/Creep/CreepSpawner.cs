using UnityEngine;

public class CreepSpawner : MonoBehaviour
{
    [SerializeField] private GameObject creepPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Transform enemyThrone;

    [SerializeField] private float spawnInterval = 10f;

    private float spawnTimer;

    private void Update()
    {
        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            SpawnWave();
            spawnTimer = spawnInterval;
        }
    }

    private void SpawnWave()
    {
        GameObject creep = Instantiate(
            creepPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        CreepMovement movement =
            creep.GetComponent<CreepMovement>();

        CreepCombat combat =
            creep.GetComponent<CreepCombat>();

        if (movement != null)
        {
            movement.SetTarget(enemyThrone);
        }

        if (combat != null)
        {
            combat.SetEnemyThrone(enemyThrone);
        }
    }
}