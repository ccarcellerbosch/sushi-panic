using System.Collections.Generic;
using SushiPanic.Game.CameraControl;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace SushiPanic.Game.Interaction
{
    /// <summary>
    /// Bridges device input and the world: feeds touches (or the mouse in the editor) to the
    /// <see cref="GestureRecognizer"/>, finds what each touch started on, and sends the resulting gestures
    /// to tappables, draggables or the camera. Touches that start on UI never reach the world.
    /// </summary>
    public sealed class InputRouter : MonoBehaviour, IGestureListener
    {
        private const int MousePointerId = -1;
        private const int MaxTrackedPointers = 10;
        private const float RaycastDistance = 500f;
        private const float FallbackDpi = 160f;
        private const float MillimetresPerInch = 25.4f;

        [SerializeField, Min(0.5f)] private float _dragThresholdMillimetres = 2.5f;
        [SerializeField, Min(0.05f)] private float _tapMaxDuration = 0.4f;
        [SerializeField, Min(1f)] private float _mouseWheelZoomStep = 1.12f;

        private readonly Dictionary<int, Component> _pressTargets = new Dictionary<int, Component>(MaxTrackedPointers);
        private readonly HashSet<int> _uiPointers = new HashSet<int>();
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>(8);

        private Camera _camera;
        private CameraRig _cameraRig;
        private GestureRecognizer _recognizer;
        private PointerEventData _uiPointerData;
        private EventSystem _uiPointerDataOwner;
        private IDraggable _activeDraggable;

        public void Initialize(Camera camera, CameraRig cameraRig)
        {
            _camera = camera;
            _cameraRig = cameraRig;

            float dpi = Screen.dpi > 0f ? Screen.dpi : FallbackDpi;
            float dragThresholdPixels = _dragThresholdMillimetres * dpi / MillimetresPerInch;
            _recognizer = new GestureRecognizer(this, dragThresholdPixels, _tapMaxDuration);
        }

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable()
        {
            _recognizer?.CancelAll();
            _pressTargets.Clear();
            _uiPointers.Clear();
            EnhancedTouchSupport.Disable();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _recognizer?.CancelAll();
                _pressTargets.Clear();
                _uiPointers.Clear();
            }
        }

        private void Update()
        {
            if (_recognizer == null)
            {
                return;
            }

            double now = Time.unscaledTimeAsDouble;
            var touches = Touch.activeTouches;
            if (touches.Count > 0)
            {
                for (int i = 0; i < touches.Count; i++)
                {
                    HandleTouch(touches[i], now);
                }

                return;
            }

            HandleMouse(now);
        }

        private void HandleTouch(Touch touch, double now)
        {
            int id = touch.touchId;
            Vector2 position = touch.screenPosition;

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    BeginPointer(id, position, now);
                    break;
                case TouchPhase.Moved:
                    if (!_uiPointers.Contains(id))
                    {
                        _recognizer.Move(id, position, now);
                    }

                    break;
                case TouchPhase.Ended:
                    EndPointer(id, position, now, cancelled: false);
                    break;
                case TouchPhase.Canceled:
                    EndPointer(id, position, now, cancelled: true);
                    break;
            }
        }

        private void HandleMouse(double now)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Vector2 position = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                BeginPointer(MousePointerId, position, now);
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                EndPointer(MousePointerId, position, now, cancelled: false);
            }
            else if (mouse.leftButton.isPressed && !_uiPointers.Contains(MousePointerId))
            {
                _recognizer.Move(MousePointerId, position, now);
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && !IsOverUi(position))
            {
                _cameraRig.ZoomAt(scroll > 0f ? _mouseWheelZoomStep : 1f / _mouseWheelZoomStep, position);
            }
        }

        private void BeginPointer(int id, Vector2 position, double now)
        {
            if (IsOverUi(position))
            {
                _uiPointers.Add(id);
                return;
            }

            Component target = FindTarget(position, out PointerTargetKind kind);
            _pressTargets[id] = target;
            _recognizer.Press(id, position, now, kind);
        }

        private void EndPointer(int id, Vector2 position, double now, bool cancelled)
        {
            if (_uiPointers.Remove(id))
            {
                return;
            }

            if (cancelled)
            {
                _recognizer.Cancel(id);
            }
            else
            {
                _recognizer.Release(id, position, now);
            }

            _pressTargets.Remove(id);
        }

        private Component FindTarget(Vector2 screenPosition, out PointerTargetKind kind)
        {
            kind = PointerTargetKind.None;
            Ray ray = _camera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, RaycastDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                return null;
            }

            var draggable = hit.collider.GetComponentInParent<IDraggable>();
            if (draggable != null)
            {
                kind = PointerTargetKind.Draggable;
                return (Component)draggable;
            }

            var tappable = hit.collider.GetComponentInParent<ITappable>();
            if (tappable != null)
            {
                kind = PointerTargetKind.Tappable;
                return (Component)tappable;
            }

            return null;
        }

        private bool IsOverUi(Vector2 screenPosition)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            if (_uiPointerData == null || _uiPointerDataOwner != eventSystem)
            {
                _uiPointerData = new PointerEventData(eventSystem);
                _uiPointerDataOwner = eventSystem;
            }

            _uiPointerData.position = screenPosition;
            _uiHits.Clear();
            eventSystem.RaycastAll(_uiPointerData, _uiHits);
            return _uiHits.Count > 0;
        }

        private T GetPressTarget<T>(int pointerId) where T : class =>
            _pressTargets.TryGetValue(pointerId, out Component target) && target != null ? target as T : null;

        void IGestureListener.OnPress(int pointerId, Vector2 position, PointerTargetKind kind)
        {
            if (kind == PointerTargetKind.Draggable)
            {
                GetPressTarget<IDraggable>(pointerId)?.OnPressed();
            }
        }

        void IGestureListener.OnPressCancelled(int pointerId) => GetPressTarget<IDraggable>(pointerId)?.OnReleased();

        void IGestureListener.OnTap(int pointerId, Vector2 position)
        {
            GetPressTarget<IDraggable>(pointerId)?.OnReleased();
            GetPressTarget<ITappable>(pointerId)?.OnTapped();
        }

        void IGestureListener.OnDragBegin(int pointerId, Vector2 position)
        {
            _activeDraggable = GetPressTarget<IDraggable>(pointerId);
            _activeDraggable?.OnDragBegin(_camera.ScreenPointToRay(position));
        }

        void IGestureListener.OnDrag(int pointerId, Vector2 position) =>
            _activeDraggable?.OnDrag(_camera.ScreenPointToRay(position));

        void IGestureListener.OnDragEnd(int pointerId, Vector2 position, bool cancelled)
        {
            _activeDraggable?.OnDragEnd(_camera.ScreenPointToRay(position), cancelled);
            _activeDraggable = null;
        }

        void IGestureListener.OnPanBegin(Vector2 position) => _cameraRig.BeginPan();

        void IGestureListener.OnPan(Vector2 previous, Vector2 current, float deltaTime) =>
            _cameraRig.PanByScreen(previous, current, deltaTime);

        void IGestureListener.OnPanEnd() => _cameraRig.EndPan();

        void IGestureListener.OnPinchBegin(Vector2 center) => _cameraRig.StopMotion();

        void IGestureListener.OnPinch(Vector2 previousCenter, Vector2 center, float scale)
        {
            _cameraRig.ZoomAt(scale, center);
            _cameraRig.PanByScreen(previousCenter, center, deltaTime: 0f);
        }

        void IGestureListener.OnPinchEnd()
        {
        }
    }
}
