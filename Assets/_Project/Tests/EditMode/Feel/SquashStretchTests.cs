using NUnit.Framework;
using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Tests.EditMode.Feel
{
    public sealed class SquashStretchTests
    {
        [Test]
        public void ASquash_FlattensAndWidens()
        {
            Vector3 scale = SquashStretch.Scale(1f, 0.2f, 0.5f);

            Assert.That(scale.y, Is.EqualTo(0.8f).Within(1e-5f));
            Assert.That(scale.x, Is.EqualTo(1.1f).Within(1e-5f));
            Assert.That(scale.z, Is.EqualTo(scale.x));
        }

        [Test]
        public void AHardSquash_NeverFlattensToNothing()
        {
            // A zero scale breaks the object's lighting into NaN, which bloom smears into black squares.
            Assert.That(SquashStretch.Scale(1f, 1f, 0.5f).y, Is.EqualTo(SquashStretch.MinHeight));
            Assert.That(SquashStretch.Scale(2f, 3f, 0.5f).y, Is.EqualTo(2f * SquashStretch.MinHeight));
        }
    }
}
