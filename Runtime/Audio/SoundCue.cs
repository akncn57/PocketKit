using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.Audio
{
    /// <summary>
    /// One sound as the game asks for it: its clips and how loud, how often and how important it is. Everything that is
    /// tuned by ear lives here, so none of it is in code.
    /// </summary>
    [CreateAssetMenu(menuName = "Audio/Sound Cue", fileName = "SoundCue")]
    public sealed class SoundCue : ScriptableObject
    {
        [Tooltip("One of these plays, never the same one twice in a row.")]
        [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();

        [SerializeField] private SoundChannel _channel = SoundChannel.Effects;

        [SerializeField, Range(0f, 1f)] private float _volume = 0.7f;

        [Tooltip("Each play is up to this share quieter or louder.")]
        [SerializeField, Range(0f, 0.5f)] private float _volumeSpread;

        [Tooltip("Each play is up to this many semitones lower or higher.")]
        [SerializeField, Range(0f, 6f)] private float _pitchSpread;

        [Header("Crowd")]
        [Tooltip("Seconds between two plays; one asked for sooner is skipped.")]
        [SerializeField, Min(0f)] private float _minInterval;

        [Tooltip("Copies heard at once; one more is skipped.")]
        [SerializeField, Min(1)] private int _maxVoices = 2;

        [Tooltip("When every voice is busy, a sound takes the place of the least important one. Higher is more important.")]
        [SerializeField, Range(0, 100)] private int _priority = 50;

        [Tooltip("While this plays, less important effects are turned down by this share. 0 leaves them alone.")]
        [SerializeField, Range(0f, 1f)] private float _duck;

        [Header("Loop")]
        [Tooltip("Plays until it is stopped.")]
        [SerializeField] private bool _loop;

        [Tooltip("The loop goes quiet while the game holds its loops (a pause, a window on top).")]
        [SerializeField] private bool _heldWithGame = true;

        [Tooltip("Seconds; only loops fade in.")]
        [SerializeField, Min(0f)] private float _fadeIn = 0.08f;

        [Tooltip("Seconds it takes to go quiet when stopped early.")]
        [SerializeField, Min(0f)] private float _fadeOut = 0.15f;

        [Header("Climb")]
        [Tooltip("Semitones added on every play that follows the last one closely. 0: no climbing.")]
        [SerializeField, Min(0f)] private float _climbStep;

        [Tooltip("Steps until it stays at the top.")]
        [SerializeField, Min(0)] private int _climbSteps = 12;

        [Tooltip("This many seconds without a play starts again from the bottom.")]
        [SerializeField, Min(0f)] private float _climbReset = 0.6f;

        public IReadOnlyList<AudioClip> Clips => _clips;

        public SoundChannel Channel => _channel;

        public float Volume => _volume;

        public float VolumeSpread => _volumeSpread;

        public float PitchSpread => _pitchSpread;

        public float MinInterval => _minInterval;

        public int MaxVoices => _maxVoices;

        public int Priority => _priority;

        public float Duck => _duck;

        public bool Loop => _loop;

        public bool HeldWithGame => _heldWithGame;

        public float FadeIn => _fadeIn;

        public float FadeOut => _fadeOut;

        public float ClimbStep => _climbStep;

        public int ClimbSteps => _climbSteps;

        public float ClimbReset => _climbReset;

        /// <summary>For editor tools and tests: writes everything but the clips.</summary>
        public void Set(SoundCueValues values)
        {
            _channel = values.Channel;
            _volume = values.Volume;
            _volumeSpread = values.VolumeSpread;
            _pitchSpread = values.PitchSpread;
            _minInterval = values.MinInterval;
            _maxVoices = Mathf.Max(1, values.MaxVoices);
            _priority = values.Priority;
            _duck = values.Duck;
            _loop = values.Loop;
            _heldWithGame = values.HeldWithGame;
            _fadeIn = values.FadeIn;
            _fadeOut = values.FadeOut;
            _climbStep = values.ClimbStep;
            _climbSteps = values.ClimbSteps;
            _climbReset = values.ClimbReset;
        }

        /// <summary>For editor tools and tests: swaps the clips and keeps everything tuned by hand.</summary>
        public void SetClips(params AudioClip[] clips) => _clips = clips ?? Array.Empty<AudioClip>();
    }

    /// <summary>
    /// The tuning of a <see cref="SoundCue"/>, for <see cref="SoundCue.Set"/>. Starts with the same defaults.
    /// </summary>
    public sealed class SoundCueValues
    {
        public SoundChannel Channel = SoundChannel.Effects;
        public float Volume = 0.7f;
        public float VolumeSpread;
        public float PitchSpread;
        public float MinInterval;
        public int MaxVoices = 2;
        public int Priority = 50;
        public float Duck;
        public bool Loop;
        public bool HeldWithGame = true;
        public float FadeIn = 0.08f;
        public float FadeOut = 0.15f;
        public float ClimbStep;
        public int ClimbSteps = 12;
        public float ClimbReset = 0.6f;
    }
}
