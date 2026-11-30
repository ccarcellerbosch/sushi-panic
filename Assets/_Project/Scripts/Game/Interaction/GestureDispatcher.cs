using System;
using System.Collections.Generic;
using UnityEngine;

namespace SushiPanic.Game.Interaction
{
    /// <summary>
    /// Routes pointer events to the world: picks what each touch starts on, lets the <see cref="GestureRecognizer"/>
    /// decide the gesture, then hands it to the touched tappable/draggable or to the camera. Plain C#, so the routing
    /// rules are tested with fakes; device polling lives in <see cref="PointerInput"/>.
    /// </summary>
    public sealed class GestureDispatcher : IGestureListener
    {
        private const int ExpectedMaxPointers = 10;

        private readonly IWorldPicker _picker;
        private readonly ICameraController _camera;
        private readonly GestureRecognizer _recognizer;
        private readonly Dictionary<int, PickResult> _pressTargets = new Dictionary<int, PickResult>(ExpectedMaxPointers);

        private IDraggable _activeDraggable;

        public GestureDispatcher(IWorldPicker picker, ICameraController camera, float dragThresholdPixels, double tapMaxDurationSeconds)
        {
            _picker = picker ?? throw new ArgumentNullException(nameof(picker));
            _camera = camera ?? throw new ArgumentNullException(nameof(camera));
            _recognizer = new GestureRecognizer(this, dragThresholdPixels, tapMaxDurationSeconds);
        }

        public void PointerDown(int pointerId, Vector2 position, double time)
        {
            PickResult target = _picker.Pick(position);
            _pressTargets[pointerId] = target;
            _recognizer.Press(pointerId, position, time, target.Kind);
        }

        public void PointerMove(int pointerId, Vector2 position, double time) => _recognizer.Move(pointerId, position, time);

        public void PointerUp(int pointerId, Vector2 position, double time)
        {
            _recognizer.Release(pointerId, position, time);
            _pressTargets.Remove(pointerId);
        }

        public void PointerCancel(int pointerId)
        {
            _recognizer.Cancel(pointerId);
            _pressTargets.Remove(pointerId);
        }

        /// <summary>Ends any gesture in progress without committing it (app paused, input disabled).</summary>
        public void CancelAll()
        {
            _recognizer.CancelAll();
            _pressTargets.Clear();
            _activeDraggable = null;
        }

        /// <summary>Discrete zoom from a mouse wheel. Touch zoom arrives as a pinch gesture instead.</summary>
        public void Zoom(float factor, Vector2 screenAnchor) => _camera.ZoomAt(factor, screenAnchor);

        private PickResult TargetOf(int pointerId) =>
            _pressTargets.TryGetValue(pointerId, out PickResult target) ? target : PickResult.Nothing;

        void IGestureListener.OnPress(int pointerId, Vector2 position, PointerTargetKind kind) =>
            TargetOf(pointerId).Draggable?.OnPressed();

        void IGestureListener.OnPressCancelled(int pointerId) => TargetOf(pointerId).Draggable?.OnReleased();

        void IGestureListener.OnTap(int pointerId, Vector2 position)
        {
            PickResult target = TargetOf(pointerId);
            target.Draggable?.OnReleased();
            target.Tappable?.OnTapped();
        }

        void IGestureListener.OnDragBegin(int pointerId, Vector2 position)
        {
            _activeDraggable = TargetOf(pointerId).Draggable;
            _activeDraggable?.OnDragBegin(_picker.ScreenRay(position));
        }

        void IGestureListener.OnDrag(int pointerId, Vector2 position) => _activeDraggable?.OnDrag(_picker.ScreenRay(position));

        void IGestureListener.OnDragEnd(int pointerId, Vector2 position, bool cancelled)
        {
            _activeDraggable?.OnDragEnd(_picker.ScreenRay(position), cancelled);
            _activeDraggable = null;
        }

        void IGestureListener.OnPanBegin(Vector2 position) => _camera.BeginPan();

        void IGestureListener.OnPan(Vector2 previous, Vector2 current, float deltaTime) =>
            _camera.PanByScreen(previous, current, deltaTime);

        void IGestureListener.OnPanEnd() => _camera.EndPan();

        void IGestureListener.OnPinchBegin(Vector2 center) => _camera.StopMotion();

        void IGestureListener.OnPinch(Vector2 previousCenter, Vector2 center, float scale)
        {
            _camera.ZoomAt(scale, center);
            _camera.PanByScreen(previousCenter, center, deltaTime: 0f);
        }

        void IGestureListener.OnPinchEnd()
        {
            // Nothing to commit: zoom and pan were applied live during the pinch.
        }
    }
}
