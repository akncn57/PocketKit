using System;
using NUnit.Framework;
using PocketKit.TrustedTime;
using PocketKit.TrustedTime.DI;
using PocketKit.TrustedTime.Unity;
using UnityEngine;
using VContainer;

namespace PocketKit.Tests
{
    public sealed class TrustedTimeContainerTests
    {
        private const string Url = "https://example.com";

        [Test]
        public void RegisterTrustedTime_AsksAtTheStartAndSharesOneClock()
        {
            var server = new FakeServerTime();
            var container = Build(server);

            try
            {
                var clock = container.Resolve<ITrustedClock>();
                Assert.That(server.Asked, Is.EqualTo(1));

                server.Answer(1_800_000_000L);

                Assert.That(clock.IsVerified, Is.True);
                Assert.That(container.Resolve<ITrustedClock>(), Is.SameAs(clock));
                Assert.That(Apps(), Is.EqualTo(1));
            }
            finally
            {
                container.Dispose();
            }

            Assert.That(Apps(), Is.Zero, "The hidden object goes with the scope.");
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("http://example.com")]
        public void AnAddressWithoutHttps_IsRefused(string url)
        {
            Assert.Throws<ArgumentException>(() => new ContainerBuilder().RegisterTrustedTime(url));
        }

        [Test]
        public void ATimeoutOfNothing_IsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ContainerBuilder().RegisterTrustedTime(Url, 0));
        }

        [Test]
        public void PlayerPrefsMemory_KeepsTheTime()
        {
            const string Key = "pocketkit.tests.trusted-time";

            try
            {
                Assert.That(new PlayerPrefsTrustedTimeMemory(Key).Load(), Is.Zero);
                new PlayerPrefsTrustedTimeMemory(Key).Save(4_000_000_000L);
                Assert.That(new PlayerPrefsTrustedTimeMemory(Key).Load(), Is.EqualTo(4_000_000_000L));
            }
            finally
            {
                PlayerPrefs.DeleteKey(Key);
            }
        }

        private static IObjectResolver Build(IServerTime server)
        {
            var builder = new ContainerBuilder();
            builder.RegisterInstance(server);
            builder.RegisterInstance<ITrustedTimeMemory>(new InMemoryTrustedTimeMemory());
            builder.RegisterTrustedTime(Url);
            return builder.Build();
        }

        private static int Apps() => Resources.FindObjectsOfTypeAll<TrustedTimeApp>().Length;
    }
}
