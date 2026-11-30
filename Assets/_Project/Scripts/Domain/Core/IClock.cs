using System;

namespace SushiPanic.Domain.Core
{
    /// <summary>
    /// Wall-clock time in UTC. Injected so station recharge and offline progress can be tested with a fake clock.
    /// </summary>
    public interface IClock
    {
        DateTime UtcNow { get; }
    }

    /// <summary>Real clock used at runtime.</summary>
    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }
}
