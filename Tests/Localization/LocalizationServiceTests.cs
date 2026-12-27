using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using PocketKit.Localization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PocketKit.Tests
{
    public sealed class LocalizationServiceTests
    {
        private static readonly LocalizationKey Play = new LocalizationKey("menu.play");
        private static readonly LocalizationKey Kills = new LocalizationKey("run.kills");

        private FakeLanguageSource _source;

        [SetUp]
        public void SetUp() => _source = new FakeLanguageSource("en", "tr", "ru", "zh-Hant", "zh-Hans")
            .With("en", "menu.play", "PLAY")
            .With("en", "run.kills", "Kill {0} {0:enemy|enemies}")
            .With("tr", "menu.play", "OYNA")
            .With("tr", "run.kills", "{0} düşman öldür")
            .With("ru", "run.kills", "Убей {0} {0:врага|врагов|врагов}");

        [Test]
        public void Get_ReadsTheLanguageInUse()
        {
            Assert.That(new LocalizationService(_source, "tr").Get(Play), Is.EqualTo("OYNA"));
            Assert.That(new LocalizationService(_source).Get(Play), Is.EqualTo("PLAY"));
        }

        [Test]
        public void MissingOrEmptyTranslation_IsTheSourceText()
        {
            _source.With("zh-Hans", "menu.play", string.Empty);

            Assert.That(new LocalizationService(_source, "ru").Get(Play), Is.EqualTo("PLAY"));
            Assert.That(new LocalizationService(_source, "zh-Hans").Get(Play), Is.EqualTo("PLAY"));
        }

        [Test]
        public void UnknownKey_IsShownAsItIs_AndLoggedOnce()
        {
            var service = new LocalizationService(_source, "tr");
            LogAssert.Expect(LogType.Warning, new Regex("menu.nothing"));

            Assert.That(service.Get(new LocalizationKey("menu.nothing")), Is.EqualTo("menu.nothing"));
            Assert.That(service.Get(new LocalizationKey("menu.nothing")), Is.EqualTo("menu.nothing"));
            Assert.That(service.Get(default), Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Format_PicksTheWordThatGoesWithTheNumber()
        {
            var english = new LocalizationService(_source, "en");
            var turkish = new LocalizationService(_source, "tr");

            Assert.That(english.Format(Kills, 1), Is.EqualTo("Kill 1 enemy"));
            Assert.That(english.Format(Kills, 5), Is.EqualTo("Kill 5 enemies"));
            Assert.That(turkish.Format(Kills, 5), Is.EqualTo("5 düşman öldür"));
        }

        [Test]
        public void Format_WithoutTranslation_UsesTheSourceLanguagesPlural()
        {
            // 21 is singular in Russian, but the sentence shown is English.
            _source = new FakeLanguageSource("en", "ru").With("en", "run.kills", "{0} {0:enemy|enemies}");

            Assert.That(new LocalizationService(_source, "ru").Format(Kills, 21), Is.EqualTo("21 enemies"));
        }

        [Test]
        public void BrokenTranslation_FallsBackInsteadOfThrowing()
        {
            _source.With("tr", "run.kills", "{0 düşman");
            LogAssert.Expect(LogType.Warning, new Regex("run.kills"));

            Assert.That(new LocalizationService(_source, "tr").Format(Kills, 2), Is.EqualTo("Kill 2 enemies"));
        }

        [Test]
        public void Format_WritesNumbersTheLanguagesWay()
        {
            var key = new LocalizationKey("run.score");
            _source.With("en", "run.score", "{0:N0} and {1:0.#}").With("tr", "run.score", "{0:N0} ve {1:0.#}");

            Assert.That(new LocalizationService(_source, "en").Format(key, 12500, 1.5f), Is.EqualTo("12,500 and 1.5"));
            Assert.That(new LocalizationService(_source, "tr").Format(key, 12500, 1.5f), Is.EqualTo("12.500 ve 1,5"));
        }

        [Test]
        public void SetLanguage_ChangesTheLanguage_AndSaysSoOnce()
        {
            var service = new LocalizationService(_source, "en");
            var changes = 0;
            service.Changed += () => changes++;

            service.SetLanguage("tr");
            service.SetLanguage("tr-TR");

            Assert.That(service.Language, Is.EqualTo("tr"));
            Assert.That(service.Get(Play), Is.EqualTo("OYNA"));
            Assert.That(changes, Is.EqualTo(1));
        }

        [TestCase("tr", "tr")]
        [TestCase("tr-TR", "tr")]
        [TestCase("TR", "tr")]
        [TestCase("zh-TW", "zh-Hant")]
        [TestCase("zh_CN", "zh-Hans")]
        [TestCase("zh", "zh-Hans")]
        [TestCase("zh-Hant-HK", "zh-Hant")]
        [TestCase("pl", "en")]
        [TestCase("", "en")]
        [TestCase(null, "en")]
        public void Match_FindsTheClosestLanguage(string wanted, string expected) =>
            Assert.That(LanguageMatcher.Find(_source.Languages, wanted), Is.EqualTo(expected));

        [Test]
        public void Match_TakesAnotherRegionOfTheSameLanguage()
        {
            var source = new FakeLanguageSource("en", "pt-BR");

            Assert.That(LanguageMatcher.Find(source.Languages, "pt"), Is.EqualTo("pt-BR"));
            Assert.That(LanguageMatcher.Find(source.Languages, "pt-PT"), Is.EqualTo("pt-BR"));
        }

        [Test]
        public void Upper_FollowsTheLanguage()
        {
            Assert.That(new LocalizationService(_source, "tr").Upper("iyi ışık"), Is.EqualTo("İYİ IŞIK"));
            Assert.That(new LocalizationService(_source, "en").Upper("iron"), Is.EqualTo("IRON"));
        }

        [TestCase("en", 1, 0)]
        [TestCase("en", 0, 1)]
        [TestCase("fr", 0, 0)]
        [TestCase("fr", 2, 1)]
        [TestCase("ru", 1, 0)]
        [TestCase("ru", 21, 0)]
        [TestCase("ru", 3, 1)]
        [TestCase("ru", 22, 1)]
        [TestCase("ru", 5, 2)]
        [TestCase("ru", 11, 2)]
        [TestCase("ru", 112, 2)]
        [TestCase("ru", 1.5, 1)]
        [TestCase("pl", 21, 2)]
        [TestCase("ja", 7, 0)]
        [TestCase("zh-Hant", 7, 0)]
        public void Plural_FollowsTheLanguagesRule(string code, double number, int form) =>
            Assert.That(PluralRules.Index(code, number, 3), Is.EqualTo(form));

        // The form of each number, from CLDR 48.
        [TestCase("ar", "0:0 1:1 2:2 3:3 10:3 11:4 99:4 100:5 102:5 103:3 111:4 200:5 1.5:5")]
        [TestCase("he", "0:2 1:0 2:1 3:2 20:2 0.5:0 1.5:2")]
        [TestCase("hi", "0:0 1:0 2:1 0.5:0 1.5:1")]
        [TestCase("is", "0:1 1:0 2:1 11:1 21:0 101:0 111:1 1.5:1")]
        [TestCase("lt", "0:2 1:0 2:1 9:1 10:2 11:2 19:2 20:2 21:0 22:1 111:2 1.5:1")]
        [TestCase("lv", "0:0 1:1 2:2 9:2 10:0 11:0 19:0 20:0 21:1 22:2 111:0 1.5:2")]
        [TestCase("ro", "0:1 1:0 2:1 19:1 20:2 100:2 101:1 119:1 120:2 1.5:1")]
        [TestCase("sl", "0:3 1:0 2:1 3:2 4:2 5:3 11:3 101:0 102:1 103:2 1.5:2")]
        [TestCase("da", "0:1 1:0 2:1 0.5:0 1.5:0 2.5:1")]
        public void Plural_FollowsCldr(string code, string expected)
        {
            var forms = PluralRules.Forms(code);
            var actual = expected.Split(' ').Select(pair => pair.Split(':')[0]).Select(number =>
                $"{number}:{PluralRules.Index(code, double.Parse(number, CultureInfo.InvariantCulture), forms)}");

            Assert.That(string.Join(" ", actual), Is.EqualTo(expected));
        }

        [TestCase("ar")]
        [TestCase("lv")]
        public void Plural_WithOnlyOneAndMany_StillReadsRight(string code)
        {
            Assert.That(PluralRules.Index(code, 0, 2), Is.EqualTo(1));
            Assert.That(PluralRules.Index(code, 1, 2), Is.EqualTo(0));
            Assert.That(PluralRules.Index(code, 2, 2), Is.EqualTo(1));
        }

        [Test]
        public void Plural_WithFewerForms_UsesTheLast() => Assert.That(PluralRules.Index("ru", 5, 1), Is.EqualTo(0));

        [Test]
        public void Device_NamesTheTwoChineseScripts()
        {
            Assert.That(DeviceLanguage.CodeOf(SystemLanguage.ChineseTraditional), Is.EqualTo("zh-Hant"));
            Assert.That(DeviceLanguage.CodeOf(SystemLanguage.Chinese), Is.EqualTo("zh-Hans"));
            Assert.That(DeviceLanguage.CodeOf(SystemLanguage.Unknown), Is.Empty);
        }
    }
}
