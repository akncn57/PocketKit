using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PocketKit.Notifications;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PocketKit.Tests
{
    public sealed class NotificationCenterTests
    {
        private NotificationRules _rules;
        private EditorNotificationPhone _phone;
        private FakeApp _app;
        private FakeClock _clock;
        private InMemoryNotificationMemory _memory;
        private NotificationCenter _center;

        [SetUp]
        public void SetUp()
        {
            _rules = ScriptableObject.CreateInstance<NotificationRules>();
            _rules.SetAndroid("icon", Color.white, new NotificationChannel("first", "First", ""), new NotificationChannel("second", "Second", ""));
            _phone = new EditorNotificationPhone { Permission = NotificationPermission.Granted };
            _clock = new FakeClock { Now = new DateTime(2026, 12, 17, 21, 0, 0) };
            _memory = new InMemoryNotificationMemory();
            Launch();
        }

        [TearDown]
        public void TearDown()
        {
            _center.Dispose();
            Object.DestroyImmediate(_rules);
        }

        // A new process: the memory and the phone stay.
        private void Launch()
        {
            _center?.Dispose();
            _app = new FakeApp();
            _center = new NotificationCenter(_rules, _phone, _app, _memory, _clock);
        }

        private static FakeSource Daily(string onceKey = "") => new FakeSource(times =>
            new NotificationNote("daily", times.OnDay(1), "Title", "Text") { Data = "Screen", Channel = "second", OnceKey = onceKey });

        private string[] Scheduled => _phone.Scheduled.Select(entry => entry.Planned.Note.Id).ToArray();

        [Test]
        public void LeavingSchedulesAndReturningTakesItBack()
        {
            _center.Add(Daily());

            _app.Leave();
            Assert.AreEqual(new[] { "daily" }, Scheduled);
            Assert.AreEqual("second", _phone.Scheduled[0].Channel);

            _app.Return();
            Assert.IsEmpty(Scheduled);
        }

        [Test]
        public void LeavingAgainDoesNotPileUp()
        {
            _center.Add(Daily());

            _app.Leave();
            _app.Leave();

            Assert.AreEqual(1, _phone.Scheduled.Count);
        }

        [TestCase(false, NotificationPermission.Granted)]
        [TestCase(true, NotificationPermission.NotAsked)]
        [TestCase(true, NotificationPermission.Blocked)]
        public void SwitchedOffOrNotAllowedSendsNothing(bool enabled, NotificationPermission permission)
        {
            _center.Add(Daily());
            _center.Enabled = enabled;
            _phone.Permission = permission;

            _app.Leave();

            Assert.IsEmpty(Scheduled);
            Assert.AreEqual(1, _center.Plan().Count, "the debug panel still shows the plan");
        }

        [Test]
        public void LeavingBeforeAnySourceKeepsTheOldPlan()
        {
            _center.Add(Daily());
            _app.Leave();
            Launch();

            _app.Return();
            _app.Leave();

            Assert.AreEqual(new[] { "daily" }, Scheduled);
        }

        [Test]
        public void LeavingBetweenScenesUsesWhatTheLastSceneWanted()
        {
            _center.Add(Daily()).Dispose();

            _app.Leave();
            Assert.AreEqual(new[] { "daily" }, Scheduled);

            _app.Return();
            _center.Add(new FakeSource(times => new NotificationNote("other", times.OnDay(2), "", "")));
            _app.Leave();
            Assert.AreEqual(new[] { "other" }, Scheduled);
        }

        [Test]
        public void BrokenSourceDoesNotSilenceTheOthers()
        {
            _center.Add(new FakeSource(_ => throw new InvalidOperationException("broken")));
            _center.Add(Daily());
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: broken");

            _app.Leave();

            Assert.AreEqual(new[] { "daily" }, Scheduled);
        }

        [Test]
        public void OnceKeyCountsOnlyWhenItsTimePassed()
        {
            _center.Add(Daily("once"));
            _app.Leave();
            _clock.Now = _clock.Now.AddHours(1);
            _app.Return();
            Assert.AreEqual(1, _center.Plan().Count);

            _app.Leave();
            _clock.Now = _clock.Now.AddDays(2);
            Launch();
            _center.Add(Daily("once"));
            Assert.IsEmpty(_center.Plan());

            _center.ForgetSent();
            Assert.AreEqual(1, _center.Plan().Count);
        }

        [Test]
        public void TappedNotificationIsToldOnce()
        {
            _center.Add(Daily());
            _app.Leave();
            _phone.Tap(_phone.Scheduled[0].Payload);
            var told = 0;
            _center.Opened += () => told++;

            _app.Return();
            var opened = _center.TakeOpened();

            Assert.AreEqual(1, told);
            Assert.AreEqual("daily", opened.Id);
            Assert.AreEqual("Screen", opened.Data);
            Assert.IsNull(_center.TakeOpened());
            Assert.AreSame(opened, _center.TakeUncounted());
            Assert.IsNull(_center.TakeUncounted());

            // Android gives the same intent again, also to a new process.
            _app.Leave();
            _app.Return();
            Launch();
            _center.Add(Daily());
            Assert.IsNull(_center.TakeOpened());
        }

        [Test]
        public void StrangePayloadIsIgnored()
        {
            _phone.Tap("from another sender");

            _center.Add(Daily());

            Assert.IsNull(_center.TakeOpened());
        }

        [Test]
        public void TestNoteGoesOutOnceAfterTheWait()
        {
            _center.Add(Daily());
            _center.SendTest(new NotificationNote("test", default, "", ""), TimeSpan.FromSeconds(10));

            _app.Leave();
            Assert.AreEqual(new[] { "test", "daily" }, Scheduled);
            Assert.AreEqual(_clock.Now.AddSeconds(10), _phone.Scheduled[0].Planned.Time);
            Assert.AreNotEqual(_phone.Scheduled[0].Number, _phone.Scheduled[1].Number);

            _app.Return();
            _app.Leave();
            Assert.AreEqual(new[] { "daily" }, Scheduled);
        }

        [Test]
        public void UnknownChannelFallsBackToTheFirst()
        {
            _center.Add(new FakeSource(times => new NotificationNote("a", times.OnDay(1), "", "") { Channel = "gone" }));

            _app.Leave();

            Assert.AreEqual("first", _phone.Scheduled[0].Channel);
        }

        private sealed class FakeSource : INotificationSource
        {
            private readonly Func<NotificationTimes, NotificationNote> _note;

            public FakeSource(Func<NotificationTimes, NotificationNote> note) => _note = note;

            public void Collect(NotificationTimes times, List<NotificationNote> notes) => notes.Add(_note(times));
        }

        private sealed class FakeApp : INotificationApp
        {
            public event Action Left;
            public event Action Returned;

            public void Leave() => Left?.Invoke();
            public void Return() => Returned?.Invoke();
        }

        private sealed class FakeClock : INotificationClock
        {
            public DateTime Now { get; set; }

            public DateTime ToLocal(DateTime utc) => utc.AddHours(3);
        }
    }
}
