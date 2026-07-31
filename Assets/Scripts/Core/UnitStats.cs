using UnityEngine;

namespace Dota.Core
{
    // Баланс юнита - в ассете, а не размазан по префабам и полям инспектора.
    [CreateAssetMenu(menuName = "Dota/Unit Stats", fileName = "UnitStats")]
    public sealed class UnitStats : ScriptableObject
    {
        public float maxHealth = 100f;
        public float moveSpeed = 5f;
        public float acceleration = 20f;
        public float stoppingAccel = 25f;
        public float attackRange = 2f;
        public float attackDamage = 25f;
        public float attackCooldown = 1f;
        public float aggroRange = 5f;
    }
}
