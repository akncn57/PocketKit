using System;

namespace PocketKit.Notifications
{
    /// <summary>Says when the player leaves the game and comes back. An interface so tests decide it.</summary>
    public interface INotificationApp
    {
        /// <summary>The game went to the background. The phone may end it there without another word.</summary>
        event Action Left;

        event Action Returned;
    }
}
