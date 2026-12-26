#if FIREBASE_SDK
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Extensions;
using Firebase.RemoteConfig;
using UnityEngine;

namespace PocketKit.RemoteConfig.Firebase
{
    /// <summary>
    /// Firebase Remote Config. Compiled only with the FIREBASE_SDK define, so a project without the SDK still builds.
    /// Like the analytics sender it does not start Firebase itself: whoever owns that start hands it in.
    /// </summary>
    public sealed class FirebaseRemoteConfigSource : IRemoteConfigSource
    {
        private readonly Action<Action<bool>> _startFirebase;

        public FirebaseRemoteConfigSource(Action<Action<bool>> startFirebase) =>
            _startFirebase = startFirebase ?? throw new ArgumentNullException(nameof(startFirebase));

        private static FirebaseRemoteConfig Config => FirebaseRemoteConfig.DefaultInstance;

        // The stored values are read from the phone first; before that every key looks unset.
        public void Start(Action<bool> done) => _startFirebase(isReady =>
        {
            if (isReady)
                Answer(Config.EnsureInitializedAsync(), done);
            else
                done(false);
        });

        // Its result only says whether anything changed, which is no failure.
        public void Activate(Action<bool> done) => Answer(Config.ActivateAsync(), done);

        public void Fetch(TimeSpan minAge, Action<bool> done) => Answer(Config.FetchAsync(minAge), done);

        public IReadOnlyDictionary<string, string> Read()
        {
            var values = new Dictionary<string, string>();

            foreach (var pair in Config.AllValues)
            {
                if (pair.Value.Source == ValueSource.RemoteValue)
                    values[pair.Key] = pair.Value.StringValue;
            }

            return values;
        }

        private static void Answer(Task task, Action<bool> done) => task.ContinueWithOnMainThread(finished =>
        {
            if (finished.IsFaulted)
                Debug.LogWarning($"[RemoteConfig] Firebase: {finished.Exception?.GetBaseException().Message}");

            done(!finished.IsFaulted && !finished.IsCanceled);
        });
    }
}
#endif
