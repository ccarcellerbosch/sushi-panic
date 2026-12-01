using NUnit.Framework;
using SushiPanic.Feel;

namespace SushiPanic.Tests.EditMode.Feel
{
    public sealed class TweenTests
    {
        [Test]
        public void Progress_GrowsWithTime_AndStopsAtOne()
        {
            Tween tween = Tween.Start(2f);

            Assert.That(tween.Step(0.5f), Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(tween.IsRunning, Is.True);
            Assert.That(tween.Step(5f), Is.EqualTo(1f));
            Assert.That(tween.IsRunning, Is.False);
        }

        [Test]
        public void ZeroDuration_IsCompleteAtOnce()
        {
            Tween tween = Tween.Start(0f);

            Assert.That(tween.Progress, Is.EqualTo(1f));
            Assert.That(tween.IsRunning, Is.False);
        }

        [Test]
        public void DefaultTween_IsComplete()
        {
            Assert.That(default(Tween).IsRunning, Is.False);
            Assert.That(default(Tween).Progress, Is.EqualTo(1f));
        }

        [Test]
        public void NegativeTime_DoesNotRewind()
        {
            Tween tween = Tween.Start(1f);
            tween.Step(0.5f);

            Assert.That(tween.Step(-1f), Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void Eased_AppliesTheCurveToProgress()
        {
            Tween tween = Tween.Start(1f);
            tween.Step(0.5f);

            Assert.That(tween.Eased(EaseKind.OutQuad), Is.EqualTo(0.75f).Within(1e-5f));
        }

        [Test]
        public void Stepping_AllocatesNothing()
        {
            Tween tween = Tween.Start(1f);

            NoAllocation.Assert(() =>
            {
                tween.Step(0.01f);
                tween.Eased(EaseKind.OutBack);
            });
        }
    }
}
