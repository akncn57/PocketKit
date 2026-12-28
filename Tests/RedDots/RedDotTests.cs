using System.Collections.Generic;
using NUnit.Framework;
using PocketKit.RedDots;
using PocketKit.RedDots.DI;
using UnityEngine;
using VContainer;

namespace PocketKit.Tests
{
    public class RedDotTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();
        private RedDotBoard _board;

        [SetUp]
        public void SetUp()
        {
            _board = new RedDotBoard();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var gameObject in _objects)
                Object.DestroyImmediate(gameObject);

            _objects.Clear();
        }

        [Test]
        public void TheDotShowsWhileItsPathIsLit()
        {
            var (dot, art) = Dot();
            var reward = _board.AddFlag("shop.reward");

            dot.Bind(_board, "shop");
            Assert.That(art.activeSelf, Is.False);

            reward.IsLit = true;
            Assert.That(art.activeSelf, Is.True);

            reward.IsLit = false;
            Assert.That(art.activeSelf, Is.False);
        }

        [Test]
        public void TheDotTellsTheCount()
        {
            var (dot, _) = Dot();
            var counts = new List<int>();
            dot.CountChanged += counts.Add;
            var flag = _board.AddFlag("mail", 2);

            dot.Bind(_board, "mail");
            flag.Count = 3;

            Assert.That(counts, Is.EqualTo(new[] { 2, 3 }));
            Assert.That(dot.LastCount, Is.EqualTo(3));
        }

        [Test]
        public void AnUnboundDotStopsListening()
        {
            var (dot, art) = Dot();
            var flag = _board.AddFlag("a");
            dot.Bind(_board, "a");

            dot.Unbind();
            flag.IsLit = true;

            Assert.That(dot.IsBound, Is.False);
            Assert.That(art.activeSelf, Is.False);
        }

        [Test]
        public void BindingAgainMovesTheDotToTheNewBoard()
        {
            var (dot, art) = Dot();
            var oldFlag = _board.AddFlag("a");
            dot.Bind(_board, "a");

            var newBoard = new RedDotBoard();
            newBoard.AddFlag("a", 1);
            dot.Bind(newBoard);
            Assert.That(art.activeSelf, Is.True);

            oldFlag.IsLit = true;
            newBoard.Remove(newBoard.Sources[0]);
            Assert.That(art.activeSelf, Is.False, "The old board no longer drives it.");
        }

        [Test]
        public void ADotWithoutAPathStaysHidden()
        {
            var (dot, art) = Dot();
            art.SetActive(true);
            _board.AddFlag("a", 1);

            dot.Bind(_board);

            Assert.That(dot.IsBound, Is.False);
            Assert.That(art.activeSelf, Is.False);
        }

        [Test]
        public void TheScopeBindsTheDotsInTheScene()
        {
            var (dot, art) = Dot();
            var (bound, _) = Dot();
            var other = new RedDotBoard();
            bound.Bind(other, "a");

            // The dot's path comes from the inspector; Bind with a path sets it the same way.
            dot.Bind(null, "shop");
            dot.gameObject.SetActive(false);

            var builder = new ContainerBuilder();
            builder.RegisterInstance(_board);
            builder.BindRedDots();
            using (builder.Build())
            {
                _board.AddFlag("shop.reward", 1);

                Assert.That(dot.IsBound, Is.True, "Inactive dots are bound too.");
                Assert.That(art.activeSelf, Is.True);

                other.AddFlag("a", 1);
                Assert.That(bound.LastCount, Is.EqualTo(1), "An already bound dot keeps its board.");
            }
        }

        [Test]
        public void TheBoardIsOneSingleton()
        {
            var builder = new ContainerBuilder();
            builder.RegisterRedDots();

            using (var container = builder.Build())
                Assert.That(container.Resolve<RedDotBoard>(), Is.SameAs(container.Resolve<RedDotBoard>()));
        }

        private (RedDot Dot, GameObject Art) Dot()
        {
            var button = new GameObject("Button");
            var art = new GameObject("Dot");
            art.transform.SetParent(button.transform);
            _objects.Add(button);

            var dot = button.AddComponent<RedDot>();
            dot.Dot = art;
            return (dot, art);
        }
    }
}
