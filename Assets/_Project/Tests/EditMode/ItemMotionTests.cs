using NUnit.Framework;
using SushiPanic.Feel;
using SushiPanic.Game.Board;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    public sealed class ItemMotionTests
    {
        private const float FrameTime = 1f / 60f;
        private const int MaxFrames = 600;

        private static readonly Vector3 Home = new Vector3(1f, 0.3f, -2f);
        private static readonly Vector3 Elsewhere = new Vector3(-1f, 0.3f, -3f);
        private static readonly ArcTuning ShortArc = new ArcTuning(0.5f, 0.3f, EaseKind.Linear);

        private ItemMotion _motion;

        [SetUp]
        public void SetUp()
        {
            _motion = new ItemMotion(new ItemFeel(), Vector3.right);
            _motion.Snap(Home);
        }

        [Test]
        public void AfterSnap_TheItemRestsWhereItWasPut()
        {
            Assert.That(_motion.IsSettled, Is.True);
            Assert.That(Distance(_motion.Position, Home), Is.LessThan(1e-6f));
            Assert.That(_motion.Scale, Is.EqualTo(Vector3.one));
            Assert.That(_motion.Rotation, Is.EqualTo(Quaternion.identity));
        }

        [Test]
        public void Arc_LandsOnTheTarget_WithASquash()
        {
            _motion.Snap(Elsewhere);
            _motion.ArcTo(Home, ShortArc, ArcEnding.Land);
            float peak = float.MinValue;
            while (_motion.IsArcing)
            {
                _motion.Step(FrameTime);
                peak = Mathf.Max(peak, _motion.Position.y);
            }

            Assert.That(Distance(_motion.Position, Home), Is.LessThan(1e-4f));
            Assert.That(peak, Is.GreaterThan(Home.y + 0.3f));
            _motion.Step(FrameTime);
            Assert.That(_motion.Scale.y, Is.LessThan(1f), "Landing should squash the item.");
        }

        [Test]
        public void ShrinkingArc_GetsSmallerAsItFlies()
        {
            _motion.ArcTo(Elsewhere, ShortArc, ArcEnding.Shrink);
            StepFor(ShortArc.DurationSeconds * 0.75f);

            Assert.That(_motion.IsArcing, Is.True);
            Assert.That(_motion.Scale.x, Is.LessThan(0.5f));
        }

        [Test]
        public void Settling_OvershootsThenComesToRestOnTheTarget()
        {
            _motion.SettleAt(Elsewhere);
            float furthestX = Home.x;
            int frames = 0;
            while (!_motion.IsSettled && frames++ < MaxFrames)
            {
                _motion.Step(FrameTime);
                furthestX = Mathf.Min(furthestX, _motion.Position.x);
            }

            Assert.That(_motion.IsSettled, Is.True);
            Assert.That(Distance(_motion.Position, Elsewhere), Is.LessThan(1e-4f));
            Assert.That(furthestX, Is.LessThan(Elsewhere.x), "An elastic return passes the target once.");
        }

        [Test]
        public void Following_CatchesUpWithTheTarget_AndLeansIntoTheMove()
        {
            var target = new Vector3(Home.x + 2f, Home.y, Home.z);
            _motion.Follow(target);
            _motion.Step(FrameTime);

            Assert.That(_motion.Rotation.eulerAngles.z, Is.GreaterThan(180f), "Moving right leans the top to the right.");

            StepFor(1f);
            Assert.That(Distance(_motion.Position, target), Is.LessThan(1e-3f));
        }

        [Test]
        public void Tilt_StraightensOnceTheItemStops()
        {
            _motion.Follow(Elsewhere);
            StepFor(0.1f);
            _motion.SettleAt(Elsewhere);
            StepUntilSettled();

            Assert.That(Quaternion.Angle(_motion.Rotation, Quaternion.identity), Is.LessThan(0.1f));
        }

        [Test]
        public void Pop_GrowsPastFullSize_ThenSettlesAtIt()
        {
            _motion.PopFrom(0.5f);
            float largest = 0f;
            for (int frame = 0; frame < 60; frame++)
            {
                _motion.Step(FrameTime);
                largest = Mathf.Max(largest, _motion.Scale.y);
            }

            StepUntilSettled();
            Assert.That(largest, Is.GreaterThan(1.02f));
            Assert.That(_motion.Scale.y, Is.EqualTo(1f).Within(1e-3f));
        }

        [Test]
        public void ShakeNo_EndsWhereItStarted()
        {
            _motion.ShakeNo();
            _motion.Step(FrameTime * 3f);
            Assert.That(_motion.Position.x, Is.Not.EqualTo(Home.x));

            StepUntilSettled();
            Assert.That(Distance(_motion.Position, Home), Is.LessThan(1e-4f));
        }

        [Test]
        public void ItemIsNotSettled_WhileAnyEffectRuns()
        {
            _motion.Punch(3f);
            _motion.Step(FrameTime);

            Assert.That(_motion.IsSettled, Is.False);
        }

        [Test]
        public void Lifting_ScalesUpAndStaysThere()
        {
            _motion.ScaleTo(1.2f);
            StepUntilSettled();

            Assert.That(_motion.Scale.x, Is.EqualTo(1.2f).Within(1e-3f));
        }

        [Test]
        public void EveryKindOfMotion_AllocatesNothing()
        {
            NoAllocation.Assert(() =>
            {
                _motion.Snap(Home);
                _motion.ScaleTo(1.2f);
                _motion.Follow(Elsewhere);
                _motion.Step(FrameTime);
                _motion.SettleAt(Home);
                _motion.Step(FrameTime);
                _motion.ArcTo(Elsewhere, ShortArc, ArcEnding.Land);
                _motion.PopFrom(0.5f);
                _motion.Punch(2f);
                _motion.ShakeNo();
                _motion.Step(FrameTime);
                _ = _motion.Position;
                _ = _motion.Rotation;
                _ = _motion.Scale;
                _ = _motion.IsSettled;
            });
        }

        private void StepFor(float seconds)
        {
            for (float time = 0f; time < seconds; time += FrameTime)
            {
                _motion.Step(FrameTime);
            }
        }

        private void StepUntilSettled()
        {
            for (int frame = 0; frame < MaxFrames && !_motion.IsSettled; frame++)
            {
                _motion.Step(FrameTime);
            }

            Assert.That(_motion.IsSettled, Is.True, "The motion never settled.");
        }

        private static float Distance(Vector3 a, Vector3 b) => Vector3.Distance(a, b);
    }
}
