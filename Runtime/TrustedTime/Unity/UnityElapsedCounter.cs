using UnityEngine;

namespace PocketKit.TrustedTime.Unity
{
    /// <summary>Unity's time since the start of the app.</summary>
    public sealed class UnityElapsedCounter : IElapsedCounter
    {
        public double Seconds => Time.realtimeSinceStartupAsDouble;
    }
}
