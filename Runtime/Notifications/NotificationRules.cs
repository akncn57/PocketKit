using System;
using UnityEngine;

namespace PocketKit.Notifications
{
    /// <summary>When notifications may go out and how many, for the whole game in one place.</summary>
    [CreateAssetMenu(fileName = "NotificationRules", menuName = "Notifications/Rules")]
    public sealed class NotificationRules : ScriptableObject
    {
        private const string DefaultChannel = "default";

        [Header("Time of day, on the player's clock")]
        [Tooltip("The hour notifications go out, when their feature does not need another one.")]
        [Range(0, 23)]
        [SerializeField] private int _hour = 19;

        [Range(0, 59)]
        [SerializeField] private int _minute;

        [Tooltip("From this hour on nothing goes out; it waits for the end of the quiet hours. The same as the end for none.")]
        [Range(0, 23)]
        [SerializeField] private int _quietFrom = 22;

        [Range(0, 23)]
        [SerializeField] private int _quietTo = 10;

        [Header("How many")]
        [Tooltip("The highest priorities of the day go out, the rest are dropped. Notes that ignore the limit come on top.")]
        [Min(1)]
        [SerializeField] private int _maxPerDay = 1;

        [Tooltip("Nothing goes out this soon after the player left, unless the note says otherwise.")]
        [Min(0f)]
        [SerializeField] private float _minHoursAway = 4f;

        [Tooltip("Days away that ordinary notifications go on for. After them only the recall ones do.")]
        [Min(0)]
        [SerializeField] private int _ordinaryDays = 6;

        [Tooltip("Nothing at all goes out after this many days away.")]
        [Min(1)]
        [SerializeField] private int _lastDay = 30;

        [Header("Android")]
        [Tooltip("The kinds the player can turn off on their own in the phone's settings. The first one takes the notes " +
                 "that name none.")]
        [SerializeField] private NotificationChannel[] _channels = { new NotificationChannel(DefaultChannel, "Notifications", string.Empty) };

        [Tooltip("The small icon's id in Project Settings, Mobile Notifications. Empty shows the app icon, usually as a " +
                 "white square.")]
        [SerializeField] private string _smallIcon = string.Empty;

        [Tooltip("Behind the small icon, in the opened notification list.")]
        [SerializeField] private Color _color = Color.white;

        public TimeSpan TimeOfDay => new TimeSpan(_hour, _minute, 0);
        public int QuietFrom => _quietFrom;
        public int QuietTo => _quietTo;
        public int MaxPerDay => _maxPerDay;
        public TimeSpan MinAway => TimeSpan.FromHours(_minHoursAway);
        public int OrdinaryDays => _ordinaryDays;
        public int LastDay => _lastDay;
        public NotificationChannel[] Channels => _channels ?? Array.Empty<NotificationChannel>();
        public string SmallIcon => _smallIcon ?? string.Empty;
        public Color Color => _color;

        /// <summary>The note's channel, or the first one when it names none or one that is not in the list.</summary>
        public string ChannelOf(NotificationNote note)
        {
            foreach (var channel in Channels)
            {
                if (channel.Id == note.Channel)
                    return channel.Id;
            }

            return Channels.Length > 0 ? Channels[0].Id : DefaultChannel;
        }

        public void SetTime(int hour, int minute = 0)
        {
            _hour = hour;
            _minute = minute;
        }

        /// <summary>The same hour twice for no quiet hours.</summary>
        public void SetQuiet(int from, int to)
        {
            _quietFrom = from;
            _quietTo = to;
        }

        public void SetLimits(int maxPerDay, float minHoursAway, int ordinaryDays, int lastDay)
        {
            _maxPerDay = maxPerDay;
            _minHoursAway = minHoursAway;
            _ordinaryDays = ordinaryDays;
            _lastDay = lastDay;
        }

        public void SetAndroid(string smallIcon, Color color, params NotificationChannel[] channels)
        {
            _smallIcon = smallIcon;
            _color = color;
            _channels = channels;
        }
    }
}
