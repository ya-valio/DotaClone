using UnityEngine;
using Dota.Core;
using Dota.Systems;

namespace Dota.Adapters
{
    // Единственное место, где есть new: собирает мир, усыновляет placed-юниты, строит системы и заводит петлю.
    // Порядок систем в массиве и есть документация к кадру.
    public sealed class Bootstrap : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] private GameLoop loop;
        [SerializeField] private UnitFactory factory;
        [SerializeField] private PlayerInputAdapter playerInput;
        [SerializeField] private GameResultUI resultUI;

        [Header("Placed units")]
        [SerializeField] private UnitBody heroBody;
        [SerializeField] private Transform radiantThrone;
        [SerializeField] private Transform direThrone;

        [Header("Stats (ScriptableObject)")]
        [SerializeField] private UnitStats heroStats;
        [SerializeField] private UnitStats throneStats;

        private void Awake()
        {
            World world = new World();
            Bindings bindings = new Bindings();

            factory.Init(world, bindings);
            bindings.PlayerInput = playerInput;

            // Усыновляем то, что уже расставлено в сцене.
            if (heroBody != null)
                bindings.HeroId = factory.RegisterBody(heroBody, heroStats, UnitKind.Hero, Team.Radiant);
            if (radiantThrone != null)
                factory.RegisterStatic(radiantThrone, throneStats, UnitKind.Throne, Team.Radiant);
            if (direThrone != null)
                factory.RegisterStatic(direThrone, throneStats, UnitKind.Throne, Team.Dire);

            // Герой не толкает крипов: разводим по слоям и отключаем их взаимную коллизию.
            int heroLayer = LayerMask.NameToLayer("Hero");
            int creepLayer = LayerMask.NameToLayer("Creep");
            if (heroLayer >= 0 && creepLayer >= 0)
                Physics.IgnoreLayerCollision(heroLayer, creepLayer, true);
            if (heroBody != null && heroLayer >= 0)
                heroBody.gameObject.layer = heroLayer;

            PhysicsWriteSystem write = new PhysicsWriteSystem(world, bindings);

            ISystem[] fixedSystems =
            {
                new PhysicsReadSystem(world, bindings), // вход:    физика -> данные
                new CreepAISystem(world),               // правило: выбор цели крипами
                new CombatSystem(world),                // правило: урон
                new MovementSystem(world),              // правило: желаемая скорость
                write,                                  // выход:   данные -> тела
                new DeathSystem(world, factory),        // правило: смысл смерти по типу
                new SpawnSystem(world, factory),        // правило: волны крипов
                new WinConditionSystem(world)           // правило: конец матча
            };

            ISystem[] frameSystems =
            {
                new PlayerCommandSystem(world, bindings), // вход:  приказ игрока
                new ViewSyncSystem(world, bindings),      // выход: данные -> аниматоры
                new MatchEndView(world, resultUI)         // выход: экран результата
            };

            ISystem[] endedSystems =
            {
                new FreezeSystem(world), // всех остановить
                write                    // и применить остановку к телам
            };

            GameManager game = new GameManager(world, fixedSystems, frameSystems, endedSystems);
            loop.Bind(game);
        }
    }
}
