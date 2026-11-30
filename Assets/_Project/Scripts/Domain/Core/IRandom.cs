namespace SushiPanic.Domain.Core
{
    /// <summary>
    /// Source of randomness for gameplay rules. Injected so every rule stays deterministic under test.
    /// </summary>
    public interface IRandom
    {
        /// <summary>Returns a float in [0, 1).</summary>
        float NextFloat();

        /// <summary>Returns an int in [minInclusive, maxExclusive).</summary>
        int NextInt(int minInclusive, int maxExclusive);
    }
}
