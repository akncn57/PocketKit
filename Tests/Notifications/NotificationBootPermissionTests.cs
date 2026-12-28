using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PocketKit.Notifications.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PocketKit.Tests
{
    public sealed class NotificationBootPermissionTests
    {
        private const string Permission = "android.permission.RECEIVE_BOOT_COMPLETED";
        private const string Empty = "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"></manifest>";

        private string _root;
        private string _library;
        private string _package;
        private string _launcher;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            _library = Path.Combine(_root, "unityLibrary");
            _package = Path.Combine(_library, "mobilenotifications.androidlib/src/main/AndroidManifest.xml");
            _launcher = Path.Combine(_root, "launcher/src/main/AndroidManifest.xml");
            Directory.CreateDirectory(Path.GetDirectoryName(_package));
            Directory.CreateDirectory(Path.GetDirectoryName(_launcher));
            File.WriteAllText(_launcher, Empty);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_root, true);

        private void Run() => new NotificationBootPermission().OnPostGenerateGradleAndroidProject(_library);

        private int Asked => Regex.Matches(File.ReadAllText(_launcher), Regex.Escape(Permission)).Count;

        [Test]
        public void TheAppAsksForWhatThePackageAsksFor_Once()
        {
            File.WriteAllText(_package, $"<manifest>{Permission}</manifest>");

            Run();
            Run();

            Assert.That(Asked, Is.EqualTo(1));
            Assert.That(File.ReadAllText(_launcher), Does.Contain($"<uses-permission android:name=\"{Permission}\""));
        }

        [Test]
        public void WhenThePackageDoesNotAsk_NothingChanges()
        {
            Run();
            File.WriteAllText(_package, "<manifest />");
            Run();

            Assert.That(File.ReadAllText(_launcher), Is.EqualTo(Empty));
        }

        [Test]
        public void WithoutALauncherManifest_ItWarns()
        {
            File.WriteAllText(_package, $"<manifest>{Permission}</manifest>");
            File.Delete(_launcher);
            LogAssert.Expect(LogType.Warning, new Regex("launcher manifest"));

            Run();
        }
    }
}
