using System;

namespace PocketKit.Herald
{
    /// <summary>
    /// The screen the acts open on, written by the game. Acts only open while it is free, so they never cover a screen
    /// the player opened or stop a scene from leaving.
    /// </summary>
    public interface IHeraldStage
    {
        /// <summary>False while another screen is open, the scene is leaving or anything else should not be covered.</summary>
        bool IsFree { get; }

        /// <summary>Raised when <see cref="IsFree"/> turns true again; acts that were waiting go on.</summary>
        event Action BecameFree;
    }
}
