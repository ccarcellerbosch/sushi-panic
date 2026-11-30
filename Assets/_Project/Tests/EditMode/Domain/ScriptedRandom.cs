using System;
using System.Collections.Generic;
using SushiPanic.Domain.Core;

namespace SushiPanic.Tests.EditMode.Domain
{
    /// <summary>Returns exactly the values a test lists, and fails loudly on any draw the test did not expect.</summary>
    internal sealed class ScriptedRandom : IRandom
    {
        private readonly Queue<int> _values;

        public ScriptedRandom(params int[] values)
        {
            _values = new Queue<int>(values);
        }

        public int Remaining => _values.Count;

        public float NextFloat() => throw new InvalidOperationException("This test scripted no floats.");

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (_values.Count == 0)
            {
                throw new InvalidOperationException("The code drew more random numbers than the test scripted.");
            }

            int value = _values.Dequeue();
            if (value < minInclusive || value >= maxExclusive)
            {
                throw new InvalidOperationException($"Scripted value {value} is outside [{minInclusive}, {maxExclusive}).");
            }

            return value;
        }
    }
}
