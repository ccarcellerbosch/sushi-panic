using System;

namespace SushiPanic.Domain.Core
{
    /// <summary>
    /// PCG32 (XSH-RR) generator by M. E. O'Neill, pcg-random.org.
    /// Small, fast and allocation-free. The same seed gives the same sequence on every platform and runtime,
    /// which <see cref="System.Random"/> does not guarantee. That makes spawn rolls reproducible in tests and bug reports.
    /// </summary>
    public sealed class Pcg32Random : IRandom
    {
        private const ulong Multiplier = 6364136223846793005UL;
        private const float FloatUnit = 1f / 16777216f; // 2^-24

        private readonly ulong _increment;
        private ulong _state;

        public Pcg32Random(ulong seed, ulong sequence = 54UL)
        {
            _increment = (sequence << 1) | 1UL;
            _state = 0UL;
            NextUInt();
            _state += seed;
            NextUInt();
        }

        public uint NextUInt()
        {
            ulong old = _state;
            _state = unchecked(old * Multiplier + _increment);
            uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            int rotation = (int)(old >> 59);
            return (xorShifted >> rotation) | (xorShifted << (-rotation & 31));
        }

        public float NextFloat()
        {
            // The top 24 bits map exactly onto the float mantissa, so every result is in [0, 1).
            return (NextUInt() >> 8) * FloatUnit;
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");
            }

            uint range = unchecked((uint)(maxExclusive - minInclusive));

            // Rejection sampling removes modulo bias: discard the few values below 2^32 mod range.
            uint threshold = unchecked(0u - range) % range;
            while (true)
            {
                uint value = NextUInt();
                if (value >= threshold)
                {
                    return unchecked(minInclusive + (int)(value % range));
                }
            }
        }
    }
}
