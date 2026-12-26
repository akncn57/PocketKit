namespace PocketKit.Audio
{
    /// <summary>
    /// One playing sound. The default value is no sound, and a finished sound's handle never points at a new one.
    /// </summary>
    public readonly struct SoundHandle
    {
        internal readonly int Voice;
        internal readonly int Play;

        internal SoundHandle(int voice, int play)
        {
            Voice = voice;
            Play = play;
        }

        /// <summary>False when the sound was skipped (too soon, too many) and nothing plays.</summary>
        public bool IsValid => Play != 0;
    }
}
