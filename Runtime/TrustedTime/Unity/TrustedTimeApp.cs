using System;
using UnityEngine;

namespace PocketKit.TrustedTime.Unity
{
    /// <summary>
    /// Tells a <see cref="TrustedClock"/> when the game goes to the background and comes back, from a hidden object that
    /// stays through every scene. Early, so other scripts already see an unverified clock when they hear of the return.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class TrustedTimeApp : MonoBehaviour
    {
        private TrustedClock _clock;

        public static TrustedTimeApp Create(TrustedClock clock)
        {
            if (clock == null)
                throw new ArgumentNullException(nameof(clock));

            var holder = new GameObject("Trusted Time") { hideFlags = HideFlags.HideInHierarchy };

            // Not allowed outside play mode, where the tests run.
            if (Application.isPlaying)
                DontDestroyOnLoad(holder);

            var app = holder.AddComponent<TrustedTimeApp>();
            app._clock = clock;
            return app;
        }

        // Unity also sends false once as the object starts; the clock only counts a real return.
        private void OnApplicationPause(bool paused)
        {
            if (paused)
                _clock?.Suspend();
            else
                _clock?.Resume();
        }
    }
}
