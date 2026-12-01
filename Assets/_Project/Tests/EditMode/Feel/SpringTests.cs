using NUnit.Framework;
using SushiPanic.Feel;

namespace SushiPanic.Tests.EditMode.Feel
{
    public sealed class SpringTests
    {
        private const float FrameTime = 1f / 60f;

        [Test]
        public void SettlesOnTarget()
        {
            var spring = new Spring(0f);
            for (int i = 0; i < 120; i++)
            {
                spring.Step(1f, frequency: 4f, dampingRatio: 1f, FrameTime);
            }

            Assert.That(spring.Value, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(spring.Velocity, Is.EqualTo(0f).Within(1e-2f));
        }

        [Test]
        public void LowDamping_Overshoots()
        {
            var spring = new Spring(0f);
            float peak = 0f;
            for (int i = 0; i < 120; i++)
            {
                spring.Step(1f, frequency: 3f, dampingRatio: 0.2f, FrameTime);
                peak = System.Math.Max(peak, spring.Value);
            }

            Assert.That(peak, Is.GreaterThan(1.05f));
        }

        [Test]
        public void CriticalDamping_DoesNotOvershoot()
        {
            var spring = new Spring(0f);
            for (int i = 0; i < 240; i++)
            {
                spring.Step(1f, frequency: 4f, dampingRatio: 1f, FrameTime);
                Assert.That(spring.Value, Is.LessThanOrEqualTo(1f + 1e-4f));
            }
        }

        [Test]
        public void FrameSpikes_StayStable()
        {
            var spring = new Spring(0f);
            for (int i = 0; i < 40; i++)
            {
                spring.Step(1f, frequency: 10f, dampingRatio: 0.1f, deltaTime: 0.5f);
                Assert.That(float.IsNaN(spring.Value) || float.IsInfinity(spring.Value), Is.False);
            }

            Assert.That(spring.Value, Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void Impulse_PunchesOutAndComesBack()
        {
            var spring = new Spring(0f);
            spring.Impulse(5f);
            spring.Step(0f, frequency: 5f, dampingRatio: 0.3f, FrameTime);
            Assert.That(spring.Value, Is.GreaterThan(0f));

            for (int i = 0; i < 240; i++)
            {
                spring.Step(0f, frequency: 5f, dampingRatio: 0.3f, FrameTime);
            }

            Assert.That(spring.IsSettled(0f), Is.True);
        }
    }
}
