namespace PocketKit.Analytics
{
    /// <summary>
    /// What the game tells about its players. Nothing here waits, throws or answers: measuring must never hold up the
    /// game. <see cref="AnalyticsService"/> is the real one, <see cref="NullAnalytics"/> tells nobody.
    /// </summary>
    public interface IAnalytics
    {
        void Log(AnalyticsEvent happened);

        /// <summary>Something true of the player from now on; it goes with every later event.</summary>
        void SetProperty(string name, string value);

        /// <summary>A random id, never a name or an address.</summary>
        void SetUserId(string id);

        /// <summary>The player asked to be forgotten: what comes next belongs to somebody new.</summary>
        void ResetUser();
    }

    /// <summary>For tests, bots and scenes without analytics.</summary>
    public sealed class NullAnalytics : IAnalytics
    {
        public void Log(AnalyticsEvent happened)
        {
        }

        public void SetProperty(string name, string value)
        {
        }

        public void SetUserId(string id)
        {
        }

        public void ResetUser()
        {
        }
    }
}
