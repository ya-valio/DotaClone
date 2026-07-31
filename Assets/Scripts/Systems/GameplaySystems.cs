using System.Collections.Generic;
using UnityEngine;
using Dota.Core;

namespace Dota.Systems
{
    // Ближайший враг в радиусе агро - общий помощник для крип-ИИ и авто-атаки героя.
    public static class Targeting
    {
        public static int? NearestEnemy(World w, UnitData u)
        {
            int? best = null;
            float bestDist = float.PositiveInfinity;
            foreach (UnitData unitData in w.Units.Values)
            {
                if (!unitData.Alive || unitData.Team == u.Team || unitData.Kind == UnitKind.Throne)
                    continue;

                float d = Vector3.Distance(u.Position, unitData.Position);
                if (d <= u.AggroRange && d < bestDist)
                {
                    bestDist = d;
                    best = unitData.Id;
                }
            }
            return best;
        }
    }

    // Крип-ИИ: каждый тик берёт ближайшего врага (крипа/героя) в радиусе агро и держит его целью;
    // рядом никого - идёт на вражеский трон. Просто и надёжно.
    public sealed class CreepAISystem : ISystem
    {
        private readonly World world;

        public CreepAISystem(World world)
        {
            this.world = world;
        }

        public void Run(float dt)
        {
            foreach (UnitData unitData in world.Units.Values)
            {
                if (unitData.Kind != UnitKind.Creep || !unitData.Alive)
                    continue;

                int? enemy = Targeting.NearestEnemy(world, unitData);
                if (enemy != null)
                {
                    unitData.TargetId = enemy;
                }
                else
                {
                    UnitData throne = world.EnemyThrone(unitData.Team);
                    unitData.TargetId = throne != null ? throne.Id : (int?)null;
                }
            }
        }
    }

    // Бой: если цель врага в радиусе атаки и кулдаун готов - урон. Единственное место, где HP убывает.
    public sealed class CombatSystem : ISystem
    {
        private readonly World world;

        public CombatSystem(World world)
        {
            this.world = world;
        }

        public void Run(float dt)
        {
            foreach (UnitData unitData in world.Units.Values)
            {
                if (unitData.AttackTimer > 0f)
                    unitData.AttackTimer -= dt;

                if (!unitData.Alive || unitData.TargetId == null)
                    continue;

                int id = unitData.TargetId.Value;
                if (!world.Units.TryGetValue(id, out UnitData target) || !target.Alive)
                {
                    unitData.TargetId = null;
                    continue;
                }

                if (target.Team == unitData.Team)
                {
                    unitData.TargetId = null;
                    continue;
                }

                if (Vector3.Distance(unitData.Position, target.Position) > unitData.AttackRange + target.Radius)
                    continue; // не в радиусе - подойти должна MovementSystem (у крупных целей радиус меряется до поверхности)

                if (unitData.AttackTimer > 0f)
                    continue;

                unitData.AttackTimer = unitData.AttackCooldown;
                unitData.WantsAttackAnim = true;
                target.Health -= unitData.AttackDamage;
            }
        }
    }

    // Движение: ОДИН код для всех юнитов. Раньше это были почти дословно одинаковые HeroMovement и CreepMovement.
    // Разница "герой против крипа" уехала в то, КТО выставил цель (PlayerCommandSystem против CreepAISystem).
    public sealed class MovementSystem : ISystem
    {
        private readonly World world;

        public MovementSystem(World world)
        {
            this.world = world;
        }

        public void Run(float dt)
        {
            foreach (UnitData u in world.Units.Values)
            {
                if (!u.Alive)
                {
                    Decelerate(u, dt);
                    continue;
                }

                // Приказ "иди сюда" выполнен - забываем точку.
                if (u.TargetId == null && u.MoveGoal is Vector3 mg)
                {
                    Vector3 arrived = mg - u.Position;
                    arrived.y = 0f;
                    if (arrived.magnitude < 0.2f)
                        u.MoveGoal = null;
                }

                // Куда смотреть: на цель боя (даже стоя в упор), иначе в точку приказа.
                // Нет ни того, ни другого - FacingYaw не трогаем, юнит держит текущий поворот.
                Vector3? faceAt = FacePoint(world, u);
                if (faceAt != null)
                {
                    Vector3 look = faceAt.Value - u.Position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.0001f)
                        u.FacingYaw = Quaternion.LookRotation(look).eulerAngles.y;
                }

                // Куда идти: к цели, пока дальше радиуса атаки; в радиусе - стоим (уже развёрнуты). Иначе точка приказа.
                Vector3? goal = ResolveMove(world, u);
                if (goal == null)
                {
                    Decelerate(u, dt);
                    continue;
                }

                Vector3 flat = goal.Value - u.Position;
                flat.y = 0f;

                if (flat.magnitude < 0.1f)
                {
                    Decelerate(u, dt);
                    continue;
                }

                Vector3 dir = flat.normalized;
                u.DesiredVelocity = Vector3.MoveTowards(u.DesiredVelocity, dir * u.MoveSpeed, u.Acceleration * dt);
            }
        }

