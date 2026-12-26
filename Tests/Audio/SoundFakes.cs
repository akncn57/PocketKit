using System.Collections.Generic;
using PocketKit.Audio;
using UnityEngine;

namespace PocketKit.Tests
{
    internal sealed class FakeVoice : ISoundVoice
    {
        public bool IsPlaying { get; set; }

        public float Volume { get; set; }

        public float Muffle { get; set; }

        public AudioClip Clip { get; private set; }

        public float Pitch { get; private set; }

        public float Pan { get; private set; }

        public bool IsHeld { get; private set; }

        public int Plays { get; private set; }

        public void Play(AudioClip clip, float volume, float pitch, float pan, bool loop)
        {
            Clip = clip;
            Volume = volume;
            Pitch = pitch;
            Pan = pan;
            IsPlaying = true;
            IsHeld = false;
            Plays++;
        }

        public void Hold() => IsHeld = true;

        public void Resume() => IsHeld = false;

        public void Stop() => IsPlaying = false;
    }

    internal sealed class FakeSoundOutput : ISoundOutput
    {
        public readonly List<FakeVoice> Voices = new List<FakeVoice>();
        public readonly List<FakeVoice> Music = new List<FakeVoice>();

        public ISoundVoice CreateVoice(bool forMusic)
        {
            var voice = new FakeVoice();
            (forMusic ? Music : Voices).Add(voice);
            return voice;
        }

        public void Dispose()
        {
        }
    }
}
