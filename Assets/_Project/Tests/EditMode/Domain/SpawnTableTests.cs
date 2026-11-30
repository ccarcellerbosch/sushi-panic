using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Domain.Catalogue;
using SushiPanic.Domain.Core;

namespace SushiPanic.Tests.EditMode.Domain
{
    public sealed class SpawnTableTests
    {
        private readonly SpawnTable _table = SpecCatalogue.SpawnTable();

        [Test]
        public void SpecRows_AreValid()
        {
            var problems = new List<string>();
            _table.Validate(problems);

            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void Q3WithoutNori_FoldsLevels3AndAboveIntoLevel2()
        {
            // Spec §5 example: Q3 without Nori gives L1 55 %, L2 45 %.
            int[] expected = { 55, 45, 0, 0, 0 };
            for (int level = 1; level <= expected.Length; level++)
            {
                Assert.That(_table.EffectivePercent(3, level, 2), Is.EqualTo(expected[level - 1]), $"L{level}");
            }
        }

        [Test]
        public void EveryQualityAndReach_SumsTo100_WithNothingAboveTheReach()
        {
            for (int quality = 1; quality <= _table.QualityCount; quality++)
            {
                for (int reach = 1; reach <= 6; reach++)
                {
                    int sum = 0;
                    for (int level = 1; level <= 6; level++)
                    {
                        int percent = _table.EffectivePercent(quality, level, reach);
                        sum += percent;
                        if (level > reach)
                        {
                            Assert.That(percent, Is.Zero, $"Q{quality}, reach L{reach}, L{level}");
                        }
                    }

                    Assert.That(sum, Is.EqualTo(SpawnTable.PercentTotal), $"Q{quality}, reach L{reach}");
                }
            }
        }

        [TestCase(0, 1)]
        [TestCase(84, 1)]
        [TestCase(85, 2)]
        [TestCase(99, 2)]
        public void Roll_PicksTheLevelWhoseBucketHoldsTheDraw(int draw, int expectedLevel)
        {
            Assert.That(_table.Roll(1, 2, new ScriptedRandom(draw)), Is.EqualTo(expectedLevel));
        }

        [Test]
        public void Roll_NeverGoesAboveTheReach_AndMatchesTheFoldedChances()
        {
            const int samples = 100_000;
            var random = new Pcg32Random(7UL);
            var counts = new int[6];

            for (int i = 0; i < samples; i++)
            {
                int level = _table.Roll(3, 2, random);
                Assert.That(level, Is.InRange(1, 2));
                counts[level]++;
            }

            Assert.That(counts[1] * 100.0 / samples, Is.EqualTo(55.0).Within(1.0));
            Assert.That(counts[2] * 100.0 / samples, Is.EqualTo(45.0).Within(1.0));
        }

        [Test]
        public void Validate_ReportsRowsThatDoNotSumTo100_AndNegativeChances()
        {
            var broken = new SpawnTable(new[] { new[] { 80, 19 }, new[] { 110, -10 } });
            var problems = new List<string>();

            broken.Validate(problems);

            Assert.That(problems, Has.Some.Contains("Q1 sums to 99"));
            Assert.That(problems, Has.Some.Contains("Q2 has a negative chance"));
        }
    }
}