        // На что смотреть: живая цель боя или точка приказа.
        private static Vector3? FacePoint(World w, UnitData u)
        {
            if (u.TargetId is int id && w.Units.TryGetValue(id, out UnitData t) && t.Alive)
                return t.Position;
            return u.MoveGoal;
        }

        // Куда двигаться: к цели, пока не в радиусе атаки; иначе точка приказа; иначе стоять.
        private static Vector3? ResolveMove(World w, UnitData u)
        {
            if (u.TargetId is int id && w.Units.TryGetValue(id, out UnitData t) && t.Alive)
            {
                float d = Vector3.Distance(u.Position, t.Position);
                return d <= u.AttackRange + t.Radius ? (Vector3?)null : t.Position;
            }
            return u.MoveGoal;
        }

        private static void Decelerate(UnitData u, float dt)
        {
            u.DesiredVelocity = Vector3.MoveTowards(u.DesiredVelocity, Vector3.zero, u.StoppingAccel * dt);
        }
    }

    // Смерть: HP<=0 -> Alive=false, а ЧТО это значит - зависит от типа юнита и решается ТОЛЬКО здесь.
    // Именно из-за того, что раньше это жило в Health.Die вместе с Destroy, смерть героя запирала игру.
    public sealed class DeathSystem : ISystem
    {
        private readonly World world;
        private readonly IUnitSink sink;
        private readonly List<int> dead = new List<int>();

        public DeathSystem(World world, IUnitSink sink)
        {
            this.world = world;
            this.sink = sink;
        }

        public void Run(float dt)
        {
            dead.Clear();
            foreach (UnitData u in world.Units.Values)
                if (u.Alive && u.Health <= 0f)
                    dead.Add(u.Id);

            foreach (int id in dead)
            {
                if (!world.Units.TryGetValue(id, out UnitData u))
                    continue;

                u.Alive = false;
                u.DesiredVelocity = Vector3.zero;
                u.TargetId = null;

                switch (u.Kind)
                {
                    case UnitKind.Creep:
                        sink.Despawn(id);
                        break;
                    case UnitKind.Hero:
                        sink.Respawn(id); // порт вернёт HP и поставит на базу, снова Alive
                        break;
                    case UnitKind.Throne:
                        break; // ничего не рушим: WinConditionSystem прочитает Alive == false
                }
            }
        }
    }

    // Победа: просто читает Alive тронов. Без событий с payload - смотрит на данные.
    public sealed class WinConditionSystem : ISystem
    {
        private readonly World world;

        public WinConditionSystem(World world)
        {
            this.world = world;
        }

        public void Run(float dt)
        {
            MatchState m = world.Match;
            if (m.Over)
                return;

            foreach (UnitData u in world.Units.Values)
            {
                if (u.Kind == UnitKind.Throne && !u.Alive)
                {
                    m.Over = true;
                    m.Winner = u.Team == Team.Radiant ? Team.Dire : Team.Radiant;
                    return;
                }
            }
        }
    }

    // Спавн волн: система решает КОГДА, фабрика (Unity) - ГДЕ и ЧТО.
    public sealed class SpawnSystem : ISystem
    {
        private readonly World world;
        private readonly IUnitFactory factory;

        public SpawnSystem(World world, IUnitFactory factory)
        {
            this.world = world;
            this.factory = factory;
        }

        public void Run(float dt)
        {
            MatchState m = world.Match;
            m.SpawnTimer -= dt;
            if (m.SpawnTimer > 0f)
                return;

            m.SpawnTimer = m.SpawnInterval;
            factory.SpawnWave();
        }
    }

    // После конца матча: обнулить желаемую скорость всем. Дальше PhysicsWriteSystem применит остановку к телам.
    public sealed class FreezeSystem : ISystem
    {
        private readonly World world;

        public FreezeSystem(World world)
        {
            this.world = world;
        }

        public void Run(float dt)
        {
            foreach (UnitData u in world.Units.Values)
                u.DesiredVelocity = Vector3.zero;
        }
    }
}
