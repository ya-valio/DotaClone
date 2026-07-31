using System.Collections.Generic;
using UnityEngine;

namespace Dota.Core
{
    // Тело: вход (позиция из физики, кто в сенсоре) и выход (скорость, поворот).
    // Реализуется тонким MonoBehaviour. Никакой игровой логики за портом нет.
    public interface IBody
    {
        Vector3 Position { get; }
        IReadOnlyList<int> Sensed { get; }
        void Apply(Vector3 velocity, float yaw);
    }

    // Вью: только выход - гонит данные в Animator.
    public interface IUnitView
    {
        void Render(UnitData data);
    }

    // Ввод игрока: только вход. Камера и рейкасты живут в реализации, на границе.
    public interface IPlayerInput
    {
        PlayerCommand Read();
    }

    // Рождение юнитов. Instantiate и префабы - за портом.
    public interface IUnitFactory
    {
        void SpawnWave();
    }

    // Утилизация / возрождение. Destroy и репозиция тела - за портом.
    public interface IUnitSink
    {
        void Despawn(int id);
        void Respawn(int id);
    }
}
