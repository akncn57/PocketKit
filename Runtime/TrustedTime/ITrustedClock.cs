using System;

namespace PocketKit.TrustedTime
{
    /// <summary>
    /// The time for everything that runs on while the game is closed. The server's once it answered, the device's until
    /// then. It never punishes: the game reads <see cref="IsVerified"/> and decides.
    /// </summary>
    public interface ITrustedClock
    {
        /// <summary>
        /// Now, in Unix seconds. It may jump, also back, when <see cref="IsVerified"/> changes; use
        /// <see cref="ElapsedSince"/> for the time that passed.
        /// </summary>
        long Now { get; }

        /// <summary>
        /// Whether <see cref="Now"/> comes from the server. False until it answers, without internet, and again each time
        /// the game comes back from the background, until it answered anew.
        /// </summary>
        bool IsVerified { get; }

        /// <summary>
        /// The time is not verified and the device's clock is behind what it showed earlier, also in an earlier launch:
        /// somebody set it back.
        /// </summary>
        bool IsTurnedBack { get; }

        /// <summary>Raised every time the server's time arrives: after the start, and after each return to the game.</summary>
        event Action Verified;

        /// <summary>The seconds since a moment taken from <see cref="Now"/>. 0 when that moment is ahead, never negative.</summary>
        long ElapsedSince(long unixSeconds);

        /// <summary>Asks the server again, for example when the internet is back. Does nothing while an answer is on its way.</summary>
        void Verify();
    }
}
