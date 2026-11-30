using System;
using SushiPanic.Game.Interaction;
using UnityEngine;

namespace SushiPanic.Game.CameraControl
{
    /// <summary>
    /// Orthographic 3/4 diorama camera (spec §10): pan with inertia and soft bounds, zoom anchored under the fingers,
    /// animated reset. The player never rotates it.
    /// </summary>
    /// <remarks>
    /// The rig tracks a <i>pivot</i>: the ground point at the centre of the screen. Screen-to-ground mapping is solved
    /// analytically for the orthographic projection, so pan and zoom keep the exact point under the finger, with no
    /// raycasts.
    /// </remarks>
    public sealed class CameraRig : MonoBehaviour, ICameraController
    {
        private const float RestVelocitySqr = 1e-6f;
        private const float RestDistanceSqr = 1e-8f;

        [Tooltip("Chosen on device in M2: the best balance between diorama feel and board cell size.")]
        [SerializeField] private CameraFraming _framing = DefaultFraming;

        [Tooltip("Where the framing target (the board) sits on screen, in viewport space, after a reset.")]
        [SerializeField] private Vector2 _targetViewportPoint = new Vector2(0.5f, 0.3f);

        [Tooltip("The ground point at the centre of the screen is kept inside this XZ rectangle.")]
        [SerializeField] private Rect _panBounds = new Rect(-3.6f, -4.8f, 7.2f, 9.6f);

        [Tooltip("Height of the plane used for panning and zoom anchoring (the board surface).")]
        [SerializeField] private float _groundHeight = 0.3f;

        [SerializeField, Min(1f)] private float _cameraDistance = 40f;

        [Header("Feel")]
        [SerializeField, Min(0f)] private float _inertiaDamping = 6f;
        [SerializeField, Min(0f)] private float _velocitySmoothing = 18f;
        [Tooltip("If the finger rests this long before lifting, the pan stops instead of gliding.")]
        [SerializeField, Min(0f)] private float _inertiaStopDelaySeconds = 0.08f;
        [SerializeField, Range(0f, 1f)] private float _overscrollResistance = 0.3f;
        [SerializeField, Min(0f)] private float _boundsReturnSharpness = 12f;
        [SerializeField, Min(0.01f)] private float _resetDurationSeconds = 0.35f;

        private Camera _camera;
        private Vector3 _framingTarget;
        private float _size;
        private Vector3 _pivot;
        private Vector3 _velocity;
        private bool _isPanning;
        private float _lastPanMoveTime;

        private bool _isResetting;
        private float _resetProgress;
        private float _resetFromSize;
        private Vector3 _resetFromPivot;
        private Vector3 _resetToPivot;

        public static CameraFraming DefaultFraming => new CameraFraming(pitch: 45f, yaw: 25f, defaultSize: 5.75f, minSize: 3.5f, maxSize: 9f);

        public CameraFraming Framing => _framing;
        public float Size => _size;

        /// <param name="camera">The orthographic camera this rig drives.</param>
        /// <param name="framingTarget">World point placed at the framing viewport point on reset (the board centre).</param>
        public void Initialize(Camera camera, Vector3 framingTarget)
        {
            _camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            _camera.orthographic = true;
            _framingTarget = framingTarget;
            ResetView(animate: false);
        }

        public void ResetView(bool animate)
        {
            Vector3 targetPivot = PivotThatFrames(_framingTarget, _framing.DefaultSize);
            _velocity = Vector3.zero;
            _isPanning = false;

            if (!animate)
            {
                _isResetting = false;
                _size = _framing.DefaultSize;
                _pivot = targetPivot;
                ApplyToCamera();
                return;
            }

            _isResetting = true;
            _resetProgress = 0f;
            _resetFromSize = _size;
            _resetFromPivot = _pivot;
            _resetToPivot = targetPivot;
        }

        public void BeginPan()
        {
            StopMotion();
            _isPanning = true;
            _lastPanMoveTime = Time.unscaledTime;
        }

        public void PanByScreen(Vector2 from, Vector2 to, float deltaTime)
        {
            if (_camera == null || _isResetting)
            {
                return;
            }

            Vector3 delta = GroundAtScreen(from) - GroundAtScreen(to);
            delta.x = ResistOverscroll(_pivot.x, delta.x, _panBounds.xMin, _panBounds.xMax);
            delta.z = ResistOverscroll(_pivot.z, delta.z, _panBounds.yMin, _panBounds.yMax);
            delta.y = 0f;
            _pivot += delta;

            if (deltaTime > 1e-4f)
            {
                float blend = 1f - Mathf.Exp(-_velocitySmoothing * deltaTime);
                _velocity = Vector3.Lerp(_velocity, delta / deltaTime, blend);
                _lastPanMoveTime = Time.unscaledTime;
            }

            ApplyToCamera();
        }

        public void EndPan()
        {
            _isPanning = false;
            if (Time.unscaledTime - _lastPanMoveTime > _inertiaStopDelaySeconds)
            {
                _velocity = Vector3.zero;
            }
        }

