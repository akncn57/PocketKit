using PocketKit.Simulation;
using UnityEngine;
using UnityEngine.Scripting;
using VContainer.Unity;

namespace PocketKit.DI
{
    /// <summary>
    /// Drives <see cref="SimulationRunner"/> from Unity's player loop with unscaled time,
    /// so Time.timeScale never touches the simulation.
    /// </summary>
    public sealed class SimulationTicker : ITickable
    {
        private readonly SimulationRunner _runner;

        // VContainer calls it through reflection only; without this, high managed stripping removes it.
        [Preserve]
        public SimulationTicker(SimulationRunner runner)
        {
            _runner = runner;
        }

        public void Tick()
        {
            _runner.Step(Time.unscaledDeltaTime);
        }
    }
}
