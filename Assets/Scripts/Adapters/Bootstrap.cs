using UnityEngine;
using Dota.Core;
using Dota.Systems;

namespace Dota.Adapters
{
    // Единственное место, где есть new: собирает мир, системы и заводит петлю.
    // Порядок систем в массиве и есть документация к игре.
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField] private GameLoop loop;
        [SerializeField] private UnitFactory factory;
        [SerializeField] private PlayerInputAdapter playerInput;
        [SerializeField] private GameResultUI resultUI;

        private void Awake()
        {
            World world = new World();
            Bindings bindings = new Bindings();

            factory.Init(world, bindings);
            bindings.PlayerInput = playerInput;
            factory.SpawnInitialUnits();

            PhysicsWriteSystem write = new PhysicsWriteSystem(bindings);

            ISystem[] fixedSystems =
            {
                new PhysicsReadSystem(bindings), // вход:    физика -> данные
                new CreepAISystem(),             // правило: выбор цели крипами
                new CombatSystem(),              // правило: урон
                new MovementSystem(),            // правило: желаемая скорость
                write,                           // выход:   данные -> тела
                new DeathSystem(factory),        // правило: смысл смерти по типу
                new SpawnSystem(factory),        // правило: волны
                new WinConditionSystem()         // правило: конец матча
            };

            ISystem[] frameSystems =
            {
                new PlayerCommandSystem(bindings), // вход:  приказ игрока
                new ViewSyncSystem(bindings),      // выход: данные -> аниматоры
                new MatchEndView(resultUI)         // выход: экран результата
            };

            ISystem[] endedSystems =
            {
                new FreezeSystem(), // всех остановить
                write               // и применить остановку к телам
            };

            GameManager game = new GameManager(world, fixedSystems, frameSystems, endedSystems);
            loop.Bind(game);
        }
    }
}
