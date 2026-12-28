using System;
using UnityEngine;

namespace PocketKit.Notifications
{
    /// <summary>Unity's pause and quit messages, on a hidden object that stays through every scene.</summary>
    public sealed class UnityNotificationApp : MonoBehaviour, INotificationApp
    {
        private bool _away;

        public event Action Left;
        public event Action Returned;

        public static UnityNotificationApp Create()
        {
            var holder = new GameObject("Notifications") { hideFlags = HideFlags.HideInHierarchy };

            // Not allowed outside play mode, where the tests run.
            if (Application.isPlaying)
                DontDestroyOnLoad(holder);

            return holder.AddComponent<UnityNotificationApp>();
        }

        // Unity also sends false once as the object starts; only a real return counts.
        private void OnApplicationPause(bool paused) => Set(paused);

        // The editor and Application.Quit may send no pause.
        private void OnApplicationQuit() => Set(true);

        private void Set(bool away)
        {
            if (_away == away)
                return;

            _away = away;

            if (away)
                Left?.Invoke();
            else
                Returned?.Invoke();
        }
    }
}
