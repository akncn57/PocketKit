using System;
using System.Collections.Generic;
using NUnit.Framework;
using PocketKit.TrustedTime;

namespace PocketKit.Tests
{
    public sealed class TrustedClockTests
    {
        private const long Hour = 3600L;
        private const long Start = 1_800_000_000L;

        private FakeServerTime _server;
        private FakePhone _phone;
        private InMemoryTrustedTimeMemory _memory;
        private List<Exception> _errors;
        private TrustedClock _clock;

        [SetUp]
        public void SetUp()
        {
            _phone = new FakePhone { UnixSeconds = Start, Seconds = 7d };
            _memory = new InMemoryTrustedTimeMemory();
            _errors = new List<Exception>();
            Launch();
        }

        // A new process: the phone and the memory stay.
        private void Launch()
        {
            _server = new FakeServerTime();
            _clock = new TrustedClock(_server, _phone, _phone, _memory, _errors.Add);
        }

        private void VerifyAt(long serverTime)
        {
            _clock.Verify();
            _server.Answer(serverTime);
        }

        [Test]
        public void UntilTheServerAnswers_TheDeviceTimeIsUsed()
        {
            _clock.Verify();

            Assert.That(_clock.IsVerified, Is.False);
            Assert.That(_clock.Now, Is.EqualTo(Start));
        }

        [Test]
        public void TheAnswer_ReplacesTheDeviceTimeAndIsTold()
        {
            var told = 0;
            _clock.Verified += () => told++;

            VerifyAt(Start - 500L);

            Assert.That(told, Is.EqualTo(1));
            Assert.That(_clock.IsVerified, Is.True);
            Assert.That(_clock.Now, Is.EqualTo(Start - 500L));
        }

        [Test]
        public void Verified_ChangingTheDeviceClockChangesNothing()
        {
            VerifyAt(Start);
            _phone.Pass(10L);
            _phone.UnixSeconds += 8L * Hour;

            Assert.That(_clock.Now, Is.EqualTo(Start + 10L));
        }

        [TestCase(null)]
        [TestCase(0L)]
        [TestCase(-5L)]
        public void NoUsableAnswer_StaysUnverified(long? answer)
        {
            var told = 0;
            _clock.Verified += () => told++;
            _clock.Verify();

            _server.Answer(answer);

            Assert.That(_clock.IsVerified, Is.False);
            Assert.That(told, Is.Zero);
            Assert.That(_errors, Is.Empty, "No internet is no error.");
        }

        [Test]
        public void AfterAFailure_VerifyAsksAgain()
        {
            _clock.Verify();
            _server.Answer(null);

            VerifyAt(Start + 3L);

            Assert.That(_clock.Now, Is.EqualTo(Start + 3L));
        }

        [Test]
        public void AFailedSecondQuestion_KeepsTheFirstAnswer()
        {
            VerifyAt(Start + 100L);
            _clock.Verify();
            _server.Answer(null);

            Assert.That(_clock.IsVerified, Is.True);
            Assert.That(_clock.Now, Is.EqualTo(Start + 100L));
        }

        [Test]
        public void Verify_WhileAsking_DoesNotAskTwice()
        {
            _clock.Verify();
            _clock.Verify();

            Assert.That(_server.Asked, Is.EqualTo(1));
        }

        [Test]
        public void AServerThatThrows_IsReportedAndCanBeAskedAgain()
        {
            _server.Failure = new InvalidOperationException();
            _clock.Verify();
            _server.Failure = null;

            VerifyAt(Start);

            Assert.That(_errors.Count, Is.EqualTo(1));
            Assert.That(_clock.IsVerified, Is.True);
        }

        [Test]
        public void AThrowingListener_DoesNotKeepTheTimeFromTheOthers()
        {
            var told = 0;
            _clock.Verified += () => throw new InvalidOperationException();
            _clock.Verified += () => told++;

            VerifyAt(Start);

            Assert.That(told, Is.EqualTo(1));
            Assert.That(_errors.Count, Is.EqualTo(1));
        }

        // --- Background ---

        [TestCase(0L)]
        [TestCase(8L * Hour)]
        public void BackFromTheBackground_TheTimeIsVerifiedAnew(long countedWhileAsleep)
        {
            VerifyAt(Start);
            _clock.Suspend();
            _phone.UnixSeconds += 8L * Hour;
            _phone.Seconds += countedWhileAsleep;
            _clock.Resume();

            Assert.That(_clock.IsVerified, Is.False);
            Assert.That(_clock.Now, Is.EqualTo(Start + 8L * Hour));
            Assert.That(_server.Asked, Is.EqualTo(2));

            _server.Answer(Start + 8L * Hour + 1L);
            _phone.Pass(5L);

            Assert.That(_clock.Now, Is.EqualTo(Start + 8L * Hour + 6L), "The counter's sleep does not matter.");
        }

