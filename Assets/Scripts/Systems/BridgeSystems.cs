using System.Collections.Generic;
using Dota.Core;

namespace Dota.Systems
{
    // ВХОД: перелить физику (позицию тел) и сенсоры в данные мира.
    public sealed class PhysicsReadSystem : ISystem
    {
        private readonly Bindings bindings;

        public PhysicsReadSystem(Bindings bindings)
        {
            this.bindings = bindings;
        }

        public void Run(in Tick ctx)
        {
            foreach (KeyValuePair<int, IBody> kv in bindings.Bodies)
            {
                if (!ctx.World.Units.TryGetValue(kv.Key, out UnitData u))
                    continue;

                u.Position = kv.Value.Position;

                if (!ctx.World.Sensed.TryGetValue(kv.Key, out List<int> buffer))
                {
                    buffer = new List<int>();
                    ctx.World.Sensed[kv.Key] = buffer;
                }
                buffer.Clear();
                buffer.AddRange(kv.Value.Sensed);
            }
        }
    }

    // ВХОД: приказ игрока (кадровый). Ставит намерения на данные героя.
    public sealed class PlayerCommandSystem : ISystem
    {
        private readonly Bindings bindings;

        public PlayerCommandSystem(Bindings bindings)
        {
            this.bindings = bindings;
        }

        public void Run(in Tick ctx)
        {
            if (ctx.World.Match.Over || bindings.PlayerInput == null)
                return;
            if (!ctx.World.Units.TryGetValue(bindings.HeroId, out UnitData hero) || !hero.Alive)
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
        private readonly Bindings bindings;

        public PhysicsWriteSystem(Bindings bindings)
        {
            this.bindings = bindings;
        }

        public void Run(in Tick ctx)
        {
            foreach (KeyValuePair<int, IBody> kv in bindings.Bodies)
            {
                if (!ctx.World.Units.TryGetValue(kv.Key, out UnitData u))
                    continue;
                kv.Value.Apply(u.DesiredVelocity, u.FacingYaw);
            }
        }
    }

    // ВЫХОД: погнать данные в Animator каждого юнита.
    public sealed class ViewSyncSystem : ISystem
    {
        private readonly Bindings bindings;

        public ViewSyncSystem(Bindings bindings)
        {
            this.bindings = bindings;
        }

        public void Run(in Tick ctx)
        {
            foreach (KeyValuePair<int, IUnitView> kv in bindings.Views)
            {
                if (ctx.World.Units.TryGetValue(kv.Key, out UnitData u))
                    kv.Value.Render(u);
            }
        }
    }

    // ВЫХОД: экран результата. Читает MatchState, показывает панель один раз. Без событий.
    public sealed class MatchEndView : ISystem
    {
        private readonly GameResultUI ui;
        private bool shown;

        public MatchEndView(GameResultUI ui)
        {
            this.ui = ui;
        }

        public void Run(in Tick ctx)
        {
            if (shown || !ctx.World.Match.Over || ui == null)
                return;

            shown = true;

            // Radiant - команда игрока: победа, если пал трон Dire.
            if (ctx.World.Match.Winner == Team.Radiant)
                ui.ShowVictory();
            else
                ui.ShowDefeat();
        }
    }
}
