using System;

namespace PocketKit.TrustedTime
{
    /// <summary>
    /// Takes the time from a server once and counts on from there, so changing the device's clock changes nothing while the
    /// game runs. Whoever creates it tells it when the game goes to the background and comes back.
    /// </summary>
    /// <remarks>Not thread safe: use it from the main thread.</remarks>
    public sealed class TrustedClock : ITrustedClock, IDisposable
    {
        /// <summary>Phones correct their own clocks by a little; less than this is not somebody setting it back.</summary>
        public const long DefaultToleranceSeconds = 60L;

        private readonly IServerTime _server;
        private readonly IDeviceTime _device;
        private readonly IElapsedCounter _counter;
        private readonly ITrustedTimeMemory _memory;
        private readonly Action<Exception> _onError;
        private readonly long _tolerance;

        // The server's answer, and what the device and the counter showed when it came.
        private long _serverAt;
        private long _deviceAt;
        private double _counterAt;

        // On the device's clock, not the server's: a phone that is honestly some minutes off must not look turned back.
        private long _lastSeen;

        // An answer to an older question is not used: the phone may have slept in between.
        private int _question;
        private bool _isAsking;
        private bool _isAway;
        private bool _isDisposed;

        /// <param name="memory">Null to remember only while the app runs.</param>
        /// <param name="onError">Told about a part or a listener that throws (e.g. Debug.LogException).</param>
        public TrustedClock(IServerTime server, IDeviceTime device, IElapsedCounter counter, ITrustedTimeMemory memory = null,
            Action<Exception> onError = null, long toleranceSeconds = DefaultToleranceSeconds)
        {
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _counter = counter ?? throw new ArgumentNullException(nameof(counter));
            _memory = memory ?? new InMemoryTrustedTimeMemory();
            _onError = onError;
            _tolerance = toleranceSeconds >= 0L
                ? toleranceSeconds
                : throw new ArgumentOutOfRangeException(nameof(toleranceSeconds), "The tolerance cannot be negative.");

            try
            {
                _lastSeen = _memory.Load();
            }
            catch (Exception exception)
            {
                _onError?.Invoke(exception);
            }
        }

        public bool IsVerified { get; private set; }

        public bool IsTurnedBack => !IsVerified && _device.UnixSeconds < _lastSeen - _tolerance;

        public long Now => IsVerified ? _serverAt + SinceAnswer() : _device.UnixSeconds;

        public event Action Verified;

        public long ElapsedSince(long unixSeconds) => Math.Max(0L, Now - unixSeconds);

        public void Verify()
        {
            // Away, the answer would be old by the time the game is back; Resume asks.
            if (_isAsking || _isAway || _isDisposed)
                return;

            _isAsking = true;
            var question = ++_question;

            try
            {
                _server.Ask(answer => OnAnswer(question, answer));
            }
            catch (Exception exception)
            {
                if (question == _question)
                    _isAsking = false;

                _onError?.Invoke(exception);
            }
        }

        /// <summary>The game goes to the background, where the phone may end it: saves the last time seen.</summary>
        public void Suspend()
        {
            if (_isAway || _isDisposed)
                return;

            _isAway = true;
            _isAsking = false;
            _question++;
            Remember();
        }

        /// <summary>
        /// The game is back. Whether the counter went on while the phone slept differs between phones, so the old answer is
        /// dropped and the server asked again.
        /// </summary>
        public void Resume()
        {
            if (!_isAway || _isDisposed)
                return;

            _isAway = false;
            IsVerified = false;
            Verify();
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            if (!_isAway)
                Remember();

            _isDisposed = true;
            _question++;
        }

        private void OnAnswer(int question, long? answer)
        {
            if (question != _question || !_isAsking)
                return;

            _isAsking = false;

            // No internet is no error. An older answer of this visit still counts.
            if (answer == null || answer.Value <= 0L)
                return;

            _serverAt = answer.Value;
            _deviceAt = _device.UnixSeconds;
            _counterAt = _counter.Seconds;
            IsVerified = true;

            // Starts over from here: a clock that was wrongly ahead and is right now must not count as turned back forever.
            _lastSeen = _deviceAt;
            Save();
            RaiseVerified();
        }

        private void Remember()
        {
            // Verified, the counter knows what the device's clock should show, even if it was set back meanwhile.
            var seen = IsVerified ? Math.Max(_device.UnixSeconds, _deviceAt + SinceAnswer()) : _device.UnixSeconds;

            if (seen <= _lastSeen)
                return;

            _lastSeen = seen;
            Save();
        }

        private void Save()
        {
            try
            {
                _memory.Save(_lastSeen);
            }
            catch (Exception exception)
            {
                _onError?.Invoke(exception);
            }
        }

        private void RaiseVerified()
        {
            if (Verified == null)
                return;

            // One broken feature must not keep the time from the others.
            foreach (var listener in Verified.GetInvocationList())
            {
                try
                {
                    ((Action)listener)();
                }
                catch (Exception exception)
                {
                    _onError?.Invoke(exception);
                }
            }
        }

        private long SinceAnswer() => (long)Math.Max(0d, _counter.Seconds - _counterAt);
    }
}
