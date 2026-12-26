using System;
using System.Collections.Generic;
using System.Linq;
using PocketKit.Analytics;
using PocketKit.Analytics.DI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace PocketKit.Tests
{
    public sealed class AnalyticsServiceTests
    {
        private FakeSender _sender;

        [SetUp]
        public void SetUp() => _sender = new FakeSender();

        [Test]
        public void BeforeTheSenderIsReady_EverythingWaitsAndKeepsItsOrder()
        {
            var service = new AnalyticsService(_sender);
            service.SetUserId("p1");
            service.Log(new AnalyticsEvent("first"));
            service.SetProperty("build", "dev");
            service.Log(new AnalyticsEvent("second"));

            Assert.That(_sender.Calls, Is.Empty);

            _sender.Answer(true);

            Assert.That(_sender.Calls, Is.EqualTo(new[] { "player p1", "first", "build=dev", "second" }));
        }

        [Test]
        public void Ready_SendsAtOnce()
        {
            var service = Ready();

            service.Log(new AnalyticsEvent("run_end").With("kills", 12));

            Assert.That(_sender.Calls, Is.EqualTo(new[] { "run_end (kills=12)" }));
        }

        [Test]
        public void SenderThatCannotStart_MakesTheServiceSilent()
        {
            var service = new AnalyticsService(_sender);
            service.Log(new AnalyticsEvent("early"));

            _sender.Answer(false);
            service.Log(new AnalyticsEvent("late"));
            _sender.Answer(true);

            Assert.That(_sender.Calls, Is.Empty);
        }

        [Test]
        public void TooManyWaiting_DropsTheOldestEventsButNoProperty()
        {
            var service = new AnalyticsService(_sender);
            service.SetProperty("build", "dev");

            for (var i = 0; i < AnalyticsService.MaxWaiting + 2; i++)
                service.Log(new AnalyticsEvent($"e{i}"));

            _sender.Answer(true);

            Assert.That(_sender.Calls.Count, Is.EqualTo(AnalyticsService.MaxWaiting + 1));
            Assert.That(_sender.Calls[0], Is.EqualTo("build=dev"));
            Assert.That(_sender.Calls[1], Is.EqualTo("e2"));
            Assert.That(_sender.Calls.Last(), Is.EqualTo($"e{AnalyticsService.MaxWaiting + 1}"));
        }

        [Test]
        public void SameValueAgain_IsNotSentAgain()
        {
            var service = Ready();

            service.SetProperty("runs_band", "1");
            service.SetProperty("runs_band", "1");
            service.SetProperty("runs_band", "2");
            service.SetUserId("p1");
            service.SetUserId("p1");
            service.SetUserId(null);

            Assert.That(_sender.Calls, Is.EqualTo(new[] { "runs_band=1", "runs_band=2", "player p1" }));
        }

        [Test]
        public void ResetUser_SetsThePropertiesAgainButNotThePlayer()
        {
            var service = Ready();
            service.SetProperty("build", "dev");
            service.SetUserId("p1");
            _sender.Calls.Clear();

            service.ResetUser();
            service.SetUserId("p1");

            Assert.That(_sender.Calls, Is.EqualTo(new[] { "forget", "build=dev", "player p1" }));
        }

        [Test]
        public void ThrowingSender_DoesNotReachTheGame()
        {
            var service = Ready();
            _sender.Throws = true;
            LogAssert.Expect(LogType.Warning, "[Analytics] InvalidOperationException: broken");

            Assert.DoesNotThrow(() => service.Log(new AnalyticsEvent("run_end")));
        }

        [Test]
        public void SenderThatThrowsOnStart_MakesTheServiceSilent()
        {
            _sender.Throws = true;
            LogAssert.Expect(LogType.Warning, "[Analytics] InvalidOperationException: broken");
            var service = new AnalyticsService(_sender);
            _sender.Throws = false;

            service.Log(new AnalyticsEvent("run_end"));

            Assert.That(_sender.Calls, Is.Empty);
        }

        [Test]
        public void RegisterAnalytics_GivesOneService()
        {
            var builder = new ContainerBuilder();
            builder.RegisterAnalytics(_ => _sender);

            using var container = builder.Build();

            Assert.That(container.Resolve<IAnalytics>(), Is.InstanceOf<AnalyticsService>());
            Assert.That(container.Resolve<IAnalytics>(), Is.SameAs(container.Resolve<IAnalytics>()));
        }

        private AnalyticsService Ready()
        {
            var service = new AnalyticsService(_sender);
            _sender.Answer(true);
            return service;
        }

        private sealed class FakeSender : IAnalyticsSender
        {
            private Action<bool> _done;

            public List<string> Calls { get; } = new List<string>();

            public bool Throws { get; set; }

            public void Answer(bool isReady) => _done(isReady);

            public void Start(Action<bool> done)
            {
                _done = done;
                Check();
            }

            public void Send(AnalyticsEvent happened) => Add(happened.ToString());

            public void SetProperty(string name, string value) => Add($"{name}={value}");

            public void SetUserId(string id) => Add($"player {id}");

            public void ResetUser() => Add("forget");

            private void Add(string call)
            {
                Check();
                Calls.Add(call);
            }

            private void Check()
            {
                if (Throws)
                    throw new InvalidOperationException("broken");
            }
        }
    }
}
