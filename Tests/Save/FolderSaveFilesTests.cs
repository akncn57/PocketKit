using System;
using System.IO;
using NUnit.Framework;
using PocketKit.Save;

namespace PocketKit.Tests
{
    /// <summary>The store on real files.</summary>
    public sealed class FolderSaveFilesTests
    {
        private string _folder;
        private SaveStore _saves;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "PocketKitTests", Guid.NewGuid().ToString("N"));
            _saves = new SaveStore(new FolderSaveFiles(_folder), warn: warning => Assert.Fail(warning));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
                Directory.Delete(_folder, true);
        }

        [Test]
        public void ReadingFirst_MakesNoFolder()
        {
            Assert.That(_saves.TryRead("player", out _), Is.False);
            Assert.That(Directory.Exists(_folder), Is.False);
        }

        [Test]
        public void SavesOverEachOther_KeepTheLastAndItsBackup()
        {
            for (var i = 1; i <= 3; i++)
                Assert.That(_saves.Write("player", $"save {i}"), Is.True);

            Assert.That(_saves.TryRead("player", out var text), Is.True);
            Assert.That(text, Is.EqualTo("save 3"));

            File.Delete(Path.Combine(_folder, "player.save"));

            Assert.That(_saves.TryRead("player", out text), Is.True);
            Assert.That(text, Is.EqualTo("save 2"));
        }

        [Test]
        public void Delete_LeavesNoFiles()
        {
            _saves.Write("player", "a");
            _saves.Write("player", "b");
            _saves.Delete("player");

            Assert.That(Directory.GetFiles(_folder), Is.Empty);
        }
    }
}
