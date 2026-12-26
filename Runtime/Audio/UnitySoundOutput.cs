using System.Collections.Generic;
using UnityEngine;

namespace PocketKit.Audio
{
    /// <summary>
    /// Voices as audio sources on an object of their own that outlives scenes. The scene needs an AudioListener.
    /// When the audio device changes (headphones, Bluetooth) Unity may stop every source; loops and music are started
    /// again, from their beginning.
    /// </summary>
    public sealed class UnitySoundOutput : ISoundOutput
    {
        private readonly List<Voice> _voices = new List<Voice>();
        private GameObject _root;

        public ISoundVoice CreateVoice(bool forMusic)
        {
            if (_root == null)
            {
                _root = new GameObject("Audio");

                // Not allowed outside Play mode (editor tools, tests).
                if (Application.isPlaying)
                    Object.DontDestroyOnLoad(_root);

                AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
            }

            // A filter works on everything on its object, so every music voice has an object of its own.
            var host = _root;

            if (forMusic)
            {
                host = new GameObject("Music");
                host.transform.SetParent(_root.transform, false);
            }

            var voice = new Voice(host, forMusic);
            _voices.Add(voice);
            return voice;
        }

        public void Dispose()
        {
            AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
            _voices.Clear();

            if (_root == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(_root);
            else
                Object.DestroyImmediate(_root);

            _root = null;
        }

        private void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            foreach (var voice in _voices)
                voice.Restore();
        }

        private sealed class Voice : ISoundVoice
        {
            private const float ClearCutoff = 20000f;
            private const float MuffledCutoff = 700f;

            private readonly AudioSource _source;
            private readonly AudioLowPassFilter _filter;
            private bool _isHeld;
            private bool _isCut;

            public Voice(GameObject host, bool forMusic)
            {
                _source = host.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;

                if (!forMusic)
                    return;

                // Unity drops the highest number first when it runs out of voices: never the music.
                _source.priority = 0;
                _filter = host.AddComponent<AudioLowPassFilter>();
                _filter.enabled = false;
            }

            // The object may be gone already while the app closes, so every call checks the source.
            public bool IsPlaying => _source != null && _source.isPlaying;

            public float Volume
            {
                set
                {
                    if (_source != null)
                        _source.volume = value;
                }
            }

            public float Muffle
            {
                set
                {
                    if (_filter == null)
                        return;

                    // Off while clear: a filter costs a little every frame.
                    _filter.enabled = value > 0.001f;

                    // In ratios, as the ear hears pitch.
                    _filter.cutoffFrequency = ClearCutoff * Mathf.Pow(MuffledCutoff / ClearCutoff, Mathf.Clamp01(value));
                }
            }

            public void Play(AudioClip clip, float volume, float pitch, float pan, bool loop)
            {
                if (_source == null)
                    return;

                _source.clip = clip;
                _source.volume = volume;
                _source.pitch = pitch;
                _source.panStereo = pan;
                _source.loop = loop;
                _source.Play();
                _isHeld = false;
                _isCut = false;
            }

            public void Hold()
            {
                if (_source == null)
                    return;

                _source.Pause();
                _isHeld = true;
            }

            public void Resume()
            {
                if (_source == null)
                    return;

                _isHeld = false;

                // A device change while it was held ended the pause: there is nothing left to go on from.
                if (_isCut)
                    _source.Play();
                else
                    _source.UnPause();

                _isCut = false;
            }

            /// <summary>
            /// Starts a loop again that the device change stopped. A one-shot is left alone: it is over by the time the
            /// player has the headphones off.
            /// </summary>
            public void Restore()
            {
                if (_source == null || _source.clip == null || !_source.loop || _source.isPlaying)
                    return;

                if (_isHeld)
                    _isCut = true;
                else
                    _source.Play();
            }

            public void Stop()
            {
                if (_source == null)
                    return;

                _source.Stop();
                _isHeld = false;
                _isCut = false;

                // Lets go of the clip, so a scene's sounds unload with it.
                _source.clip = null;
            }
        }
    }
}
