using System;
using System.Collections.Generic;

namespace PocketKit.Notifications
{
    /// <summary>
    /// Stands in for a phone in the editor and in tests: keeps what would be scheduled, answers the permission question as
    /// told and can act as if a notification was tapped.
    /// </summary>
    public sealed class EditorNotificationPhone : INotificationPhone
    {
        private readonly List<Entry> _scheduled = new List<Entry>();
        private string _opened;

        public NotificationPermission Permission { get; set; } = NotificationPermission.NotAsked;

        /// <summary>What the player answers when asked.</summary>
        public bool Answer { get; set; } = true;

        public int SettingsOpened { get; private set; }
        public int Cleared { get; private set; }
        public IReadOnlyList<Entry> Scheduled => _scheduled;

        public void AskPermission(Action<bool> done)
        {
            if (Permission == NotificationPermission.NotAsked)
                Permission = Answer ? NotificationPermission.Granted : NotificationPermission.Blocked;

            done?.Invoke(Permission == NotificationPermission.Granted);
        }

        public void OpenSettings() => SettingsOpened++;

        public void CancelAll() => _scheduled.Clear();

        public void ClearShown() => Cleared++;

        public void Schedule(int number, PlannedNotification planned, string channel, string payload) =>
            _scheduled.Add(new Entry(number, planned, channel, payload));

        public string OpenedWith() => _opened;

        /// <summary>The next look at the phone finds the game opened with this payload.</summary>
        public void Tap(string payload) => _opened = payload;

        public readonly struct Entry
        {
            public readonly int Number;
            public readonly PlannedNotification Planned;
            public readonly string Channel;
            public readonly string Payload;

            public Entry(int number, PlannedNotification planned, string channel, string payload)
            {
                Number = number;
                Planned = planned;
                Channel = channel;
                Payload = payload;
            }
        }
    }
}
