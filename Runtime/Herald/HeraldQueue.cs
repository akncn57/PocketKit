using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace PocketKit.Herald
{
    /// <summary>Waits the given seconds in real time. Tests give one they finish by hand.</summary>
    public delegate UniTask HeraldDelay(float seconds, CancellationToken cancellation);

    /// <summary>
    /// Shows the acts that are ready, one at a time, in the lineup's order, only while the stage is free. Call
    /// <see cref="BeginVisit"/> each time the player arrives (the menu opens); acts that could not open because the stage
    /// was busy open when it becomes free, the rest wait for the next visit. No frame updates: it moves only when a visit
    /// begins, the stage becomes free or an act closes.
    /// </summary>
    public sealed class HeraldQueue : IDisposable
    {
        private readonly HeraldLineup _lineup;
        private readonly IHeraldStage _stage;
        private readonly IHeraldMemory _memory;
        private readonly IHeraldClock _clock;
        private readonly HeraldDelay _delay;

        // In show order: the lineup's acts first, then the ones it does not name.
        private readonly List<IHeraldAct> _acts = new List<IHeraldAct>();
        private readonly Dictionary<string, HeraldLineupEntry> _entries = new Dictionary<string, HeraldLineupEntry>();

        private readonly HashSet<string> _shownThisVisit = new HashSet<string>();

        // Acts that timed out or threw: asked again on the next visit, not on every turn of this one.
        private readonly HashSet<string> _skippedThisVisit = new HashSet<string>();

        private readonly CancellationTokenSource _life = new CancellationTokenSource();

        private HeraldState _state;
        private int _promosThisVisit;
        private bool _subscribed;
        private bool _running;
        private bool _disposed;

        /// <summary>Raised right before an act opens. Hook analytics here.</summary>
        public event Action<IHeraldAct> Showing;

        /// <summary>The visit number, 1 on the very first launch; 0 before the first <see cref="BeginVisit"/>.</summary>
        public int Visit => _state?.Visits ?? 0;

        /// <summary>The act that is open now, or null.</summary>
        public IHeraldAct Current { get; private set; }

        /// <summary>The acts in the order they are shown.</summary>
        public IReadOnlyList<IHeraldAct> Acts => _acts;

        public HeraldQueue(HeraldLineup lineup, IEnumerable<IHeraldAct> acts, IHeraldStage stage, IHeraldMemory memory,
            IHeraldClock clock = null, HeraldDelay delay = null)
        {
            _lineup = lineup != null ? lineup : throw new ArgumentNullException(nameof(lineup));
            _stage = stage ?? throw new ArgumentNullException(nameof(stage));
            _memory = memory ?? throw new ArgumentNullException(nameof(memory));
            _clock = clock ?? new SystemHeraldClock();
            _delay = delay ?? RealtimeDelay;

            foreach (var entry in lineup.Entries)
            {
                if (entry != null && !string.IsNullOrEmpty(entry.Id) && !_entries.ContainsKey(entry.Id))
                    _entries.Add(entry.Id, entry);
            }

            Order(acts);
        }

        /// <summary>
        /// The player arrived: counts the visit, forgets what this visit showed and starts showing. Calling it again
        /// begins a new visit.
        /// </summary>
        public void BeginVisit()
        {
            if (_disposed)
                return;

            _state = _memory.Load() ?? new HeraldState();
            _state.Visits++;
            _memory.Save(_state);

            _shownThisVisit.Clear();
            _skippedThisVisit.Clear();
            _promosThisVisit = 0;

            if (!_subscribed)
            {
                _stage.BecameFree += OnBecameFree;
                _subscribed = true;
            }

            RunAsync().Forget();
        }

        /// <summary>
        /// Whether the lineup lets this act open now, before asking it: enabled, and for a promo its visit, per visit cap,
        /// show count and cooldown. Shown acts and skipped ones wait for the next visit.
        /// </summary>
        public bool IsAllowed(IHeraldAct act)
        {
            if (_state == null || _shownThisVisit.Contains(act.Id) || _skippedThisVisit.Contains(act.Id))
                return false;

            _entries.TryGetValue(act.Id, out var entry);

            if (entry != null && !entry.Enabled)
                return false;

            if (entry != null && entry.Kind == HeraldActKind.Reward)
                return true;

            if (_state.Visits < _lineup.FirstPromoVisit || _promosThisVisit >= _lineup.MaxPromosPerVisit)
                return false;

            var record = entry != null ? _state.Find(act.Id) : null;

            if (record == null)
                return true;

            if (entry.MaxShows > 0 && record.Shows >= entry.MaxShows)
                return false;

            if (entry.CooldownHours > 0f && record.LastShownTicks > 0L)
            {
                var since = _clock.UtcNow - new DateTime(record.LastShownTicks, DateTimeKind.Utc);

                if (since.TotalHours < entry.CooldownHours)
                    return false;
            }

            return true;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            if (_subscribed)
                _stage.BecameFree -= OnBecameFree;

            _life.Cancel();
            _life.Dispose();
        }

        private void OnBecameFree() => RunAsync().Forget();

        private async UniTaskVoid RunAsync()
        {
            // One loop at a time; a stage that frees up while an act is open just lets the loop go on.
            if (_running || _disposed || _state == null)
                return;

            _running = true;
            var token = _life.Token;

            try
            {
                while (!token.IsCancellationRequested && _stage.IsFree)
                {
                    var act = await NextAsync(token);

                    // The stage may have filled while the act was asked; it is asked again when it frees.
                    if (act == null || !_stage.IsFree)
                        break;

                    Remember(act);
                    Current = act;
                    RaiseShowing(act);

                    try
                    {
                        await act.ShowAsync(token);
                    }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested)
                    {
                        // The act canceled its own screen (e.g. its tween was killed): it counts as closed.
                        // Only the queue's own token may stop the queue.
                    }
                    catch (Exception exception) when (!(exception is OperationCanceledException))
                    {
                        Debug.LogException(exception);
                    }
                    finally
                    {
                        Current = null;
                    }

                    if (_lineup.Gap > 0f)
                        await _delay(_lineup.Gap, token);
                }
            }
            catch (OperationCanceledException)
            {
                // Disposed while waiting.
            }
            finally
            {
                _running = false;
            }
        }

        private void RaiseShowing(IHeraldAct act)
        {
            var handlers = Showing;
            if (handlers == null)
                return;

            // One broken listener (e.g. analytics) must not stop the queue or the other listeners.
            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<IHeraldAct>)handler)(act);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        private async UniTask<IHeraldAct> NextAsync(CancellationToken token)
        {
            foreach (var act in _acts)
            {
                if (!IsAllowed(act))
                    continue;

                bool ready;

                try
                {
                    ready = await IsReadyAsync(act, token);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    // The act canceled its own check; only the queue's own token may stop the queue.
                    Debug.LogWarning($"Herald: '{act.Id}' canceled its check, skipped for this visit.");
                    _skippedThisVisit.Add(act.Id);
                    continue;
                }
                catch (Exception exception) when (!(exception is OperationCanceledException))
                {
                    Debug.LogException(exception);
                    _skippedThisVisit.Add(act.Id);
                    continue;
                }

                token.ThrowIfCancellationRequested();

                if (ready)
                    return act;
            }

            return null;
        }

        private async UniTask<bool> IsReadyAsync(IHeraldAct act, CancellationToken token)
        {
            using (var check = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                var answer = act.IsReadyAsync(check.Token);

                // Most acts answer at once; no timer needed then.
                if (answer.Status.IsCompleted())
                    return answer.GetAwaiter().GetResult();

                var timeout = _delay(_lineup.CheckTimeout, check.Token).SuppressCancellationThrow();
                var (answered, ready) = await UniTask.WhenAny(answer, timeout.AsUniTask());

                // Stops whichever is still waiting: the timer, or the act's own check.
                check.Cancel();
                token.ThrowIfCancellationRequested();

                if (answered)
                    return ready;

                Debug.LogWarning($"Herald: '{act.Id}' did not answer in {_lineup.CheckTimeout} s, skipped for this visit.");
                _skippedThisVisit.Add(act.Id);
                return false;
            }
        }

        private void Remember(IHeraldAct act)
        {
            _shownThisVisit.Add(act.Id);

            if (_entries.TryGetValue(act.Id, out var entry) && entry.Kind == HeraldActKind.Reward)
                return;

            // Counted when it opens, so a promo still counts if the app is closed on top of it.
            _promosThisVisit++;
            var record = _state.FindOrAdd(act.Id);
            record.Shows++;
            record.LastShownTicks = _clock.UtcNow.Ticks;
            _memory.Save(_state);
        }

        private void Order(IEnumerable<IHeraldAct> acts)
        {
            var named = new List<(int Index, IHeraldAct Act)>();
            var unnamed = new List<IHeraldAct>();
            var ids = new HashSet<string>();

            if (acts != null)
            {
                foreach (var act in acts)
                {
                    if (act == null)
                        continue;

                    if (string.IsNullOrEmpty(act.Id) || !ids.Add(act.Id))
                    {
                        Debug.LogWarning($"Herald: an act without an id or with a repeated id ('{act.Id}') is left out.");
                        continue;
                    }

                    var index = _lineup.IndexOf(act.Id);

                    if (index >= 0)
                    {
                        named.Add((index, act));
                    }
                    else
                    {
                        Debug.LogWarning($"Herald: '{act.Id}' is not in the lineup '{_lineup.name}'; shown last, as a promo.");
                        unnamed.Add(act);
                    }
                }
            }

            named.Sort((a, b) => a.Index.CompareTo(b.Index));

            foreach (var (_, act) in named)
                _acts.Add(act);

            _acts.AddRange(unnamed);
        }

        private static UniTask RealtimeDelay(float seconds, CancellationToken cancellation) =>
            UniTask.Delay(TimeSpan.FromSeconds(seconds), DelayType.Realtime, PlayerLoopTiming.Update, cancellation);
    }
}
