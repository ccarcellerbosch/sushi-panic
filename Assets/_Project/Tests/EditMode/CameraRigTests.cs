using NUnit.Framework;
using SushiPanic.Game.CameraControl;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>Camera feel depends on exact maths: the world point under the fingers must not slip.</summary>
    public sealed class CameraRigTests
    {
        private static readonly Vector3 FramingTarget = new Vector3(0f, 0.3f, -2.4f);

        private GameObject _cameraObject;
        private GameObject _rigObject;
        private RenderTexture _target;
        private Camera _camera;
        private CameraRig _rig;

        [SetUp]
        public void SetUp()
        {
            // A fixed-size target gives the camera a known pixel size and portrait aspect, independent of the editor.
            _target = new RenderTexture(1080, 2400, 16);
            _cameraObject = new GameObject("Camera");
            _camera = _cameraObject.AddComponent<Camera>();
            _camera.targetTexture = _target;
            _camera.aspect = 1080f / 2400f;

            _rigObject = new GameObject("Rig");
            _rig = _rigObject.AddComponent<CameraRig>();
            _rig.Initialize(_camera, FramingTarget);
        }

        [TearDown]
        public void TearDown()
        {
            _camera.targetTexture = null;
            Object.DestroyImmediate(_rigObject);
            Object.DestroyImmediate(_cameraObject);
            _target.Release();
            Object.DestroyImmediate(_target);
        }

        [Test]
        public void Reset_PutsTheBoardAtTheFramingPoint()
        {
            Vector3 viewport = _camera.WorldToViewportPoint(FramingTarget);

            Assert.That(viewport.x, Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(viewport.y, Is.EqualTo(0.3f).Within(1e-3f));
        }

        [Test]
        public void Reset_RestoresTheDefaultZoom()
        {
            _rig.ZoomAt(1.5f, new Vector2(300f, 900f));
            _rig.ResetView(animate: false);

            Assert.That(_rig.Size, Is.EqualTo(_rig.Framing.DefaultSize).Within(1e-4f));
        }

        [Test]
        public void GroundAtScreen_MatchesWhatTheCameraSees()
        {
            var screenPoint = new Vector2(300f, 900f);
            Vector3 projected = _camera.WorldToScreenPoint(_rig.GroundAtScreen(screenPoint));

            Assert.That(projected.x, Is.EqualTo(screenPoint.x).Within(0.05f));
            Assert.That(projected.y, Is.EqualTo(screenPoint.y).Within(0.05f));
        }

        [Test]
        public void Zoom_KeepsThePointUnderTheFingersFixed()
        {
            var anchor = new Vector2(200f, 700f);
            Vector3 before = _rig.GroundAtScreen(anchor);
            float sizeBefore = _rig.Size;

            _rig.ZoomAt(1.4f, anchor);

            Assert.That(_rig.Size, Is.LessThan(sizeBefore));
            Assert.That(Vector3.Distance(_rig.GroundAtScreen(anchor), before), Is.LessThan(1e-3f));
        }

        [Test]
        public void Zoom_IsClampedToTheFramingRange()
        {
            for (int i = 0; i < 20; i++)
            {
                _rig.ZoomAt(2f, new Vector2(540f, 1200f));
            }

            Assert.That(_rig.Size, Is.EqualTo(_rig.Framing.MinSize).Within(1e-4f));
        }

        [Test]
        public void Pan_MovesTheWorldWithTheFinger()
        {
            var from = new Vector2(540f, 1200f);
            var to = new Vector2(600f, 1150f);
            Vector3 grabbed = _rig.GroundAtScreen(from);

            _rig.PanByScreen(from, to, deltaTime: 0f);

            Assert.That(Vector3.Distance(_rig.GroundAtScreen(to), grabbed), Is.LessThan(1e-3f));
        }
    }
}
