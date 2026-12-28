using System.Globalization;
using NUnit.Framework;
using PocketKit.TrustedTime;

namespace PocketKit.Tests
{
    public sealed class HttpDateTests
    {
        private CultureInfo _culture;

        [SetUp]
        public void SetUp() => _culture = CultureInfo.CurrentCulture;

        [TearDown]
        public void TearDown() => CultureInfo.CurrentCulture = _culture;

        [TestCase("en-US")]
        [TestCase("tr-TR")]
        [TestCase("ar-SA")]
        [TestCase("th-TH")]
        public void ReadsTheHeaderInEveryLanguage(string culture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            Assert.That(HttpDate.TryParse("Sun, 06 Nov 1994 08:49:37 GMT", out var seconds), Is.True);
            Assert.That(seconds, Is.EqualTo(784111777L));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("yesterday")]
        [TestCase("06.11.1994")]
        public void AnythingElse_IsRefused(string header)
        {
            Assert.That(HttpDate.TryParse(header, out var seconds), Is.False);
            Assert.That(seconds, Is.Zero);
        }
    }
}
