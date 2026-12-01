using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Game.Dining;
using SushiPanic.Game.Feedback;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    public sealed class CatMotionTests
    {
        private const float FrameTime = 1f / 60f;
        private const int MaxFrames = 1200;

        private CatFeel _feel;
        private CatMotion _motion;
        private List<Vector3> _path;

        [SetUp]
        public void SetUp()
        {
            _feel = new CatFeel();
            _motion = new CatMotion(_feel, maxWaypoints: 8);
            _path = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(2f, 0f, 0f), new Vector3(2f, 0.3f, 1f) };
            _motion.Place(_path[0], yaw: 0f);
        }

        [Test]
        public void Walking_EndsOnTheLastPoint_FacingTheGivenWay()
        {
            _motion.WalkAlong(_path, finalYaw: 180f);
            StepWhile(() => _motion.IsWalking);
            StepFor(1f);

            Assert.That(Vector3.Distance(_motion.Position, _path[2]), Is.LessThan(0.02f), "breathing never lifts the cat");
            Assert.That(Mathf.DeltaAngle(_motion.Rotation.eulerAngles.y, 180f), Is.EqualTo(0f).Within(1f));
        }

        [Test]
        public void Walking_TakesAsLongAsThePathAtWalkingSpeed()
        {
            _motion.WalkAlong(_path, finalYaw: 0f);
            int frames = StepWhile(() => _motion.IsWalking);

            float length = Vector3.Distance(_path[0], _path[1]) + Vector3.Distance(_path[1], _path[2]);
            float expectedFrames = length / _feel.WalkSpeedMetresPerSecond / FrameTime;
            Assert.That(frames, Is.EqualTo(expectedFrames).Within(2f));
        }

        [Test]
        public void Walking_Hops_AndFacesWhereItGoes()
        {
            _motion.WalkAlong(_path, finalYaw: 0f);
            float highest = 0f;
            for (int frame = 0; frame < 40; frame++)
            {
                _motion.Step(FrameTime);
                highest = Mathf.Max(highest, _motion.Position.y);
            }

            Assert.That(highest, Is.EqualTo(_feel.HopHeightMetres).Within(0.01f));
            Assert.That(Mathf.DeltaAngle(_motion.Rotation.eulerAngles.y, 90f), Is.EqualTo(0f).Within(5f), "walking along +X");
        }

        [Test]
        public void Eating_ThenCheering_ThenSittingIdle()
        {
            _motion.Eat();
            Assert.That(_motion.IsActing, Is.True);

            float highest = 0f;
            int frames = StepWhile(() =>
            {
                highest = Mathf.Max(highest, _motion.Position.y);
                return _motion.IsActing;
            });

            float expectedFrames = (_feel.EatSeconds + _feel.CheerSeconds) / FrameTime;
            Assert.That(frames, Is.EqualTo(expectedFrames).Within(3f));
            Assert.That(highest, Is.GreaterThan(_feel.CheerHeightMetres * 0.9f), "the happy bounce");
            Assert.That(_motion.Position.y, Is.EqualTo(0f).Within(1e-3f));
        }

        [Test]
        public void AStartDelay_KeepsTheCatAtTheFirstPoint_ThenItWalks()
        {
            _motion.WalkAlong(_path, finalYaw: 0f, startDelaySeconds: 0.5f);

            StepFor(0.45f);
            Assert.That(Vector3.Distance(_motion.Position, _path[0]), Is.LessThan(1e-4f));

            StepFor(0.3f);
            Assert.That(_motion.Position.x, Is.GreaterThan(0.1f));
        }

        [Test]
        public void ASinglePointPath_ArrivesAtOnce()
        {
            var seat = new List<Vector3> { new Vector3(1f, 0.32f, 1f) };
            _motion.Place(seat[0], yaw: 0f);
            _motion.WalkAlong(seat, finalYaw: 0f);

            _motion.Step(FrameTime);

            Assert.That(_motion.IsWalking, Is.False);
        }

        [Test]
        public void APathLongerThanTheBuffer_IsRefused()
        {
            var tooLong = new List<Vector3>(new Vector3[9]);

            Assert.Throws<System.ArgumentException>(() => _motion.WalkAlong(tooLong, finalYaw: 0f));
        }

        [Test]
        public void EveryKindOfMotion_AllocatesNothing()
        {
            NoAllocation.Assert(() =>
            {
                _motion.Place(_path[0], 0f);
                _motion.WalkAlong(_path, 90f);
                _motion.Step(FrameTime);
                _motion.Eat();
                _motion.Step(FrameTime);
                _ = _motion.Position;
                _ = _motion.Rotation;
                _ = _motion.Scale;
            });
        }

        private int StepWhile(System.Func<bool> condition)
        {
            int frames = 0;
            while (condition() && frames < MaxFrames)
            {
                _motion.Step(FrameTime);
                frames++;
            }

            Assert.That(frames, Is.LessThan(MaxFrames), "The motion never finished.");
            return frames;
        }

        private void StepFor(float seconds)
        {
            for (float time = 0f; time < seconds; time += FrameTime)
            {
                _motion.Step(FrameTime);
            }
        }
    }
}
