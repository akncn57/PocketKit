using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PocketKit.RemoteConfig
{
    /// <summary>
    /// The values of one launch. <see cref="Open"/> takes the last launch's values at once and asks for new ones;
    /// <see cref="Freeze"/> ends the waiting, and from then on nothing changes until the app starts again: a price must
    /// not move while the player looks at it. An answer that comes later is kept by the source for the next launch.
    /// </summary>
    public sealed class RemoteConfigService : IRemoteConfig
    {
        private readonly IRemoteConfigSource _source;
        private readonly TimeSpan _minAge;
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _overrides = new Dictionary<string, string>();

        private bool _isOpen;
        private bool _isFrozen;

        /// <param name="minAge">How old the server's last answer may be before it is asked again.</param>
        public RemoteConfigService(IRemoteConfigSource source, TimeSpan minAge)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _minAge = minAge;
        }

        public RemoteConfigState State { get; private set; }

        /// <summary>Nothing more will come in this launch; no need to wait.</summary>
        public bool IsSettled { get; private set; }

        /// <summary>What debug panels set on this device, until the app closes.</summary>
        public IReadOnlyDictionary<string, string> Overrides => _overrides;

        public void Open()
        {
            if (_isOpen)
                return;

            _isOpen = true;

            Ask(_source.Start, isReady =>
            {
                if (!isReady)
                {
                    IsSettled = true;
                    return;
                }

                // An answer that came too late for the last launch is waiting to be taken into use.
                Activate(RemoteConfigState.Cached, () => Ask(done => _source.Fetch(_minAge, done), isFetched =>
                {
                    if (isFetched && !_isFrozen)
                        Activate(RemoteConfigState.Fresh, () => IsSettled = true);
                    else
                        IsSettled = true;
                }));
            });
        }

        public void Freeze()
        {
            _isFrozen = true;
            IsSettled = true;
        }

        /// <summary>
        /// For debug panels: this value instead of the server's, until the app closes; null takes it back.
        /// </summary>
        public void Override(string key, string value)
        {
            if (value == null)
                _overrides.Remove(key);
            else
                _overrides[key] = value;
        }

        public void ClearOverrides() => _overrides.Clear();

        public bool GetBool(string key, bool fallback)
        {
            if (!TryGet(key, out var text))
                return fallback;

            switch (text.Trim().ToLowerInvariant())
            {
                case "true":
                case "1":
                case "yes":
                case "on":
                    return true;
                case "false":
                case "0":
                case "no":
                case "off":
                    return false;
                default:
                    return Unread(key, text, fallback);
            }
        }

        // Through double: a console may hold 3.0, and a number too big for an int still has to stop at the limit.
        public int GetInt(string key, int fallback, int min, int max) =>
            TryGetNumber(key, out var number)
                ? (int)Math.Round(Math.Min(Math.Max(number, min), max), MidpointRounding.AwayFromZero)
                : fallback;

        public float GetFloat(string key, float fallback, float min, float max) =>
            TryGetNumber(key, out var number) ? (float)Math.Min(Math.Max(number, min), max) : fallback;

        public string GetString(string key, string fallback) => TryGet(key, out var text) ? text : fallback;

        private bool TryGetNumber(string key, out double number)
        {
            number = 0d;

            if (!TryGet(key, out var text))
                return false;

            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && !double.IsNaN(number))
                return true;

            return Unread(key, text, false);
        }

        // An empty value is "not set": the console cannot save a number field without one.
        private bool TryGet(string key, out string text) =>
            (_overrides.TryGetValue(key, out text) || _values.TryGetValue(key, out text)) && !string.IsNullOrWhiteSpace(text);

        private static T Unread<T>(string key, string text, T fallback)
        {
            Debug.LogWarning($"[RemoteConfig] {key} cannot be read: \"{text}\". The game's own value is used.");
            return fallback;
        }

        private void Activate(RemoteConfigState state, Action then) => Ask(_source.Activate, _ =>
        {
            if (!_isFrozen)
                Take(state);

            then();
        });

        private void Take(RemoteConfigState state)
        {
            var values = _source.Read();
            _values.Clear();

            foreach (var pair in values)
                _values[pair.Key] = pair.Value;

            // Fresh also with nothing in it: the server was asked and has none.
            if (state == RemoteConfigState.Fresh || _values.Count > 0)
                State = state;
        }

        // A source that throws must not keep the game on its first screen.
        private static void Ask(Action<Action<bool>> question, Action<bool> answer)
        {
            var isAnswered = false;

            void Once(bool result)
            {
                if (isAnswered)
                    return;

                isAnswered = true;
                answer(result);
            }

            try
            {
                question(Once);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[RemoteConfig] {exception.Message}");
                Once(false);
            }
        }
    }
}
