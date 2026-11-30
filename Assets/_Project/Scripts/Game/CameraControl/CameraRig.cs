using UnityEngine;

namespace SushiPanic.Game.CameraControl
{
    /// <summary>
    /// Orthographic 3/4 camera for the diorama (spec §10): pan with inertia and soft bounds, zoom anchored under
    /// the fingers, and animated switches between framings. No rotation by the player.
    /// </summary>
    /// <remarks>
    /// The rig tracks a <i>pivot</i>: the ground point at the centre of the screen. Screen-to-ground mapping is
    /// solved analytically for the orthographic projection, so panning and zooming keep the exact world point
    /// under the finger without raycasts.
    /// </remarks>
    public sealed class CameraRig : MonoBehaviour
    {
        [SerializeField] private CameraFraming[] _framings = DefaultFramings();
        [Tooltip("Framing used on start. 3/4 25° is the M2 candidate: diorama feel with the largest cells.")]
        [SerializeField, Min(0)] private int _startFraming = 1;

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
        [SerializeField, Min(0f)] private float _inertiaStopDelay = 0.08f;
        [SerializeField, Range(0f, 1f)] private float _overscrollResistance = 0.3f;
        [SerializeField, Min(0f)] private float _boundsReturnSharpness = 12f;
        [SerializeField, Min(0.01f)] private float _framingTransitionDuration = 0.35f;

        private Camera _camera;
        private Vector3 _framingTarget;
        private int _framingIndex;

        private float _pitch;
        private float _yaw;
        private float _size;
        private Vector3 _pivot;
        private Vector3 _velocity;
        private bool _isPanning;
        private float _lastPanMoveTime;

        private bool _isTransitioning;
        private float _transitionProgress;
        private float _fromPitch;
        private float _fromYaw;
        private float _fromSize;
        private Vector3 _fromPivot;
        private Vector3 _toPivot;

        public int FramingCount => _framings.Length;
        public int FramingIndex => _framingIndex;
        public string FramingName => _framings[_framingIndex].Name;
        public float Size => _size;
        public Vector3 Pivot => _pivot;

        public static CameraFraming[] DefaultFramings() => new[]
        {
            new CameraFraming("Iso 45°", pitch: 35f, yaw: 45f, defaultSize: 6f, minSize: 3.5f, maxSize: 9f),
            new CameraFraming("3/4 25°", pitch: 45f, yaw: 25f, defaultSize: 5.75f, minSize: 3.5f, maxSize: 9f),
            new CameraFraming("Front 0°", pitch: 50f, yaw: 0f, defaultSize: 5.5f, minSize: 3.5f, maxSize: 9f),
        };

        public string GetFramingName(int index) => _framings[index].Name;

        /// <param name="camera">The orthographic camera this rig drives.</param>
        /// <param name="framingTarget">World point placed at the framing viewport point on reset (the board centre).</param>
        public void Initialize(Camera camera, Vector3 framingTarget)
        {
            _camera = camera;
            _camera.orthographic = true;
            _framingTarget = framingTarget;
            SetFraming(_startFraming, animate: false);
        }

        public void SetFraming(int index, bool animate)
        {
            _framingIndex = Mathf.Clamp(index, 0, _framings.Length - 1);
            CameraFraming framing = _framings[_framingIndex];
            Vector3 targetPivot = PivotThatFrames(_framingTarget, framing.Pitch, framing.Yaw, framing.DefaultSize);

            _velocity = Vector3.zero;
            _isPanning = false;

            if (!animate)
            {
                _isTransitioning = false;
                _pitch = framing.Pitch;
                _yaw = framing.Yaw;
                _size = framing.DefaultSize;
                _pivot = targetPivot;
                ApplyToCamera();
                return;
            }

            _isTransitioning = true;
            _transitionProgress = 0f;
            _fromPitch = _pitch;
            _fromYaw = _yaw;
            _fromSize = _size;
            _fromPivot = _pivot;
            _toPivot = targetPivot;
        }

        public void ResetView(bool animate) => SetFraming(_framingIndex, animate);

        public void BeginPan()
        {
            StopMotion();
            _isPanning = true;
            _lastPanMoveTime = Time.unscaledTime;
        }

