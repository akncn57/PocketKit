using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.Notifications
{
    /// <summary>
    /// Local notifications for a game that is closed. Each time the player leaves, every feature says what it would send,
    /// the planner picks, and the phone gets the plan; when the player is back the plan is taken back. One for the app,
    /// since the player may leave in any scene. No frame updates: it moves only when the player leaves or returns.
    /// </summary>
    public sealed class NotificationCenter : IDisposable
    {
        private readonly NotificationRules _rules;
        private readonly INotificationPhone _phone;
        private readonly INotificationApp _app;
        private readonly INotificationMemory _memory;
        private readonly INotificationClock _clock;
        private readonly List<INotificationSource> _sources = new List<INotificationSource>();

        // What the last scene's sources wanted as they went, for a player who leaves while the next one loads.
        private readonly List<NotificationNote> _leftover = new List<NotificationNote>();

        private bool _started;
        private OpenedNotification _opened;
        private OpenedNotification _uncounted;
        private NotificationNote _test;
        private TimeSpan _testWait;

        public NotificationCenter(NotificationRules rules, INotificationPhone phone, INotificationApp app, INotificationMemory memory = null,
            INotificationClock clock = null)
        {
            _rules = rules != null ? rules : throw new ArgumentNullException(nameof(rules));
            _phone = phone ?? throw new ArgumentNullException(nameof(phone));
            _app = app ?? throw new ArgumentNullException(nameof(app));
            _memory = memory ?? new PlayerPrefsNotificationMemory();
            _clock = clock ?? new SystemNotificationClock();
            _app.Left += OnLeft;
            _app.Returned += OnReturned;
        }

        /// <summary>The game's own switch. Off sends nothing; the phone's permission is asked apart.</summary>
        public bool Enabled { get; set; } = true;

        public NotificationPermission Permission => _phone.Permission;

        /// <summary>Enabled, and the phone allows it.</summary>
        public bool CanSend => Enabled && Permission == NotificationPermission.Granted;

        /// <summary>The player came back; the permission may have changed in the phone's settings.</summary>
        public event Action Returned;

        /// <summary>A tapped notification brought the player in; <see cref="TakeOpened"/> has it.</summary>
        public event Action Opened;

        /// <summary>Adds a feature. Dispose what it returns when the feature goes (the scene closes).</summary>
        public IDisposable Add(INotificationSource source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            if (_sources.Count == 0)
                _leftover.Clear();

            _sources.Add(source);
            Begin();
            return new Handle(this, source);
        }

        /// <summary>What would go out if the player left now, whatever the switch and the permission say.</summary>
        public List<PlannedNotification> Plan() => Plan(_memory.Load());

        public void AskPermission(Action<bool> done) => _phone.AskPermission(done);

        public void OpenSettings() => _phone.OpenSettings();

        /// <summary>The notification the player came in with, once; null when there is none.</summary>
        public OpenedNotification TakeOpened()
        {
            var opened = _opened;
            _opened = null;
            return opened;
        }

        /// <summary>The same as <see cref="TakeOpened"/>, apart from it: for whoever only counts them.</summary>
        public OpenedNotification TakeUncounted()
        {
            var opened = _uncounted;
            _uncounted = null;
            return opened;
        }

        /// <summary>For debug panels: sends this note too, that long after the player leaves.</summary>
        public void SendTest(NotificationNote note, TimeSpan wait)
        {
            _test = note;
            _testWait = wait;
        }

        /// <summary>For debug panels: forgets what was told once.</summary>
        public void ForgetSent()
        {
            var state = _memory.Load();
            state.Waiting.Clear();
            state.Sent.Clear();
            _memory.Save(state);
        }

        public void Dispose()
        {
            _app.Left -= OnLeft;
            _app.Returned -= OnReturned;
            _sources.Clear();
        }

        // With the first source, not before: a player who leaves on the splash keeps the plan of the last visit.
        private void Begin()
        {
            if (_started)
                return;

            _started = true;
            Arrive();
        }

        private void OnReturned()
        {
            if (!_started)
                return;

            Arrive();
            Returned?.Invoke();
        }

        private void Arrive()
        {
            _phone.CancelAll();
            _phone.ClearShown();

            var state = _memory.Load();
            var now = _clock.Now.Ticks;

            foreach (var waiting in state.Waiting)
            {
                if (waiting.Time <= now && !state.Sent.Contains(waiting.Key))
                    state.Sent.Add(waiting.Key);
            }

            state.Waiting.Clear();
            var payload = _phone.OpenedWith();
            var opened = payload == state.LastOpened ? null : OpenedNotification.Unpack(payload);

            if (opened != null)
                state.LastOpened = payload;

            _memory.Save(state);

            if (opened == null)
                return;

            if (state.LeftAt > 0L && now > state.LeftAt)
                opened.Away = TimeSpan.FromTicks(now - state.LeftAt);

            _opened = opened;
            _uncounted = opened;
            Opened?.Invoke();
        }

        private void OnLeft()
        {
            if (!_started)
                return;

            _phone.CancelAll();

            if (!CanSend)
                return;

            var state = _memory.Load();
            var number = 1;
            state.LeftAt = _clock.Now.Ticks;

            if (_test != null)
                Schedule(number++, new PlannedNotification(_test, _clock.Now + _testWait));

            _test = null;

            foreach (var planned in Plan(state))
            {
                Schedule(number++, planned);

                if (planned.Note.OnceKey.Length > 0)
                    state.Waiting.Add(new WaitingNotification { Key = planned.Note.OnceKey, Time = planned.Time.Ticks });
            }

            _memory.Save(state);
        }

        private void Schedule(int number, PlannedNotification planned) =>
            _phone.Schedule(number, planned, _rules.ChannelOf(planned.Note), OpenedNotification.Pack(planned));

        private List<PlannedNotification> Plan(NotificationState state) =>
            NotificationPlanner.Plan(Collect(), _rules, _clock.Now, state.Sent.Contains);

        private List<NotificationNote> Collect()
        {
            if (_sources.Count == 0)
                return _leftover;

            var notes = new List<NotificationNote>();

            foreach (var source in _sources)
                Ask(source, notes);

            return notes;
        }

        private void Ask(INotificationSource source, List<NotificationNote> notes)
        {
            // One broken feature must not silence the others.
            try
            {
                source.Collect(new NotificationTimes(_clock.Now, _rules.TimeOfDay, _clock.ToLocal), notes);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private void Remove(INotificationSource source)
        {
            if (_sources.Remove(source))
                Ask(source, _leftover);
        }

        private sealed class Handle : IDisposable
        {
            private readonly NotificationCenter _center;
            private INotificationSource _source;

            public Handle(NotificationCenter center, INotificationSource source)
            {
                _center = center;
                _source = source;
            }

            public void Dispose()
            {
                if (_source == null)
                    return;

                _center.Remove(_source);
                _source = null;
            }
        }
    }
}