        public void StopMotion()
        {
            _velocity = Vector3.zero;
            _isResetting = false;
        }

        public void ZoomAt(float factor, Vector2 screenAnchor)
        {
            if (_camera == null || _isResetting || factor <= 0f)
            {
                return;
            }

            Vector3 before = GroundAtScreen(screenAnchor);
            _size = Mathf.Clamp(_size / factor, _framing.MinSize, _framing.MaxSize);
            _pivot += before - GroundAtScreen(screenAnchor);
            ApplyToCamera();
        }

        public Vector3 GroundAtScreen(Vector2 screenPosition) =>
            GroundAtViewport(new Vector2(screenPosition.x / _camera.pixelWidth, screenPosition.y / _camera.pixelHeight));

        private Vector3 GroundAtViewport(Vector2 viewport) => _pivot + GroundOffset(_size, viewport);

        private bool IsSettled => !_isResetting && _velocity == Vector3.zero && ClampToBounds(_pivot) == _pivot;

        private void LateUpdate()
        {
            // Pan and zoom apply immediately, so frames only matter while gliding, springing back or resetting.
            if (_camera == null || _isPanning || IsSettled)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;
            if (_isResetting)
            {
                UpdateReset(deltaTime);
            }
            else
            {
                UpdateInertia(deltaTime);
            }

            ApplyToCamera();
        }

        private void UpdateReset(float deltaTime)
        {
            _resetProgress = Mathf.Min(1f, _resetProgress + deltaTime / _resetDurationSeconds);
            float t = Mathf.SmoothStep(0f, 1f, _resetProgress);
            _size = Mathf.Lerp(_resetFromSize, _framing.DefaultSize, t);
            _pivot = Vector3.Lerp(_resetFromPivot, _resetToPivot, t);
            _isResetting = _resetProgress < 1f;
        }

        private void UpdateInertia(float deltaTime)
        {
            if (_velocity != Vector3.zero)
            {
                _pivot += _velocity * deltaTime;
                _velocity *= Mathf.Exp(-_inertiaDamping * deltaTime);
                if (_velocity.sqrMagnitude < RestVelocitySqr)
                {
                    _velocity = Vector3.zero;
                }
            }

            Vector3 clamped = ClampToBounds(_pivot);
            if (clamped == _pivot)
            {
                return;
            }

            // Soft bounds: glide back inside, then snap so the rig can go back to sleep.
            _pivot = (clamped - _pivot).sqrMagnitude < RestDistanceSqr
                ? clamped
                : Vector3.Lerp(_pivot, clamped, 1f - Mathf.Exp(-_boundsReturnSharpness * deltaTime));

            // Drop the velocity component that still pushes outwards.
            if ((_pivot.x > _panBounds.xMax && _velocity.x > 0f) || (_pivot.x < _panBounds.xMin && _velocity.x < 0f))
            {
                _velocity.x = 0f;
            }

            if ((_pivot.z > _panBounds.yMax && _velocity.z > 0f) || (_pivot.z < _panBounds.yMin && _velocity.z < 0f))
            {
                _velocity.z = 0f;
            }
        }

        private float ResistOverscroll(float position, float delta, float min, float max)
        {
            float next = position + delta;
            bool pushesOut = (next > max && delta > 0f) || (next < min && delta < 0f);
            return pushesOut ? delta * _overscrollResistance : delta;
        }

        private Vector3 ClampToBounds(Vector3 point) => new Vector3(
            Mathf.Clamp(point.x, _panBounds.xMin, _panBounds.xMax),
            point.y,
            Mathf.Clamp(point.z, _panBounds.yMin, _panBounds.yMax));

        private Vector3 PivotThatFrames(Vector3 target, float size)
        {
            Vector3 offset = GroundOffset(size, _targetViewportPoint);
            return new Vector3(target.x - offset.x, _groundHeight, target.z - offset.z);
        }

        private void ApplyToCamera()
        {
            _pivot.y = _groundHeight;
            Quaternion rotation = _framing.Rotation;
            _camera.transform.SetPositionAndRotation(_pivot - rotation * Vector3.forward * _cameraDistance, rotation);
            _camera.orthographicSize = _size;
        }

        /// <summary>
        /// Offset from the pivot to the ground point seen at a viewport position. For an orthographic camera it depends
        /// only on rotation, size and aspect, never on where the camera is.
        /// </summary>
        private Vector3 GroundOffset(float size, Vector2 viewport)
        {
            Quaternion rotation = _framing.Rotation;
            Vector3 forward = rotation * Vector3.forward;
            Vector3 onViewPlane = rotation * Vector3.right * ((viewport.x - 0.5f) * 2f * size * _camera.aspect)
                                  + rotation * Vector3.up * ((viewport.y - 0.5f) * 2f * size);

            // Slide along the view direction until the point is back on the ground plane.
            return onViewPlane - forward * (onViewPlane.y / forward.y);
        }
    }
}
