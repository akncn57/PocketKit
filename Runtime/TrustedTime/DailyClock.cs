using System;

namespace PocketKit.TrustedTime
{
    /// <summary>
    /// The one turn of the day for everything that starts over daily. It counts days instead of "24 hours since the last
    /// time", which would come a little later every day.
    /// </summary>
    public static class DailyClock
    {
        public const int SecondsPerDay = 86400;

        private const long SecondsPerHour = 3600L;

        /// <summary>The number of the day a moment falls on. Save it and compare: another number is another day.</summary>
        /// <param name="resetHourUtc">The hour the day turns, 0 to 23, in UTC.</param>
        public static int DayOf(long unixSeconds, int resetHourUtc)
        {
            CheckHour(resetHourUtc);
            var shifted = unixSeconds - resetHourUtc * SecondsPerHour;
            var day = shifted / SecondsPerDay;

            // Division rounds towards zero; before 1970 (a broken clock) that would make two days one.
            return (int)(shifted % SecondsPerDay < 0L ? day - 1L : day);
        }

        /// <summary>The seconds until the next day begins: 1 to 86400.</summary>
        public static long SecondsUntilReset(long now, int resetHourUtc)
        {
            var nextDay = DayOf(now, resetHourUtc) + 1L;
            return nextDay * SecondsPerDay + resetHourUtc * SecondsPerHour - now;
        }

        private static void CheckHour(int resetHourUtc)
        {
            if (resetHourUtc < 0 || resetHourUtc > 23)
                throw new ArgumentOutOfRangeException(nameof(resetHourUtc), "The hour is 0 to 23.");
        }
    }
}