        [Test]
        public void AnAnswerFromBeforeTheBackground_IsNotUsed()
        {
            _clock.Verify();
            _clock.Suspend();
            _phone.UnixSeconds += Hour;
            _clock.Resume();

            _server.Answer(Start);
            Assert.That(_clock.IsVerified, Is.False);

            _server.Answer(Start + Hour);
            Assert.That(_clock.Now, Is.EqualTo(Start + Hour));
        }

        [Test]
        public void InTheBackground_NothingIsAsked()
        {
            _clock.Suspend();
            _clock.Verify();

            Assert.That(_server.Asked, Is.Zero);
        }

        [Test]
        public void ResumeWithoutSuspend_KeepsTheAnswer()
        {
            VerifyAt(Start);
            _clock.Resume();

            Assert.That(_clock.IsVerified, Is.True, "Unity says 'not paused' once at the start.");
            Assert.That(_server.Asked, Is.EqualTo(1));
        }

        // --- A clock set back ---

        [Test]
        public void ElapsedTime_IsNeverNegative()
        {
            var since = _clock.Now;
            _phone.Pass(30L);
            Assert.That(_clock.ElapsedSince(since), Is.EqualTo(30L));

            _phone.UnixSeconds -= 5L * Hour;
            Assert.That(_clock.ElapsedSince(since), Is.Zero);
        }

        [Test]
        public void SetBackBetweenLaunches_IsNoticed()
        {
            _clock.Suspend();
            _phone.UnixSeconds -= Hour;
            Launch();

            Assert.That(_clock.IsTurnedBack, Is.True);

            VerifyAt(Start);
            Assert.That(_clock.IsTurnedBack, Is.False, "The server's time does not depend on the device.");
        }

        [Test]
        public void SetBackInTheBackground_IsNoticed()
        {
            _clock.Suspend();
            _phone.UnixSeconds -= Hour;
            _clock.Resume();

            Assert.That(_clock.IsTurnedBack, Is.True);
        }

        [Test]
        public void SetBackWhileVerified_IsNoticedInTheNextLaunch()
        {
            VerifyAt(Start);
            _phone.Pass(100L);
            _phone.UnixSeconds -= Hour;
            _clock.Suspend();
            Launch();

            Assert.That(_clock.IsTurnedBack, Is.True);
        }

        [Test]
        public void SetBack_StaysNoticedUntilTheClockCatchesUp()
        {
            _clock.Suspend();
            _phone.UnixSeconds -= Hour;
            Launch();
            _clock.Suspend();
            Launch();
            Assert.That(_clock.IsTurnedBack, Is.True, "Leaving with the wrong clock does not make it the right one.");

            _phone.Pass(Hour);
            Assert.That(_clock.IsTurnedBack, Is.False);
        }

        [Test]
        public void ASmallCorrection_IsNotTurnedBack()
        {
            _clock.Suspend();
            _phone.UnixSeconds -= TrustedClock.DefaultToleranceSeconds;
            Launch();

            Assert.That(_clock.IsTurnedBack, Is.False);
        }

        [Test]
        public void ADeviceThatIsHonestlySlow_IsNotTurnedBack()
        {
            VerifyAt(Start + Hour);
            _clock.Suspend();
            Launch();

            Assert.That(_clock.IsTurnedBack, Is.False);
        }

        [Test]
        public void AClockThatWasAheadAndIsRightAgain_IsForgivenByTheServer()
        {
            _phone.UnixSeconds += 1000L * Hour;
            _clock.Suspend();
            _phone.UnixSeconds -= 1000L * Hour;
            Launch();
            Assert.That(_clock.IsTurnedBack, Is.True);

            VerifyAt(Start);
            _clock.Suspend();
            Launch();

            Assert.That(_clock.IsTurnedBack, Is.False);
        }

        [Test]
        public void Dispose_RemembersTheTimeAndDropsTheAnswer()
        {
            _clock.Verify();
            _clock.Dispose();
            _server.Answer(Start);

            Assert.That(_clock.IsVerified, Is.False);
            Assert.That(_memory.Load(), Is.EqualTo(Start));
        }

        [Test]
        public void AMemoryThatThrows_IsReportedAndTheClockWorks()
        {
            _clock = new TrustedClock(_server, _phone, _phone, new BrokenMemory(), _errors.Add);
            VerifyAt(Start + 9L);

            Assert.That(_clock.Now, Is.EqualTo(Start + 9L));
            Assert.That(_errors.Count, Is.EqualTo(2));
        }

        private sealed class BrokenMemory : ITrustedTimeMemory
        {
            public long Load() => throw new InvalidOperationException();
            public void Save(long unixSeconds) => throw new InvalidOperationException();
        }
    }
}
