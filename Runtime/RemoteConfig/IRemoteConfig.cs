namespace PocketKit.RemoteConfig
{
    /// <summary>Where the values in use come from.</summary>
    public enum RemoteConfigState
    {
        /// <summary>The game's own values: nothing came from the server, now or before.</summary>
        Default,

        /// <summary>What an earlier launch brought.</summary>
        Cached,

        /// <summary>Asked for in this launch.</summary>
        Fresh,
    }

    /// <summary>
    /// Values that can be changed from a console without an update. Whoever asks always brings the game's own value, and
    /// gets it back when the console has none, or one that cannot be read. There is no other list of defaults.
    /// </summary>
    public interface IRemoteConfig
    {
        RemoteConfigState State { get; }

        bool GetBool(string key, bool fallback);

        /// <summary>A value from the console is brought between the two limits; the game's own is never touched.</summary>
        int GetInt(string key, int fallback, int min, int max);

        /// <summary>A value from the console is brought between the two limits; the game's own is never touched.</summary>
        float GetFloat(string key, float fallback, float min, float max);

        string GetString(string key, string fallback);
    }

    /// <summary>Always the game's own values: for tests, bots and reports, and a game without a console.</summary>
    public sealed class NullRemoteConfig : IRemoteConfig
    {
        public static readonly NullRemoteConfig Instance = new NullRemoteConfig();

        public RemoteConfigState State => RemoteConfigState.Default;

        public bool GetBool(string key, bool fallback) => fallback;

        public int GetInt(string key, int fallback, int min, int max) => fallback;

        public float GetFloat(string key, float fallback, float min, float max) => fallback;

        public string GetString(string key, string fallback) => fallback;
    }
}
