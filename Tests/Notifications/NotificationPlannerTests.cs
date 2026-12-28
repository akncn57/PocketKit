using System;
using System.Linq;
using NUnit.Framework;
using PocketKit.Notifications;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PocketKit.Tests
{
    public sealed class NotificationPlannerTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 17, 21, 0, 0);

        private NotificationRules _rules;

        [SetUp]
        public void SetUp() => _rules = ScriptableObject.CreateInstance<NotificationRules>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_rules);

        private static NotificationNote Note(string id, int day, int hour = 19, int priority = 0) =>
            new NotificationNote(id, Now.Date.AddDays(day).AddHours(hour), id, id) { Priority = priority };

        private string[] Ids(params NotificationNote[] notes) =>
            NotificationPlanner.Plan(notes, _rules, Now).Select(planned => planned.Note.Id).ToArray();

        [Test]
        public void HighestPriorityTakesTheDay() =>
            Assert.AreEqual(new[] { "event" }, Ids(Note("daily", 1, priority: 1), Note("event", 1, priority: 5)));

        [Test]
        public void EqualPrioritiesKeepTheirOrder() => Assert.AreEqual(new[] { "a" }, Ids(Note("a", 1), Note("b", 1)));

        [Test]
        public void MoreADayGoOutByTime()
        {
            _rules.SetLimits(2, 4f, 6, 30);

            Assert.AreEqual(new[] { "noon", "evening" },
                Ids(Note("evening", 1, priority: 5), Note("noon", 1, 12, 3), Note("left out", 1, 13, 1)));
        }

        [Test]
        public void PlanIsInOrderOfTime() => Assert.AreEqual(new[] { "a", "b" }, Ids(Note("b", 3), Note("a", 1)));

        [Test]
        public void PastAndTooSoonAreDropped()
        {
            _rules.SetQuiet(0, 0);

            Assert.IsEmpty(Ids(Note("past", 0, 20), Note("soon", 1, 0)));
            Assert.AreEqual(new[] { "later" }, Ids(Note("later", 1, 1)));
        }

        [Test]
        public void QuietHoursWaitForTheMorning()
        {
            var plan = NotificationPlanner.Plan(new[] { Note("late", 1, 23), Note("early", 4, 8), Note("edge", 5, 10) }, _rules, Now);

            Assert.AreEqual(Now.Date.AddDays(2).AddHours(10), plan[0].Time);
            Assert.AreEqual(Now.Date.AddDays(4).AddHours(10), plan[1].Time);
            Assert.AreEqual(Now.Date.AddDays(5).AddHours(10), plan[2].Time);
        }

        [Test]
        public void QuietHoursInTheDay()
        {
            _rules.SetQuiet(9, 17);

            var plan = NotificationPlanner.Plan(new[] { Note("a", 1, 12), Note("b", 2, 8) }, _rules, Now);

            Assert.AreEqual(17, plan[0].Time.Hour);
            Assert.AreEqual(8, plan[1].Time.Hour);
        }

        [Test]
        public void PushedPastItsEndIsDropped()
        {
            var note = Note("ends at midnight", 1, 23);
            note.Until = Now.Date.AddDays(2);

            Assert.IsEmpty(Ids(note));
        }

        [Test]
        public void OnlyRecallsGoOutAfterTheOrdinaryDays()
        {
            var recall = Note("recall", 7);
            recall.IsRecall = true;

            Assert.AreEqual(new[] { "sixth", "recall" }, Ids(Note("sixth", 6), Note("seventh", 7, priority: 9), Note("eighth", 8), recall));
        }

        [Test]
        public void SilenceAfterTheLastDay()
        {
            var last = Note("last", 30);
            var never = Note("never", 31);
            last.IsRecall = never.IsRecall = true;

            Assert.AreEqual(new[] { "last" }, Ids(last, never));
        }

        [Test]
        public void OnceKeyGoesOutOnce()
        {
            var notes = new[] { Note("a", 1), Note("b", 2) };
            notes[0].OnceKey = notes[1].OnceKey = "map";

            Assert.AreEqual(new[] { "a" }, Ids(notes));
            Assert.IsEmpty(NotificationPlanner.Plan(notes, _rules, Now, key => key == "map"));
        }

        [Test]
        public void OnceKeyThatLostItsDayMayGoAnotherDay()
        {
            var lost = Note("lost", 1);
            var later = Note("later", 2);
            lost.OnceKey = later.OnceKey = "map";

            Assert.AreEqual(new[] { "winner", "later" }, Ids(lost, Note("winner", 1, priority: 1), later));
        }

        [Test]
        public void ANoteMayGoOutSoonerThanTheRules()
        {
            _rules.SetQuiet(0, 0);
            var soon = new NotificationNote("soon", Now.AddMinutes(30), "", "") { MinAway = TimeSpan.Zero };
            var tooSoon = new NotificationNote("too soon", Now.AddMinutes(30), "", "") { MinAway = TimeSpan.FromHours(1) };
            var past = new NotificationNote("past", Now, "", "") { MinAway = TimeSpan.Zero };

            Assert.AreEqual(new[] { "soon" }, Ids(tooSoon, past, soon));
        }

        [Test]
        public void ANoteMayAskForMoreTimeAwayThanTheRules()
        {
            var note = Note("later", 1);
            note.MinAway = TimeSpan.FromDays(2);

            Assert.IsEmpty(Ids(note));
        }

        [Test]
        public void ANoteThatIgnoresTheLimitLeavesTheDaysShareAlone()
        {
            var first = Note("first", 1, 12);
            var second = Note("second", 1, 13, 9);
            first.IgnoresDailyLimit = second.IgnoresDailyLimit = true;

            Assert.AreEqual(new[] { "first", "second", "high" },
                Ids(first, second, Note("low", 1, 18), Note("high", 1, 19, 5)));
        }

        [Test]
        public void ANoteThatIgnoresTheLimitStillWaitsForTheMorning()
        {
            var note = new NotificationNote("done", Now.AddHours(5), "", "") { MinAway = TimeSpan.Zero, IgnoresDailyLimit = true };

            var plan = NotificationPlanner.Plan(new[] { note }, _rules, Now);

            Assert.AreEqual(Now.Date.AddDays(1).AddHours(10), plan[0].Time);
        }

        [Test]
        public void LastBeforeLeavesTheMargin()
        {
            // UTC-8: the week ends on Sunday at 16:00, so Sunday evening is too late.
            var west = new NotificationTimes(Now, TimeSpan.FromHours(19), utc => utc.AddHours(-8));
            var east = new NotificationTimes(Now, TimeSpan.FromHours(19), utc => utc.AddHours(3));
            var monday = new DateTime(2026, 12, 21);

            Assert.AreEqual(new DateTime(2026, 12, 19, 19, 0, 0), west.LastBefore(monday, TimeSpan.FromHours(3)));
            Assert.AreEqual(new DateTime(2026, 12, 20, 19, 0, 0), east.LastBefore(monday, TimeSpan.FromHours(3)));
        }

        [Test]
        public void FirstAfterWaitsTheMargin()
        {
            var times = new NotificationTimes(Now, TimeSpan.FromHours(19), utc => utc.AddHours(3));
            var monday = new DateTime(2026, 12, 21);

            Assert.AreEqual(new DateTime(2026, 12, 21, 19, 0, 0), times.FirstAfter(monday, TimeSpan.Zero));
            Assert.AreEqual(new DateTime(2026, 12, 22, 19, 0, 0), times.FirstAfter(monday, TimeSpan.FromHours(17)));
        }
    }
}
