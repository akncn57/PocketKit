using System;
using NUnit.Framework;
using PocketKit.TrustedTime;

namespace PocketKit.Tests
{
    public sealed class DailyClockTests
    {
        private const long Day = DailyClock.SecondsPerDay;
        private const long Hour = 3600L;

        [TestCase(0L, 0, 0)]
        [TestCase(Day - 1L, 0, 0)]
        [TestCase(Day, 0, 1)]
        [TestCase(Day + 5L * Hour - 1L, 5, 0)]
        [TestCase(Day + 5L * Hour, 5, 1)]
        [TestCase(-1L, 0, -1)]
        [TestCase(-Day, 0, -1)]
        [TestCase(-Day - 1L, 0, -2)]
        public void DayOf_TurnsAtTheResetHour(long moment, int resetHour, int day)
        {
            Assert.That(DailyClock.DayOf(moment, resetHour), Is.EqualTo(day));
        }

        [TestCase(0L, 0, Day)]
        [TestCase(Day - 1L, 0, 1L)]
        [TestCase(Day, 5, 5L * Hour)]
        [TestCase(Day + 5L * Hour, 5, Day)]
        [TestCase(-1L, 0, 1L)]
        public void SecondsUntilReset_CountsDownToTheNextDay(long now, int resetHour, long left)
        {
            Assert.That(DailyClock.SecondsUntilReset(now, resetHour), Is.EqualTo(left));
        }

        [TestCase(-1)]
        [TestCase(24)]
        public void AnHourThatIsNone_IsRefused(int resetHour)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DailyClock.DayOf(0L, resetHour));
            Assert.Throws<ArgumentOutOfRangeException>(() => DailyClock.SecondsUntilReset(0L, resetHour));
        }
    }
}
