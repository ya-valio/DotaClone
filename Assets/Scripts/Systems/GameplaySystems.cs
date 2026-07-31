using System.Collections.Generic;
using UnityEngine;
using Dota.Core;

namespace Dota.Systems
{
    // Крип-ИИ: держит цель, пока она жива и в агро; иначе берёт ближайшего врага из сенсора; иначе идёт на трон.
    // Никаких OverlapSphere - работает только с данными сенсора (World.Sensed), собранными на границе.
    public sealed class CreepAISystem : ISystem
    {
        public void Run(in Tick ctx)
        {
            World w = ctx.World;
            foreach (UnitData u in w.Units.Values)
            {
                if (u.Kind != UnitKind.Creep || !u.Alive)
                    continue;

                if (!TargetStillValid(w, u))
                {
                    int? next = PickNearestSensedEnemy(w, u);
                    if (next == null)
                    {
                        UnitData throne = w.EnemyThrone(u.Team);
                        next = throne != null ? throne.Id : (int?)null;
                    }
                    u.TargetId = next;
                }
            }
        }

        private static bool TargetStillValid(World w, UnitData u)
        {
            if (u.TargetId is int id && w.Units.TryGetValue(id, out UnitData t) && t.Alive)
                return t.Kind == UnitKind.Throne || Vector3.Distance(u.Position, t.Position) <= u.AggroRange;
            return false;
        }

        private static int? PickNearestSensedEnemy(World w, UnitData u)
        {
            if (!w.Sensed.TryGetValue(u.Id, out List<int> ids))
                return null;

            int? best = null;
            float bestDist = float.PositiveInfinity;
            foreach (int id in ids)
            {
                if (!w.Units.TryGetValue(id, out UnitData other) || !other.Alive)
                    continue;
                if (other.Team == u.Team || other.Kind == UnitKind.Throne)
                    continue;

                float d = Vector3.Distance(u.Position, other.Position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = id;
                }
            }
            return best;
        }
    }

    // Бой: если цель врага в радиусе атаки и кулдаун готов - урон. Единственное место, где HP убывает.
    public sealed class CombatSystem : ISystem
    {
        public void Run(in Tick ctx)
        {
            foreach (UnitData u in ctx.World.Units.Values)
            {
                u.WantsAttackAnim = false;

                if (u.AttackTimer > 0f)
                    u.AttackTimer -= ctx.Dt;

                if (!u.Alive || u.TargetId == null)
                    continue;

                int id = u.TargetId.Value;
                if (!ctx.World.Units.TryGetValue(id, out UnitData target) || !target.Alive)
                {
                    u.TargetId = null;
                    continue;
                }

                if (target.Team == u.Team)
                {
                    u.TargetId = null;
                    continue;
                }

                if (Vector3.Distance(u.Position, target.Position) > u.AttackRange)
                    continue; // не в радиусе - подойти должна MovementSystem

                if (u.AttackTimer > 0f)
                    continue;

                u.AttackTimer = u.AttackCooldown;
                u.WantsAttackAnim = true;
                target.Health -= u.AttackDamage;
            }
        }
    }

    // Движение: ОДИН код для всех юнитов. Раньше это были почти дословно одинаковые HeroMovement и CreepMovement.
    // Разница "герой против крипа" уехала в то, КТО выставил цель (PlayerCommandSystem против CreepAISystem).
    public sealed class MovementSystem : ISystem
    {
        public void Run(in Tick ctx)
        {
            foreach (UnitData u in ctx.World.Units.Values)
            {
                if (!u.Alive)
                {
                    Decelerate(u, ctx.Dt);
                    continue;
                }

                Vector3? goal = ResolveGoal(ctx.World, u);
                if (goal == null)
                {
                    Decelerate(u, ctx.Dt);
                    continue;
                }

                Vector3 flat = goal.Value - u.Position;
                flat.y = 0f;

                if (flat.magnitude < 0.1f)
                {
                    Decelerate(u, ctx.Dt);
                    continue;
                }

                Vector3 dir = flat.normalized;
                u.FacingYaw = Quaternion.LookRotation(dir).eulerAngles.y;

                Vector3 target = dir * u.MoveSpeed;
                u.DesiredVelocity = Vector3.MoveTowards(u.DesiredVelocity, target, u.Acceleration * ctx.Dt);
            }
        }

        private static Vector3? ResolveGoal(World w, UnitData u)
        {
            if (u.TargetId is int id && w.Units.TryGetValue(id, out UnitData t) && t.Alive)
            {
                float d = Vector3.Distance(u.Position, t.Position);
                return d <= u.AttackRange ? (Vector3?)null : t.Position; // в радиусе атаки - стоим и бьём
            }
            return u.MoveGoal; // иначе идём в точку приказа игрока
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
        private readonly IUnitSink sink;
        private readonly List<int> dead = new List<int>();

        public DeathSystem(IUnitSink sink)
        {
            this.sink = sink;
        }

        public void Run(in Tick ctx)
        {
            dead.Clear();
            foreach (UnitData u in ctx.World.Units.Values)
                if (u.Alive && u.Health <= 0f)
                    dead.Add(u.Id);

            foreach (int id in dead)
            {
                if (!ctx.World.Units.TryGetValue(id, out UnitData u))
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
        public void Run(in Tick ctx)
        {
            MatchState m = ctx.World.Match;
            if (m.Over)
                return;

            foreach (UnitData u in ctx.World.Units.Values)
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
        private readonly IUnitFactory factory;

        public SpawnSystem(IUnitFactory factory)
        {
            this.factory = factory;
        }

        public void Run(in Tick ctx)
        {
            MatchState m = ctx.World.Match;
            m.SpawnTimer -= ctx.Dt;
            if (m.SpawnTimer > 0f)
                return;

            m.SpawnTimer = m.SpawnInterval;
            factory.SpawnWave();
        }
    }

    // После конца матча: обнулить желаемую скорость всем. Дальше PhysicsWriteSystem применит остановку к телам.
    public sealed class FreezeSystem : ISystem
    {
        public void Run(in Tick ctx)
        {
            foreach (UnitData u in ctx.World.Units.Values)
                u.DesiredVelocity = Vector3.zero;
        }
    }
}
