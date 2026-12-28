using System;

namespace PocketKit.Notifications
{
    /// <summary>One notification a feature would like to send. The planner decides whether it goes out.</summary>
    public sealed class NotificationNote
    {
        /// <param name="id">Names the notification, like "daily.reward"; the game reads it back when it is tapped.</param>
        /// <param name="time">The player's local time, usually from <see cref="NotificationTimes"/>.</param>
        public NotificationNote(string id, DateTime time, string title, string text)
        {
            Id = id;
            Time = time;
            Title = title;
            Text = text;
        }

        public string Id { get; }
        public DateTime Time { get; }
        public string Title { get; }
        public string Text { get; }

        /// <summary>Of the notes that fall on one day, the highest ones go out.</summary>
        public int Priority { get; set; }

        /// <summary>A channel of <see cref="NotificationRules"/>; empty for the first one.</summary>
        public string Channel { get; set; } = string.Empty;

        /// <summary>For the game, read back when the notification is tapped: the screen to open.</summary>
        public string Data { get; set; } = string.Empty;

        /// <summary>
        /// Set for news told only once ("event.last.day"): after a notification with this key went out, no other with
        /// it is planned. Empty repeats.
        /// </summary>
        public string OnceKey { get; set; } = string.Empty;

        /// <summary>
        /// Calls back a player who has been away long. These go out after the ordinary ones have stopped
        /// (<see cref="NotificationRules.OrdinaryDays"/>), and win their day.
        /// </summary>
        public bool IsRecall { get; set; }

        /// <summary>
        /// How soon after the player left this one may go out, in place of <see cref="NotificationRules.MinAway"/>. Zero
        /// for something short the player waits for ("the oven is done"). Null keeps the rule.
        /// </summary>
        public TimeSpan? MinAway { get; set; }

        /// <summary>Goes out on top of <see cref="NotificationRules.MaxPerDay"/>, and does not use up the day's share.</summary>
        public bool IgnoresDailyLimit { get; set; }

        /// <summary>Worth nothing from this local time on: dropped when the quiet hours would push it past. Null for never.</summary>
        public DateTime? Until { get; set; }
    }
}
