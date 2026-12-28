using System;
using System.Collections.Generic;

namespace PocketKit.Notifications
{
    /// <summary>Picks which of the wanted notifications go out. Knows no phone and no clock, so every rule is testable.</summary>
    public static class NotificationPlanner
    {
        /// <param name="now">The moment the player leaves, local time.</param>
        /// <param name="wasSent">Whether a <see cref="NotificationNote.OnceKey"/> already went out. Null when none did.</param>
        /// <returns>The notes to schedule, by time.</returns>
        public static List<PlannedNotification> Plan(
            IEnumerable<NotificationNote> notes, NotificationRules rules, DateTime now, Func<string, bool> wasSent = null)
        {
            var days = new SortedDictionary<DateTime, List<PlannedNotification>>();

            foreach (var note in notes)
            {
                if (note.OnceKey.Length > 0 && wasSent != null && wasSent(note.OnceKey))
                    continue;

                var time = AfterQuiet(note.Time, rules);
                var day = (time.Date - now.Date).Days;

                if (time <= now || time - now < (note.MinAway ?? rules.MinAway) || time >= note.Until || day > rules.LastDay)
                    continue;

                if (day > rules.OrdinaryDays && !note.IsRecall)
                    continue;

                if (!days.TryGetValue(time.Date, out var sameDay))
                    days.Add(time.Date, sameDay = new List<PlannedNotification>());

                // Behind the ones as high as it, so the order they were given in decides a tie.
                var index = sameDay.FindIndex(other => IsHigher(note, other.Note));
                sameDay.Insert(index < 0 ? sameDay.Count : index, new PlannedNotification(note, time));
            }

            return Take(days.Values, rules.MaxPerDay);
        }

        // Once keys are only spent by notes that made it: one pushed out today may still go another day.
        private static List<PlannedNotification> Take(IEnumerable<List<PlannedNotification>> days, int maxPerDay)
        {
            var plan = new List<PlannedNotification>();
            var once = new HashSet<string>();

            foreach (var day in days)
            {
                var taken = new List<PlannedNotification>();
                var counted = 0;

                foreach (var planned in day)
                {
                    var isCounted = !planned.Note.IgnoresDailyLimit;

                    if (isCounted && counted >= maxPerDay)
                        continue;

                    if (planned.Note.OnceKey.Length > 0 && !once.Add(planned.Note.OnceKey))
                        continue;

                    taken.Add(planned);

                    if (isCounted)
                        counted++;
                }

                taken.Sort((a, b) => a.Time.CompareTo(b.Time));
                plan.AddRange(taken);
            }

            return plan;
        }

        private static bool IsHigher(NotificationNote note, NotificationNote other) =>
            note.IsRecall != other.IsRecall ? note.IsRecall : note.Priority > other.Priority;

        // Moves a time inside the quiet hours to their end, the next morning when they run over midnight.
        private static DateTime AfterQuiet(DateTime time, NotificationRules rules)
        {
            var from = rules.QuietFrom;
            var to = rules.QuietTo;

            if (from == to)
                return time;

            if (from < to)
                return time.Hour >= from && time.Hour < to ? time.Date.AddHours(to) : time;

            if (time.Hour >= from)
                return time.Date.AddDays(1).AddHours(to);

            return time.Hour < to ? time.Date.AddHours(to) : time;
        }
    }

    /// <summary>A note that goes out and when; the time is later than the note's own when it fell in the quiet hours.</summary>
    public readonly struct PlannedNotification
    {
        public readonly NotificationNote Note;
        public readonly DateTime Time;

        public PlannedNotification(NotificationNote note, DateTime time)
        {
            Note = note;
            Time = time;
        }
    }
}
