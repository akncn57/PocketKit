#if POCKETKIT_MOBILE_NOTIFICATIONS && UNITY_IOS
using System;
using Unity.Notifications.iOS;
using UnityEngine;

namespace PocketKit.Notifications.Mobile
{
    /// <summary>
    /// The iPhone's notifications through Unity's package. iOS asks only once and has no channels: the channel only
    /// groups the notifications in the phone's list. The icon is always the game's own.
    /// </summary>
    public sealed class IosNotificationPhone : INotificationPhone
    {
        public NotificationPermission Permission
        {
            get
            {
                switch (iOSNotificationCenter.GetNotificationSettings().AuthorizationStatus)
                {
                    case AuthorizationStatus.NotDetermined:
                        return NotificationPermission.NotAsked;
                    case AuthorizationStatus.Denied:
                        return NotificationPermission.Blocked;
                    default:
                        return NotificationPermission.Granted;
                }
            }
        }

        public async void AskPermission(Action<bool> done)
        {
            if (Permission != NotificationPermission.NotAsked)
            {
                done?.Invoke(Permission == NotificationPermission.Granted);
                return;
            }

            var isGranted = false;

            try
            {
                using var request = new AuthorizationRequest(AuthorizationOption.Alert | AuthorizationOption.Sound, false);

                // The package only says so when looked at.
                while (!request.IsFinished)
                    await Awaitable.NextFrameAsync();

                isGranted = request.Granted;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Notifications] The permission could not be asked for: {exception.Message}");
            }

            done?.Invoke(isGranted);
        }

        public void OpenSettings() => iOSNotificationCenter.OpenNotificationSettings();

        public void CancelAll() => iOSNotificationCenter.RemoveAllScheduledNotifications();

        public void ClearShown() => iOSNotificationCenter.RemoveAllDeliveredNotifications();

        public void Schedule(int number, PlannedNotification planned, string channel, string payload)
        {
            var time = planned.Time;

            iOSNotificationCenter.ScheduleNotification(new iOSNotification(number.ToString())
            {
                Title = planned.Note.Title,
                Body = planned.Note.Text,
                ThreadIdentifier = channel,
                Data = payload,
                Trigger = new iOSNotificationCalendarTrigger
                {
                    Year = time.Year,
                    Month = time.Month,
                    Day = time.Day,
                    Hour = time.Hour,
                    Minute = time.Minute,
                    Second = time.Second,
                },
            });
        }

        // The package's newer call answers frames later; by the time this is asked the phone has long told the game.
#pragma warning disable CS0618
        public string OpenedWith() => iOSNotificationCenter.GetLastRespondedNotification()?.Data;
#pragma warning restore CS0618
    }
}
#endif
