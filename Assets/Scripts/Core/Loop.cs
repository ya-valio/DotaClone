namespace Dota.Core
{
    // Контекст одного тика: мир + шаг времени. Передаётся системам по ссылке.
    public readonly struct Tick
    {
        public readonly World World;
        public readonly float Dt;

        public Tick(World world, float dt)
        {
            World = world;
            Dt = dt;
        }
    }

    // Одна система = одна ответственность. Читает вход и данные, мутирует данные.
    public interface ISystem
    {
        void Run(in Tick ctx);
    }

    // "Полноценный контроллер": держит мир и конвейеры систем, сам ничего не тикает.
    // Tick ему даёт отдельный MonoBehaviour (GameLoop).
    public sealed class GameManager
    {
        private readonly World world;
        private readonly ISystem[] fixedSystems; // физика / бой / смерть - фиксированный шаг
        private readonly ISystem[] frameSystems; // ввод / вью - кадровый шаг
        private readonly ISystem[] endedSystems; // что крутится после конца матча

        public GameManager(World world, ISystem[] fixedSystems, ISystem[] frameSystems, ISystem[] endedSystems)
        {
            this.world = world;
            this.fixedSystems = fixedSystems;
            this.frameSystems = frameSystems;
            this.endedSystems = endedSystems;
        }

        public void FixedTick(float dt)
        {
            // Конец матча = смена набора систем, а не флаг GameEnded в каждом мувере.
            ISystem[] pipeline = world.Match.Over ? endedSystems : fixedSystems;
            Tick ctx = new Tick(world, dt);
            for (int i = 0; i < pipeline.Length; i++)
                pipeline[i].Run(in ctx);
        }

        public void FrameTick(float dt)
        {
            Tick ctx = new Tick(world, dt);
            for (int i = 0; i < frameSystems.Length; i++)
                frameSystems[i].Run(in ctx);
        }
    }
}
