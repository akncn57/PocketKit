using System;
using System.Collections.Generic;
using PocketKit.TrustedTime;

namespace PocketKit.Tests
{
    internal sealed class FakeServerTime : IServerTime
    {
        private readonly List<Action<long?>> _open = new List<Action<long?>>();

        public int Asked { get; private set; }
        public Exception Failure { get; set; }

        public void Ask(Action<long?> onAnswer)
        {
            Asked++;

            if (Failure != null)
                throw Failure;

            _open.Add(onAnswer);
        }

        /// <summary>Answers the oldest question that has no answer yet.</summary>
        public void Answer(long? unixSeconds)
        {
            var onAnswer = _open[0];
            _open.RemoveAt(0);
            onAnswer(unixSeconds);
        }
    }

    /// <summary>A phone: its clock can be set, its counter only goes on.</summary>
    internal sealed class FakePhone : IDeviceTime, IElapsedCounter
    {
        public long UnixSeconds { get; set; }
        public double Seconds { get; set; }

        public void Pass(long seconds)
        {
            UnixSeconds += seconds;
            Seconds += seconds;
        }
    }
}
