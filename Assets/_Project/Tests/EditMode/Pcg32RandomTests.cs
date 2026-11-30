using System;
using NUnit.Framework;
using SushiPanic.Domain.Core;

namespace SushiPanic.Tests.EditMode
{
    public sealed class Pcg32RandomTests
    {
        [Test]
        public void MatchesPcgReferenceVector()
        {
            // First outputs of pcg32_srandom_r(42, 54) from the reference pcg-c-basic demo.
            var random = new Pcg32Random(42UL, 54UL);
            uint[] expected = { 0xa15c02b7u, 0x7b47f409u, 0xba1d3330u, 0x83d2f293u, 0xbfa4784bu, 0xcbed606eu };

            foreach (uint value in expected)
            {
                Assert.That(random.NextUInt(), Is.EqualTo(value));
            }
        }

        [Test]
        public void SameSeed_GivesSameSequence()
        {
            var a = new Pcg32Random(1234UL);
            var b = new Pcg32Random(1234UL);

            for (int i = 0; i < 1000; i++)
            {
                Assert.That(a.NextInt(0, 100), Is.EqualTo(b.NextInt(0, 100)));
            }
        }

        [Test]
        public void NextFloat_StaysInUnitInterval()
        {
            var random = new Pcg32Random(7UL);

            for (int i = 0; i < 100_000; i++)
            {
                float value = random.NextFloat();
                Assert.That(value, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
            }
        }

        [Test]
        public void NextInt_StaysInRange_AndHitsEveryValue()
        {
            var random = new Pcg32Random(99UL);
            var seen = new bool[5];

            for (int i = 0; i < 10_000; i++)
            {
                int value = random.NextInt(3, 8);
                Assert.That(value, Is.InRange(3, 7));
                seen[value - 3] = true;
            }

            Assert.That(seen, Is.All.True);
        }

        [Test]
        public void NextInt_IsUniformWithinTolerance()
        {
            const int buckets = 6;
            const int samples = 60_000;
            var random = new Pcg32Random(2026UL);
            var counts = new int[buckets];

            for (int i = 0; i < samples; i++)
            {
                counts[random.NextInt(0, buckets)]++;
            }

            const float expected = samples / (float)buckets;
            foreach (int count in counts)
            {
                Assert.That(count, Is.EqualTo(expected).Within(3).Percent);
            }
        }

        [Test]
        public void NextInt_RejectsEmptyRange()
        {
            var random = new Pcg32Random(1UL);
            Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt(5, 5));
        }
    }
}
