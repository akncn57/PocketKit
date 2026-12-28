using System;

namespace PocketKit.TrustedTime
{
    /// <summary>Asks a server for the time.</summary>
    public interface IServerTime
    {
        /// <param name="onAnswer">
        /// Called once, on the main thread: the Unix seconds, or null when there was no usable answer in time.
        /// </param>
        void Ask(Action<long?> onAnswer);
    }

    /// <summary>The device's own clock, which the player can change.</summary>
    public interface IDeviceTime
    {
        long UnixSeconds { get; }
    }

    /// <summary>
    /// Counts seconds from any start, whatever the player does to the clock. It only has to be right while the game is in
    /// the foreground.
    /// </summary>
    public interface IElapsedCounter
    {
        double Seconds { get; }
    }

    /// <summary>Keeps the last time seen on the device between launches. The game may write its own to use its save system.</summary>
    public interface ITrustedTimeMemory
    {
        /// <returns>Unix seconds; 0 when nothing was saved yet.</returns>
        long Load();

        void Save(long unixSeconds);
    }

    public sealed class SystemDeviceTime : IDeviceTime
    {
        public long UnixSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    /// <summary>Remembers only while the app runs. For tests.</summary>
    public sealed class InMemoryTrustedTimeMemory : ITrustedTimeMemory
    {
        private long _lastSeen;

        public long Load() => _lastSeen;

        public void Save(long unixSeconds) => _lastSeen = unixSeconds;
    }
}
