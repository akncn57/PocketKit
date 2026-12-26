using System.Collections.Generic;
using System.Linq;
using PocketKit.Audio;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace PocketKit.Tests
{
    public sealed class SoundPlayerTests
    {
        private readonly List<Object> _made = new List<Object>();
        private FakeSoundOutput _output;
        private SoundPlayer _player;

        [SetUp]
        public void SetUp()
        {
            _output = new FakeSoundOutput();
            _player = new SoundPlayer(_output, 3, new Random(1));
        }

        [TearDown]
        public void TearDown()
        {
            _player.Dispose();

            foreach (var item in _made)
                Object.DestroyImmediate(item);

            _made.Clear();
        }

        [Test]
        public void Play_UsesTheCuesVolumeAndTheCallers()
        {
            _player.Play(Cue(new SoundCueValues { Volume = 0.5f }), 0.5f, -0.3f, 2f);

            Assert.That(_output.Voices[0].Volume, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(_output.Voices[0].Pan, Is.EqualTo(-0.3f).Within(0.0001f));
            Assert.That(_output.Voices[0].Pitch, Is.EqualTo(2f).Within(0.0001f));
        }

        [Test]
        public void NoCueOrNoClips_PlaysNothing()
        {
            Assert.That(_player.Play(null).IsValid, Is.False);
            Assert.That(_player.Play(Cue(new SoundCueValues(), 0)).IsValid, Is.False);
            Assert.That(_player.ActiveVoices, Is.EqualTo(0));
        }

        [Test]
        public void MinInterval_SkipsTheOnesInBetween()
        {
            var cue = Cue(new SoundCueValues { MinInterval = 0.1f, MaxVoices = 3 });

            _player.Play(cue);
            Assert.That(_player.Play(cue).IsValid, Is.False);

            _player.Tick(0.11f);
            Assert.That(_player.Play(cue).IsValid, Is.True);
        }

        [Test]
        public void MaxVoices_SkipsOneMore_UntilOneEnds()
        {
            var cue = Cue(new SoundCueValues { MaxVoices = 1 });

            _player.Play(cue);
            Assert.That(_player.Play(cue).IsValid, Is.False);

            _output.Voices[0].IsPlaying = false;
            _player.Tick(0.01f);
            Assert.That(_player.Play(cue).IsValid, Is.True);
        }

        [Test]
        public void AllVoicesBusy_TheLeastImportantGivesWay()
        {
            var low = _player.Play(Cue(new SoundCueValues { Priority = 10 }));
            var middle = _player.Play(Cue(new SoundCueValues { Priority = 50 }));
            var high = _player.Play(Cue(new SoundCueValues { Priority = 90 }));

            Assert.That(_player.Play(Cue(new SoundCueValues { Priority = 5 })).IsValid, Is.False);
            Assert.That(_player.Play(Cue(new SoundCueValues { Priority = 60 })).IsValid, Is.True);
            Assert.That(_player.IsPlaying(low), Is.False);
            Assert.That(_player.IsPlaying(middle), Is.True);
            Assert.That(_player.IsPlaying(high), Is.True);
        }

        [Test]
        public void ALoop_IsNotCutByASoundAsImportant()
        {
            var loop = _player.Play(Cue(new SoundCueValues { Priority = 20, Loop = true }));
            _player.Play(Cue(new SoundCueValues { Priority = 20 }));
            _player.Play(Cue(new SoundCueValues { Priority = 20 }));

            Assert.That(_player.Play(Cue(new SoundCueValues { Priority = 20 })).IsValid, Is.True);
            Assert.That(_player.IsPlaying(loop), Is.True);
        }

        [Test]
        public void Clips_NeverRepeatTwiceInARow()
        {
            var cue = Cue(new SoundCueValues { MaxVoices = 1 }, 3);
            AudioClip last = null;

            for (var i = 0; i < 30; i++)
            {
                _player.Play(cue);
                Assert.That(_output.Voices[0].Clip, Is.Not.SameAs(last));
                last = _output.Voices[0].Clip;
                _player.StopAll(SoundChannel.Effects);
            }
        }

        [Test]
        public void Climb_RisesWhileFollowedClosely_AndStartsAgain()
        {
            var cue = Cue(new SoundCueValues { MaxVoices = 1, ClimbStep = 12f, ClimbSteps = 2, ClimbReset = 0.5f });
            var pitches = new List<float>();

            for (var i = 0; i < 4; i++)
            {
                _player.Play(cue);
                pitches.Add(_output.Voices[0].Pitch);
                _player.StopAll(SoundChannel.Effects);
                _player.Tick(0.1f);
            }

            Assert.That(pitches, Is.EqualTo(new[] { 1f, 2f, 4f, 4f }).Within(0.001f));

            _player.Tick(1f);
            _player.Play(cue);
            Assert.That(_output.Voices[0].Pitch, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void Duck_TurnsTheLessImportantDown_AndBackUp()
        {
            _player.Play(Cue(new SoundCueValues { Volume = 1f, Priority = 10 }));
            _player.Play(Cue(new SoundCueValues { Volume = 1f, Priority = 90, Duck = 0.5f }));
            _player.Tick(0.2f);

            Assert.That(_output.Voices[0].Volume, Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(_output.Voices[1].Volume, Is.EqualTo(1f).Within(0.001f));

            _output.Voices[1].IsPlaying = false;
            _player.Tick(0.01f);
            _player.Tick(1f);
            Assert.That(_output.Voices[0].Volume, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void ChannelVolume_ChangesWhatIsPlaying()
        {
            _player.Play(Cue(new SoundCueValues { Volume = 1f }));
            _player.Play(Cue(new SoundCueValues { Volume = 1f, Channel = SoundChannel.Interface }));
            _player.SetVolume(SoundChannel.Effects, 0.2f);

            Assert.That(_output.Voices[0].Volume, Is.EqualTo(0.2f).Within(0.001f));
            Assert.That(_output.Voices[1].Volume, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void Stop_FadesALoopOut()
        {
            var loop = _player.Play(Cue(new SoundCueValues { Volume = 1f, Loop = true, FadeIn = 0f, FadeOut = 0.2f }));
            _player.Stop(loop);

            Assert.That(_player.IsPlaying(loop), Is.False);
            _player.Tick(0.1f);
            Assert.That(_output.Voices[0].Volume, Is.EqualTo(0.5f).Within(0.01f));
            _player.Tick(0.11f);
            Assert.That(_output.Voices[0].IsPlaying, Is.False);
            Assert.That(_player.ActiveVoices, Is.EqualTo(0));
        }

        [Test]
        public void AnOldHandle_DoesNotStopTheSoundThatTookItsVoice()
        {
            var cue = Cue(new SoundCueValues { MaxVoices = 1, FadeOut = 0f });
            var first = _player.Play(cue);
            _player.Stop(first);
            var second = _player.Play(cue);
            _player.Stop(first);

            Assert.That(_player.IsPlaying(second), Is.True);
        }

        [Test]
        public void HoldLoops_PausesLoopsAndLeavesTheRest()
        {
            var loop = _player.Play(Cue(new SoundCueValues { Loop = true, FadeIn = 0f }));
            _player.Play(Cue(new SoundCueValues()));

            // Fades out first, then stands still.
            _player.SetLoopsPaused(true);
            _player.Tick(0.2f);
            _player.Tick(0.01f);
            Assert.That(_output.Voices[0].IsHeld, Is.True);
            Assert.That(_output.Voices[1].IsHeld, Is.False);
            Assert.That(_player.IsPlaying(loop), Is.True, "held, not over");

            _player.SetLoopsPaused(false);
            _player.Tick(1f);
            Assert.That(_output.Voices[0].IsHeld, Is.False);
            Assert.That(_output.Voices[0].Volume, Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(_output.Voices[0].Plays, Is.EqualTo(1), "goes on where it was");
        }

        [Test]
        public void Music_CrossfadesOnTwoDecks()
        {
            var run = Music();
            var boss = Music();
            _player.Music.Play(run, 1f);
            _player.Tick(1f);
            _player.Music.Play(boss, 1f);
            _player.Tick(0.5f);

            Assert.That(_player.Music.Current, Is.SameAs(boss));
            Assert.That(_output.Music.Count(voice => voice.IsPlaying), Is.EqualTo(2));

            _player.Tick(0.5f);
            Assert.That(_output.Music.Count(voice => voice.IsPlaying), Is.EqualTo(1));
        }

        [Test]
        public void Music_AskedBackWhileFading_GoesOnWhereItWas()
        {
            var run = Music();
            _player.Music.Play(run, 1f);
            _player.Tick(1f);
            _player.Music.Play(Music(), 1f);
            _player.Tick(0.3f);
            _player.Music.Play(run, 1f);
            _player.Tick(1f);

            Assert.That(_output.Music.Sum(voice => voice.Plays), Is.EqualTo(2));
            Assert.That(_output.Music.Count(voice => voice.IsPlaying), Is.EqualTo(1));
        }

        [Test]
        public void Music_FollowsItsLevelMuffleAndChannel()
        {
            _player.Music.Play(Music(), 0f);
            _player.SetVolume(SoundChannel.Music, 0.5f);
            _player.Music.SetLevel(0.5f, 0f);
            _player.Music.SetMuffle(0.8f, 0f);
            _player.Tick(0.01f);

            var voice = _output.Music.Single(item => item.IsPlaying);
            Assert.That(voice.Volume, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(voice.Muffle, Is.EqualTo(0.8f).Within(0.001f));
        }

        private SoundCue Music() => Cue(new SoundCueValues { Channel = SoundChannel.Music, Volume = 1f, Loop = true });

        private SoundCue Cue(SoundCueValues values, int clips = 1)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.Set(values);
            cue.SetClips(Enumerable.Range(0, clips).Select(i => AudioClip.Create($"Clip{i}", 441, 1, 44100, false)).ToArray());
            _made.Add(cue);
            _made.AddRange(cue.Clips);
            return cue;
        }
    }
}
