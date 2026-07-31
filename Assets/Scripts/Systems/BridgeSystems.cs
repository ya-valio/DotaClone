using System.Collections.Generic;
using Dota.Core;

namespace Dota.Systems
{
    // ВХОД: перелить позицию тел из физики в данные мира.
    public sealed class PhysicsReadSystem : ISystem
    {
        private readonly World world;
        private readonly Bindings bindings;

        public PhysicsReadSystem(World world, Bindings bindings)
        {
            this.world = world;
            this.bindings = bindings;
        }

        public void Run(float dt)
        {
            foreach (KeyValuePair<int, IBody> kv in bindings.Bodies)
            {
                if (!world.Units.TryGetValue(kv.Key, out UnitData u))
                    continue;

                u.Position = kv.Value.Position;
            }
        }
    }

    // ВХОД: приказ игрока (кадровый). Ставит намерения на данные героя.
    public sealed class PlayerCommandSystem : ISystem
    {
        private readonly World world;
        private readonly Bindings bindings;

        public PlayerCommandSystem(World world, Bindings bindings)
        {
            this.world = world;
            this.bindings = bindings;
        }

        public void Run(float dt)
        {
            if (world.Match.Over || bindings.PlayerInput == null)
                return;
            if (!world.Units.TryGetValue(bindings.HeroId, out UnitData hero) || !hero.Alive)
                return;

            PlayerCommand cmd = bindings.PlayerInput.Read();

            if (cmd.Move)
            {
                hero.MoveGoal = cmd.MovePoint;
                hero.TargetId = null;
            }
            if (cmd.Attack && cmd.AttackTargetId is int tid)
            {
                hero.TargetId = tid;
                hero.MoveGoal = null;
            }
        }
    }

    // ВЫХОД: отдать желаемую скорость и поворот телам.
    public sealed class PhysicsWriteSystem : ISystem
    {
        private readonly World world;
        private readonly Bindings bindings;

        public PhysicsWriteSystem(World world, Bindings bindings)
        {
            this.world = world;
            this.bindings = bindings;
        }

        public void Run(float dt)
        {
            foreach (KeyValuePair<int, IBody> kv in bindings.Bodies)
            {
                if (!world.Units.TryGetValue(kv.Key, out UnitData u))
                    continue;
                kv.Value.Apply(u.DesiredVelocity, u.FacingYaw);
            }
        }
    }
    
    //model
    //controller
    //view

    // ВЫХОД: погнать данные в Animator каждого юнита.
    public sealed class ViewSyncSystem : ISystem
    {
        private readonly World world;
        private readonly Bindings bindings;

        public ViewSyncSystem(World world, Bindings bindings)
        {
            this.world = world;
            this.bindings = bindings;
        }

        public void Run(float dt)
        {
            foreach (KeyValuePair<int, IUnitView> kv in bindings.Views)
            {
                if (world.Units.TryGetValue(kv.Key, out UnitData u))
                {
                    kv.Value.Render(u);
                    u.WantsAttackAnim = false; // одноразовый триггер: гасим сразу после показа, чтобы не сработал дважды
                }
            }
        }
    }

    // ВЫХОД: экран результата. Читает MatchState, показывает панель один раз. Без событий.
    public sealed class MatchEndView : ISystem
    {
        private readonly World world;
        private readonly GameResultUI ui;
        private bool shown;

        public MatchEndView(World world, GameResultUI ui)
        {
            this.world = world;
            this.ui = ui;
        }

        public void Run(float dt)
        {
            if (shown || !world.Match.Over || ui == null)
                return;

            shown = true;

            // Radiant - команда игрока: победа, если пал трон Dire.
            if (world.Match.Winner == Team.Radiant)
                ui.ShowVictory();
            else
                ui.ShowDefeat();
        }
    }
}
