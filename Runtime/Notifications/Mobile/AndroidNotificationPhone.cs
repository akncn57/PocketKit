#if POCKETKIT_MOBILE_NOTIFICATIONS && UNITY_ANDROID
using System;
using Unity.Notifications.Android;
using UnityEngine;
using UnityEngine.Android;

namespace PocketKit.Notifications.Mobile
{
    /// <summary>
    /// Android's notifications through Unity's package. Times are not to the minute: exact alarms need a permission that
    /// Google Play keeps for alarm clocks and calendars.
    /// </summary>
    public sealed class AndroidNotificationPhone : INotificationPhone
    {
        private const string PostPermission = "android.permission.POST_NOTIFICATIONS";

        private readonly NotificationRules _rules;
        private bool _hasChannels;

        public AndroidNotificationPhone(NotificationRules rules)
        {
            _rules = rules;
            AndroidNotificationCenter.Initialize();
        }

        public NotificationPermission Permission
        {
            get
            {
                switch (AndroidNotificationCenter.UserPermissionToPost)
                {
                    case PermissionStatus.Allowed:
                        return NotificationPermission.Granted;
                    case PermissionStatus.NotRequested:
                    case PermissionStatus.RequestPending:
                        return NotificationPermission.NotAsked;

                    // Android wants a reason shown only after the first refusal, when it would still ask once more.
                    case PermissionStatus.Denied when AndroidNotificationCenter.ShouldShowPermissionToPostRationale:
                        return NotificationPermission.NotAsked;
                    default:
                        return NotificationPermission.Blocked;
                }
            }
        }

        public void AskPermission(Action<bool> done)
        {
            if (Permission != NotificationPermission.NotAsked)
            {
                done?.Invoke(Permission == NotificationPermission.Granted);
                return;
            }

            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => Answer(PermissionStatus.Allowed, done);
            callbacks.PermissionDenied += _ => Answer(PermissionStatus.Denied, done);
            UnityEngine.Android.Permission.RequestUserPermission(PostPermission, callbacks);
        }

        public void OpenSettings() => AndroidNotificationCenter.OpenNotificationSettings();

        public void CancelAll() => AndroidNotificationCenter.CancelAllScheduledNotifications();

        public void ClearShown() => AndroidNotificationCenter.CancelAllDisplayedNotifications();

        public void Schedule(int number, PlannedNotification planned, string channel, string payload)
        {
            RegisterChannels();

            var notification = new AndroidNotification(planned.Note.Title, planned.Note.Text, planned.Time)
            {
                SmallIcon = _rules.SmallIcon,
                Color = _rules.Color,
                IntentData = payload,
                ShouldAutoCancel = true,
            };

            AndroidNotificationCenter.SendNotificationWithExplicitID(notification, channel, number);
        }

        public string OpenedWith() => AndroidNotificationCenter.GetLastNotificationIntent()?.Notification.IntentData;

        // The package reads the first answer from here; its own request class cannot tell when it was given.
        private static void Answer(PermissionStatus status, Action<bool> done)
        {
            PlayerPrefs.SetInt(AndroidNotificationCenter.SETTING_POST_NOTIFICATIONS_PERMISSION, (int)status);
            done?.Invoke(status == PermissionStatus.Allowed);
        }

        // Once per launch, which also brings changed names to the phone; what the player turned off stays off.
        private void RegisterChannels()
        {
            if (_hasChannels)
                return;

            _hasChannels = true;

            foreach (var channel in _rules.Channels)
            {
                AndroidNotificationCenter.RegisterNotificationChannel(
                    new AndroidNotificationChannel(channel.Id, channel.Name, channel.Description, Importance.Default));
            }
        }
    }
}
#endif
