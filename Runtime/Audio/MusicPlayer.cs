using UnityEngine;

namespace PocketKit.Audio
{
    /// <summary>Two decks taking turns: the new track fades in on one while the old one fades out on the other.</summary>
    internal sealed class MusicPlayer : IMusicPlayer
    {
        private readonly Deck[] _decks;
        private int _live;
        private float _channelVolume = 1f;
        private VolumeFade _level = new VolumeFade(1f);
        private VolumeFade _muffle = new VolumeFade(0f);

        public MusicPlayer(ISoundOutput output)
        {
            _decks = new[] { new Deck(output.CreateVoice(true)), new Deck(output.CreateVoice(true)) };
        }

        public SoundCue Current { get; private set; }

        public void Play(SoundCue track, float seconds = 1f)
        {
            if (track != null && (track.Clips.Count == 0 || track.Clips[0] == null))
                track = null;

            if (track == Current)
                return;

            Current = track;
            var live = _decks[_live];

            // Asked back while still fading to silence: it turns around.
            if (track != null && live.Track == track)
            {
                live.Fade.To(1f, seconds);
                Apply();
                return;
            }

            live.Fade.To(0f, seconds);

            if (track != null)
            {
                _live = 1 - _live;
                var next = _decks[_live];

                // The same for the track before: a boss that dies at once does not start the run's music over.
                if (next.Track != track)
                {
                    next.Track = track;
                    next.Fade = new VolumeFade(0f);
                    next.Voice.Play(track.Clips[0], 0f, 1f, 0f, track.Loop);
                }

                next.Fade.To(1f, seconds);
            }

            Apply();
        }

        public void SetLevel(float level, float seconds = 0.3f) => _level.To(Mathf.Clamp01(level), seconds);

        public void SetMuffle(float amount, float seconds = 0.3f) => _muffle.To(Mathf.Clamp01(amount), seconds);

        public void SetChannelVolume(float volume)
        {
            _channelVolume = volume;
            Apply();
        }

        public void Tick(float deltaTime)
        {
            _level.Tick(deltaTime);
            _muffle.Tick(deltaTime);

            foreach (var deck in _decks)
                deck.Fade.Tick(deltaTime);

            Apply();
        }

        private void Apply()
        {
            foreach (var deck in _decks)
            {
                if (deck.Track == null)
                    continue;

                if (deck.Fade.IsDone && deck.Fade.Value <= 0f)
                {
                    deck.Voice.Stop();
                    deck.Track = null;
                    continue;
                }

                // A quarter sine keeps the loudness even through the middle of a crossfade.
                var fade = Mathf.Sin(deck.Fade.Value * Mathf.PI * 0.5f);
                deck.Voice.Volume = deck.Track.Volume * fade * _level.Value * _channelVolume;
                deck.Voice.Muffle = _muffle.Value;
            }
        }

        private sealed class Deck
        {
            public readonly ISoundVoice Voice;
            public SoundCue Track;
            public VolumeFade Fade = new VolumeFade(0f);

            public Deck(ISoundVoice voice) => Voice = voice;
        }
    }
}
