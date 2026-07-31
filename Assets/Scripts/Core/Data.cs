using System.Collections.Generic;
using UnityEngine;

namespace Dota.Core
{
    public enum Team { Radiant, Dire }

    public enum UnitKind { Hero, Creep, Throne }

    // Чистые данные одного юнита. Ни одной ссылки на MonoBehaviour.
    // sim ЧИТАЕТ Position (вход от физики) и ПИШЕТ DesiredVelocity / FacingYaw / WantsAttackAnim (выход телу и вью).
    
    //entity
    // - health
    // - damage
    // - isDead
    //CheckHealthSystem -> entities.GetAll<HealthComponent>().NoneOf<DeadComponent> 
    public sealed class UnitData
    {
        public int Id;
        public Team Team;
        public UnitKind Kind;

        public float MaxHealth;
        public float Health;
        public bool Alive = true;

        public Vector3 Position;        // вход: куда физика проинтегрировала тело
        public Vector3 DesiredVelocity; // выход: какую горизонтальную скорость тело должно принять
        public float FacingYaw;         // выход: куда развернуться

        public float MoveSpeed;
        public float Acceleration;
        public float StoppingAccel;

        public float AttackRange;
        public float AttackDamage;
        public float AttackCooldown;
        public float AttackTimer;
        public float AggroRange;
        public float Radius;      // «толщина» цели: для крупного объекта (трона) радиус атаки меряется до поверхности, а не до центра. Юниты - 0.

        public int? TargetId;     // кого бить (герой - по клику, крип - по агро / трон)
        public Vector3? MoveGoal; // куда идти, если цели нет (точка приказа игрока)

        public bool WantsAttackAnim; // выход для вью, живёт один тик
    }

    public sealed class MatchState
    {
        public bool Over;
        public Team? Winner;
        public float SpawnTimer;
        public float SpawnInterval = 10f;
    }

    // Весь игровой мир как данные. Системы работают только с этим.
    public sealed class World
    {
        public readonly Dictionary<int, UnitData> Units = new Dictionary<int, UnitData>();
        public readonly MatchState Match = new MatchState();

        private int nextId = 1;

        public UnitData Add(UnitData unit)
        {
            unit.Id = nextId++;
            Units[unit.Id] = unit;
            return unit;
        }

        public void Remove(int id)
        {
            Units.Remove(id);
        }

        public UnitData EnemyThrone(Team of)
        {
            foreach (UnitData u in Units.Values)
                if (u.Kind == UnitKind.Throne && u.Team != of)
                    return u;
            return null;
        }
    }

    // Приказ игрока за один кадр. Рейкасты уже сделаны на границе - здесь только результат.
    public struct PlayerCommand
    {
        public bool Move;
        public Vector3 MovePoint;
        public bool Attack;
        public int? AttackTargetId;
    }

    // Реестр "id -> порт". Мост между чистыми данными и Unity-адаптерами.
    public sealed class Bindings
    {
        public readonly Dictionary<int, IBody> Bodies = new Dictionary<int, IBody>();
        public readonly Dictionary<int, IUnitView> Views = new Dictionary<int, IUnitView>();
        public IPlayerInput PlayerInput;
        public int HeroId;
    }
}
