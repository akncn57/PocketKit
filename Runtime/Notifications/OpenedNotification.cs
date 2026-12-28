using System;
using System.Globalization;

namespace PocketKit.Notifications
{
    /// <summary>The notification the player tapped to come in.</summary>
    public sealed class OpenedNotification
    {
        private const char Separator = '|';

        public OpenedNotification(string id, string data)
        {
            Id = id;
            Data = data;
        }

        public string Id { get; }
        public string Data { get; }

        /// <summary>How long the player was away before the tap; zero when it is not known.</summary>
        public TimeSpan Away { get; internal set; }

        /// <summary>What travels with the notification. The time tells two with the same id apart.</summary>
        public static string Pack(PlannedNotification planned) =>
            planned.Note.Id + Separator + planned.Time.Ticks.ToString(CultureInfo.InvariantCulture) + Separator + planned.Note.Data;

        /// <returns>Null for something this module did not send.</returns>
        public static OpenedNotification Unpack(string payload)
        {
            var parts = (payload ?? string.Empty).Split(new[] { Separator }, 3);
            return parts.Length == 3 ? new OpenedNotification(parts[0], parts[2]) : null;
        }
    }
}
