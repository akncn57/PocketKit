using System;

namespace PocketKit.Notifications
{
    public enum NotificationPermission
    {
        /// <summary>The phone will ask the player when told to.</summary>
        NotAsked,

        Granted,

        /// <summary>The phone asks no more; only its own settings can turn notifications on.</summary>
        Blocked,
    }

    /// <summary>The phone's notifications. An interface so the rest runs in tests and in the editor, where there are none.</summary>
    public interface INotificationPhone
    {
        NotificationPermission Permission { get; }

        /// <summary>Opens the phone's own question. <paramref name="done"/> hears whether notifications are allowed now.</summary>
        void AskPermission(Action<bool> done);

        /// <summary>This game's notification page in the phone's settings.</summary>
        void OpenSettings();

        /// <summary>Takes back everything scheduled that has not gone out.</summary>
        void CancelAll();

        /// <summary>Clears this game's notifications from the phone's list.</summary>
        void ClearShown();

        /// <param name="number">Different for every notification of a plan.</param>
        /// <param name="payload">Comes back through <see cref="OpenedWith"/> when it is tapped.</param>
        void Schedule(int number, PlannedNotification planned, string channel, string payload);

        /// <summary>
        /// The payload of the notification the game was opened with, or null. The phone may go on giving the same one after
        /// it was handled.
        /// </summary>
        string OpenedWith();
    }
}
