using System;

namespace PocketKit.Simulation
{
    /// <summary>
    /// Turns real frame time into a whole number of fixed simulation ticks.
    /// Pause and game speed live here instead of Time.timeScale, so menus and UI tweens
    /// keep running while the game is paused.
    /// </summary>
    /// <remarks>
    /// The simulation only ever sees whole ticks, never the frame delta, so the same commands
    /// on the same ticks always give the same result (replays, tests, solvers).
    /// </remarks>
    public sealed class GameClock
    {
        // Real deltas are floats, so a frame that is exactly one tick long can land a hair short of it.
        private const double TickEpsilon = 1e-9;

        private readonly double _tickDuration;
        private double _accumulator;

        /// <param name="tickRate">Simulation ticks per gameplay second.</param>
        /// <param name="maxTicksPerFrame">
        /// Ticks a single frame may run. Time beyond it is dropped after a long hitch (loading, breakpoint)
        /// instead of piling up into a catch-up spiral.
        /// </param>
        public GameClock(int tickRate, int maxTicksPerFrame)
        {
            if (tickRate <= 0)
                throw new ArgumentOutOfRangeException(nameof(tickRate), tickRate, "Must be positive.");
            if (maxTicksPerFrame <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxTicksPerFrame), maxTicksPerFrame, "Must be positive.");

            TickRate = tickRate;
            MaxTicksPerFrame = maxTicksPerFrame;
            _tickDuration = 1.0 / tickRate;
        }

        public int TickRate { get; }
        public int MaxTicksPerFrame { get; }

        /// <summary>Gameplay seconds one tick covers.</summary>
        public double TickDuration => _tickDuration;

        public bool IsPaused { get; private set; }
        public float TimeScale { get; private set; } = 1f;

        /// <summary>
        /// How far gameplay time is into the next tick, from 0 to 1.
        /// Views use it to interpolate between the last two tick states.
        /// </summary>
        public float Alpha => (float)(_accumulator / _tickDuration);

        public void SetPaused(bool isPaused)
        {
            IsPaused = isPaused;
        }

        public void SetTimeScale(float timeScale)
        {
            if (float.IsNaN(timeScale) || float.IsInfinity(timeScale) || timeScale < 0f)
                throw new ArgumentOutOfRangeException(nameof(timeScale), timeScale, "Must be a finite, non-negative number.");

            TimeScale = timeScale;
        }

        /// <summary>Adds a real frame delta and returns how many ticks to run this frame.</summary>
        public int Advance(double realDeltaTime)
        {
            if (IsPaused || TimeScale <= 0f || !(realDeltaTime > 0.0))
                return 0;

            _accumulator += realDeltaTime * TimeScale;

            var dueTicks = (long)((_accumulator + TickEpsilon) / _tickDuration);
            _accumulator = Math.Max(0.0, _accumulator - dueTicks * _tickDuration);

            return (int)Math.Min(dueTicks, MaxTicksPerFrame);
        }

        /// <summary>Drops the partial tick, e.g. when a level restarts.</summary>
        public void Reset()
        {
            _accumulator = 0.0;
        }
    }
}
