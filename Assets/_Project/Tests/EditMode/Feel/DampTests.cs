using NUnit.Framework;
using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Tests.EditMode.Feel
{
    public sealed class DampTests
    {
        [Test]
        public void TwoHalfFrames_EqualOneFullFrame()
        {
            float halves = Damp.Toward(Damp.Toward(0f, 10f, 12f, 0.01f), 10f, 12f, 0.01f);
            float whole = Damp.Toward(0f, 10f, 12f, 0.02f);

            Assert.That(halves, Is.EqualTo(whole).Within(1e-4f));
        }

        [Test]
        public void Damping_ApproachesTheTarget_WithoutPassingIt()
        {
            Vector3 position = Vector3.zero;
            var target = new Vector3(1f, 2f, 3f);
            for (int i = 0; i < 300; i++)
            {
                position = Damp.Toward(position, target, 20f, 1f / 60f);
                Assert.That(position.z, Is.LessThanOrEqualTo(target.z));
            }

            Assert.That(Vector3.Distance(position, target), Is.LessThan(1e-3f));
        }

        [Test]
        public void ZeroTime_DoesNotMove()
        {
            Assert.That(Damp.Toward(3f, 10f, 20f, 0f), Is.EqualTo(3f));
        }
    }
}
