using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;

namespace PocketKit.Events
{
    /// <summary>
    /// Typed publish/subscribe hub. Lets systems react to each other without direct references.
    /// </summary>
    /// <remarks>
    /// A throwing handler never stops the other handlers from receiving the event.
    /// With an <c>exceptionHandler</c> the exception is passed to it (e.g. Debug.LogException).
    /// Without one, it is rethrown once every handler has run, so nothing fails silently.
    /// </remarks>
    public sealed class EventBus : IEventBus
    {
        private readonly Dictionary<Type, object> _channels = new();
        private readonly Action<Exception> _exceptionHandler;

        public EventBus(Action<Exception> exceptionHandler = null)
        {
            _exceptionHandler = exceptionHandler;
        }

        public void Publish<TEvent>(in TEvent gameEvent) where TEvent : struct, IGameEvent
        {
            if (_channels.TryGetValue(typeof(TEvent), out var channel))
                ((Channel<TEvent>)channel).Publish(gameEvent);
        }

        public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IGameEvent
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            if (!_channels.TryGetValue(typeof(TEvent), out var channel))
            {
                channel = new Channel<TEvent>(_exceptionHandler);
                _channels.Add(typeof(TEvent), channel);
            }

            return ((Channel<TEvent>)channel).Add(handler);
        }

        private sealed class Channel<TEvent> where TEvent : struct, IGameEvent
        {
            private readonly Action<Exception> _exceptionHandler;
            private readonly List<Subscription> _subscriptions = new();
            private Subscription[] _snapshot = Array.Empty<Subscription>();
            private bool _isSnapshotDirty;

            public Channel(Action<Exception> exceptionHandler)
            {
                _exceptionHandler = exceptionHandler;
            }

            public IDisposable Add(Action<TEvent> handler)
            {
                var subscription = new Subscription(this, handler);
                _subscriptions.Add(subscription);
                _isSnapshotDirty = true;
                return subscription;
            }

            public void Publish(in TEvent gameEvent)
            {
                // Iterate a snapshot so handlers can subscribe or unsubscribe while we are publishing.
                // The snapshot is rebuilt only when the list changed, so normal publishing doesn't allocate.
                if (_isSnapshotDirty)
                {
                    _snapshot = _subscriptions.ToArray();
                    _isSnapshotDirty = false;
                }

                // Allocated only when a handler throws and there is no exception handler.
                List<Exception> unhandled = null;

                foreach (var subscription in _snapshot)
                {
                    // A handler earlier in this loop may have disposed this one.
                    if (!subscription.IsActive)
                        continue;

                    try
                    {
                        subscription.Handler(gameEvent);
                    }
                    catch (Exception exception)
                    {
                        if (_exceptionHandler != null)
                            _exceptionHandler(exception);
                        else
                            (unhandled ??= new List<Exception>()).Add(exception);
                    }
                }

                if (unhandled == null)
                    return;

                if (unhandled.Count == 1)
                    ExceptionDispatchInfo.Capture(unhandled[0]).Throw();

                throw new AggregateException(unhandled);
            }

            private void Remove(Subscription subscription)
            {
                if (_subscriptions.Remove(subscription))
                    _isSnapshotDirty = true;
            }

            private sealed class Subscription : IDisposable
            {
                private readonly Channel<TEvent> _owner;

                public Subscription(Channel<TEvent> owner, Action<TEvent> handler)
                {
                    _owner = owner;
                    Handler = handler;
                }

                public Action<TEvent> Handler { get; }
                public bool IsActive { get; private set; } = true;

                public void Dispose()
                {
                    if (!IsActive)
                        return;

                    IsActive = false;
                    _owner.Remove(this);
                }
            }
        }
    }
}
