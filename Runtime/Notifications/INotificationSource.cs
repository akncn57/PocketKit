using System.Collections.Generic;

namespace PocketKit.Notifications
{
    /// <summary>
    /// A feature that has something to say while the game is closed. Asked each time the player leaves; it adds its notes
    /// from the state it is in now, since nothing changes until the player is back.
    /// </summary>
    public interface INotificationSource
    {
        void Collect(NotificationTimes times, List<NotificationNote> notes);
    }
}
