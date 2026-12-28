using System;
using UnityEngine;

namespace PocketKit.Notifications
{
    /// <summary>A kind of notification the player can turn off on its own in the phone's settings (Android 8 and up).</summary>
    [Serializable]
    public sealed class NotificationChannel
    {
        [Tooltip("Never change it once the game is out: the player's choice is kept under it.")]
        [SerializeField] private string _id;

        [Tooltip("Shown to the player in the phone's settings.")]
        [SerializeField] private string _name;

        [Tooltip("Shown under the name.")]
        [SerializeField] private string _description;

        public NotificationChannel(string id, string name, string description)
        {
            _id = id;
            _name = name;
            _description = description;
        }

        public string Id => _id;
        public string Name => _name;
        public string Description => _description;
    }
}
