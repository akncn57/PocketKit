using System.Collections.Generic;
using PocketKit.DI;
using PocketKit.Events;
using PocketKit.Simulation;
using NUnit.Framework;
using VContainer;

namespace PocketKit.Tests
{
    public class PocketKitContainerExtensionsTests
    {
        public sealed class TickLog
        {
            public List<string> Entries { get; } = new();
        }

        public sealed class LateSystem : ISimulationSystem
        {
            private readonly TickLog _log;
            public LateSystem(TickLog log) => _log = log;
            public int Order => 200;
            public void Tick(long tick) => _log.Entries.Add("late");
        }

        public sealed class EarlySystem : ISimulationSystem
        {
            private readonly TickLog _log;
            public EarlySystem(TickLog log) => _log = log;
            public int Order => 100;
            public void Tick(long tick) => _log.Entries.Add("early");
        }

        [Test]
        public void RegisterSimulationSystem_AddsSystemsToRunnerInOrder()
        {
            var builder = new ContainerBuilder();
            builder.Register<TickLog>(Lifetime.Singleton);
            builder.RegisterInstance(new GameClock(4, 5));
            builder.Register<SimulationRunner>(Lifetime.Singleton);
            builder.RegisterSimulationSystem<LateSystem>();
            builder.RegisterSimulationSystem<EarlySystem>();

            using var container = builder.Build();
            container.Resolve<SimulationRunner>().RunTick();

            CollectionAssert.AreEqual(new[] { "early", "late" }, container.Resolve<TickLog>().Entries);
        }

        [Test]
        public void RegisterEventBus_ResolvesOneSharedBus()
        {
            var builder = new ContainerBuilder();
            builder.RegisterEventBus();

            using var container = builder.Build();

            Assert.IsInstanceOf<EventBus>(container.Resolve<IEventBus>());
            Assert.AreSame(container.Resolve<IEventBus>(), container.Resolve<IEventBus>());
        }
    }
}
