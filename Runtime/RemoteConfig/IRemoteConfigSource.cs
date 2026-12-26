using System;
using System.Collections.Generic;

namespace PocketKit.RemoteConfig
{
    /// <summary>
    /// The backend the values come from (Firebase Remote Config). Every answer comes once and on the main thread. The
    /// backend keeps what it fetched on the phone, for the next launch.
    /// </summary>
    public interface IRemoteConfigSource
    {
        /// <param name="done">False when the backend does not run on this device.</param>
        void Start(Action<bool> done);

        /// <summary>Takes what was last fetched into use. False when that did not work.</summary>
        void Activate(Action<bool> done);

        /// <summary>
        /// Asks the server, unless it answered within <paramref name="minAge"/>: then that answer still counts. False
        /// without a connection.
        /// </summary>
        void Fetch(TimeSpan minAge, Action<bool> done);

        /// <summary>The values in use, as texts; only the keys the server sent.</summary>
        IReadOnlyDictionary<string, string> Read();
    }

    /// <summary>A build without the backend.</summary>
    public sealed class NullRemoteConfigSource : IRemoteConfigSource
    {
        private static readonly Dictionary<string, string> Nothing = new Dictionary<string, string>();

        public void Start(Action<bool> done) => done(false);

        public void Activate(Action<bool> done) => done(false);

        public void Fetch(TimeSpan minAge, Action<bool> done) => done(false);

        public IReadOnlyDictionary<string, string> Read() => Nothing;
    }
}
