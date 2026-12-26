namespace PocketKit.Simulation
{
    /// <summary>
    /// A gameplay system run by <see cref="SimulationRunner"/> once per fixed tick, instead of its own Update.
    /// </summary>
    public interface ISimulationSystem
    {
        /// <summary>
        /// Lower runs first; systems with the same order run in the order they were added.
        /// Each game defines its own order constants, leaving gaps for new systems.
        /// </summary>
        int Order { get; }

        /// <param name="tick">Index of the tick being run, starting at 0. Its length is <see cref="GameClock.TickDuration"/>.</param>
        void Tick(long tick);
    }
}
