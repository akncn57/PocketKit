using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace PocketKit.Audio
{
    /// <summary>
    /// Plays <see cref="SoundCue"/>s on a fixed number of voices. A crowd asks for far more sounds than anyone can hear,
    /// so each cue has a smallest interval and a most at once, and when every voice is busy the least important sound
    /// gives way. Important sounds also turn the others down while they last.
    /// Call <see cref="Tick"/> every frame with unscaled time: fades and limits run on it.
    /// </summary>
    public sealed class SoundPlayer : ISoundPlayer, IDisposable
    {
        public const int DefaultVoices = 24;

        // How fast the others go down under an important sound, and come back up after it.
        private const float DuckDownTime = 0.04f;
        private const float DuckUpTime = 0.35f;

        private const float HoldFadeTime = 0.12f;

        private readonly ISoundOutput _output;
        private readonly Random _random;
        private readonly Voice[] _voices;
        private readonly MusicPlayer _music;
        private readonly float[] _volumes = { 1f, 1f, 1f };
        private readonly Dictionary<SoundCue, CueState> _cues = new Dictionary<SoundCue, CueState>();

        private float _time;
        private int _plays;
        private bool _held;
        private float _duck;
        private int _duckPriority;

        /// <param name="random">Seeded in tests.</param>
        public SoundPlayer(ISoundOutput output, int voices = DefaultVoices, Random random = null)
        {
            _output = output;
            _random = random ?? new Random();
            _voices = new Voice[Mathf.Max(1, voices)];

            for (var i = 0; i < _voices.Length; i++)
                _voices[i] = new Voice(output.CreateVoice(false));

            _music = new MusicPlayer(output);
        }

        public IMusicPlayer Music => _music;

        /// <summary>Voices in use right now, without the music.</summary>
        public int ActiveVoices
        {
            get
            {
                var count = 0;

                foreach (var voice in _voices)
                {
                    if (voice.Cue != null)
                        count++;
                }

                return count;
            }
        }

        public int VoiceCount => _voices.Length;

        public SoundHandle Play(SoundCue cue, float volume = 1f, float pan = 0f, float pitch = 1f)
        {
            if (cue == null || cue.Clips.Count == 0 || volume <= 0f)
                return default;

            if (!_cues.TryGetValue(cue, out var state))
                _cues.Add(cue, state = new CueState());

            if (_time < state.NextTime || CountOf(cue) >= cue.MaxVoices)
                return default;

            var index = FindVoice(cue.Priority);

            if (index < 0)
                return default;

            var clip = PickClip(cue, state);

            if (clip == null)
                return default;

            var semitones = Climb(cue, state) + Spread(cue.PitchSpread);
            state.NextTime = _time + cue.MinInterval;
            state.LastTime = _time;

            var voice = _voices[index];
            voice.Output.Stop();
            voice.Cue = cue;
            voice.Play = ++_plays;
            voice.Volume = cue.Volume * volume * (1f + Spread(cue.VolumeSpread));
            voice.IsStopping = false;
            voice.IsHeld = false;
            voice.Fade = new VolumeFade(cue.Loop ? 0f : 1f);
            voice.Fade.To(1f, cue.FadeIn);

            voice.Output.Play(
                clip, VolumeOf(voice), pitch * Mathf.Pow(2f, semitones / 12f), Mathf.Clamp(pan, -1f, 1f), cue.Loop);
            return new SoundHandle(index, voice.Play);
        }

        public void Stop(SoundHandle sound)
        {
            if (!IsPlaying(sound))
                return;

            var voice = _voices[sound.Voice];

            // A held loop is silent already.
            if (voice.IsHeld || voice.Cue.FadeOut <= 0f)
            {
                Free(voice);
                return;
            }

            voice.IsStopping = true;
            voice.Fade.To(0f, voice.Cue.FadeOut);
        }

        public bool IsPlaying(SoundHandle sound)
        {
            if (!sound.IsValid)
                return false;

            var voice = _voices[sound.Voice];
            return voice.Play == sound.Play && voice.Cue != null && !voice.IsStopping;
        }

        public float GetVolume(SoundChannel channel) => _volumes[(int)channel];

        public void SetVolume(SoundChannel channel, float volume)
        {
            volume = Mathf.Clamp01(volume);
            _volumes[(int)channel] = volume;

            if (channel == SoundChannel.Music)
            {
                _music.SetChannelVolume(volume);
                return;
            }

            foreach (var voice in _voices)
            {
                if (voice.Cue != null)
                    voice.Output.Volume = VolumeOf(voice);
            }
        }

        public void SetLoopsPaused(bool paused) => _held = paused;

        public void StopAll(SoundChannel channel)
        {
            foreach (var voice in _voices)
            {
                if (voice.Cue != null && voice.Cue.Channel == channel)
                    Free(voice);
            }
        }

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            _music.Tick(deltaTime);
            TickDuck(deltaTime);

            foreach (var voice in _voices)
            {
                if (voice.Cue != null)
                    TickVoice(voice, deltaTime);
            }
        }

        public void Dispose()
        {
            foreach (var voice in _voices)
                voice.Cue = null;

            _cues.Clear();
            _output.Dispose();
        }

        private void TickVoice(Voice voice, float deltaTime)
        {
            // Loops only end when stopped; a source also reads as not playing while the app is in the background.
            if (!voice.Cue.Loop && !voice.Output.IsPlaying)
            {
                Free(voice);
                return;
            }

            if (voice.Cue.Loop && voice.Cue.HeldWithGame && !voice.IsStopping && TickHold(voice))
                return;

            voice.Fade.Tick(deltaTime);

            if (voice.IsStopping && voice.Fade.Value <= 0f)
            {
                Free(voice);
                return;
            }

            voice.Output.Volume = VolumeOf(voice);
        }

        /// <returns>True while the loop stands still and needs nothing more.</returns>
        private bool TickHold(Voice voice)
        {
            if (!_held)
            {
                if (voice.IsHeld)
                {
                    voice.IsHeld = false;
                    voice.Output.Resume();
                }

                voice.Fade.To(1f, Mathf.Max(HoldFadeTime, voice.Cue.FadeIn));
                return false;
            }

            if (voice.IsHeld)
                return true;

            voice.Fade.To(0f, HoldFadeTime);

            if (voice.Fade.Value > 0f)
                return false;

            voice.IsHeld = true;
            voice.Output.Hold();
            return true;
        }

        private void TickDuck(float deltaTime)
        {
            var wanted = 0f;

            foreach (var voice in _voices)
            {
                if (voice.Cue == null || voice.Cue.Duck <= wanted)
                    continue;

                wanted = voice.Cue.Duck;
                _duckPriority = voice.Cue.Priority;
            }

            // The priority stays until the others are all the way back up.
            _duck = Mathf.MoveTowards(_duck, wanted, deltaTime / (wanted > _duck ? DuckDownTime : DuckUpTime));
        }

        private float VolumeOf(Voice voice)
        {
            var volume = voice.Volume * voice.Fade.Value * _volumes[(int)voice.Cue.Channel];

            if (voice.Cue.Channel == SoundChannel.Effects && voice.Cue.Priority < _duckPriority)
                volume *= 1f - _duck;

            return Mathf.Clamp01(volume);
        }

        private int CountOf(SoundCue cue)
        {
            var count = 0;

            foreach (var voice in _voices)
            {
                if (voice.Cue == cue && !voice.IsStopping)
                    count++;
            }

            return count;
        }

        // A free voice, or the least important one that is not more important than the new sound; of equals the oldest.
        private int FindVoice(int priority)
        {
            var found = -1;

            for (var i = 0; i < _voices.Length; i++)
            {
                var voice = _voices[i];

                if (voice.Cue == null)
                    return i;

                // A cut loop is missed more than a cut shot, so only a more important sound takes it.
                if (voice.Cue.Priority > priority || (voice.Cue.Loop && voice.Cue.Priority == priority))
                    continue;

                if (found < 0 || voice.Cue.Priority < _voices[found].Cue.Priority ||
                    (voice.Cue.Priority == _voices[found].Cue.Priority && voice.Play < _voices[found].Play))
                    found = i;
            }

            return found;
        }

        private AudioClip PickClip(SoundCue cue, CueState state)
        {
            var count = cue.Clips.Count;
            var pick = 0;

            // Steps past the last one, so every other clip is equally likely.
            if (count > 1)
                pick = state.LastClip < 0 ? _random.Next(count) : (state.LastClip + 1 + _random.Next(count - 1)) % count;

            state.LastClip = pick;
            return cue.Clips[pick];
        }

        private float Climb(SoundCue cue, CueState state)
        {
            if (cue.ClimbStep <= 0f)
                return 0f;

            state.Step = _time - state.LastTime <= cue.ClimbReset ? Mathf.Min(state.Step + 1, cue.ClimbSteps) : 0;
            return state.Step * cue.ClimbStep;
        }

        private float Spread(float amount) => amount <= 0f ? 0f : ((float)_random.NextDouble() * 2f - 1f) * amount;

        private static void Free(Voice voice)
        {
            voice.Output.Stop();
            voice.Cue = null;
            voice.IsHeld = false;
            voice.IsStopping = false;
        }

        private sealed class CueState
        {
            public float NextTime = float.NegativeInfinity;
            public float LastTime = float.NegativeInfinity;
            public int LastClip = -1;
            public int Step;
        }

        private sealed class Voice
        {
            public readonly ISoundVoice Output;
            public SoundCue Cue;
            public int Play;
            public float Volume;
            public VolumeFade Fade;
            public bool IsStopping;
            public bool IsHeld;

            public Voice(ISoundVoice output) => Output = output;
        }
    }
}