        /// <summary>Moves the view so the ground point under <paramref name="from"/> ends up under <paramref name="to"/>.</summary>
        /// <param name="deltaTime">Time since the previous pan step, used for inertia. Pass 0 to skip velocity tracking.</param>
        public void PanByScreen(Vector2 from, Vector2 to, float deltaTime)
        {
            if (_camera == null || _isTransitioning)
            {
                return;
            }

            Vector3 delta = GroundAtScreen(from) - GroundAtScreen(to);
            delta.y = 0f;
            delta.x = ResistOverscroll(_pivot.x, delta.x, _panBounds.xMin, _panBounds.xMax);
            delta.z = ResistOverscroll(_pivot.z, delta.z, _panBounds.yMin, _panBounds.yMax);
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
            if (Time.unscaledTime - _lastPanMoveTime > _inertiaStopDelay)
            {
                _velocity = Vector3.zero;
            }
        }

        public void StopMotion()
        {
            _velocity = Vector3.zero;
            _isTransitioning = false;
        }

        /// <summary>Zooms by <paramref name="factor"/> (above 1 zooms in) keeping the ground point under the anchor fixed.</summary>
        public void ZoomAt(float factor, Vector2 screenAnchor)
        {
            if (_camera == null || _isTransitioning || factor <= 0f)
            {
                return;
            }

            CameraFraming framing = _framings[_framingIndex];
            Vector3 before = GroundAtScreen(screenAnchor);
            _size = Mathf.Clamp(_size / factor, framing.MinSize, framing.MaxSize);
            Vector3 after = GroundAtScreen(screenAnchor);
            _pivot += before - after;
            ApplyToCamera();
        }

        public Vector3 GroundAtScreen(Vector2 screenPosition)
        {
            var viewport = new Vector2(screenPosition.x / _camera.pixelWidth, screenPosition.y / _camera.pixelHeight);
            return GroundAtViewport(viewport);
        }

        public Vector3 GroundAtViewport(Vector2 viewport) =>
            _pivot + GroundOffset(_pitch, _yaw, _size, _camera.aspect, viewport);

        private void LateUpdate()
        {
            if (_camera == null)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;

            if (_isTransitioning)
            {
                UpdateTransition(deltaTime);
            }
            else if (!_isPanning)
            {
                UpdateInertia(deltaTime);
            }

            ApplyToCamera();
        }

        private void UpdateTransition(float deltaTime)
        {
            _transitionProgress = Mathf.Min(1f, _transitionProgress + deltaTime / _framingTransitionDuration);
            float t = Mathf.SmoothStep(0f, 1f, _transitionProgress);
            CameraFraming framing = _framings[_framingIndex];

            _pitch = Mathf.Lerp(_fromPitch, framing.Pitch, t);
            _yaw = Mathf.LerpAngle(_fromYaw, framing.Yaw, t);
            _size = Mathf.Lerp(_fromSize, framing.DefaultSize, t);
            _pivot = Vector3.Lerp(_fromPivot, _toPivot, t);

            if (_transitionProgress >= 1f)
            {
                _isTransitioning = false;
            }
        }

        private void UpdateInertia(float deltaTime)
        {
            if (_velocity.sqrMagnitude > 1e-6f)
            {
                _pivot += _velocity * deltaTime;
                _velocity *= Mathf.Exp(-_inertiaDamping * deltaTime);
            }

            Vector3 clamped = ClampToBounds(_pivot);
            if (clamped == _pivot)
            {
                return;
            }

            // Soft bounds: glide back inside and drop the velocity that pushes outwards.
            _pivot = Vector3.Lerp(_pivot, clamped, 1f - Mathf.Exp(-_boundsReturnSharpness * deltaTime));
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

        private Vector3 PivotThatFrames(Vector3 target, float pitch, float yaw, float size)
        {
            Vector3 offset = GroundOffset(pitch, yaw, size, _camera.aspect, _targetViewportPoint);
            return new Vector3(target.x - offset.x, _groundHeight, target.z - offset.z);
        }

        private void ApplyToCamera()
        {
            if (_camera == null)
            {
                return;
            }

            _pivot.y = _groundHeight;
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            _camera.transform.SetPositionAndRotation(_pivot - rotation * Vector3.forward * _cameraDistance, rotation);
            _camera.orthographicSize = _size;
        }

        /// <summary>
        /// Offset from the pivot to the ground point seen at a viewport position. For an orthographic camera this
        /// does not depend on where the camera is, only on its rotation, size and aspect.
        /// </summary>
        private static Vector3 GroundOffset(float pitch, float yaw, float size, float aspect, Vector2 viewport)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            Vector3 forward = rotation * Vector3.forward;

            Vector3 onViewPlane = right * ((viewport.x - 0.5f) * 2f * size * aspect) + up * ((viewport.y - 0.5f) * 2f * size);

            // Slide along the view direction until the point is back on the ground plane.
            return onViewPlane - forward * (onViewPlane.y / forward.y);
        }
    }
}
