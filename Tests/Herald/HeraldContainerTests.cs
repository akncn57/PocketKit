using System.Collections.Generic;
using PocketKit.Herald.DI;
using PocketKit.Herald;
using NUnit.Framework;
using VContainer;
using Object = UnityEngine.Object;

namespace PocketKit.Tests
{
    public class HeraldContainerTests
    {
        private HeraldLineup _lineup;
        private FakeStage _stage;
        private IObjectResolver _container;

        [SetUp]
        public void SetUp()
        {
            _lineup = HeraldLineup.Create(new[]
            {
                new HeraldLineupEntry("a", HeraldActKind.Reward),
                new HeraldLineupEntry("b", HeraldActKind.Reward)
            });

            _stage = new FakeStage();
        }

        [TearDown]
        public void TearDown()
        {
            _container?.Dispose();
            Object.DestroyImmediate(_lineup);
        }

        [Test]
        public void BuildsWithoutActs()
        {
            Build(builder => { });

            Assert.That(_container.Resolve<HeraldQueue>().Acts, Is.Empty);
        }

        [Test]
        public void CollectsTheRegisteredActsInLineupOrder()
        {
            var log = new List<string>();
            var a = new FakeAct("a", log);
            var b = new OtherFakeAct("b", log);

            Build(builder =>
            {
                builder.RegisterInstance<IHeraldAct>(b);
                builder.RegisterInstance<IHeraldAct>(a);
            });

            var acts = _container.Resolve<HeraldQueue>().Acts;
            Assert.That(acts, Is.EqualTo(new IHeraldAct[] { a, b }));
        }

        [Test]
        public void TheEntryPointBeginsAVisitAndTheScopeStopsTheQueue()
        {
            var a = new FakeAct("a");
            Build(builder => builder.RegisterInstance<IHeraldAct>(a));
            var queue = _container.Resolve<HeraldQueue>();

            new HeraldEntryPoint(queue).Start();
            Assert.That(a.IsOpen, Is.True);
            Assert.That(queue.Visit, Is.EqualTo(1));

            _container.Dispose();
            _container = null;
            Assert.That(a.IsOpen, Is.False);
        }

        private void Build(System.Action<IContainerBuilder> configure)
        {
            var builder = new ContainerBuilder();
            // The entry point is left out: outside a LifetimeScope it would wait for the player loop.
            builder.RegisterHerald(_lineup, beginOnStart: false);
            builder.RegisterInstance<IHeraldStage>(_stage);
            builder.RegisterInstance<IHeraldMemory>(new InMemoryHeraldMemory());
            configure(builder);
            _container = builder.Build();
        }
    }
}
