using UnityEngine;
using Dota.Core;

namespace Dota.Adapters
{
    // Граница рождения / смерти юнитов: Instantiate, Destroy, префабы и точки спавна - здесь.
    // Системам отдаёт только порты IUnitFactory / IUnitSink.
    public sealed class UnitFactory : MonoBehaviour, IUnitFactory, IUnitSink
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject heroPrefab;
        [SerializeField] private GameObject creepPrefab;
        [SerializeField] private GameObject thronePrefab;

        [Header("Spawn points")]
        [SerializeField] private Transform radiantHeroSpawn;
        [SerializeField] private Transform radiantCreepSpawn;
        [SerializeField] private Transform direCreepSpawn;
        [SerializeField] private Transform radiantThronePoint;
        [SerializeField] private Transform direThronePoint;

        [Header("Stats (ScriptableObject)")]
        [SerializeField] private UnitStats heroStats;
        [SerializeField] private UnitStats creepStats;
        [SerializeField] private UnitStats throneStats;

        private World world;
        private Bindings bindings;

        public void Init(World world, Bindings bindings)
        {
            this.world = world;
            this.bindings = bindings;
        }

        // Стартовая расстановка: трон каждой команды + герой игрока.
        public void SpawnInitialUnits()
        {
            SpawnUnit(thronePrefab, throneStats, UnitKind.Throne, Team.Radiant, radiantThronePoint);
            SpawnUnit(thronePrefab, throneStats, UnitKind.Throne, Team.Dire, direThronePoint);

            UnitData hero = SpawnUnit(heroPrefab, heroStats, UnitKind.Hero, Team.Radiant, radiantHeroSpawn);
            bindings.HeroId = hero.Id;
        }

        public void SpawnWave()
        {
            SpawnUnit(creepPrefab, creepStats, UnitKind.Creep, Team.Radiant, radiantCreepSpawn);
            SpawnUnit(creepPrefab, creepStats, UnitKind.Creep, Team.Dire, direCreepSpawn);
        }

        public void Despawn(int id)
        {
            if (bindings.Bodies.TryGetValue(id, out IBody body) && body is Component c)
                Destroy(c.gameObject);

            bindings.Bodies.Remove(id);
            bindings.Views.Remove(id);
            world.Remove(id);
        }

        public void Respawn(int id)
        {
            if (!world.Units.TryGetValue(id, out UnitData u))
                return;

            u.Health = u.MaxHealth;
            u.Alive = true;
            u.TargetId = null;
            u.MoveGoal = null;

            if (bindings.Bodies.TryGetValue(id, out IBody body) && body is Component c && radiantHeroSpawn != null)
            {
                c.transform.position = radiantHeroSpawn.position;
                u.Position = radiantHeroSpawn.position;
            }
        }

        private UnitData SpawnUnit(GameObject prefab, UnitStats stats, UnitKind kind, Team team, Transform point)
        {
            Vector3 pos = point != null ? point.position : Vector3.zero;
            Quaternion rot = point != null ? point.rotation : Quaternion.identity;

            GameObject go = Instantiate(prefab, pos, rot);

            UnitData data = new UnitData
            {
                Team = team,
                Kind = kind,
                Position = pos,
                MaxHealth = stats.maxHealth,
                Health = stats.maxHealth,
                MoveSpeed = stats.moveSpeed,
                Acceleration = stats.acceleration,
                StoppingAccel = stats.stoppingAccel,
                AttackRange = stats.attackRange,
                AttackDamage = stats.attackDamage,
                AttackCooldown = stats.attackCooldown,
                AggroRange = stats.aggroRange
            };
            world.Add(data);

            UnitBody bodyComp = go.GetComponent<UnitBody>();
            if (bodyComp != null)
            {
                bodyComp.SetId(data.Id);
                bindings.Bodies[data.Id] = bodyComp;
            }

            UnitView viewComp = go.GetComponent<UnitView>();
            if (viewComp != null)
                bindings.Views[data.Id] = viewComp;

            return data;
        }
    }
}
