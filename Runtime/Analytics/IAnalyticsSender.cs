using System;
using UnityEngine;

namespace PocketKit.Analytics
{
    /// <summary>
    /// The backend behind <see cref="AnalyticsService"/>. It may throw; AnalyticsService keeps that away from the game.
    /// </summary>
    public interface IAnalyticsSender
    {
        /// <summary>
        /// Called once. Answers on the main thread, at once or later: true when it can send, false when it never will on
        /// this device.
        /// </summary>
        void Start(Action<bool> done);

        void Send(AnalyticsEvent happened);

        void SetProperty(string name, string value);

        void SetUserId(string id);

        /// <summary>Drops what the backend knows of this player. Properties are set again after it.</summary>
        void ResetUser();
    }

    /// <summary>Writes everything to the log instead of sending it: the editor and development builds.</summary>
    public sealed class LogAnalyticsSender : IAnalyticsSender
    {
        public void Start(Action<bool> done) => done(true);

        public void Send(AnalyticsEvent happened) => Write(happened.ToString());

        public void SetProperty(string name, string value) => Write($"player {name}={value}");

        public void SetUserId(string id) => Write($"player id {id}");

        public void ResetUser() => Write("player forgotten");

        private static void Write(string text) => Debug.Log($"[Analytics] {text}");
    }

    /// <summary>A build without a backend.</summary>
    public sealed class NullAnalyticsSender : IAnalyticsSender
    {
        public void Start(Action<bool> done) => done(false);

        public void Send(AnalyticsEvent happened)
        {
        }

        public void SetProperty(string name, string value)
        {
        }

        public void SetUserId(string id)
        {
        }

        public void ResetUser()
        {
        }
    }
}
