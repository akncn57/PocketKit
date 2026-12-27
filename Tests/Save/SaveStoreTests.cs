using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using PocketKit.Save;

namespace PocketKit.Tests
{
    public sealed class SaveStoreTests
    {
        private FakeSaveFiles _files;
        private List<string> _warnings;
        private SaveStore _saves;

        [SetUp]
        public void SetUp()
        {
            _files = new FakeSaveFiles();
            _warnings = new List<string>();
            _saves = Store();
        }

        [TestCase("{\"coins\": 5}")]
        [TestCase("")]
        [TestCase("line one\nline two\r\n")]
        [TestCase("İstanbul 日本 🎮")]
        public void ASave_ComesBackAsItWas(string text)
        {
            Assert.That(_saves.Write("player", text), Is.True);

            Assert.That(Store().TryRead("player", out var read), Is.True);
            Assert.That(read, Is.EqualTo(text));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void WithoutASave_ThereIsNothingToReadAndNothingToWarnAbout()
        {
            Assert.That(_saves.TryRead("player", out var text), Is.False);
            Assert.That(text, Is.Null);
            Assert.That(_warnings, Is.Empty);
            Assert.That(_files.Files, Is.Empty);
        }

        [Test]
        public void Names_DoNotMix()
        {
            _saves.Write("player", "a");
            _saves.Write("settings", "b");
            _saves.Delete("player");

            Assert.That(_saves.TryRead("player", out _), Is.False);
            Assert.That(Read("settings"), Is.EqualTo("b"));
        }

        [Test]
        public void ClosedAtAnyStepOfAWrite_TheOldOrTheNewSaveIsThere()
        {
            for (var step = 0; Interrupt(step, "new"); step++)
                Assert.That(Read("player"), Is.EqualTo("old").Or.EqualTo("new"), $"closed at step {step}");
        }

        [Test]
        public void ClosedInTwoWritesInARow_NoSaveIsLostThatCouldBeReadBefore()
        {
            for (var first = 0; Interrupt(first, "new"); first++)
            {
                for (var second = 0; ; second++)
                {
                    Interrupt(first, "new");
                    var before = Read("player");
                    _files.StepsLeft = second;
                    var isDone = Store().Write("player", "newest");
                    _files.StepsLeft = -1;

                    Assert.That(Read("player"), Is.EqualTo(before).Or.EqualTo("newest"), $"closed at {first}, then at {second}");

                    if (isDone)
                        break;
                }
            }
        }

        [Test]
        public void AFailedWrite_SaysSoAndWarns()
        {
            _files.StepsLeft = 0;

            Assert.That(_saves.Write("player", "text"), Is.False);
            Assert.That(_warnings, Has.Count.EqualTo(1));
        }

        [Test]
        public void ADamagedSave_IsReplacedByItsBackup()
        {
            _saves.Write("player", "first");
            _saves.Write("player", "second");
            Damage("player.save");

            Assert.That(Read("player"), Is.EqualTo("first"));
            Assert.That(_warnings, Has.Count.EqualTo(1));
        }

        [Test]
        public void ADamagedSave_DoesNotPushOutTheBackup()
        {
            _saves.Write("player", "first");
            _saves.Write("player", "second");
            Damage("player.save");
            _saves.Write("player", "third");
            Damage("player.save");

            Assert.That(Read("player"), Is.EqualTo("first"));
        }

        [Test]
        public void EveryChangedByte_IsNoticed()
        {
            _saves.Write("player", "coins: 100");
            var good = _files.Files["player.save"];

            for (var i = 0; i < good.Length; i++)
            {
                var bad = (byte[])good.Clone();
                bad[i] ^= 1;
                _files.Files["player.save"] = bad;

                Assert.That(_saves.TryRead("player", out _), Is.False, $"byte {i}");
            }
        }

        [Test]
        public void ASaveNothingCanRead_IsSetAside()
        {
            _files.Files["player.save"] = Encoding.UTF8.GetBytes("not a save");

            Assert.That(_saves.TryRead("player", out _), Is.False);
            _saves.Write("player", "fresh");
            _saves.Write("player", "start");

            Assert.That(Encoding.UTF8.GetString(_files.Files["player.lost"]), Is.EqualTo("not a save"));
        }

        [Test]
        public void AnOldSave_GoesThroughEachUpgradeInOrder()
        {
            _saves.Write("player", "v1");
            var updated = Store(3, new Dictionary<int, Func<string, string>>
            {
                [2] = text => text + ">v3",
                [1] = text => text + ">v2",
            });

            Assert.That(updated.TryRead("player", out var read), Is.True);
            Assert.That(read, Is.EqualTo("v1>v2>v3"));

            updated.Write("player", read);
            updated.TryRead("player", out read);

            Assert.That(read, Is.EqualTo("v1>v2>v3"), "upgraded twice");
        }

        [Test]
        public void AMissingUpgrade_IsFoundWhenTheStoreIsMade()
        {
            var upgrades = new Dictionary<int, Func<string, string>> { [1] = text => text };

            Assert.Throws<ArgumentException>(() => Store(3, upgrades));
            Assert.Throws<ArgumentException>(() => Store(2));
        }

        [Test]
        public void AnUpgradeThatThrows_KeepsTheOldSaveAside()
        {
            _saves.Write("player", "v1");
            var old = _files.Files["player.save"];
            var updated = Store(2, new Dictionary<int, Func<string, string>> { [1] = _ => throw new FormatException("bug") });

            Assert.That(updated.TryRead("player", out _), Is.False);
            Assert.That(_files.Files["player.lost"], Is.EqualTo(old));
            Assert.That(_warnings, Has.Some.Contains("bug"));
        }

        [Test]
        public void ASaveOfANewerBuild_IsNotReadAndBecomesTheBackup()
        {
            var newer = Store(2, new Dictionary<int, Func<string, string>> { [1] = text => text });
            newer.Write("player", "v2");

            Assert.That(_saves.TryRead("player", out _), Is.False);
            _saves.Write("player", "v1");
            Damage("player.save");

            Assert.That(newer.TryRead("player", out var read), Is.True);
            Assert.That(read, Is.EqualTo("v2"));
        }

        [Test]
        public void Delete_LeavesNothing()
        {
            _saves.Write("player", "first");
            _saves.Write("player", "second");
            _saves.Delete("player");

            Assert.That(_files.Files, Is.Empty);
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("../player")]
        [TestCase("a/b")]
        [TestCase("player.save")]
        [TestCase("oyuncı")]
        public void AnUnsafeName_IsRefused(string name)
        {
            Assert.Throws<ArgumentException>(() => _saves.Write(name, "text"));
            Assert.Throws<ArgumentException>(() => _saves.TryRead(name, out _));
            Assert.Throws<ArgumentException>(() => _saves.Delete(name));
        }

        private SaveStore Store(int version = 1, IReadOnlyDictionary<int, Func<string, string>> upgrades = null) =>
            new SaveStore(_files, version, upgrades, _warnings.Add);

        private string Read(string name) => Store().TryRead(name, out var text) ? text : null;

        private void Damage(string file) => _files.Files[file][_files.Files[file].Length - 1] ^= 1;

        /// <summary>Starts from "older" and "old", then closes the app at the given step of the next write.</summary>
        /// <returns>False when the write was done before that step.</returns>
        private bool Interrupt(int step, string text)
        {
            _files.Files.Clear();
            _files.StepsLeft = -1;
            Store().Write("player", "older");
            Store().Write("player", "old");
            _files.StepsLeft = step;
            var isDone = Store().Write("player", text);
            _files.StepsLeft = -1;
            return !isDone;
        }
    }
}
