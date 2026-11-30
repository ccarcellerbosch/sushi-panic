using System;
using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Game.Interaction;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>Gestures reach the right receiver: the touched object, or the camera, never both.</summary>
    public sealed class GestureDispatcherTests
    {
        private const float DragThresholdPixels = 20f;
        private const double TapMaxDurationSeconds = 0.4;

        private FakePicker _picker;
        private FakeCamera _camera;
        private FakeStation _station;
        private FakeItem _item;
        private GestureDispatcher _dispatcher;

        [SetUp]
        public void SetUp()
        {
            _picker = new FakePicker();
            _camera = new FakeCamera();
            _station = new FakeStation();
            _item = new FakeItem();
            _dispatcher = new GestureDispatcher(_picker, _camera, DragThresholdPixels, TapMaxDurationSeconds);
        }

        [Test]
        public void TappingAStation_TapsItOnce_AndLeavesTheCameraAlone()
        {
            _picker.Next = new PickResult(_station, null);
            _dispatcher.PointerDown(1, P(100, 100), 0.0);
            _dispatcher.PointerUp(1, P(102, 100), 0.1);

            Assert.That(_station.Taps, Is.EqualTo(1));
            Assert.That(_camera.Calls, Is.Empty);
        }

        [Test]
        public void DraggingAnItem_MovesTheItem_NotTheCamera()
        {
            _picker.Next = new PickResult(null, _item);
            _dispatcher.PointerDown(1, P(100, 100), 0.0);
            _dispatcher.PointerMove(1, P(150, 100), 0.05);
            _dispatcher.PointerMove(1, P(200, 100), 0.10);
            _dispatcher.PointerUp(1, P(200, 100), 0.15);

            Assert.That(_item.Log, Is.EqualTo(new[] { "Pressed", "DragBegin", "Drag", "Drag", "DragEnd" }));
            Assert.That(_camera.Calls, Is.Empty);
        }

        [Test]
        public void TappingAnItem_ReleasesItWithoutDragging()
        {
            _picker.Next = new PickResult(null, _item);
            _dispatcher.PointerDown(1, P(100, 100), 0.0);
            _dispatcher.PointerUp(1, P(100, 100), 0.1);

            Assert.That(_item.Log, Is.EqualTo(new[] { "Pressed", "Released" }));
        }

        [Test]
        public void DraggingEmptyFloor_PansTheCamera()
        {
            _picker.Next = PickResult.Nothing;
            _dispatcher.PointerDown(1, P(100, 100), 0.0);
            _dispatcher.PointerMove(1, P(160, 100), 0.05);
            _dispatcher.PointerUp(1, P(160, 100), 0.1);

            Assert.That(_camera.Calls, Is.EqualTo(new[] { "BeginPan", "Pan", "EndPan" }));
        }

        [Test]
        public void Pinching_ZoomsAndPansAroundTheFingers()
        {
            _picker.Next = PickResult.Nothing;
            _dispatcher.PointerDown(1, P(100, 100), 0.0);
            _dispatcher.PointerDown(2, P(300, 100), 0.02);
            _dispatcher.PointerMove(2, P(400, 100), 0.05);

            Assert.That(_camera.Calls, Is.EqualTo(new[] { "StopMotion", "Zoom", "Pan" }));
        }

        [Test]
        public void CancellingEverything_DropsTheHeldItemAsCancelled()
        {
            _picker.Next = new PickResult(null, _item);
            _dispatcher.PointerDown(1, P(100, 100), 0.0);
            _dispatcher.PointerMove(1, P(200, 100), 0.05);
            _dispatcher.CancelAll();

            Assert.That(_item.Log[_item.Log.Count - 1], Is.EqualTo("DragCancelled"));
        }

        [Test]
        public void MouseWheel_ZoomsTheCamera()
        {
            _dispatcher.Zoom(1.2f, P(500, 500));

            Assert.That(_camera.Calls, Is.EqualTo(new[] { "Zoom" }));
        }

        [Test]
        public void MissingDependencies_AreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new GestureDispatcher(null, _camera, DragThresholdPixels, TapMaxDurationSeconds));
            Assert.Throws<ArgumentNullException>(() => new GestureDispatcher(_picker, null, DragThresholdPixels, TapMaxDurationSeconds));
        }

        private static Vector2 P(float x, float y) => new Vector2(x, y);

        private sealed class FakePicker : IWorldPicker
        {
            public PickResult Next;

            public PickResult Pick(Vector2 screenPosition) => Next;

            public Ray ScreenRay(Vector2 screenPosition) => new Ray(new Vector3(screenPosition.x, 10f, screenPosition.y), Vector3.down);
        }

        private sealed class FakeCamera : ICameraController
        {
            public readonly List<string> Calls = new List<string>();

            public void BeginPan() => Calls.Add("BeginPan");
            public void PanByScreen(Vector2 from, Vector2 to, float deltaTime) => Calls.Add("Pan");
            public void EndPan() => Calls.Add("EndPan");
            public void StopMotion() => Calls.Add("StopMotion");
            public void ZoomAt(float factor, Vector2 screenAnchor) => Calls.Add("Zoom");
        }

        private sealed class FakeStation : ITappable
        {
            public int Taps;

            public void OnTapped() => Taps++;
        }

        private sealed class FakeItem : IDraggable
        {
            public readonly List<string> Log = new List<string>();

            public void OnPressed() => Log.Add("Pressed");
            public void OnReleased() => Log.Add("Released");
            public void OnDragBegin(Ray ray) => Log.Add("DragBegin");
            public void OnDrag(Ray ray) => Log.Add("Drag");
            public void OnDragEnd(Ray ray, bool cancelled) => Log.Add(cancelled ? "DragCancelled" : "DragEnd");
        }
    }
}
