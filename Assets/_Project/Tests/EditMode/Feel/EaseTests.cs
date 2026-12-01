using System;
using NUnit.Framework;
using SushiPanic.Feel;

namespace SushiPanic.Tests.EditMode.Feel
{
    public sealed class EaseTests
    {
        private static readonly EaseKind[] AllKinds = (EaseKind[])Enum.GetValues(typeof(EaseKind));

        [TestCaseSource(nameof(AllKinds))]
        public void EveryCurve_StartsAtZero_AndEndsAtOne(EaseKind kind)
        {
            Assert.That(Ease.Evaluate(kind, 0f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(Ease.Evaluate(kind, 1f), Is.EqualTo(1f).Within(1e-5f));
        }

        [TestCaseSource(nameof(AllKinds))]
        public void TimeOutsideTheTween_IsClamped(EaseKind kind)
        {
            Assert.That(Ease.Evaluate(kind, -0.5f), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(Ease.Evaluate(kind, 1.5f), Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void OutBack_OvershootsBeforeSettling()
        {
            float peak = 0f;
            for (int i = 0; i <= 100; i++)
            {
                peak = Math.Max(peak, Ease.OutBack(i / 100f));
            }

            Assert.That(peak, Is.GreaterThan(1.05f));
        }

        [Test]
        public void InBack_PullsBackBeforeLeaving()
        {
            Assert.That(Ease.InBack(0.2f), Is.LessThan(0f));
        }

        [Test]
        public void OutCurves_AreAheadOfLinearHalfway()
        {
            Assert.That(Ease.Evaluate(EaseKind.OutQuad, 0.5f), Is.GreaterThan(0.5f));
            Assert.That(Ease.Evaluate(EaseKind.OutCubic, 0.5f), Is.GreaterThan(Ease.Evaluate(EaseKind.OutQuad, 0.5f)));
            Assert.That(Ease.Evaluate(EaseKind.InCubic, 0.5f), Is.LessThan(0.5f));
            Assert.That(Ease.Evaluate(EaseKind.InOutSine, 0.5f), Is.EqualTo(0.5f).Within(1e-5f));
        }
    }
}
