using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using PocketKit.Herald;

namespace PocketKit.Tests
{
    internal sealed class FakeStage : IHeraldStage
    {
        private bool _isFree = true;

        public event Action BecameFree;

        public bool IsFree
        {
            get => _isFree;
            set
            {
                var freed = value && !_isFree;
                _isFree = value;

                if (freed)
                    BecameFree?.Invoke();
            }
        }

        public bool HasListener => BecameFree != null;
    }

    /// <summary>
    /// An act whose answers and screens are finished by hand. By default it is ready at once and its screen stays open
    /// until <see cref="Close"/>.
    /// </summary>
    internal class FakeAct : IHeraldAct
    {
        private readonly List<string> _log;
        private UniTaskCompletionSource _screen;
        private UniTaskCompletionSource<bool> _answer;

        public string Id { get; }
        public bool Ready = true;
        public bool AnswersLater;
        public bool ClosesAtOnce;
        public Exception CheckThrows;
        public Exception ShowThrows;
        public int Checks;
        public int Shows;
        public CancellationToken LastCheckToken;

        public bool IsOpen => _screen != null;

        public FakeAct(string id, List<string> log = null)
        {
            Id = id;
            _log = log;
        }

        public UniTask<bool> IsReadyAsync(CancellationToken cancellation)
        {
            Checks++;
            LastCheckToken = cancellation;

            if (CheckThrows != null)
                throw CheckThrows;

            if (!AnswersLater)
                return UniTask.FromResult(Ready);

            _answer = new UniTaskCompletionSource<bool>();
            return _answer.Task;
        }

        public UniTask ShowAsync(CancellationToken cancellation)
        {
            Shows++;
            _log?.Add(Id);

            if (ShowThrows != null)
                throw ShowThrows;

            if (ClosesAtOnce)
                return UniTask.CompletedTask;

            var screen = new UniTaskCompletionSource();
            _screen = screen;

            cancellation.Register(() =>
            {
                if (_screen == screen)
                    _screen = null;

                screen.TrySetCanceled();
            });

            return screen.Task;
        }

        public void Answer(bool ready) => _answer.TrySetResult(ready);

        public void Close()
        {
            var screen = _screen;
            _screen = null;
            screen.TrySetResult();
        }
    }

    internal sealed class FakeClock : IHeraldClock
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);
    }

    /// <summary>Delays that finish only when told; <see cref="Instant"/> makes them finish at once.</summary>
    internal sealed class ManualDelay
    {
        private readonly List<(float Seconds, UniTaskCompletionSource Source)> _pending =
            new List<(float, UniTaskCompletionSource)>();

        public bool Instant = true;

        public int PendingCount => _pending.Count;

        public UniTask Wait(float seconds, CancellationToken cancellation)
        {
            if (Instant)
                return UniTask.CompletedTask;

            var source = new UniTaskCompletionSource();
            cancellation.Register(() => source.TrySetCanceled());
            _pending.Add((seconds, source));
            return source.Task;
        }

        /// <summary>Finishes the oldest delay that is still waiting.</summary>
        public void Finish()
        {
            while (_pending.Count > 0)
            {
                var (_, source) = _pending[0];
                _pending.RemoveAt(0);

                if (source.TrySetResult())
                    return;
            }
        }
    }

    // VContainer refuses the same class registered twice for one interface; real acts are each their own class.
    internal sealed class OtherFakeAct : FakeAct
    {
        public OtherFakeAct(string id, List<string> log = null) : base(id, log)
        {
        }
    }
}
