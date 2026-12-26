using System;
using UnityEngine;

namespace PocketKit.Audio
{
    /// <summary>One thing that can play one clip. An interface so the rules are testable without audio.</summary>
    public interface ISoundVoice
    {
        bool IsPlaying { get; }

        float Volume { set; }

        /// <summary>0 clear, 1 as if heard through a wall. Only voices made for music have to support it.</summary>
        float Muffle { set; }

        void Play(AudioClip clip, float volume, float pitch, float pan, bool loop);

        /// <summary>Stops where it is; <see cref="Resume"/> goes on from there.</summary>
        void Hold();

        void Resume();

        void Stop();
    }

    /// <summary>Makes the voices and takes them away again when disposed.</summary>
    public interface ISoundOutput : IDisposable
    {
        ISoundVoice CreateVoice(bool forMusic);
    }
}
