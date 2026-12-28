using System;

namespace PocketKit.Notifications
{
    /// <summary>
    /// The moments a feature can ask for while the plan is made. Everything is the player's local time and sits on the
    /// rules' time of day; moments the game keeps in UTC come in through <see cref="ToLocal"/>.
    /// </summary>
    public sealed class NotificationTimes
    {
        private readonly TimeSpan _timeOfDay;
        private readonly Func<DateTime, DateTime> _toLocal;

        public NotificationTimes(DateTime now, TimeSpan timeOfDay, Func<DateTime, DateTime> toLocal)
        {
            Now = now;
            _timeOfDay = timeOfDay;
            _toLocal = toLocal;
        }

        /// <summary>The moment the player leaves.</summary>
        public DateTime Now { get; }

        /// <summary>That many days after today: 1 is tomorrow.</summary>
        public DateTime OnDay(int days) => Now.Date.AddDays(days) + _timeOfDay;

        /// <summary>The last one that leaves at least <paramref name="margin"/> before a UTC moment. It may be in the past.</summary>
        public DateTime LastBefore(DateTime utc, TimeSpan margin)
        {
            var latest = ToLocal(utc) - margin;
            var time = latest.Date + _timeOfDay;
            return time <= latest ? time : time.AddDays(-1);
        }

        /// <summary>The first one at least <paramref name="margin"/> after a UTC moment.</summary>
        public DateTime FirstAfter(DateTime utc, TimeSpan margin)
        {
            var earliest = ToLocal(utc) + margin;
            var time = earliest.Date + _timeOfDay;
            return time >= earliest ? time : time.AddDays(1);
        }

        public DateTime ToLocal(DateTime utc) => _toLocal(utc);
    }
}
