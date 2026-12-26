using System;
using PocketKit.Simulation;
using NUnit.Framework;

namespace PocketKit.Tests
{
    public class GameClockTests
    {
        // 4 ticks per second = 0.25 s per tick, exact in binary so the numbers stay readable.
        private const int TickRate = 4;
        private const int MaxTicksPerFrame = 5;

        private GameClock _clock;

        [SetUp]
        public void SetUp()
        {
            _clock = new GameClock(TickRate, MaxTicksPerFrame);
        }

        [Test]
        public void Advance_OneTickOfTime_ReturnsOneTick()
        {
            Assert.AreEqual(1, _clock.Advance(0.25));
        }

        [Test]
        public void Advance_LessThanATick_ReturnsZeroAndCarriesTheRest()
        {
            Assert.AreEqual(0, _clock.Advance(0.1));
            Assert.AreEqual(0, _clock.Advance(0.1));
            Assert.AreEqual(1, _clock.Advance(0.1));
        }

        [Test]
        public void Advance_SeveralTicksOfTime_ReturnsAllOfThem()
        {
            Assert.AreEqual(3, _clock.Advance(0.75));
        }

        [Test]
        public void Advance_WhenPaused_ReturnsZeroAndKeepsPartialTick()
        {
            _clock.Advance(0.2);
            _clock.SetPaused(true);

            Assert.AreEqual(0, _clock.Advance(1.0));

            _clock.SetPaused(false);
            Assert.AreEqual(1, _clock.Advance(0.05));
        }

        [Test]
        public void Advance_AppliesTimeScale()
        {
            _clock.SetTimeScale(2f);

            Assert.AreEqual(2, _clock.Advance(0.25));
        }

        [Test]
        public void Advance_ZeroTimeScale_ReturnsZero()
        {
            _clock.SetTimeScale(0f);

            Assert.AreEqual(0, _clock.Advance(1.0));
        }

        [Test]
        public void Advance_LongFrame_IsCappedAndExcessIsDropped()
        {
            Assert.AreEqual(MaxTicksPerFrame, _clock.Advance(100.0));

            // The dropped time must not come back on the next frame.
            Assert.AreEqual(1, _clock.Advance(0.25));
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        public void Advance_InvalidDelta_ReturnsZero(double delta)
        {
            Assert.AreEqual(0, _clock.Advance(delta));
        }

        [Test]
        public void Advance_FloatFramesAtTickRate_RunOneTickEveryFrame()
        {
            // Real deltas come in as floats; a 60 Hz frame on a 60 Hz clock must not stutter between 0 and 2 ticks.
            var clock = new GameClock(60, MaxTicksPerFrame);
            const float frame = 1f / 60f;

            for (var i = 0; i < 600; i++)
                Assert.AreEqual(1, clock.Advance(frame), $"frame {i}");
        }

        [Test]
        public void Alpha_IsFractionOfNextTick()
        {
            _clock.Advance(0.375);

            Assert.AreEqual(0.5f, _clock.Alpha, 0.0001f);
        }

        [Test]
        public void Reset_DropsPartialTick()
        {
            _clock.Advance(0.2);
            _clock.Reset();

            Assert.AreEqual(0f, _clock.Alpha, 0.0001f);
            Assert.AreEqual(0, _clock.Advance(0.1));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void SetTimeScale_InvalidValue_Throws(float timeScale)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _clock.SetTimeScale(timeScale));
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        public void Constructor_NonPositiveArguments_Throw(int tickRate, int maxTicksPerFrame)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameClock(tickRate, maxTicksPerFrame));
        }
    }
}
