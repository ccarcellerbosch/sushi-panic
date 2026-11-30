using System;
using SushiPanic.Domain.Core;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>A clock that only moves when the test says so, backwards included.</summary>
    internal sealed class FakeClock : IClock
    {
        public FakeClock(DateTime startUtc)
        {
            UtcNow = startUtc;
        }

        public DateTime UtcNow { get; private set; }

        public void Advance(TimeSpan time) => UtcNow += time;

        public void AdvanceSeconds(double seconds) => Advance(TimeSpan.FromTicks((long)Math.Round(seconds * TimeSpan.TicksPerSecond)));
    }
}
