namespace PocketKit.Audio
{
    /// <summary>
    /// Plays cues. <see cref="SoundPlayer"/> is the real one; <see cref="SilentSoundPlayer"/> plays nothing.
    /// </summary>
    public interface ISoundPlayer
    {
        IMusicPlayer Music { get; }

        /// <summary>Plays the cue unless its limits skip it. A null cue plays nothing.</summary>
        /// <param name="volume">Times the cue's own volume.</param>
        /// <param name="pan">-1 left, 1 right.</param>
        /// <param name="pitch">Times the cue's own pitch.</param>
        SoundHandle Play(SoundCue cue, float volume = 1f, float pan = 0f, float pitch = 1f);

        /// <summary>Fades the sound out over its cue's fade. A finished or empty handle does nothing.</summary>
        void Stop(SoundHandle sound);

        bool IsPlaying(SoundHandle sound);

        float GetVolume(SoundChannel channel);

        void SetVolume(SoundChannel channel, float volume);

        /// <summary>
        /// Loops that are held with the game fade out, and come back where they were. Other sounds play on.
        /// </summary>
        void SetLoopsPaused(bool paused);

        /// <summary>Cuts every sound of the channel at once. Not the music: that is <see cref="Music"/>.</summary>
        void StopAll(SoundChannel channel);
    }

    /// <summary>One track at a time, crossfading into the next.</summary>
    public interface IMusicPlayer
    {
        /// <summary>The track playing or fading in; null in silence.</summary>
        SoundCue Current { get; }

        /// <summary>Crossfades to the track. The one already playing goes on undisturbed; null fades to silence.</summary>
        void Play(SoundCue track, float seconds = 1f);

        /// <summary>Turns the music down under something else (a pause, a window) and back up with 1.</summary>
        void SetLevel(float level, float seconds = 0.3f);

        /// <summary>0 clear, 1 as if heard through a wall.</summary>
        void SetMuffle(float amount, float seconds = 0.3f);
    }

    /// <summary>Plays nothing: for tests, tools and games without their sounds set up.</summary>
    public sealed class SilentSoundPlayer : ISoundPlayer, IMusicPlayer
    {
        public static readonly SilentSoundPlayer Instance = new SilentSoundPlayer();

        public IMusicPlayer Music => this;

        public SoundCue Current => null;

        public SoundHandle Play(SoundCue cue, float volume = 1f, float pan = 0f, float pitch = 1f) => default;

        public void Stop(SoundHandle sound)
        {
        }

        public bool IsPlaying(SoundHandle sound) => false;

        public float GetVolume(SoundChannel channel) => 0f;

        public void SetVolume(SoundChannel channel, float volume)
        {
        }

        public void SetLoopsPaused(bool paused)
        {
        }

        public void StopAll(SoundChannel channel)
        {
        }

        public void Play(SoundCue track, float seconds = 1f)
        {
        }

        public void SetLevel(float level, float seconds = 0.3f)
        {
        }

        public void SetMuffle(float amount, float seconds = 0.3f)
        {
        }
    }
}
