using PocketKit.Events;
using PocketKit.Simulation;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace PocketKit.DI
{
    public static class PocketKitContainerExtensions
    {
        /// <summary>Registers a singleton <see cref="IEventBus"/> that logs throwing handlers to the Unity console.</summary>
        public static RegistrationBuilder RegisterEventBus(this IContainerBuilder builder)
        {
            return builder.Register<IEventBus>(_ => new EventBus(Debug.LogException), Lifetime.Singleton);
        }

        /// <summary>
        /// Registers <see cref="GameClock"/>, <see cref="SimulationRunner"/> and the
        /// <see cref="SimulationTicker"/> that runs it every frame.
        /// </summary>
        public static void RegisterSimulation(this IContainerBuilder builder, int tickRate, int maxTicksPerFrame)
        {
            builder.Register<GameClock>(_ => new GameClock(tickRate, maxTicksPerFrame), Lifetime.Singleton);
            // Built by hand: under high managed stripping a constructor that only reflection calls is removed,
            // and the engine-free runner cannot carry a [Preserve] of its own.
            builder.Register<SimulationRunner>(
                resolver => new SimulationRunner(resolver.Resolve<GameClock>()), Lifetime.Singleton);
            builder.RegisterEntryPoint<SimulationTicker>();
        }

        /// <summary>
        /// Registers a system and adds it to the <see cref="SimulationRunner"/> once the container is built.
        /// </summary>
        public static RegistrationBuilder RegisterSimulationSystem<TSystem>(this IContainerBuilder builder)
            where TSystem : class, ISimulationSystem
        {
            // VContainer can't resolve an empty collection, so systems are added one by one
            // instead of injecting IEnumerable<ISimulationSystem> into the runner.
            builder.RegisterBuildCallback(container =>
                container.Resolve<SimulationRunner>().Add(container.Resolve<TSystem>()));

            return builder.Register<TSystem>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
        }
    }
}
