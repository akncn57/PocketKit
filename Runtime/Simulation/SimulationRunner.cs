using System;
using System.Collections.Generic;

namespace PocketKit.Simulation
{
    /// <summary>
    /// The single gameplay loop. Asks the <see cref="GameClock"/> how many ticks are due
    /// and runs every registered system once per tick, ordered by <see cref="ISimulationSystem.Order"/>.
    /// </summary>
    public sealed class SimulationRunner
    {
        private readonly GameClock _clock;
        private readonly List<ISimulationSystem> _systems = new();
        private bool _isTicking;

        public SimulationRunner(GameClock clock)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        }

        /// <summary>Ticks run so far. Also the index of the next tick.</summary>
        public long CurrentTick { get; private set; }

        public void Add(ISimulationSystem system)
        {
            if (system == null)
                throw new ArgumentNullException(nameof(system));
            ThrowIfTicking();

            if (_systems.Contains(system))
                return;

            // Insert after the last system with the same or a lower order,
            // so systems with equal order keep their registration order.
            var index = _systems.FindLastIndex(existing => existing.Order <= system.Order) + 1;
            _systems.Insert(index, system);
        }

        public bool Remove(ISimulationSystem system)
        {
            ThrowIfTicking();
            return _systems.Remove(system);
        }

        /// <summary>Feeds one real frame delta to the clock and runs the ticks it is due.</summary>
        /// <returns>Number of ticks run.</returns>
        public int Step(double realDeltaTime)
        {
            var ticks = _clock.Advance(realDeltaTime);
            for (var i = 0; i < ticks; i++)
                RunTick();

            return ticks;
        }

        /// <summary>Runs exactly one tick, ignoring the clock. For tests, replays and headless runs.</summary>
        public void RunTick()
        {
            _isTicking = true;
            try
            {
                for (var i = 0; i < _systems.Count; i++)
                    _systems[i].Tick(CurrentTick);
            }
            finally
            {
                _isTicking = false;
            }

            CurrentTick++;
        }

        private void ThrowIfTicking()
        {
            if (_isTicking)
                throw new InvalidOperationException("Systems can't be added or removed while a tick is running.");
        }
    }
}
