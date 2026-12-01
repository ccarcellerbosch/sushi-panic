using NUnit.Framework;
using SushiPanic.Feel;
using UnityEngine;

namespace SushiPanic.Tests.EditMode.Feel
{
    public sealed class ArcTests
    {
        private static readonly Vector3 From = new Vector3(0f, 1f, 0f);
        private static readonly Vector3 To = new Vector3(4f, 0f, 2f);

        [Test]
        public void Arc_StartsAndEndsOnItsPoints()
        {
            Assert.That(Vector3.Distance(Arc.Evaluate(From, To, 2f, 0f), From), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(Arc.Evaluate(From, To, 2f, 1f), To), Is.LessThan(1e-5f));
        }

        [Test]
        public void Arc_PeaksHalfway_AtTheGivenHeightAboveTheLine()
        {
            Vector3 middle = Arc.Evaluate(From, To, 2f, 0.5f);

            Assert.That(middle.x, Is.EqualTo(2f).Within(1e-5f));
            Assert.That(middle.z, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(middle.y, Is.EqualTo(0.5f + 2f).Within(1e-5f));
        }

        [Test]
        public void ZeroHeight_IsAStraightLine()
        {
            Vector3 point = Arc.Evaluate(From, To, 0f, 0.25f);

            Assert.That(Vector3.Distance(point, Vector3.Lerp(From, To, 0.25f)), Is.LessThan(1e-5f));
        }
    }
}
