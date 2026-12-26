using System;

namespace PocketKit.Herald
{
    /// <summary>The time promo cooldowns are measured with; tests give a fake one.</summary>
    public interface IHeraldClock
    {
        DateTime UtcNow { get; }
    }

    public sealed class SystemHeraldClock : IHeraldClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }
}
