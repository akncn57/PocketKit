using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PocketKit.Herald;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PocketKit.Tests
{
    public class HeraldQueueTests
    {
        private readonly List<HeraldLineup> _lineups = new List<HeraldLineup>();
        private readonly List<HeraldQueue> _queues = new List<HeraldQueue>();

        private FakeStage _stage;
        private InMemoryHeraldMemory _memory;
        private FakeClock _clock;
        private ManualDelay _delay;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _stage = new FakeStage();
            _memory = new InMemoryHeraldMemory();
            _clock = new FakeClock();
            _delay = new ManualDelay();
            _log = new List<string>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var queue in _queues)
                queue.Dispose();

            foreach (var lineup in _lineups)
                Object.DestroyImmediate(lineup);

            _queues.Clear();
            _lineups.Clear();
        }

        // --- Order and one at a time ---

        [Test]
        public void ShowsReadyActsInLineupOrderOneAtATime()
        {
            var lineup = Lineup(Reward("a"), Reward("b"), Reward("c"));
            var c = Act("c");
            var a = Act("a");
            var b = Act("b");
            Begin(lineup, c, a, b);

            Assert.That(_log, Is.EqualTo(new[] { "a" }), "Only the first act opens.");

            a.Close();
            Assert.That(_log, Is.EqualTo(new[] { "a", "b" }));

            b.Close();
            c.Close();
            Assert.That(_log, Is.EqualTo(new[] { "a", "b", "c" }));
        }

        [Test]
        public void ActsInTheLineupComeFirstInItsOrder()
        {
            var queue = Begin(Lineup(Reward("b"), Reward("a")), Act("a"), Act("b"));

            Assert.That(queue.Acts[0].Id, Is.EqualTo("b"));
            Assert.That(queue.Acts[1].Id, Is.EqualTo("a"));
        }

        [Test]
        public void SkipsActsThatAreNotReady()
        {
            var a = Act("a");
            a.Ready = false;
            var b = Act("b");
            Begin(Lineup(Reward("a"), Reward("b")), a, b);

            Assert.That(_log, Is.EqualTo(new[] { "b" }));
        }

        [Test]
        public void AsksAnActAgainAfterAnotherOneCloses()
        {
            // A reward can make the next act ready, so every turn asks again.
            var a = Act("a");
            var b = Act("b");
            b.Ready = false;
            Begin(Lineup(Reward("a"), Reward("b")), a, b);

            b.Ready = true;
            a.Close();

            Assert.That(_log, Is.EqualTo(new[] { "a", "b" }));
        }

        [Test]
        public void ShowsNothingWithoutActs()
        {
            var queue = Begin(Lineup());

            Assert.That(queue.Current, Is.Null);
            Assert.That(queue.Visit, Is.EqualTo(1));
        }

        [Test]
        public void TellsWhichActIsOpen()
        {
            var a = Act("a");
            var shown = new List<string>();
            var queue = Queue(Lineup(Reward("a")), a);
            queue.Showing += act => shown.Add(act.Id);
            queue.BeginVisit();

            Assert.That(queue.Current, Is.SameAs(a));
            Assert.That(shown, Is.EqualTo(new[] { "a" }));

            a.Close();
            Assert.That(queue.Current, Is.Null);
        }

        // --- The stage ---

        [Test]
        public void WaitsWhileTheStageIsBusy()
        {
            var a = Act("a");
            _stage.IsFree = false;
            Begin(Lineup(Reward("a")), a);

            Assert.That(a.Shows, Is.Zero);
            Assert.That(a.Checks, Is.Zero, "Not even asked while busy.");

            _stage.IsFree = true;
            Assert.That(a.Shows, Is.EqualTo(1));
        }

        [Test]
        public void StopsBetweenActsWhenTheStageFillsAndGoesOnWhenItFrees()
        {
            var a = Act("a");
            var b = Act("b");
            Begin(Lineup(Reward("a"), Reward("b")), a, b);

            // The player opens a screen right as the first act closes.
            _stage.IsFree = false;
            a.Close();
            Assert.That(b.Shows, Is.Zero);

            _stage.IsFree = true;
            Assert.That(b.Shows, Is.EqualTo(1));
        }

        [Test]
        public void AnActAskedWhileTheStageFillsOpensLater()
        {
            _delay.Instant = false;
            var a = Act("a");
            a.AnswersLater = true;
            Begin(Lineup(Reward("a")), a);

            _stage.IsFree = false;
            a.Answer(true);
            Assert.That(a.Shows, Is.Zero, "It does not cover the screen the player opened.");

            a.AnswersLater = false;
            _stage.IsFree = true;
            Assert.That(a.Shows, Is.EqualTo(1));
        }

        [Test]
        public void AFreedStageDoesNotStartASecondActWhileOneIsOpen()
        {
            var a = Act("a");
            var b = Act("b");
            Begin(Lineup(Reward("a"), Reward("b")), a, b);

            _stage.IsFree = false;
            _stage.IsFree = true;

            Assert.That(b.Shows, Is.Zero);
        }

        // --- Rewards and promos ---

        [Test]
        public void ARewardShowsOnEveryVisitWhileReady()
        {
            var a = Act("a");
            a.ClosesAtOnce = true;
            var queue = Begin(Lineup(Reward("a")), a);

            queue.BeginVisit();
            queue.BeginVisit();
            Assert.That(a.Shows, Is.EqualTo(3));

            a.Ready = false;
            queue.BeginVisit();
            Assert.That(a.Shows, Is.EqualTo(3));
        }

        [Test]
        public void AnActShowsOnlyOncePerVisit()
        {
            var a = Act("a");
            a.ClosesAtOnce = true;
            var queue = Begin(Lineup(Reward("a")), a);

            _stage.IsFree = false;
            _stage.IsFree = true;

            Assert.That(a.Shows, Is.EqualTo(1));
            Assert.That(queue.IsAllowed(a), Is.False);
        }

        [Test]
        public void NoPromosOnTheFirstVisit()
        {
            var promo = Act("promo");
            promo.ClosesAtOnce = true;
            var queue = Begin(Lineup(Promo("promo")), promo);

            Assert.That(promo.Shows, Is.Zero);

            queue.BeginVisit();
            Assert.That(promo.Shows, Is.EqualTo(1));
        }

        [Test]
        public void TheFirstPromoVisitComesFromTheLineup()
        {
            var promo = Act("promo");
            promo.ClosesAtOnce = true;
            Begin(Lineup(1, Promo("promo")), promo);

            Assert.That(promo.Shows, Is.EqualTo(1));
        }

        [Test]
        public void AtMostTheLineupsPromosPerVisitAndRewardsDoNotCount()
        {
            VisitOnce();
            var reward = Act("reward");
            var first = Act("first");
            var second = Act("second");
            reward.ClosesAtOnce = first.ClosesAtOnce = second.ClosesAtOnce = true;
            Begin(Lineup(Reward("reward"), Promo("first"), Promo("second")), reward, first, second);

            Assert.That(_log, Is.EqualTo(new[] { "reward", "first" }));
        }

        [Test]
        public void ThePromoCapCanBeRaised()
        {
            VisitOnce();
            var first = Act("first");
            var second = Act("second");
            first.ClosesAtOnce = second.ClosesAtOnce = true;
            var lineup = HeraldLineup.Create(new[] { Promo("first"), Promo("second") }, maxPromosPerVisit: 2);
            _lineups.Add(lineup);
            Begin(lineup, first, second);

            Assert.That(_log, Is.EqualTo(new[] { "first", "second" }));
        }

        [Test]
        public void APromoWaitsForItsCooldown()
        {
            VisitOnce();
            var promo = Act("promo");
            promo.ClosesAtOnce = true;
            var queue = Begin(Lineup(Promo("promo", cooldownHours: 24f)), promo);
            Assert.That(promo.Shows, Is.EqualTo(1));

            _clock.UtcNow = _clock.UtcNow.AddHours(23);
            queue.BeginVisit();
            Assert.That(promo.Shows, Is.EqualTo(1));

            _clock.UtcNow = _clock.UtcNow.AddHours(1);
            queue.BeginVisit();
            Assert.That(promo.Shows, Is.EqualTo(2));
        }

        [Test]
        public void APromoStopsAfterItsMaxShows()
        {
            VisitOnce();
            var promo = Act("promo");
            promo.ClosesAtOnce = true;
            var queue = Begin(Lineup(Promo("promo", maxShows: 2)), promo);

            queue.BeginVisit();
            queue.BeginVisit();

            Assert.That(promo.Shows, Is.EqualTo(2));
        }

        [Test]
        public void ADisabledActNeverOpens()
        {
            var a = Act("a");
            Begin(Lineup(new HeraldLineupEntry("a", HeraldActKind.Reward, enabled: false)), a);

            Assert.That(a.Checks, Is.Zero);
            Assert.That(a.Shows, Is.Zero);
        }

        [Test]
        public void AnActMissingFromTheLineupComesLastAsAPromo()
        {
            VisitOnce();
            LogAssert.Expect(LogType.Warning, new Regex("'stray' is not in the lineup"));
            var stray = Act("stray");
            var reward = Act("reward");
            stray.ClosesAtOnce = reward.ClosesAtOnce = true;
            var queue = Begin(Lineup(Reward("reward")), stray, reward);

            Assert.That(_log, Is.EqualTo(new[] { "reward", "stray" }));
            Assert.That(queue.Acts[1], Is.SameAs(stray));
        }

        [Test]
        public void RepeatedIdsAreLeftOut()
        {
            LogAssert.Expect(LogType.Warning, new Regex("repeated id \\('a'\\)"));
            var queue = Begin(Lineup(Reward("a")), Act("a"), Act("a"));

            Assert.That(queue.Acts.Count, Is.EqualTo(1));
        }

        // --- Memory ---

        [Test]
        public void VisitsAndPromoHistoryAreKeptInTheMemory()
        {
            var promo = Act("promo");
            promo.ClosesAtOnce = true;
            var lineup = Lineup(Promo("promo", maxShows: 1));
            var first = Begin(lineup, promo);
            first.BeginVisit();
            first.Dispose();

            // A new menu, a new queue: same memory.
            var again = Begin(lineup, promo);

            Assert.That(again.Visit, Is.EqualTo(3));
            Assert.That(promo.Shows, Is.EqualTo(1));
            var record = _memory.Load().Find("promo");
            Assert.That(record.Shows, Is.EqualTo(1));
            Assert.That(record.LastShownTicks, Is.EqualTo(_clock.UtcNow.Ticks));
        }

        [Test]
        public void RewardsAreNotWrittenToTheMemory()
        {
            var a = Act("a");
            a.ClosesAtOnce = true;
            Begin(Lineup(Reward("a")), a);

            Assert.That(_memory.Load().Find("a"), Is.Null);
        }

        [Test]
        public void APromoCountsWhenItOpensNotWhenItCloses()
        {
            VisitOnce();
            var promo = Act("promo");
            Begin(Lineup(Promo("promo")), promo);

            Assert.That(promo.IsOpen, Is.True);
            Assert.That(_memory.Load().Find("promo").Shows, Is.EqualTo(1));
        }

        // --- Gap, timeout and errors ---

        [Test]
        public void TheNextActWaitsForTheGap()
        {
            _delay.Instant = false;
            var a = Act("a");
            var b = Act("b");
            Begin(Lineup(Reward("a"), Reward("b")), a, b);

            a.Close();
            Assert.That(b.Shows, Is.Zero);
            Assert.That(_delay.PendingCount, Is.EqualTo(1));

            _delay.Finish();
            Assert.That(b.Shows, Is.EqualTo(1));
        }

        [Test]
        public void ALateAnswerOpensTheAct()
        {
            _delay.Instant = false;
            var a = Act("a");
            a.AnswersLater = true;
            Begin(Lineup(Reward("a")), a);

            a.Answer(true);

            Assert.That(a.Shows, Is.EqualTo(1));
            Assert.That(a.LastCheckToken.IsCancellationRequested, Is.True, "The timer stops once the act answers.");
        }

        [Test]
        public void AnActThatDoesNotAnswerInTimeIsSkippedForTheVisit()
        {
            _delay.Instant = false;
            LogAssert.Expect(LogType.Warning, new Regex("'slow' did not answer"));
            var slow = Act("slow");
            slow.AnswersLater = true;
            var next = Act("next");
            var queue = Begin(Lineup(Reward("slow"), Reward("next")), slow, next);

            _delay.Finish();

            Assert.That(next.Shows, Is.EqualTo(1));
            Assert.That(slow.LastCheckToken.IsCancellationRequested, Is.True, "Its check is told to stop.");

            next.Close();
            _delay.Finish();
            Assert.That(slow.Checks, Is.EqualTo(1), "Not asked again on this visit.");

            slow.AnswersLater = false;
            queue.BeginVisit();
            Assert.That(slow.Shows, Is.EqualTo(1), "Asked again on the next visit.");
        }

        [Test]
        public void AnActWhoseCheckThrowsIsSkipped()
        {
            LogAssert.Expect(LogType.Exception, new Regex("broken check"));
            var broken = Act("broken");
            broken.CheckThrows = new InvalidOperationException("broken check");
            var next = Act("next");
            Begin(Lineup(Reward("broken"), Reward("next")), broken, next);

            Assert.That(next.Shows, Is.EqualTo(1));
        }

        [Test]
        public void AnActWhoseScreenThrowsDoesNotStopTheRest()
        {
            LogAssert.Expect(LogType.Exception, new Regex("broken screen"));
            var broken = Act("broken");
            broken.ShowThrows = new InvalidOperationException("broken screen");
            var next = Act("next");
            Begin(Lineup(Reward("broken"), Reward("next")), broken, next);

            Assert.That(next.Shows, Is.EqualTo(1));
        }

        [Test]
        public void AnActThatCancelsItsOwnScreenDoesNotStopTheRest()
        {
            var canceled = Act("canceled");
            canceled.ShowThrows = new OperationCanceledException();
            var next = Act("next");
            Begin(Lineup(Reward("canceled"), Reward("next")), canceled, next);

            Assert.That(next.Shows, Is.EqualTo(1));
        }

        [Test]
        public void AnActThatCancelsItsOwnCheckIsSkipped()
        {
            LogAssert.Expect(LogType.Warning, new Regex("'canceled' canceled its check"));
            var canceled = Act("canceled");
            canceled.CheckThrows = new OperationCanceledException();
            var next = Act("next");
            Begin(Lineup(Reward("canceled"), Reward("next")), canceled, next);

            Assert.That(next.Shows, Is.EqualTo(1));

            next.Close();
            Assert.That(canceled.Checks, Is.EqualTo(1), "Not asked again on this visit.");
        }

        [Test]
        public void AShowingListenerThatThrowsDoesNotStopTheQueueOrOtherListeners()
        {
            LogAssert.Expect(LogType.Exception, new Regex("broken listener"));
            LogAssert.Expect(LogType.Exception, new Regex("broken listener"));
            var a = Act("a");
            var b = Act("b");
            var queue = Queue(Lineup(Reward("a"), Reward("b")), a, b);
            var heard = new List<string>();
            queue.Showing += _ => throw new InvalidOperationException("broken listener");
            queue.Showing += act => heard.Add(act.Id);

            queue.BeginVisit();
            Assert.That(queue.Current, Is.SameAs(a));

            a.Close();
            Assert.That(queue.Current, Is.SameAs(b));
            Assert.That(heard, Is.EqualTo(new[] { "a", "b" }));
        }

        [Test]
        public void DisposingStopsTheQueue()
        {
            var a = Act("a");
            var b = Act("b");
            var queue = Begin(Lineup(Reward("a"), Reward("b")), a, b);

            queue.Dispose();

            Assert.That(a.IsOpen, Is.False, "The open screen is told to stop.");
            Assert.That(b.Shows, Is.Zero);
            Assert.That(_stage.HasListener, Is.False);

            queue.BeginVisit();
            Assert.That(b.Shows, Is.Zero);
        }

        // --- Helpers ---

        private void VisitOnce()
        {
            var state = _memory.Load();
            state.Visits++;
            _memory.Save(state);
        }

        private FakeAct Act(string id) => new FakeAct(id, _log);

        private HeraldQueue Queue(HeraldLineup lineup, params IHeraldAct[] acts)
        {
            var queue = new HeraldQueue(lineup, acts, _stage, _memory, _clock, _delay.Wait);
            _queues.Add(queue);
            return queue;
        }

        private HeraldQueue Begin(HeraldLineup lineup, params IHeraldAct[] acts)
        {
            var queue = Queue(lineup, acts);
            queue.BeginVisit();
            return queue;
        }

        private HeraldLineup Lineup(params HeraldLineupEntry[] entries) => Lineup(2, entries);

        private HeraldLineup Lineup(int firstPromoVisit, params HeraldLineupEntry[] entries)
        {
            var lineup = HeraldLineup.Create(entries, firstPromoVisit: firstPromoVisit);
            _lineups.Add(lineup);
            return lineup;
        }

        private static HeraldLineupEntry Reward(string id) => new HeraldLineupEntry(id, HeraldActKind.Reward);

        private static HeraldLineupEntry Promo(string id, float cooldownHours = 0f, int maxShows = 0) =>
            new HeraldLineupEntry(id, HeraldActKind.Promo, cooldownHours, maxShows);
    }
}
