namespace PocketKit.Audio
{
    /// <summary>The three volumes a player usually gets in a settings screen.</summary>
    public enum SoundChannel
    {
        Music = 0,

        /// <summary>The world: shots, hits, rewards, ambience.</summary>
        Effects = 1,

        /// <summary>Buttons and windows. Never turned down by a louder sound.</summary>
        Interface = 2,
    }
}
