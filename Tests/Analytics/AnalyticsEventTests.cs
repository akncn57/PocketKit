using PocketKit.Analytics;
using NUnit.Framework;

namespace PocketKit.Tests
{
    public sealed class AnalyticsEventTests
    {
        [Test]
        public void With_KeepsTheKindOfEachValue()
        {
            var happened = new AnalyticsEvent("run_end").With("map", "harbor").With("kills", 12).With("fps", 59.5).With("record", true);

            Assert.That(happened.ToString(), Is.EqualTo("run_end (map=harbor, kills=12, fps=59.5, record=1)"));
            Assert.That(happened.TryGet("kills", out var kills), Is.True);
            Assert.That(kills.Kind, Is.EqualTo(AnalyticsValueKind.Whole));
            Assert.That(happened.TryGet("fps", out var fps), Is.True);
            Assert.That(fps.Kind, Is.EqualTo(AnalyticsValueKind.Fraction));
        }

        [Test]
        public void With_LeavesEmptyTextOut()
        {
            var happened = new AnalyticsEvent("run_end").With("map", "").With("source", (string)null);

            Assert.That(happened.Values, Is.Empty);
        }

        [TestCase("run_end", true)]
        [TestCase("", false)]
        [TestCase("1st_run", false)]
        [TestCase("run-end", false)]
        [TestCase("koşu", false)]
        [TestCase("ad_reward", false)]
        [TestCase("firebase_run", false)]
        [TestCase("a234567890123456789012345678901234567890", true)]
        [TestCase("a2345678901234567890123456789012345678901", false)]
        public void Problem_ChecksTheName(string name, bool isFine) =>
            Assert.That(AnalyticsLimits.Problem(new AnalyticsEvent(name)), isFine ? Is.Null : (NUnit.Framework.Constraints.IResolveConstraint)Is.Not.Null);

        [Test]
        public void Problem_ChecksTheValues()
        {
            var full = new AnalyticsEvent("full");

            for (var i = 0; i < AnalyticsLimits.ValueCount; i++)
                full.With($"v{i}", i);

            Assert.That(AnalyticsLimits.Problem(full), Is.Null);
            Assert.That(AnalyticsLimits.Problem(full.With("more", 1)), Is.Not.Null);
            Assert.That(AnalyticsLimits.Problem(new AnalyticsEvent("long").With("text", new string('a', 101))), Is.Not.Null);
            Assert.That(AnalyticsLimits.Problem(new AnalyticsEvent("twice").With("a", 1).With("a", 2)), Is.Not.Null);
        }

        [Test]
        public void PropertyProblem_ChecksNameAndValue()
        {
            Assert.That(AnalyticsLimits.PropertyProblem("runs_band", "51+"), Is.Null);
            Assert.That(AnalyticsLimits.PropertyProblem(new string('a', 25), "1"), Is.Not.Null);
            Assert.That(AnalyticsLimits.PropertyProblem("config", new string('a', 37)), Is.Not.Null);
        }
    }
}
