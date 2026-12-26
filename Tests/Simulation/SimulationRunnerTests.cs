using System;
using System.Collections.Generic;
using PocketKit.Simulation;
using NUnit.Framework;

namespace PocketKit.Tests
{
    public class SimulationRunnerTests
    {
        private sealed class RecordingSystem : ISimulationSystem
        {
            private readonly string _name;
            private readonly List<string> _log;

            public RecordingSystem(string name, int order, List<string> log)
            {
                _name = name;
                Order = order;
                _log = log;
            }

            public int Order { get; }
            public List<long> Ticks { get; } = new();
            public Action OnTick { get; set; }

            public void Tick(long tick)
            {
                Ticks.Add(tick);
                _log.Add(_name);
                OnTick?.Invoke();
            }
        }

        private GameClock _clock;
        private SimulationRunner _runner;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            // 4 ticks per second = 0.25 s per tick.
            _clock = new GameClock(4, 5);
            _runner = new SimulationRunner(_clock);
            _log = new List<string>();
        }

        [Test]
        public void RunTick_RunsSystemsInOrder_RegardlessOfAddOrder()
        {
            _runner.Add(new RecordingSystem("late", 400, _log));
            _runner.Add(new RecordingSystem("early", 0, _log));
            _runner.Add(new RecordingSystem("middle", 300, _log));

            _runner.RunTick();

            CollectionAssert.AreEqual(new[] { "early", "middle", "late" }, _log);
        }

        [Test]
        public void RunTick_SameOrder_KeepsAddOrder()
        {
            _runner.Add(new RecordingSystem("first", 200, _log));
            _runner.Add(new RecordingSystem("second", 200, _log));

            _runner.RunTick();

            CollectionAssert.AreEqual(new[] { "first", "second" }, _log);
        }

        [Test]
        public void RunTick_PassesIncreasingTickIndex()
        {
            var system = new RecordingSystem("system", 0, _log);
            _runner.Add(system);

            _runner.RunTick();
            _runner.RunTick();
            _runner.RunTick();

            CollectionAssert.AreEqual(new long[] { 0, 1, 2 }, system.Ticks);
            Assert.AreEqual(3, _runner.CurrentTick);
        }

        [Test]
        public void Step_RunsAsManyTicksAsTheClockIsDue()
        {
            var system = new RecordingSystem("system", 0, _log);
            _runner.Add(system);

            Assert.AreEqual(3, _runner.Step(0.75));
            Assert.AreEqual(3, system.Ticks.Count);
        }

        [Test]
        public void Step_WhenPaused_DoesNotTickSystems()
        {
            _runner.Add(new RecordingSystem("system", 0, _log));
            _clock.SetPaused(true);

            _runner.Step(1.0);

            Assert.IsEmpty(_log);
            Assert.AreEqual(0, _runner.CurrentTick);
        }

        [Test]
        public void Step_DoubleSpeed_RunsTwiceTheTicks()
        {
            _runner.Add(new RecordingSystem("system", 0, _log));
            _clock.SetTimeScale(2f);

            _runner.Step(0.25);

            Assert.AreEqual(2, _log.Count);
        }

        [Test]
        public void Add_SameSystemTwice_TicksOnce()
        {
            var system = new RecordingSystem("system", 0, _log);
            _runner.Add(system);
            _runner.Add(system);

            _runner.RunTick();

            Assert.AreEqual(1, _log.Count);
        }

        [Test]
        public void Remove_StopsTicking()
        {
            var system = new RecordingSystem("system", 0, _log);
            _runner.Add(system);

            Assert.IsTrue(_runner.Remove(system));
            _runner.RunTick();

            Assert.IsEmpty(_log);
        }

        [Test]
        public void Add_DuringTick_Throws()
        {
            var system = new RecordingSystem("system", 0, _log);
            system.OnTick = () => _runner.Add(new RecordingSystem("late", 0, _log));
            _runner.Add(system);

            Assert.Throws<InvalidOperationException>(_runner.RunTick);
        }
    }
}
