using PocketKit.Localization;
using NUnit.Framework;

namespace PocketKit.Tests
{
    public sealed class LocalizedTextTests
    {
        private LocalizationService _service;

        [SetUp]
        public void SetUp()
        {
            _service = new LocalizationService(new FakeLanguageSource("en", "tr")
                .With("en", "run.kills", "{0:N0} {0:kill|kills}").With("tr", "run.kills", "{0:N0} leş"));
            LocalizedText.Use(_service);
        }

        [TearDown]
        public void TearDown() => LocalizedText.Use(null);

        [Test]
        public void AKeyReadsAsItsText_InTheLanguageInUse()
        {
            var key = new LocalizationKey("run.kills");
            string text = key;
            Assert.That(text, Is.EqualTo("{0:N0} {0:kill|kills}"));

            _service.SetLanguage("tr");
            text = key;
            Assert.That(text, Is.EqualTo("{0:N0} leş"));
            Assert.That($"{key}", Is.EqualTo(text), "also inside another text");
        }

        [Test]
        public void AnEmptyKeyIsAnEmptyText()
        {
            string text = default(LocalizationKey);
            Assert.That(text, Is.Empty);
        }

        [Test]
        public void Fill_UsesTheLanguagesNumbersAndPlurals()
        {
            Assert.That(LocalizedText.Fill(new LocalizationKey("run.kills"), 1), Is.EqualTo("1 kill"));
            Assert.That(LocalizedText.Fill(new LocalizationKey("run.kills"), 1500), Is.EqualTo("1,500 kills"));

            _service.SetLanguage("tr");
            Assert.That(LocalizedText.Fill(new LocalizationKey("run.kills"), 1500), Is.EqualTo("1.500 leş"));
        }

        [Test]
        public void Fill_OfABrokenText_GivesItBack()
        {
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Warning, new System.Text.RegularExpressions.Regex("cannot be filled in"));
            Assert.That(LocalizedText.Fill("{1} of {0}", 3), Is.EqualTo("{1} of {0}"));
        }

        [Test]
        public void Upper_FollowsTheLanguage()
        {
            Assert.That(LocalizedText.Upper("pilot"), Is.EqualTo("PILOT"));
            _service.SetLanguage("tr");
            Assert.That(LocalizedText.Upper("pilot"), Is.EqualTo("PİLOT"));
        }
    }
}
