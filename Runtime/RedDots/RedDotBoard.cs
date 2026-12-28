using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.RedDots
{
    /// <summary>
    /// Every dot's reasons in one tree. Features add sources; buttons watch a path and light while any source on it
    /// or under it is lit. Nothing is polled: a watcher hears only when its own path's count changes.
    /// </summary>
    public sealed class RedDotBoard
    {
        private readonly List<IRedDotSource> _sources = new List<IRedDotSource>();

        // Each source's own handler, so a change is told with that source's path.
        private readonly Dictionary<IRedDotSource, Action> _handlers = new Dictionary<IRedDotSource, Action>();
        private readonly List<Watcher> _watchers = new List<Watcher>();

        /// <summary>Raised with the path of a source that was added, removed or changed.</summary>
        public event Action<string> Changed;

        public IReadOnlyList<IRedDotSource> Sources => _sources;

        /// <summary>Adds a source; dispose the result to take it away (a feature whose scope ends).</summary>
        public IDisposable Add(IRedDotSource source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            RedDotPath.Check(source.Path);

            if (!_handlers.ContainsKey(source))
            {
                void OnChanged() => Notify(source.Path);

                _sources.Add(source);
                _handlers.Add(source, OnChanged);
                source.Changed += OnChanged;
                Notify(source.Path);
            }

            return new Handle(() => Remove(source));
        }

        /// <summary>Adds a <see cref="RedDotFlag"/> at the path and returns it.</summary>
        public RedDotFlag AddFlag(string path, int count = 0)
        {
            var flag = new RedDotFlag(path, count);
            Add(flag);
            return flag;
        }

        public void Remove(IRedDotSource source)
        {
            if (source == null || !_handlers.TryGetValue(source, out var onChanged))
                return;

            _handlers.Remove(source);
            _sources.Remove(source);
            source.Changed -= onChanged;
            Notify(source.Path);
        }

        /// <summary>The sum of the counts on <paramref name="path"/> and under it; "" counts everything.</summary>
        public int Count(string path)
        {
            path ??= string.Empty;
            var count = 0;

            foreach (var source in _sources)
            {
                if (RedDotPath.IsUnder(source.Path, path))
                    count += Math.Max(0, source.Count);
            }

            return count;
        }

        public bool IsLit(string path) => Count(path) > 0;

        /// <summary>
        /// Calls <paramref name="onCount"/> now with the path's count, then whenever it changes. Dispose the result to
        /// stop.
        /// </summary>
        public IDisposable Watch(string path, Action<int> onCount)
        {
            if (onCount == null)
                throw new ArgumentNullException(nameof(onCount));

            var watcher = new Watcher(path ?? string.Empty, onCount) { Last = Count(path) };
            _watchers.Add(watcher);
            Call(watcher, watcher.Last);
            return new Handle(() =>
            {
                watcher.Stopped = true;
                _watchers.Remove(watcher);
            });
        }

        private void Notify(string sourcePath)
        {
            if (_watchers.Count > 0)
            {
                // A watcher may stop watching, or start another one, from inside its callback.
                foreach (var watcher in _watchers.ToArray())
                {
                    if (watcher.Stopped || !RedDotPath.IsUnder(sourcePath, watcher.Path))
                        continue;

                    var count = Count(watcher.Path);

                    if (count == watcher.Last)
                        continue;

                    watcher.Last = count;
                    Call(watcher, count);
                }
            }

            Changed?.Invoke(sourcePath);
        }

        private static void Call(Watcher watcher, int count)
        {
            // One broken button must not keep the others dark.
            try
            {
                watcher.OnCount(count);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private sealed class Watcher
        {
            public readonly string Path;
            public readonly Action<int> OnCount;
            public int Last;
            public bool Stopped;

            public Watcher(string path, Action<int> onCount)
            {
                Path = path;
                OnCount = onCount;
            }
        }

        private sealed class Handle : IDisposable
        {
            private Action _dispose;

            public Handle(Action dispose)
            {
                _dispose = dispose;
            }

            public void Dispose()
            {
                _dispose?.Invoke();
                _dispose = null;
            }
        }
    }
}
