#if FIREBASE_SDK
using System;
using Firebase.Analytics;

namespace PocketKit.Analytics.Firebase
{
    /// <summary>
    /// Sends to Firebase Analytics. Compiled only with the FIREBASE_SDK define, so a project without the SDK still
    /// builds. Firebase may be checked and started only once per app and other services need it too, so whoever owns
    /// that start hands it in: it answers on the main thread whether Firebase runs on this device.
    /// </summary>
    public sealed class FirebaseAnalyticsSender : IAnalyticsSender
    {
        private readonly Action<Action<bool>> _startFirebase;

        public FirebaseAnalyticsSender(Action<Action<bool>> startFirebase) =>
            _startFirebase = startFirebase ?? throw new ArgumentNullException(nameof(startFirebase));

        /// <summary>
        /// For builds that must not count: the SDK sends events of its own (first open, sessions) even when the game
        /// sends none. The phone remembers it; <see cref="Start"/> turns it on again.
        /// </summary>
        public static void TurnOff(Action<Action<bool>> startFirebase) => startFirebase(isReady =>
        {
            if (isReady)
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(false);
        });

        public void Start(Action<bool> done) => _startFirebase(isReady =>
        {
            if (isReady)
                FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);

            done(isReady);
        });

        public void Send(AnalyticsEvent happened)
        {
            var parameters = new Parameter[happened.Values.Count];

            for (var i = 0; i < parameters.Length; i++)
                parameters[i] = ToParameter(happened.Values[i]);

            FirebaseAnalytics.LogEvent(happened.Name, parameters);
        }

        public void SetProperty(string name, string value) => FirebaseAnalytics.SetUserProperty(name, value);

        public void SetUserId(string id) => FirebaseAnalytics.SetUserId(id);

        public void ResetUser()
        {
            FirebaseAnalytics.SetUserId(null);
            FirebaseAnalytics.ResetAnalyticsData();
        }

        private static Parameter ToParameter(AnalyticsValue value)
        {
            switch (value.Kind)
            {
                case AnalyticsValueKind.Whole: return new Parameter(value.Name, value.Whole);
                case AnalyticsValueKind.Fraction: return new Parameter(value.Name, value.Fraction);
                default: return new Parameter(value.Name, value.Text);
            }
        }
    }
}
#endif
