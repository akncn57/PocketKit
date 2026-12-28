using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.Notifications
{
    /// <summary>What the notifications remember between launches.</summary>
    [Serializable]
    public sealed class NotificationState
    {
        /// <summary>Once keys on their way; told if their time passes before the player is back.</summary>
        public List<WaitingNotification> Waiting = new List<WaitingNotification>();

        /// <summary>Once keys that went out.</summary>
        public List<string> Sent = new List<string>();

        /// <summary>The last tapped notification handled; the phone gives the same one again after a restart.</summary>
        public string LastOpened = string.Empty;

        /// <summary>When the player last left with notifications planned, in local ticks; 0 before that.</summary>
        public long LeftAt;
    }

    [Serializable]
    public sealed class WaitingNotification
    {
        public string Key;

        // DateTime does not serialize with JsonUtility: local ticks, like the plan.
        public long Time;
    }

    /// <summary>Where <see cref="NotificationState"/> is saved. The game may write its own to use its save system.</summary>
    public interface INotificationMemory
    {
        NotificationState Load();
        void Save(NotificationState state);
    }

    /// <summary>Keeps the state only while the app runs. For tests.</summary>
    public sealed class InMemoryNotificationMemory : INotificationMemory
    {
        private string _json;

        public NotificationState Load() =>
            string.IsNullOrEmpty(_json) ? new NotificationState() : JsonUtility.FromJson<NotificationState>(_json);

        public void Save(NotificationState state) => _json = JsonUtility.ToJson(state);
    }

    public sealed class PlayerPrefsNotificationMemory : INotificationMemory
    {
        public const string DefaultKey = "pocketkit.notifications";

        private readonly string _key;

        public PlayerPrefsNotificationMemory(string key = DefaultKey)
        {
            _key = key;
        }

        public NotificationState Load()
        {
            var json = PlayerPrefs.GetString(_key, string.Empty);

            if (string.IsNullOrEmpty(json))
                return new NotificationState();

            // A broken save only forgets what was told once, never stops the game.
            try
            {
                return JsonUtility.FromJson<NotificationState>(json) ?? new NotificationState();
            }
            catch (ArgumentException)
            {
                return new NotificationState();
            }
        }

        public void Save(NotificationState state)
        {
            PlayerPrefs.SetString(_key, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }
    }
}
