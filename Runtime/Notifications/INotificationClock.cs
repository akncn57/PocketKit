using System;

namespace PocketKit.Notifications
{
    /// <summary>The player's clock and time zone. An interface so plans are testable.</summary>
    public interface INotificationClock
    {
        /// <summary>The phone's local time.</summary>
        DateTime Now { get; }

        DateTime ToLocal(DateTime utc);
    }

    public sealed class SystemNotificationClock : INotificationClock
    {
        public DateTime Now => DateTime.Now;

        public DateTime ToLocal(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
    }
}
