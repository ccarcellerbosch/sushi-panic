using System.Collections.Generic;
using NUnit.Framework;
using SushiPanic.Game.Interaction;
using UnityEngine;

namespace SushiPanic.Tests.EditMode
{
    /// <summary>Gesture routing rules from spec §10: one gesture at a time, and a drag on an item never moves the camera.</summary>
    public sealed class GestureRecognizerTests
    {
        private const float Threshold = 20f;
        private const double TapMaxDuration = 0.4;

        private Recorder _events;
        private GestureRecognizer _gestures;

        [SetUp]
        public void SetUp()
        {
            _events = new Recorder();
            _gestures = new GestureRecognizer(_events, Threshold, TapMaxDuration);
        }

        [Test]
        public void QuickStillTouch_OnStation_IsATap()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.Tappable);
            _gestures.Move(1, P(105, 100), 0.05);
            _gestures.Release(1, P(105, 100), 0.1);

            AssertEvents("Press:Tappable", "Tap");
            Assert.That(_gestures.IsIdle, Is.True);
        }

        [Test]
        public void SlowRelease_IsNotATap()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.Tappable);
            _gestures.Release(1, P(100, 100), 1.0);

            AssertEvents("Press:Tappable", "PressCancelled");
        }

        [Test]
        public void DraggingAnItem_NeverPansTheCamera()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.Draggable);
            _gestures.Move(1, P(150, 100), 0.05);
            _gestures.Move(1, P(220, 140), 0.10);
            _gestures.Release(1, P(220, 140), 0.15);

            AssertEvents("Press:Draggable", "DragBegin", "Drag", "Drag", "DragEnd");
        }

        [Test]
        public void SmallMovementOnAnItem_IsStillATap()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.Draggable);
            _gestures.Move(1, P(110, 108), 0.05);
            _gestures.Release(1, P(110, 108), 0.1);

            AssertEvents("Press:Draggable", "Tap");
        }

        [Test]
        public void DraggingFromEmptySpace_Pans()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.None);
            _gestures.Move(1, P(160, 100), 0.05);
            _gestures.Move(1, P(200, 100), 0.10);
            _gestures.Release(1, P(200, 100), 0.15);

            AssertEvents("Press:None", "PressCancelled", "PanBegin", "Pan", "Pan", "PanEnd");
        }

        [Test]
        public void DraggingFromAStation_PansInsteadOfTapping()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.Tappable);
            _gestures.Move(1, P(100, 180), 0.05);
            _gestures.Release(1, P(100, 180), 0.1);

            AssertEvents("Press:Tappable", "PressCancelled", "PanBegin", "Pan", "PanEnd");
        }

        [Test]
        public void SecondFinger_WhileDraggingAnItem_IsIgnored()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.Draggable);
            _gestures.Move(1, P(160, 100), 0.05);
            _gestures.Press(2, P(400, 400), 0.06, PointerTargetKind.None);
            _gestures.Move(2, P(500, 500), 0.07);
            _gestures.Move(1, P(200, 100), 0.08);
            _gestures.Release(2, P(500, 500), 0.09);
            _gestures.Release(1, P(200, 100), 0.10);

            AssertEvents("Press:Draggable", "DragBegin", "Drag", "Drag", "DragEnd");
            Assert.That(_gestures.IsIdle, Is.True);
        }

        [Test]
        public void SecondFinger_WhileHoldingAnItem_DoesNotStopTheDrag()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.Draggable);
            _gestures.Press(2, P(400, 400), 0.02, PointerTargetKind.None);
            _gestures.Move(1, P(160, 100), 0.05);

            AssertEvents("Press:Draggable", "DragBegin", "Drag");
        }

        [Test]
        public void SecondFinger_DuringPan_SwitchesToPinch()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.None);
            _gestures.Move(1, P(150, 100), 0.05);
            _gestures.Press(2, P(250, 100), 0.06, PointerTargetKind.None);
            _gestures.Move(2, P(350, 100), 0.07);

            AssertEvents("Press:None", "PressCancelled", "PanBegin", "Pan", "PanEnd", "PinchBegin", "Pinch");
            Assert.That(_events.LastPinchScale, Is.EqualTo(2f).Within(1e-4f), "Fingers moved from 100 px to 200 px apart.");
        }

        [Test]
        public void SecondFinger_BeforeMoving_StartsPinchDirectly()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.Tappable);
            _gestures.Press(2, P(300, 100), 0.02, PointerTargetKind.None);

            AssertEvents("Press:Tappable", "PressCancelled", "PinchBegin");
        }

        [Test]
        public void AfterPinch_RemainingFinger_IsIgnoredUntilLifted()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.None);
            _gestures.Press(2, P(300, 100), 0.02, PointerTargetKind.None);
            _gestures.Release(2, P(300, 100), 0.10);
            _gestures.Move(1, P(400, 400), 0.15);
            _gestures.Release(1, P(400, 400), 0.20);

            AssertEvents("Press:None", "PressCancelled", "PinchBegin", "PinchEnd");
            Assert.That(_gestures.IsIdle, Is.True);

            _gestures.Press(3, P(50, 50), 1.0, PointerTargetKind.Tappable);
            _gestures.Release(3, P(50, 50), 1.1);
            Assert.That(_events.Events[_events.Events.Count - 1], Is.EqualTo("Tap"), "A fresh touch works normally again.");
        }

        [Test]
        public void SystemCancel_DuringItemDrag_ReportsACancelledDrop()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.Draggable);
            _gestures.Move(1, P(200, 100), 0.05);
            _gestures.Cancel(1);

            AssertEvents("Press:Draggable", "DragBegin", "Drag", "DragCancelled");
            Assert.That(_gestures.IsIdle, Is.True);
        }

        [Test]
        public void CancelAll_EndsThePanAndResets()
        {
            _gestures.Press(1, P(100, 100), 0.0, PointerTargetKind.None);
            _gestures.Move(1, P(200, 100), 0.05);
            _gestures.CancelAll();

            AssertEvents("Press:None", "PressCancelled", "PanBegin", "Pan", "PanEnd");
            Assert.That(_gestures.IsIdle, Is.True);
        }

        [Test]
        public void EventsForUnknownPointers_AreIgnored()
        {
            _gestures.Move(9, P(10, 10), 0.0);
            _gestures.Release(9, P(10, 10), 0.1);
            _gestures.Cancel(9);

            AssertEvents();
            Assert.That(_gestures.IsIdle, Is.True);
        }

        private static Vector2 P(float x, float y) => new Vector2(x, y);

        private void AssertEvents(params string[] expected) => Assert.That(_events.Events, Is.EqualTo(expected));

        private sealed class Recorder : IGestureListener
        {
            public readonly List<string> Events = new List<string>();
            public float LastPinchScale;

            public void OnPress(int pointerId, Vector2 position, PointerTargetKind kind) => Events.Add($"Press:{kind}");
            public void OnPressCancelled(int pointerId) => Events.Add("PressCancelled");
            public void OnTap(int pointerId, Vector2 position) => Events.Add("Tap");
            public void OnDragBegin(int pointerId, Vector2 position) => Events.Add("DragBegin");
            public void OnDrag(int pointerId, Vector2 position) => Events.Add("Drag");
            public void OnDragEnd(int pointerId, Vector2 position, bool cancelled) => Events.Add(cancelled ? "DragCancelled" : "DragEnd");
            public void OnPanBegin(Vector2 position) => Events.Add("PanBegin");
            public void OnPan(Vector2 previous, Vector2 current, float deltaTime) => Events.Add("Pan");
            public void OnPanEnd() => Events.Add("PanEnd");
            public void OnPinchBegin(Vector2 center) => Events.Add("PinchBegin");

            public void OnPinch(Vector2 previousCenter, Vector2 center, float scale)
            {
                Events.Add("Pinch");
                LastPinchScale = scale;
            }

            public void OnPinchEnd() => Events.Add("PinchEnd");
        }
    }
}
