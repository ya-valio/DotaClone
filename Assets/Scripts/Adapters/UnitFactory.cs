using UnityEngine;
using Dota.Core;

namespace Dota.Adapters
{
    // Граница рождения / смерти юнитов. Умеет:
    //  - усыновить уже стоящий в сцене объект с UnitBody (герой, троны) - RegisterBody / RegisterStatic;
    //  - спавнить крипов из префабов (Instantiate) - SpawnWave;
    //  - утилизировать / возрождать (Destroy, репозиция) - IUnitSink.
    // Системам отдаёт только порты IUnitFactory / IUnitSink.
    public sealed class UnitFactory : MonoBehaviour, IUnitFactory, IUnitSink
    {
        [Header("Creep prefabs")]
        [SerializeField] private GameObject radiantCreepPrefab;
        [SerializeField] private GameObject direCreepPrefab;

        [Header("Creep spawn points")]
        [SerializeField] private Transform radiantCreepSpawn;
        [SerializeField] private Transform direCreepSpawn;

        [Header("Creep stats (ScriptableObject)")]
        [SerializeField] private UnitStats creepStats;

        private World world;
        private Bindings bindings;
        private Vector3 heroSpawn;
        private bool hasHeroSpawn;

        public void Init(World world, Bindings bindings)
        {
            this.world = world;
            this.bindings = bindings;
        }

        // Усыновляет объект с UnitBody (герой, крип) как юнит данных + тело + вью.
        public int RegisterBody(UnitBody body, UnitStats stats, UnitKind kind, Team team)
        {
            UnitData data = MakeData(stats, kind, team, body.Position);
            data.FacingYaw = body.transform.eulerAngles.y; // стартовый поворот, чтобы стоя не доворачиваться к нулю
            world.Add(data);

            Tag(body.gameObject, data.Id);
            bindings.Bodies[data.Id] = body;

            UnitView view = body.GetComponent<UnitView>();
            if (view != null)
                bindings.Views[data.Id] = view;

            if (kind == UnitKind.Hero)
            {
                heroSpawn = body.Position;
                hasHeroSpawn = true;
            }
            return data.Id;
        }

        // Регистрирует статичный объект (трон) как ДАННЫЕ - без тела и без физики.
        public int RegisterStatic(Transform point, UnitStats stats, UnitKind kind, Team team)
        {
            UnitData data = MakeData(stats, kind, team, point.position);
            data.Radius = HorizontalRadius(point); // крупная цель: бой должен доставать до стены, а не до центра сквозь неё
            world.Add(data);
            Tag(point.gameObject, data.Id);
            return data.Id;
        }

        // Радиус в плоскости XZ от логической точки юнита до дальней грани его коллайдера.
        // Меряем на границе (тут можно трогать Unity), системам отдаём готовое число.
        private static float HorizontalRadius(Transform point)
        {
            Collider col = point.GetComponentInChildren<Collider>();
            if (col == null)
                return 0f;

            Bounds b = col.bounds;
            Vector3 c = point.position;
            float dx = Mathf.Max(Mathf.Abs(b.max.x - c.x), Mathf.Abs(c.x - b.min.x));
            float dz = Mathf.Max(Mathf.Abs(b.max.z - c.z), Mathf.Abs(c.z - b.min.z));
            return Mathf.Max(dx, dz);
        }

        public void SpawnWave()
        {
            SpawnCreep(radiantCreepPrefab, radiantCreepSpawn, Team.Radiant);
            SpawnCreep(direCreepPrefab, direCreepSpawn, Team.Dire);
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
            u.DesiredVelocity = Vector3.zero;

            if (hasHeroSpawn && bindings.Bodies.TryGetValue(id, out IBody body) && body is Component c)
            {
                c.transform.position = heroSpawn;
                u.Position = heroSpawn;
            }
        }

        private void SpawnCreep(GameObject prefab, Transform point, Team team)
        {
            if (prefab == null || point == null)
                return;

            GameObject go = Instantiate(prefab, point.position, point.rotation);

            int creepLayer = LayerMask.NameToLayer("Creep");
            if (creepLayer >= 0)
                go.layer = creepLayer;

            // Префабы крипов не трогаем - адаптеры навешиваем здесь, на границе.
            UnitBody body = go.GetComponent<UnitBody>();
            if (body == null)
                body = go.AddComponent<UnitBody>();

            if (go.GetComponent<UnitView>() == null)
                go.AddComponent<UnitView>();

            RegisterBody(body, creepStats, UnitKind.Creep, team);
        }

        // Метка id на GameObject юнита: по ней клик игрока находит цель (в т.ч. трон без UnitBody).
        private static void Tag(GameObject go, int id)
        {
            UnitRef unit = go.GetComponent<UnitRef>();
            if (unit == null)
                unit = go.AddComponent<UnitRef>();
            unit.Id = id;
        }

        private static UnitData MakeData(UnitStats s, UnitKind kind, Team team, Vector3 pos)
        {
            return new UnitData
            {
                Team = team,
                Kind = kind,
                Position = pos,
                MaxHealth = s.maxHealth,
                Health = s.maxHealth,
                MoveSpeed = s.moveSpeed,
                Acceleration = s.acceleration,
                StoppingAccel = s.stoppingAccel,
                AttackRange = s.attackRange,
                AttackDamage = s.attackDamage,
                AttackCooldown = s.attackCooldown,
                AggroRange = s.aggroRange
            };
        }
    }
}
