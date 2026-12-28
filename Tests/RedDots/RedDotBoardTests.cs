using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PocketKit.RedDots;
using UnityEngine;
using UnityEngine.TestTools;

namespace PocketKit.Tests
{
    public class RedDotBoardTests
    {
        private RedDotBoard _board;

        [SetUp]
        public void SetUp()
        {
            _board = new RedDotBoard();
        }

        // --- Paths ---

        [TestCase("shop", "shop", true)]
        [TestCase("shop.reward", "shop", true)]
        [TestCase("shop.reward.week", "shop", true)]
        [TestCase("shops", "shop", false)]
        [TestCase("shop", "shop.reward", false)]
        [TestCase("mail", "shop", false)]
        [TestCase("mail", "", true)]
        public void APathIsUnderItselfAndItsParents(string path, string parent, bool under)
        {
            Assert.That(RedDotPath.IsUnder(path, parent), Is.EqualTo(under));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase(".reward")]
        [TestCase("shop.")]
        [TestCase("shop..reward")]
        public void ABrokenPathIsRefused(string path)
        {
            Assert.Throws<ArgumentException>(() => new RedDotFlag(path));
        }

        // --- Counting ---

        [Test]
        public void CountsTheSourcesOnAPathAndUnderIt()
        {
            _board.AddFlag("shop.reward", 2);
            _board.AddFlag("shop.week", 1);
            _board.AddFlag("mail.gift", 1);

            Assert.That(_board.Count("shop"), Is.EqualTo(3));
            Assert.That(_board.Count("shop.reward"), Is.EqualTo(2));
            Assert.That(_board.Count("mail"), Is.EqualTo(1));
            Assert.That(_board.Count(""), Is.EqualTo(4));
            Assert.That(_board.Count("quests"), Is.Zero);
        }

        [Test]
        public void IsLitWhileAnySourceUnderItIs()
        {
            var reward = _board.AddFlag("shop.reward");
            Assert.That(_board.IsLit("shop"), Is.False);

            reward.IsLit = true;
            Assert.That(_board.IsLit("shop"), Is.True);

            reward.IsLit = false;
            Assert.That(_board.IsLit("shop"), Is.False);
        }

        [Test]
        public void AFlagNeverGoesBelowZero()
        {
            var flag = _board.AddFlag("a", 1);
            flag.Count = -3;

            Assert.That(flag.Count, Is.Zero);
            Assert.That(_board.IsLit("a"), Is.False);
        }

        [Test]
        public void AddingASourceTwiceCountsItOnce()
        {
            var flag = new RedDotFlag("a", 1);
            _board.Add(flag);
            _board.Add(flag);

            Assert.That(_board.Count("a"), Is.EqualTo(1));
            Assert.That(_board.Sources.Count, Is.EqualTo(1));
        }

        [Test]
        public void DisposingTheHandleTakesTheSourceAway()
        {
            var flag = new RedDotFlag("a", 1);
            var handle = _board.Add(flag);

            handle.Dispose();
            handle.Dispose();

            Assert.That(_board.IsLit("a"), Is.False);

            // A removed source no longer reaches the board.
            var heard = 0;
            _board.Changed += _ => heard++;
            flag.Count = 5;
            Assert.That(heard, Is.Zero);
        }

        // --- Watching ---

        [Test]
        public void AWatcherHearsTheCountAtOnceAndOnEveryChange()
        {
            var heard = new List<int>();
            var reward = _board.AddFlag("shop.reward", 1);
            _board.Watch("shop", heard.Add);

            reward.Count = 2;
            _board.AddFlag("shop.week", 1);
            reward.Count = 0;

            Assert.That(heard, Is.EqualTo(new[] { 1, 2, 3, 1 }));
        }

        [Test]
        public void AWatcherDoesNotHearOtherPaths()
        {
            var heard = new List<int>();
            _board.Watch("shop", heard.Add);

            var store = _board.AddFlag("mail", 1);
            store.Count = 2;
            _board.AddFlag("shops", 1);

            Assert.That(heard, Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void AWatcherHearsOnlyRealChanges()
        {
            var heard = new List<int>();
            var a = _board.AddFlag("shop.a", 1);
            var b = _board.AddFlag("shop.b");
            _board.Watch("shop", heard.Add);

            b.Count = 1;
            a.Count = 0;
            Assert.That(heard, Is.EqualTo(new[] { 1, 2, 1 }));

            // Setting the same count again is no change.
            a.Count = 0;
            b.Count = 1;
            Assert.That(heard.Count, Is.EqualTo(3));
        }

        [Test]
        public void AWatcherHearsASourceLeaving()
        {
            var heard = new List<int>();
            var handle = _board.Add(new RedDotFlag("a", 2));
            _board.Watch("a", heard.Add);

            handle.Dispose();

            Assert.That(heard, Is.EqualTo(new[] { 2, 0 }));
        }

        [Test]
        public void AStoppedWatcherHearsNothing()
        {
            var heard = new List<int>();
            var flag = _board.AddFlag("a");
            var watch = _board.Watch("a", heard.Add);

            watch.Dispose();
            flag.Count = 1;

            Assert.That(heard, Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void AWatcherMayStopItselfOrAnotherWhileHearing()
        {
            var flag = _board.AddFlag("a");
            var second = new List<int>();
            IDisposable secondWatch = null;
            IDisposable firstWatch = null;

            firstWatch = _board.Watch("a", count =>
            {
                if (count == 0)
                    return;

                firstWatch.Dispose();
                secondWatch.Dispose();
            });

            secondWatch = _board.Watch("a", second.Add);
            flag.Count = 1;
            flag.Count = 2;

            Assert.That(second, Is.EqualTo(new[] { 0 }), "Stopped before its turn, so it never hears 1.");
        }

        [Test]
        public void ABrokenWatcherDoesNotKeepTheOthersDark()
        {
            LogAssert.Expect(LogType.Exception, new Regex("broken button"));
            var flag = _board.AddFlag("a");
            var heard = new List<int>();
            _board.Watch("a", count =>
            {
                if (count > 0)
                    throw new InvalidOperationException("broken button");
            });
            _board.Watch("a", heard.Add);

            flag.Count = 1;

            Assert.That(heard, Is.EqualTo(new[] { 0, 1 }));
        }

        [Test]
        public void TheBoardTellsWhichPathChanged()
        {
            var paths = new List<string>();
            _board.Changed += paths.Add;

            var flag = _board.AddFlag("shop.reward");
            flag.Count = 1;
            _board.Remove(flag);

            Assert.That(paths, Is.EqualTo(new[] { "shop.reward", "shop.reward", "shop.reward" }));
        }

        [Test]
        public void ACustomSourceWorksLikeAFlag()
        {
            var source = new CountingSource("quests.reward");
            var heard = new List<int>();
            _board.Add(source);
            _board.Watch("quests", heard.Add);

            source.Set(4);

            Assert.That(heard, Is.EqualTo(new[] { 0, 4 }));
        }

        private sealed class CountingSource : IRedDotSource
        {
            public string Path { get; }
            public int Count { get; private set; }
            public event Action Changed;

            public CountingSource(string path)
            {
                Path = path;
            }

            public void Set(int count)
            {
                Count = count;
                Changed?.Invoke();
            }
        }
    }
}
