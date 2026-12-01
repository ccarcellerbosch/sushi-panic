using System;
using NUnit.Framework;
using SushiPanic.Feel;

namespace SushiPanic.Tests.EditMode.Feel
{
    public sealed class ShakeTests
    {
        private const float FrameTime = 1f / 60f;

        [Test]
        public void Shake_MovesBothWays_WithinItsAmplitude()
        {
            Shake shake = Shake.Start(amplitude: 0.1f, frequencyHz: 8f, durationSeconds: 0.5f);
            float min = 0f;
            float max = 0f;
            while (shake.IsRunning)
            {
                float offset = shake.Step(FrameTime);
                min = Math.Min(min, offset);
                max = Math.Max(max, offset);
            }

            Assert.That(max, Is.GreaterThan(0.02f).And.LessThanOrEqualTo(0.1f));
            Assert.That(min, Is.LessThan(-0.02f).And.GreaterThanOrEqualTo(-0.1f));
        }

        [Test]
        public void Shake_Decays_SoTheLastSwingIsTheSmallest()
        {
            Shake shake = Shake.Start(amplitude: 1f, frequencyHz: 4f, durationSeconds: 1f);
            float early = 0f;
            float late = 0f;
            for (float time = 0f; shake.IsRunning; time += FrameTime)
            {
                float offset = Math.Abs(shake.Step(FrameTime));
                if (time < 0.25f)
                {
                    early = Math.Max(early, offset);
                }
                else if (time > 0.75f)
                {
                    late = Math.Max(late, offset);
                }
            }

            Assert.That(late, Is.LessThan(early * 0.25f));
        }

        [Test]
        public void FinishedShake_RestsAtZero()
        {
            Shake shake = Shake.Start(amplitude: 1f, frequencyHz: 4f, durationSeconds: 0.2f);

            shake.Step(1f);

            Assert.That(shake.IsRunning, Is.False);
            Assert.That(shake.Step(FrameTime), Is.EqualTo(0f));
        }

        [Test]
        public void DefaultShake_IsAtRest()
        {
            Shake shake = default;

            Assert.That(shake.IsRunning, Is.False);
            Assert.That(shake.Step(FrameTime), Is.EqualTo(0f));
        }

        [Test]
        public void Stepping_AllocatesNothing()
        {
            Shake shake = Shake.Start(amplitude: 1f, frequencyHz: 4f, durationSeconds: 10f);

            NoAllocation.Assert(() => shake.Step(FrameTime));
        }
    }
}
