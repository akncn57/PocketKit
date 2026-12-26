using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.Analytics
{
    /// <summary>
    /// The one <see cref="IAnalytics"/> of the app. Keeps what is told until the sender is ready, gives it over in the
    /// order it came, and lets no failure through to the game. A sender that cannot start on this device makes it
    /// silent. No frame updates.
    /// </summary>
    public sealed class AnalyticsService : IAnalytics
    {
        /// <summary>Events kept for a sender that takes long to start; the oldest go first.</summary>
        public const int MaxWaiting = 200;

        private readonly IAnalyticsSender _sender;
        private readonly List<Entry> _waiting = new List<Entry>();
        private readonly Dictionary<string, string> _properties = new Dictionary<string, string>();
        private string _userId;
        private int _waitingEvents;
        private State _state;

        public AnalyticsService(IAnalyticsSender sender)
        {
            _sender = sender ?? throw new ArgumentNullException(nameof(sender));

            try
            {
                _sender.Start(OnStarted);
            }
            catch (Exception exception)
            {
                Warn(exception);
                OnStarted(false);
            }
        }

        public void Log(AnalyticsEvent happened)
        {
            if (happened == null)
                return;

            WarnOfProblem(AnalyticsLimits.Problem(happened));
            Add(new Entry { Event = happened });
        }

        public void SetProperty(string name, string value)
        {
            value ??= string.Empty;

            // Callers may set it at every save; only a change is worth a call.
            if (string.IsNullOrEmpty(name) || _properties.TryGetValue(name, out var known) && known == value)
                return;

            WarnOfProblem(AnalyticsLimits.PropertyProblem(name, value));
            _properties[name] = value;
            Add(new Entry { Property = name, Value = value });
        }

        public void SetUserId(string id)
        {
            if (string.IsNullOrEmpty(id) || id == _userId)
                return;

            _userId = id;
            Add(new Entry { UserId = id });
        }

        public void ResetUser()
        {
            _userId = null;
            Add(new Entry { IsReset = true });

            // The backend drops these with the player, and they describe the app and the device too.
            foreach (var property in _properties)
                Add(new Entry { Property = property.Key, Value = property.Value });
        }

        private void OnStarted(bool isReady)
        {
            if (_state != State.Starting)
                return;

            _state = isReady ? State.Ready : State.Silent;

            if (isReady)
            {
                foreach (var entry in _waiting)
                    Give(entry);
            }

            _waiting.Clear();
            _waitingEvents = 0;
        }

        private void Add(Entry entry)
        {
            switch (_state)
            {
                case State.Ready:
                    Give(entry);
                    return;

                case State.Silent:
                    return;
            }

            if (entry.Event != null && ++_waitingEvents > MaxWaiting)
            {
                // Only an event: a lost property would make every later event wrong.
                _waiting.RemoveAt(_waiting.FindIndex(waiting => waiting.Event != null));
                _waitingEvents--;
            }

            _waiting.Add(entry);
        }

        private void Give(Entry entry)
        {
            try
            {
                if (entry.Event != null)
                    _sender.Send(entry.Event);
                else if (entry.Property != null)
                    _sender.SetProperty(entry.Property, entry.Value);
                else if (entry.UserId != null)
                    _sender.SetUserId(entry.UserId);
                else if (entry.IsReset)
                    _sender.ResetUser();
            }
            catch (Exception exception)
            {
                Warn(exception);
            }
        }

        // A warning, not an error: the player loses nothing.
        private static void Warn(Exception exception) => Debug.LogWarning($"[Analytics] {exception.GetType().Name}: {exception.Message}");

        private static void WarnOfProblem(string problem)
        {
            if (problem != null && Debug.isDebugBuild)
                Debug.LogWarning($"[Analytics] {problem}");
        }

        private enum State
        {
            Starting,
            Ready,
            Silent,
        }

        private struct Entry
        {
            public AnalyticsEvent Event;
            public string Property;
            public string Value;
            public string UserId;
            public bool IsReset;
        }
    }
}
