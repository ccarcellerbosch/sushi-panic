using NUnit.Framework;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>The juice toggle of spec §12: off, motion keeps its journeys but loses its juice.</summary>
    public sealed class FeelConfigTests
    {
        private FeelConfig _feel;

        [SetUp]
        public void SetUp() => _feel = ScriptableObject.CreateInstance<FeelConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_feel);

        [Test]
        public void WithTheJuiceOff_SquashHopAndArcGoFlat()
        {
            float serveSeconds = _feel.Item.ServeArc.DurationSeconds;

            _feel.IsJuiceOn = false;

            Assert.That(_feel.Item.LandSquashImpulse, Is.Zero);
            Assert.That(_feel.Item.ServeArc.HeightMetres, Is.Zero);
            Assert.That(_feel.Item.ServeArc.DurationSeconds, Is.EqualTo(serveSeconds), "a dish still takes its time to reach the cat");
            Assert.That(_feel.Cat.HopHeightMetres, Is.Zero);
            Assert.That(_feel.Station.SquashImpulse, Is.Zero);
            Assert.That(_feel.Furniture.DropMetres, Is.Zero);
        }

        [Test]
        public void TurningTheJuiceBackOn_RestoresEveryValue()
        {
            float squash = _feel.Item.LandSquashImpulse;

            _feel.IsJuiceOn = false;
            _feel.IsJuiceOn = true;

            Assert.That(_feel.Item.LandSquashImpulse, Is.EqualTo(squash));
            Assert.That(_feel.IsJuiceOn, Is.True);
        }
    }
}
