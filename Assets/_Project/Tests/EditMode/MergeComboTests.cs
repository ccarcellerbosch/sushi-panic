using NUnit.Framework;
using SushiPanic.Game.Feedback;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>Spec §12, "Merge": the pitch rises on quick merge combos.</summary>
    public sealed class MergeComboTests
    {
        private const float Semitone = 1.0594631f;

        [Test]
        public void AFirstMerge_PlaysAtItsOwnPitch()
        {
            var combo = new MergeCombo(1.2f, 7, 1f);

            Assert.That(combo.Next(10f), Is.EqualTo(1f));
        }

        [Test]
        public void QuickMerges_RiseASemitoneEach_UpToTheCeiling()
        {
            var combo = new MergeCombo(1.2f, 2, 1f);
            combo.Next(0f);

            Assert.That(combo.Next(1f), Is.EqualTo(Semitone).Within(1e-4f));
            Assert.That(combo.Next(2f), Is.EqualTo(Semitone * Semitone).Within(1e-4f));
            Assert.That(combo.Next(3f), Is.EqualTo(Semitone * Semitone).Within(1e-4f), "capped");
        }

        [Test]
        public void APause_StartsTheRunAgain()
        {
            var combo = new MergeCombo(1.2f, 7, 1f);
            combo.Next(0f);
            combo.Next(1f);

            Assert.That(combo.Next(2.5f), Is.EqualTo(1f));
        }

        [Test]
        public void CountingAMerge_AllocatesNothing()
        {
            var combo = new MergeCombo(1.2f, 7, 1f);
            float time = 0f;

            NoAllocation.Assert(() => combo.Next(time += 0.5f));
        }
    }
}
