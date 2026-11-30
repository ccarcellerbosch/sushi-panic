using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace SushiPanic.Game.Interaction
{
    /// <summary>
    /// Device adapter: polls touches (EnhancedTouch) or, when there are none, the mouse, and forwards pointer events
    /// to the <see cref="GestureDispatcher"/>. A pointer that starts on UI belongs to the UI and never reaches the world.
    /// </summary>
    public sealed class PointerInput : MonoBehaviour
    {
        private const int MousePointerId = -1;
        private const int ExpectedUiHits = 8;

        private readonly HashSet<int> _uiPointers = new HashSet<int>();
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>(ExpectedUiHits);

        private GestureDispatcher _dispatcher;
        private EventSystem _eventSystem;
        private PointerEventData _uiPointerData;
        private float _mouseWheelZoomStep = 1f;

        public void Initialize(GestureDispatcher dispatcher, EventSystem eventSystem, float mouseWheelZoomStep)
        {
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            _eventSystem = eventSystem != null ? eventSystem : throw new ArgumentNullException(nameof(eventSystem));
            _uiPointerData = new PointerEventData(eventSystem);
            _mouseWheelZoomStep = mouseWheelZoomStep;
        }

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable()
        {
            ResetPointers();
            EnhancedTouchSupport.Disable();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                ResetPointers();
            }
        }

        private void Update()
        {
            if (_dispatcher == null)
            {
                return;
            }

            double now = Time.unscaledTimeAsDouble;
            var touches = Touch.activeTouches;
            if (touches.Count == 0)
            {
                PollMouse(now);
                return;
            }

            for (int i = 0; i < touches.Count; i++)
            {
                Touch touch = touches[i];
                HandlePointer(touch.touchId, touch.screenPosition, touch.phase, now);
            }
        }

        private void PollMouse(double now)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Vector2 position = mouse.position.ReadValue();
            ButtonControl button = mouse.leftButton;
            if (button.wasPressedThisFrame)
            {
                HandlePointer(MousePointerId, position, TouchPhase.Began, now);
            }
            else if (button.wasReleasedThisFrame)
            {
                HandlePointer(MousePointerId, position, TouchPhase.Ended, now);
            }
            else if (button.isPressed)
            {
                HandlePointer(MousePointerId, position, TouchPhase.Moved, now);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && !IsOverUi(position))
            {
                _dispatcher.Zoom(scroll > 0f ? _mouseWheelZoomStep : 1f / _mouseWheelZoomStep, position);
            }
        }

        private void HandlePointer(int pointerId, Vector2 position, TouchPhase phase, double now)
        {
            if (phase == TouchPhase.Began && IsOverUi(position))
            {
                _uiPointers.Add(pointerId);
                return;
            }

            if (_uiPointers.Contains(pointerId))
            {
                if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                {
                    _uiPointers.Remove(pointerId);
                }

                return;
            }

            switch (phase)
            {
                case TouchPhase.Began:
                    _dispatcher.PointerDown(pointerId, position, now);
                    break;
                case TouchPhase.Moved:
                    _dispatcher.PointerMove(pointerId, position, now);
                    break;
                case TouchPhase.Ended:
                    _dispatcher.PointerUp(pointerId, position, now);
                    break;
                case TouchPhase.Canceled:
                    _dispatcher.PointerCancel(pointerId);
                    break;
            }
        }

        private bool IsOverUi(Vector2 screenPosition)
        {
            _uiPointerData.position = screenPosition;
            _uiHits.Clear();
            _eventSystem.RaycastAll(_uiPointerData, _uiHits);
            return _uiHits.Count > 0;
        }

        private void ResetPointers()
        {
            _dispatcher?.CancelAll();
            _uiPointers.Clear();
        }
    }
}
