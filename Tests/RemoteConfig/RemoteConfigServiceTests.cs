using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PocketKit.RemoteConfig;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PocketKit.Tests
{
    public sealed class RemoteConfigServiceTests
    {
        private FakeSource _source;
        private RemoteConfigService _config;

        [SetUp]
        public void SetUp()
        {
            _source = new FakeSource();
            _config = new RemoteConfigService(_source, TimeSpan.FromHours(1));
        }

        [Test]
        public void WithoutAService_TheGamesOwnValuesStand()
        {
            _config = new RemoteConfigService(new NullRemoteConfigSource(), TimeSpan.Zero);
            _config.Open();

            Assert.That(_config.IsSettled, Is.True);
            Assert.That(_config.State, Is.EqualTo(RemoteConfigState.Default));
            Assert.That(_config.GetInt("runs", 2, 0, 20), Is.EqualTo(2));
            Assert.That(_config.GetBool("wheel", true), Is.True);
            Assert.That(_config.GetString("notice", "none"), Is.EqualTo("none"));
        }

        [Test]
        public void ServerValues_AreBroughtBetweenTheLimits()
        {
            Serve(("low", "-5"), ("high", "99999999999"), ("fine", "7"), ("scale", "0.5"), ("off", "FALSE"));

            Assert.That(_config.GetInt("low", 2, 0, 20), Is.EqualTo(0));
            Assert.That(_config.GetInt("high", 2, 0, 20), Is.EqualTo(20));
            Assert.That(_config.GetInt("fine", 2, 0, 20), Is.EqualTo(7));
            Assert.That(_config.GetFloat("scale", 1f, 0.25f, 2f), Is.EqualTo(0.5f));
            Assert.That(_config.GetBool("off", true), Is.False);
        }

        [Test]
        public void TheGamesOwnValue_IsNotLimited()
        {
            Serve();

            Assert.That(_config.GetInt("runs", 50, 0, 20), Is.EqualTo(50));
        }

        [Test]
        public void BrokenOrEmptyText_IsTheGamesOwnValue()
        {
            Serve(("number", "two"), ("flag", "maybe"), ("empty", " "));
            LogAssert.Expect(LogType.Warning, new Regex("number"));
            LogAssert.Expect(LogType.Warning, new Regex("flag"));

            Assert.That(_config.GetInt("number", 2, 0, 20), Is.EqualTo(2));
            Assert.That(_config.GetBool("flag", true), Is.True);
            Assert.That(_config.GetInt("empty", 3, 0, 20), Is.EqualTo(3));
        }

        [Test]
        public void StoredValues_WorkWithoutAConnection()
        {
            _source.Fetched["runs"] = "5";
            _config.Open();
            _source.AnswerFetch(false);

            Assert.That(_config.IsSettled, Is.True);
            Assert.That(_config.State, Is.EqualTo(RemoteConfigState.Cached));
            Assert.That(_config.GetInt("runs", 2, 0, 20), Is.EqualTo(5));
        }

        [Test]
        public void LateAnswer_WaitsForTheNextLaunch()
        {
            _source.Fetched["runs"] = "5";
            _config.Open();
            Assert.That(_config.IsSettled, Is.False);

            _config.Freeze();
            _source.Fetched["runs"] = "9";
            _source.AnswerFetch(true);
            Assert.That(_config.IsSettled, Is.True);
            Assert.That(_config.GetInt("runs", 2, 0, 20), Is.EqualTo(5));

            var next = new RemoteConfigService(_source, TimeSpan.FromHours(1));
            next.Open();
            Assert.That(next.GetInt("runs", 2, 0, 20), Is.EqualTo(9));
        }

        [Test]
        public void ServiceReadyAfterTheFreeze_ChangesNothing()
        {
            _source.IsSlow = true;
            _source.Fetched["runs"] = "5";
            _config.Open();
            _config.Freeze();

            _source.AnswerStart(true);
            _source.AnswerFetch(true);

            Assert.That(_config.GetInt("runs", 2, 0, 20), Is.EqualTo(2));
            Assert.That(_config.State, Is.EqualTo(RemoteConfigState.Default));
        }

        [Test]
        public void KeyTakenOffTheServer_IsTheGamesOwnAgain()
        {
            _source.Fetched["runs"] = "5";
            _config.Open();
            _source.Fetched.Clear();
            _source.AnswerFetch(true);

            Assert.That(_config.GetInt("runs", 2, 0, 20), Is.EqualTo(2));
            Assert.That(_config.State, Is.EqualTo(RemoteConfigState.Fresh));
        }

        [Test]
        public void BrokenService_DoesNotKeepTheGameWaiting()
        {
            _source.Throws = true;
            LogAssert.Expect(LogType.Warning, new Regex("broken"));

            _config.Open();

            Assert.That(_config.IsSettled, Is.True);
        }

        [Test]
        public void Override_WinsAfterTheFreezeToo_UntilTakenBack()
        {
            Serve(("runs", "5"));
            _config.Freeze();

            _config.Override("runs", "8");
            Assert.That(_config.GetInt("runs", 2, 0, 20), Is.EqualTo(8));

            _config.Override("runs", null);
            Assert.That(_config.GetInt("runs", 2, 0, 20), Is.EqualTo(5));
        }

        private void Serve(params (string Key, string Value)[] values)
        {
            foreach (var (key, value) in values)
                _source.Fetched[key] = value;

            _config.Open();
            _source.AnswerFetch(true);
        }

        private sealed class FakeSource : IRemoteConfigSource
        {
            private readonly Dictionary<string, string> _active = new Dictionary<string, string>();
            private Action<bool> _start;
            private Action<bool> _fetch;

            public Dictionary<string, string> Fetched { get; } = new Dictionary<string, string>();

            public bool IsSlow { get; set; }

            public bool Throws { get; set; }

            public void Start(Action<bool> done)
            {
                if (Throws)
                    throw new InvalidOperationException("broken");

                if (IsSlow)
                    _start = done;
                else
                    done(true);
            }

            public void Activate(Action<bool> done)
            {
                _active.Clear();

                foreach (var pair in Fetched)
                    _active[pair.Key] = pair.Value;

                done(true);
            }

            public void Fetch(TimeSpan minAge, Action<bool> done) => _fetch = done;

            public IReadOnlyDictionary<string, string> Read() => _active;

            public void AnswerStart(bool isReady) => _start(isReady);

            public void AnswerFetch(bool isFetched) => _fetch(isFetched);
        }
    }
}
